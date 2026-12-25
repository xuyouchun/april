#include "ext_tree.h"
#include <modules/common_ast_maker.h>
#include <algorithm>
#include <functional>

// The builder of the ast node of an extension block (see include/modules/lang_extensions.h): the members that the block gives to the class that has it. The
// members that the user wrote (their types, their parameters, their bodies) are the nodes that the public rules gave, they are changed as they are:
//
//      extension<T>(List<T> list) where T : struct { public T First() => list[0]; }
//
// is, for the class, the method `public static T First<T>(this List<T> list) where T : struct => list[0];`. The generic parameters and the constraints of the
// block are made again for each member (a generic parameter is owned by one method). A property that has a getter only is the method get_Name(this ...): the compiler
// calls it for `x.Name` when the type of `x` has no member Name (see __walk_extension_property in compile/ast_utils.cpp).

namespace X_ROOT_NS::modules::lang_extensions {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t   __t;
    typedef common_log_code_t           __c_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        class __extension_builder_t : public x_ast_builder_base_t<common_members_node_t, __extension_builder_t>
        {
            typedef x_ast_builder_base_t<common_members_node_t, __extension_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if (__keyword == nullptr)
                    __keyword = token;
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                switch (node->value())
                {
                    case (element_value_t)xbranch_value_t::generic_params:
                        __generic_params = (generic_params_ast_node_t *)node;
                        break;

                    case (element_value_t)xbranch_value_t::param:
                        __receiver = (param_ast_node_t *)node;
                        break;

                    case (element_value_t)xbranch_value_t::generic_constraints:
                        __constraints = (generic_constraints_ast_node_t *)node;
                        break;

                    case (element_value_t)common_branch_value_t::method:
                    case (element_value_t)common_branch_value_t::property:
                        __members.push_back(node);
                        break;

                    case (element_value_t)common_branch_value_t::field:
                    case (element_value_t)xbranch_value_t::impl_fields:
                        __unsupported(node, _T("a field"), _T("an extension block has methods and properties"));
                        break;

                    case (element_value_t)common_branch_value_t::event:
                        __unsupported(node, _T("an event"), _T("an extension block has methods and properties"));
                        break;

                    case (element_value_t)common_branch_value_t::type:
                    case (element_value_t)xbranch_value_t::type_def:
                        __unsupported(node, _T("a type"), _T("an extension block has methods and properties"));
                        break;

                    default:
                        break;
                }
            }

            virtual void on_completed(__completed_args_t & args) override
            {
                if (__receiver == nullptr || __keyword == nullptr)
                    return;

                common_node_maker_t maker(this->__context);
                __m = &maker;
                __unit = &__keyword->code_unit;
                this->__node->code_unit = __unit;

                for (ast_node_t * member : __members)
                {
                    ast_node_t * result = nullptr;
                    if (member->value() == (element_value_t)common_branch_value_t::method)
                        result = __lower_method((method_ast_node_t *)member);
                    else
                        result = __lower_property((property_ast_node_t *)member);

                    if (result != nullptr)
                        this->__node->append(result);
                }

                __m = nullptr;
            }

        private:
            common_node_maker_t *      __m = nullptr;
            const code_unit_t *             __unit = nullptr;

            token_t *                       __keyword = nullptr;
            param_ast_node_t *              __receiver = nullptr;
            generic_params_ast_node_t *     __generic_params = nullptr;
            generic_constraints_ast_node_t * __constraints = nullptr;
            std::vector<ast_node_t *>       __members;

            //-------- ---------- ---------- ---------- ----------

            void __unsupported(ast_node_t * node, const char_t * what, const char_t * reason)
            {
                ast_log(this->__context, node, __c_t::extension_member_not_supported, what, reason);
            }

            template<typename node_t>
            node_t * __new()
            {
                node_t * node = __m->new_node<node_t>();
                ((ast_node_t *)node)->code_unit = __unit;
                return node;
            }

            token_t * __token(__t value)
            {
                return this->template __new_obj<token_t>((token_value_t)value, __unit);
            }

            name_t __nm(const string_t & text)
            {
                return this->__to_name(text);
            }

            //-------- ---------- ---------- ---------- ----------

            // The decorate of the member: it is static (the receiver is its first parameter). A member that is written static is not an
            // extension of the receiver.
            bool __make_static(ast_node_t * member, ast_node_t * decorate_node, decorate_ast_node_t *& result)
            {
                auto * decorate = (decorate_ast_node_t *)decorate_node;
                if (decorate != nullptr && decorate->is_static)
                {
                    __unsupported(member, _T("a static member"), _T("the members of the block are those of the receiver"));
                    return false;
                }

                if (decorate == nullptr)
                    decorate = __new<decorate_ast_node_t>();

                decorate->set_static(__token(__t::k_static));
                decorate->on_commit();

                result = decorate;
                return true;
            }

            // The parameter of the receiver: (this Type name).
            param_ast_node_t * __this_param()
            {
                auto * param = __new<param_ast_node_t>();
                param->set_name(__receiver->name, __token(__t::name));
                param->set_this(__token(__t::k_this));

                if (__receiver->ptype != param_type_t::__default__)
                    param->set_param_type(__receiver->ptype, __token(__t::name));

                param->set_child(param_ast_node_t::__type_name__, __receiver->child_at(param_ast_node_t::__type_name__));
                param->on_commit();
                return param;
            }

            // The generic parameters of the block, made again, and then those that the method has.
            generic_params_ast_node_t * __make_generic_params(ast_node_t * own)
            {
                if (__generic_params == nullptr)
                    return (generic_params_ast_node_t *)own;

                auto * params = __new<generic_params_ast_node_t>();
                bool ok = true;

                __generic_params->each_child_node<generic_param_ast_node_t>(
                    generic_params_ast_node_t::__params__,
                    [&](generic_param_ast_node_t * source) {
                        if (source->value_type_name != nullptr)
                        {
                            __unsupported(source, _T("a generic parameter that is a constant"), _T("the parameters of the block are types"));
                            ok = false;
                            return;
                        }

                        auto * param = __new<generic_param_ast_node_t>();
                        param->set_name(source->name, __token(__t::name));
                        param->on_commit();
                        params->append_child(generic_params_ast_node_t::__params__, param);
                    }
                );

                if (!ok)
                    return (generic_params_ast_node_t *)own;

                if (own != nullptr)
                {
                    ((generic_params_ast_node_t *)own)->each_child_node<generic_param_ast_node_t>(
                        generic_params_ast_node_t::__params__,
                        [&](generic_param_ast_node_t * param) {
                            // The constraints are linked again when the method is committed.
                            param->constraints.clear();
                            params->append_child(generic_params_ast_node_t::__params__, param);
                        }
                    );
                }

                params->on_commit();
                return params;
            }

            // The constraints of the block, made again, and then those that the method has.
            generic_constraints_ast_node_t * __make_constraints(ast_node_t * own)
            {
                if (__constraints == nullptr)
                    return (generic_constraints_ast_node_t *)own;

                auto * constraints = __new<generic_constraints_ast_node_t>();

                __constraints->each_child_node<generic_constraint_ast_node_t>(
                    generic_constraints_ast_node_t::__constraints__,
                    [&](generic_constraint_ast_node_t * source) {
                        if (source->value_expression != nullptr)
                        {
                            __unsupported(source, _T("a condition on values"), _T("the constraints of the block are about types"));
                            return;
                        }

                        auto * constraint = __new<generic_constraint_ast_node_t>();
                        constraint->set_name(source->param_name, __token(__t::name));
                        constraint->cttype = source->cttype;

                        // The types of the constraint (the nodes that the user wrote: notnull and unmanaged are there, the commit tells them again).
                        source->each_child_node<ast_node_t>(
                            generic_constraint_ast_node_t::__type_names__,
                            [&](ast_node_t * type_name) {
                                constraint->append_child(generic_constraint_ast_node_t::__type_names__, type_name);
                            }
                        );

                        constraint->on_commit();
                        constraints->append_child(generic_constraints_ast_node_t::__constraints__, constraint);
                    }
                );

                if (own != nullptr)
                {
                    ((generic_constraints_ast_node_t *)own)->each_child_node<generic_constraint_ast_node_t>(
                        generic_constraints_ast_node_t::__constraints__,
                        [&](generic_constraint_ast_node_t * constraint) {
                            constraints->append_child(generic_constraints_ast_node_t::__constraints__, constraint);
                        }
                    );
                }

                constraints->on_commit();
                return constraints;
            }

            // The method gets the receiver as its first parameter, the generic parameters and the constraints of the block, and it is static.
            void __extend(method_ast_node_t * method, decorate_ast_node_t * decorate)
            {
                method->set_child(method_ast_node_t::__decorate__, decorate);

                auto * params = __new<params_ast_node_t>();
                params->append_child(params_ast_node_t::__params__, __this_param());

                auto * own_params = (params_ast_node_t *)method->child_at(method_ast_node_t::__params__);
                if (own_params != nullptr)
                {
                    own_params->each_child_node<param_ast_node_t>(
                        params_ast_node_t::__params__,
                        [&](param_ast_node_t * param) { params->append_child(params_ast_node_t::__params__, param); }
                    );
                }

                params->on_commit();
                method->set_child(method_ast_node_t::__params__, params);

                auto * generic_params = __make_generic_params(method->child_at(method_ast_node_t::__generic_params__));
                if (generic_params != nullptr)
                    method->set_child(method_ast_node_t::__generic_params__, generic_params);

                auto * constraints = __make_constraints(method->child_at(method_ast_node_t::__generic_constraints__));
                if (constraints != nullptr)
                    method->set_child(method_ast_node_t::__generic_constraints__, constraints);

                method->on_commit();
            }

            //-------- ---------- ---------- ---------- ----------

            // A method of the block: public T First() => ... is public static T First<T>(this List<T> list) => ...
            ast_node_t * __lower_method(method_ast_node_t * method)
            {
                if (method->trait != method_trait_t::normal && method->trait != method_trait_t::__default__)
                {
                    __unsupported(method, _T("a constructor or a destructor"), _T("an extension block has methods and properties"));
                    return nullptr;
                }

                decorate_ast_node_t * decorate = nullptr;
                if (!__make_static(method, method->child_at(method_ast_node_t::__decorate__), decorate))
                    return nullptr;

                __extend(method, decorate);
                return method;
            }

            // A property of the block that has a getter only: public Int32 Len => s.Length; is the method get_Len(this String s).
            ast_node_t * __lower_property(property_ast_node_t * property)
            {
                if (property->child_at(property_ast_node_t::__set_method__) != nullptr)
                {
                    __unsupported(property, _T("a setter"), _T("the property of an extension block has a getter only"));
                    return nullptr;
                }

                if (property->child_at(property_ast_node_t::__params__) != nullptr)
                {
                    __unsupported(property, _T("an indexer"), _T("an extension block has methods and properties"));
                    return nullptr;
                }

                if (property->child_at(property_ast_node_t::__initializer__) != nullptr)
                {
                    __unsupported(property, _T("a property that has an initial value"), _T("the property of an extension block has a getter only"));
                    return nullptr;
                }

                ast_node_t * getter = property->child_at(property_ast_node_t::__get_method__);
                ast_node_t * body = getter == nullptr? nullptr : getter->child_at(method_ast_node_t::__body__);

                if (body == nullptr)
                {
                    __unsupported(property, _T("a property that has no body"), _T("the getter of the property of an extension block is written"));
                    return nullptr;
                }

                decorate_ast_node_t * decorate = nullptr;
                if (!__make_static(property, property->child_at(property_ast_node_t::__decorate__), decorate))
                    return nullptr;

                auto * method = __new<method_ast_node_t>();
                method->set_name(__nm(_F(_T("get_%1%"), property->name)), __token(__t::name));
                method->set_child(method_ast_node_t::__type_name__, property->child_at(property_ast_node_t::__type_name__));
                method->set_child(method_ast_node_t::__body__, body);

                if (property->child_at(property_ast_node_t::__attributes__) != nullptr)
                    method->set_child(method_ast_node_t::__attributes__, property->child_at(property_ast_node_t::__attributes__));

                __extend(method, decorate);
                return method;
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_extensions_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        return __extension_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_extensions
