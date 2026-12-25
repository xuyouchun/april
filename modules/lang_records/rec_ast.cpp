#include "rec_tree.h"
#include <modules/common_ast_maker.h>
#include <algorithm>
#include <functional>

// The builder of the ast node of a record (see include/modules/lang_records.h): the class (or the struct) that the record is, with its properties, its constructor,
// Deconstruct, Equals, GetHashCode, ToString, the operators == and !=, and the copy that `with` makes. The nodes are made here, one by one, as the builders of cs
// make them for the text of a class: the parts that the user wrote (the types, the values of the parameters, the arguments of the base, the members) are the nodes
// that the public rules gave, they are put in the class as they are, so an error in them is told at the code of the user (a type name is used in more than one
// place: the node is the same one).

namespace X_ROOT_NS::modules::lang_records {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t   __t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The name of the helpers of the generated code: System.Runtime.CompilerServices.RecordSupport.
        const std::vector<const char_t *> __support_path = { _T("Runtime"), _T("CompilerServices"), _T("RecordSupport") };

        class __record_builder_t : public x_ast_builder_base_t<type_ast_node_t, __record_builder_t>
        {
            typedef x_ast_builder_base_t<type_ast_node_t, __record_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                __tokens.push_back(token);
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                switch (node->value())
                {
                    case (element_value_t)common_branch_value_t::attributes:
                        __attributes = node;
                        break;

                    case (element_value_t)xbranch_value_t::decorate:
                        __decorate_node = (decorate_ast_node_t *)node;
                        break;

                    case (element_value_t)xbranch_value_t::generic_params:
                        __generic_params = node;
                        break;

                    case (element_value_t)xbranch_value_t::generic_constraints:
                        __constraints = node;
                        break;

                    case (element_value_t)common_branch_value_t::type_name:
                        __bases.push_back(node);
                        break;

                    case (element_value_t)xbranch_value_t::param:
                        __params.push_back((param_ast_node_t *)node);
                        break;

                    case (element_value_t)xbranch_value_t::arguments:
                        __base_args = node;
                        break;

                    case (element_value_t)common_branch_value_t::field:
                    case (element_value_t)xbranch_value_t::impl_fields:
                    case (element_value_t)common_branch_value_t::property:
                    case (element_value_t)common_branch_value_t::method:
                    case (element_value_t)common_branch_value_t::event:
                    case (element_value_t)common_branch_value_t::type:
                    case (element_value_t)xbranch_value_t::type_def:
                        __members.push_back(node);
                        break;

                    default:
                        break;
                }
            }

            virtual void on_completed(__completed_args_t & args) override
            {
                if (!__read_tokens())
                    return;

                common_node_maker_t maker(this->__context);
                __m = &maker;
                __unit = &__name_token->code_unit;
                this->__node->code_unit = __unit;

                __read_members();
                __make();

                __m = nullptr;
            }

        private:
            common_node_maker_t *      __m = nullptr;
            const code_unit_t *             __unit = nullptr;

            std::vector<token_t *>          __tokens;
            token_t *                       __record_token = nullptr;
            token_t *                       __name_token = nullptr;
            bool                            __is_struct = false;
            bool                            __is_record = true;     // false: a class or a struct that has a primary constructor.
            bool                            __has_base_args = false;

            ast_node_t *                    __attributes = nullptr;
            decorate_ast_node_t *           __decorate_node = nullptr;
            ast_node_t *                    __generic_params = nullptr;
            ast_node_t *                    __constraints = nullptr;
            ast_node_t *                    __base_args = nullptr;
            std::vector<ast_node_t *>       __bases;
            std::vector<param_ast_node_t *> __params;
            std::vector<ast_node_t *>       __members;

            std::vector<name_t>             __declared;     // The names that the members of the body declare.
            std::vector<name_t>             __inherited;    // The names of the parameters that are passed as they are to the base.
            std::vector<name_t>             __generic_names;

            bool                            __derived = false;
            bool                            __sealed = false;
            bool                            __readonly = false;

            //-------- ---------- ---------- ---------- ----------

            // Whether the token is the word: class and struct are words of this language (their values are in its range), they are known by their characters.
            static bool __is_word(token_t * token, const char_t * word)
            {
                return string_t(token->code_unit.s, token->code_unit.length) == word;
            }

            // Reads the tokens: record, class or struct, the name, and the colon and the bracket of the arguments of the base.
            bool __read_tokens()
            {
                size_t index = 0;
                if (__tokens.size() < 2)
                    return false;

                __record_token = __tokens[index];

                // class Name(parameters): the first word is class or struct.
                if (__is_word(__record_token, _T("class")) || __is_word(__record_token, _T("struct")))
                {
                    __is_record = false;
                    __is_struct = __is_word(__record_token, _T("struct"));
                    index++;
                }
                else
                {
                    index++;
                    if (index < __tokens.size() && (__is_word(__tokens[index], _T("class")) || __is_word(__tokens[index], _T("struct"))))
                        __is_struct = __is_word(__tokens[index++], _T("struct"));
                }

                if (index >= __tokens.size())
                    return false;

                __name_token = __tokens[index++];

                bool after_colon = false;
                for (; index < __tokens.size(); index++)
                {
                    token_value_t value = __tokens[index]->value;
                    if (value == (token_value_t)__t::base_mark)
                        after_colon = true;
                    else if (after_colon && value == (token_value_t)__t::left_bracket)
                        __has_base_args = true;
                }

                return true;
            }

            static bool __has(const std::vector<name_t> & names, name_t name)
            {
                return std::find(names.begin(), names.end(), name) != names.end();
            }

            // The names that the body declares, the names of the generic parameters, and the parameters that are passed as they are to the base.
            void __read_members()
            {
                for (ast_node_t * node : __members)
                {
                    switch (node->value())
                    {
                        case (element_value_t)common_branch_value_t::property:
                            __declared.push_back(((property_ast_node_t *)node)->name);
                            break;

                        case (element_value_t)common_branch_value_t::method:
                            __declared.push_back(((method_ast_node_t *)node)->name);
                            break;

                        case (element_value_t)common_branch_value_t::field:
                            __declared.push_back(((field_ast_node_t *)node)->name);
                            break;

                        // Int32 a, b; : the names of the fields of the group.
                        case (element_value_t)xbranch_value_t::impl_fields:
                            ((impl_fields_ast_node_t *)node)->each_child_node<field_ast_node_t>(
                                impl_fields_ast_node_t::__items__,
                                [this](field_ast_node_t * item) { __declared.push_back(item->name); }
                            );
                            break;

                        case (element_value_t)common_branch_value_t::type:
                            __declared.push_back(((type_ast_node_t *)node)->name);
                            break;

                        default:
                            break;
                    }
                }

                if (__generic_params != nullptr)
                {
                    ((generic_params_ast_node_t *)__generic_params)->each_child_node<generic_param_ast_node_t>(
                        generic_params_ast_node_t::__params__,
                        [this](generic_param_ast_node_t * param) { __generic_names.push_back(param->name); }
                    );
                }

                __derived = __has_base_args && !__is_struct && !__bases.empty();
                __sealed = __decorate_node != nullptr && __decorate_node->is_sealed;
                __readonly = __decorate_node != nullptr && __decorate_node->is_readonly;

                // A parameter that is passed as it is to the base is a property of the base.
                if (__base_args != nullptr)
                {
                    ((arguments_ast_node_t *)__base_args)->each_child_node<argument_ast_node_t>(
                        arguments_ast_node_t::__arguments__,
                        [this](argument_ast_node_t * argument) {
                            ast_node_t * expression = argument->child_at(argument_ast_node_t::__expression__);
                            if (expression == nullptr)
                                return;

                            expression_t * eobject = ((expression_ast_node_t *)expression)->to_eobject();
                            string_t text = eobject != nullptr? eobject->to_string() : expression->to_string();
                            for (param_ast_node_t * param : __params)
                            {
                                if (text == (string_t)param->name)
                                    __inherited.push_back(param->name);
                            }
                        }
                    );
                }
            }

            //-------- ---------- ---------- ---------- ----------
            // The nodes.

            name_t __nm(const char_t * text)
            {
                return this->__to_name(string_t(text));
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

            // A type name of the units: System.IEquatable<Self>, Self<T>.
            struct __type_unit_t
            {
                name_t                      name;
                std::vector<ast_node_t *>   args;
            };

            type_name_ast_node_t * __type(const std::vector<__type_unit_t> & units, bool global, bool nullable = false)
            {
                auto * general = __new<general_type_name_ast_node_t>();

                for (const __type_unit_t & u : units)
                {
                    auto * unit = __new<name_unit_ast_node_t>();
                    unit->name = u.name;

                    if (!u.args.empty())
                    {
                        auto * args = __new<generic_args_ast_node_t>();
                        for (ast_node_t * type : u.args)
                        {
                            auto * arg = __new<generic_arg_ast_node_t>();
                            arg->set_child(generic_arg_ast_node_t::__type_name__, type);
                            arg->on_commit();
                            args->append_child(generic_args_ast_node_t::__generic_args__, arg);
                        }

                        args->on_commit();
                        unit->set_child(name_unit_ast_node_t::__generic_args__, args);
                    }

                    unit->on_commit();
                    general->append_child(general_type_name_ast_node_t::__units__, unit);
                }

                if (global)
                    general->set_global_type(global_type_t::global);

                if (nullable)
                    general->set_nullable();

                general->on_commit();

                auto * type_name = __new<type_name_ast_node_t>();
                type_name->set_child(type_name_ast_node_t::__underlying__, general);
                type_name->on_commit();

                return type_name;
            }

            // System.Name, System.Name<args>.
            type_name_ast_node_t * __system_type(const char_t * name, const std::vector<ast_node_t *> & args = {}, bool nullable = false)
            {
                return __type({ { __nm(_T("System")), {} }, { __nm(name), args } }, true, nullable);
            }

            // The type of the record: Name, Name<T, U>.
            type_name_ast_node_t * __self_type()
            {
                std::vector<ast_node_t *> args;
                for (name_t name : __generic_names)
                    args.push_back(__type({ { name, {} } }, false));

                return __type({ { __name_token_name(), args } }, false);
            }

            name_t __name_token_name()
            {
                return this->__to_name(__name_token);
            }

            //-------- ---------- ---------- ---------- ----------
            // The expressions.

            // A name.
            ast_node_t * __name_exp(name_t name)
            {
                auto * single = __new<common_single_node_t>();
                single->append_name(name, __token(__t::name));
                single->on_commit();
                return single;
            }

            // this
            ast_node_t * __this()
            {
                auto * single = __new<common_single_node_t>();
                single->append_token(__token(__t::k_this));
                single->on_commit();
                return single;
            }

            // receiver.name
            ast_node_t * __member(ast_node_t * receiver, name_t name)
            {
                auto * single = __new<common_single_node_t>();
                single->append_expression(receiver);
                single->append_token(__token(__t::member_point));
                single->append_name(name, __token(__t::name));
                single->on_commit();
                return single;
            }

            // The arguments of a call.
            arguments_ast_node_t * __arguments(const std::vector<ast_node_t *> & expressions)
            {
                auto * arguments = __new<arguments_ast_node_t>();
                for (ast_node_t * expression : expressions)
                {
                    auto * argument = __new<argument_ast_node_t>();
                    argument->set_child(argument_ast_node_t::__expression__, expression);
                    argument->on_commit();
                    arguments->append_child(arguments_ast_node_t::__arguments__, argument);
                }

                arguments->on_commit();
                return arguments;
            }

            // receiver.method(arguments)
            ast_node_t * __call(ast_node_t * receiver, const char_t * method, const std::vector<ast_node_t *> & arguments)
            {
                return __m->call(nullptr, receiver, method, arguments, this->__node);
            }

            // RecordSupport.method(arguments)
            ast_node_t * __support(const char_t * method, const std::vector<ast_node_t *> & arguments)
            {
                return __call(__m->member_expression(__nm(_T("System")), __support_path, this->__node), method, arguments);
            }

            // base.method(arguments)
            ast_node_t * __call_base(const char_t * method, const std::vector<ast_node_t *> & arguments)
            {
                auto * base = __new<common_single_node_t>();
                base->append_token(__token(__t::k_base));
                base->on_commit();
                return __call(base, method, arguments);
            }

            // A constant.
            ast_node_t * __constant(const cvalue_t & value)
            {
                auto * cvalue = __new<cvalue_ast_node_t>();
                cvalue->set_value(value);
                cvalue->on_commit();

                auto * expression = __new<expression_ast_node_t>();
                expression->append_cvalue(cvalue);
                expression->on_commit();
                return expression;
            }

            ast_node_t * __string(const string_t & text)
            {
                sid_t sid = this->__get_spool().to_sid(text);
                return __constant(cvalue_t(sid.c_str(), text.length()));
            }

            ast_node_t * __int(int32_t value)
            {
                return __constant(cvalue_t(value));
            }

            ast_node_t * __bool(bool value)
            {
                return __constant(cvalue_t(value));
            }

            // left op right
            ast_node_t * __binary(ast_node_t * left, __t op, ast_node_t * right)
            {
                auto * expression = __new<expression_ast_node_t>();
                expression->append_expression(left);
                expression->append_token(__token(op));
                expression->append_expression(right);
                expression->on_commit();
                return expression;
            }

            // !operand
            ast_node_t * __not(ast_node_t * operand)
            {
                auto * expression = __new<expression_ast_node_t>();
                expression->append_token(__token(__t::logic_not));
                expression->append_expression(operand);
                expression->on_commit();
                return expression;
            }

            // condition? left : right
            ast_node_t * __condition(ast_node_t * condition, ast_node_t * left, ast_node_t * right)
            {
                auto * expression = __new<expression_ast_node_t>();
                expression->append_expression(condition);
                expression->append_token(__token(__t::question_mark));
                expression->append_expression(left);
                expression->append_token(__token(__t::question_colon));
                expression->append_expression(right);
                expression->on_commit();
                return expression;
            }

            // (type)operand
            ast_node_t * __cast(ast_node_t * type, ast_node_t * operand)
            {
                auto * cast = __new<type_cast_exp_ast_node_t>();
                cast->set_child(type_cast_exp_ast_node_t::__type_name__, type);
                cast->set_child(type_cast_exp_ast_node_t::__expression__, operand);
                cast->on_commit();
                return __m->expression(cast, this->__node);
            }

            // operand is type
            ast_node_t * __is(ast_node_t * operand, ast_node_t * type)
            {
                auto * type_exp = __new<type_name_exp_ast_node_t>();
                type_exp->set_child(type_name_exp_ast_node_t::__type_name__, type);
                type_exp->on_commit();

                auto * expression = __new<expression_ast_node_t>();
                expression->append_expression(operand);
                expression->append_token(__token(__t::k_is));
                expression->append_expression(type_exp);
                expression->on_commit();
                return expression;
            }

            // new type(arguments)
            ast_node_t * __new_object(ast_node_t * type, const std::vector<ast_node_t *> & arguments)
            {
                auto * node = __new<new_ast_node_t>();
                node->set_child(new_ast_node_t::__type_name__, type);
                node->set_child(new_ast_node_t::__arguments__, __arguments(arguments));
                node->has_parentheses = true;
                node->on_commit();
                return __m->expression(node, this->__node);
            }

            // The expressions joined by an operator: a && b && c (nullptr when there are none).
            ast_node_t * __join(const std::vector<ast_node_t *> & items, __t op)
            {
                ast_node_t * result = nullptr;
                for (ast_node_t * item : items)
                    result = result == nullptr? item : __binary(result, op, item);

                return result;
            }

            //-------- ---------- ---------- ---------- ----------
            // The members.

            // The decorate: public, protected, static, virtual, override.
            decorate_ast_node_t * __decorate(access_value_t access, bool is_static = false, bool is_virtual = false, bool is_override = false)
            {
                auto * decorate = __new<decorate_ast_node_t>();
                decorate->set_access(access, __token(access == access_value_t::public_? __t::k_public : __t::k_protected));

                if (is_static)
                    decorate->set_static(__token(__t::k_static));

                if (is_virtual)
                    decorate->set_virtual(__token(__t::k_virtual));

                if (is_override)
                    decorate->set_override(__token(__t::k_override));

                decorate->on_commit();
                return decorate;
            }

            // The decorate of a method that is virtual, override, or none of them (a struct, a sealed record).
            decorate_ast_node_t * __virtual_decorate()
            {
                return __decorate(access_value_t::public_, false, !__is_struct && !__derived && !__sealed, __derived);
            }

            // A parameter: Type name.
            param_ast_node_t * __param(name_t name, ast_node_t * type, bool is_out = false)
            {
                auto * param = __new<param_ast_node_t>();
                param->set_name(name, __token(__t::name));

                if (is_out)
                    param->set_param_type(param_type_t::out, __token(__t::k_out));

                param->set_child(param_ast_node_t::__type_name__, type);
                param->on_commit();
                return param;
            }

            // A method: the type that it returns (nullptr for a constructor), the parameters and the statements.
            method_ast_node_t * __method(name_t name, ast_node_t * decorate, ast_node_t * type, const std::vector<ast_node_t *> & params,
                                         const std::vector<ast_node_t *> & statements, ast_node_t * base_arguments = nullptr)
            {
                auto * method = __new<method_ast_node_t>();
                if (!name.empty())
                    method->set_name(name, __name_token);

                method->set_child(method_ast_node_t::__decorate__, decorate);

                if (type != nullptr)
                    method->set_child(method_ast_node_t::__type_name__, type);

                auto * params_node = __new<params_ast_node_t>();
                for (ast_node_t * param : params)
                    params_node->append_child(params_ast_node_t::__params__, param);

                params_node->on_commit();
                method->set_child(method_ast_node_t::__params__, params_node);

                if (base_arguments != nullptr)
                    method->set_child(method_ast_node_t::__base_ctor_args__, base_arguments);

                method->set_child(method_ast_node_t::__body__, __m->block_of(statements, this->__node));
                method->on_commit();
                return method;
            }

            // return expression;
            ast_node_t * __return(ast_node_t * expression)
            {
                auto * statement = __new<return_st_ast_node_t>();
                statement->set_child(return_st_ast_node_t::__expression__, expression);
                statement->on_commit();
                return statement;
            }

            // target = value;
            ast_node_t * __assign(ast_node_t * target, ast_node_t * value)
            {
                auto * statement = __new<expression_st_ast_node_t>();
                statement->set_child(expression_st_ast_node_t::__expression__, __binary(target, __t::assign, value));
                statement->on_commit();
                return statement;
            }

            // The property of a parameter: public Type Name { get; init; } (set in a struct that is not readonly).
            property_ast_node_t * __property(param_ast_node_t * param)
            {
                auto * property = __new<property_ast_node_t>();
                property->set_name(param->name, param);
                property->set_child(property_ast_node_t::__type_name__, param->child_at(param_ast_node_t::__type_name__));
                property->set_child(property_ast_node_t::__decorate__, __decorate(access_value_t::public_));

                auto * getter = __new<impl_fake_method_ast_node_t>();
                getter->token_value = __t::k_get;
                getter->set_name(__nm(_T("get")), nullptr);
                getter->on_commit();
                property->set_child(property_ast_node_t::__get_method__, getter);

                bool settable = __is_struct && !__readonly;
                auto * setter = __new<impl_fake_method_ast_node_t>();
                setter->token_value = settable? __t::k_set : __t::k_init;
                setter->set_name(__nm(settable? _T("set") : _T("init")), nullptr);
                setter->on_commit();
                property->set_child(property_ast_node_t::__set_method__, setter);
                property->is_init_only = !settable;

                property->on_commit();
                return property;
            }

            // The field of a parameter of a primary constructor: private Type name;
            field_ast_node_t * __field(param_ast_node_t * param)
            {
                auto * field = __new<field_ast_node_t>();
                field->set_name(param->name, param);
                field->set_child(field_ast_node_t::__type_name__, param->child_at(param_ast_node_t::__type_name__));

                auto * decorate = __new<decorate_ast_node_t>();
                decorate->set_access(access_value_t::private_, __token(__t::k_private));
                decorate->on_commit();
                field->set_child(field_ast_node_t::__decorate__, decorate);

                field->on_commit();
                return field;
            }

            bool __is_own(param_ast_node_t * param) const
            {
                // The parameters of a class that has a primary constructor are all its own: the body uses them.
                return !__is_record || !__has(__inherited, param->name);
            }

            //-------- ---------- ---------- ---------- ----------
            // The class.

            void __make()
            {
                type_ast_node_t * type = this->__node;
                type->set_ttype(__is_struct? ttype_t::struct_ : ttype_t::class_, __record_token);
                type->set_name(__name_token_name(), __name_token);

                if (__attributes != nullptr)
                    type->set_child(type_ast_node_t::__attributes__, __attributes);

                if (__decorate_node != nullptr)
                {
                    // `readonly` is for the properties (get; init;), a struct that is not readonly has set.
                    __decorate_node->is_readonly = false;
                    type->set_child(type_ast_node_t::__decorate__, __decorate_node);
                }

                if (__generic_params != nullptr)
                    type->set_child(type_ast_node_t::__generic_params__, __generic_params);

                if (__constraints != nullptr)
                    type->set_child(type_ast_node_t::__generic_constraints__, __constraints);

                // The base and the interfaces.
                for (ast_node_t * base : __bases)
                    type->append_child(type_ast_node_t::__super_type_names__, base);

                // A class that has a primary constructor: a field for each parameter, the constructor, the members of the body.
                if (!__is_record)
                {
                    for (param_ast_node_t * param : __params)
                    {
                        if (!__has(__declared, param->name))
                            type->append_child(type_ast_node_t::__fields__, __field(param));
                    }

                    __make_constructor(type);

                    for (ast_node_t * member : __members)
                        __append_member(type, member);

                    return;
                }

                type->append_child(type_ast_node_t::__super_type_names__, __system_type(_T("IStringable")));
                type->append_child(type_ast_node_t::__super_type_names__, __system_type(_T("IEquality")));
                type->append_child(type_ast_node_t::__super_type_names__, __system_type(_T("IEquatable"), { __self_type() }));

                // The properties.
                for (param_ast_node_t * param : __params)
                {
                    if (!__has(__declared, param->name) && __is_own(param))
                        type->append_child(type_ast_node_t::__properties__, __property(param));
                }

                // A record that has no parameter has the constructor without parameters too (the copy constructor is not inherited, new R() needs it).
                __make_constructor(type);

                if (!__params.empty())
                    __make_deconstruct(type);

                if (!__is_struct)
                    __make_copy(type);

                // The members of the body.
                for (ast_node_t * member : __members)
                    __append_member(type, member);

                if (!__has(__declared, __nm(_T("ToString"))))
                    __make_to_string(type);

                if (!__has(__declared, __nm(_T("Equals"))))
                    __make_equals(type);

                if (!__has(__declared, __nm(_T("GetHashCode"))))
                    __make_hash_code(type);

                __make_operators(type);
            }

            // A member of the body goes where the builder of cs puts it.
            void __append_member(type_ast_node_t * type, ast_node_t * member)
            {
                switch (member->value())
                {
                    case (element_value_t)common_branch_value_t::field:
                    case (element_value_t)xbranch_value_t::impl_fields:
                        type->append_child(type_ast_node_t::__fields__, member);
                        break;

                    case (element_value_t)common_branch_value_t::property:
                        type->append_child(type_ast_node_t::__properties__, member);
                        break;

                    case (element_value_t)common_branch_value_t::method:
                        type->append_child(type_ast_node_t::__methods__, member);
                        break;

                    case (element_value_t)common_branch_value_t::event:
                        type->append_child(type_ast_node_t::__events__, member);
                        break;

                    case (element_value_t)common_branch_value_t::type:
                        type->append_child(type_ast_node_t::__nest_types__, member);
                        break;

                    case (element_value_t)xbranch_value_t::type_def:
                        type->append_child(type_ast_node_t::__type_defs__, member);
                        break;

                    default:
                        break;
                }
            }

            // Name(Type P, ...) : base(args) { this.P = P; ... }
            void __make_constructor(type_ast_node_t * type)
            {
                std::vector<ast_node_t *> statements;
                for (param_ast_node_t * param : __params)
                {
                    if (__is_own(param) && (__is_record || !__has(__declared, param->name)))
                        statements.push_back(__assign(__member(__this(), param->name), __name_exp(param->name)));
                }

                std::vector<ast_node_t *> params(__params.begin(), __params.end());
                method_ast_node_t * constructor =
                    __method(__name_token_name(), __decorate(access_value_t::public_), nullptr, params, statements, __has_base_args? __base_args : nullptr);

                // The parameters of a primary constructor are assigned before the initial values of the fields: they use them.
                if (!__is_record)
                    constructor->primary_assign_count = statements.size();

                type->append_child(type_ast_node_t::__methods__, constructor);
            }

            // public Void Deconstruct(out Type P, ...) { P = this.P; ... }
            void __make_deconstruct(type_ast_node_t * type)
            {
                std::vector<ast_node_t *> params, statements;
                for (param_ast_node_t * param : __params)
                {
                    params.push_back(__param(param->name, param->child_at(param_ast_node_t::__type_name__), true));
                    statements.push_back(__assign(__name_exp(param->name), __member(__this(), param->name)));
                }

                type->append_child(type_ast_node_t::__methods__,
                    __method(__nm(_T("Deconstruct")), __decorate(access_value_t::public_), __system_type(_T("Void")), params, statements));
            }

            // protected Name(Name original) : base(original) { this.P = original.P; ... }, and public Name __Clone() { return new Name(this); }: what `with` calls.
            void __make_copy(type_ast_node_t * type)
            {
                std::vector<ast_node_t *> statements;
                for (param_ast_node_t * param : __params)
                {
                    if (!__has(__declared, param->name) && __is_own(param))
                        statements.push_back(__assign(__member(__this(), param->name), __member(__name_exp(__nm(_T("original"))), param->name)));
                }

                ast_node_t * base_arguments = __derived? __arguments({ __name_exp(__nm(_T("original"))) }) : nullptr;
                type->append_child(type_ast_node_t::__methods__,
                    __method(__name_token_name(), __decorate(access_value_t::protected_), nullptr, { __param(__nm(_T("original")), __self_type()) }, statements, base_arguments));

                ast_node_t * result = __derived? __bases[0] : (ast_node_t *)__self_type();
                type->append_child(type_ast_node_t::__methods__,
                    __method(__nm(_T("__Clone")), __virtual_decorate(), result, {}, { __return(__new_object(__self_type(), { __this() })) }));
            }

            // public String ToString() { return "Name { P = " + RecordSupport.Text(this.P) + ", Q = " + ... + " }"; }
            void __make_to_string(type_ast_node_t * type)
            {
                ast_node_t * text = nullptr;
                string_t literal = (string_t)__name_token_name() + _T(" {");

                auto join = [&](ast_node_t * item) { text = text == nullptr? item : __binary(text, __t::add, item); };

                for (size_t k = 0; k < __params.size(); k++)
                {
                    param_ast_node_t * param = __params[k];
                    literal += string_t(k > 0? _T(",") : _T("")) + _T(" ") + (string_t)param->name + _T(" = ");

                    join(__string(literal));
                    join(__support(_T("Text"), { __member(__this(), param->name) }));
                    literal.clear();
                }

                join(__string(literal + _T(" }")));

                type->append_child(type_ast_node_t::__methods__,
                    __method(__nm(_T("ToString")), __virtual_decorate(), __system_type(_T("String")), {}, { __return(text) }));
            }

            // Equals(Name other), and Equals(Object? obj) (or Equals(Base other) for a record that derives from another one).
            void __make_equals(type_ast_node_t * type)
            {
                std::vector<ast_node_t *> parts;

                if (!__is_struct)
                {
                    if (__derived)
                        parts.push_back(__call_base(_T("Equals"), { __cast(__bases[0], __name_exp(__nm(_T("other")))) }));
                    else
                        parts.push_back(__support(_T("SameType"), { __this(), __name_exp(__nm(_T("other"))) }));
                }

                for (param_ast_node_t * param : __params)
                {
                    if (__is_own(param))
                        parts.push_back(__support(_T("Same"), { __member(__this(), param->name), __member(__name_exp(__nm(_T("other"))), param->name) }));
                }

                ast_node_t * result;
                if (__is_struct)
                {
                    result = __join(parts, __t::logic_and);
                    if (result == nullptr)
                        result = __bool(true);
                }
                else
                {
                    ast_node_t * rest = __binary(__not(__support(_T("IsNull"), { __name_exp(__nm(_T("other"))) })), __t::logic_and, __join(parts, __t::logic_and));
                    result = __binary(__support(_T("IsSame"), { __this(), __name_exp(__nm(_T("other"))) }), __t::logic_or, rest);
                }

                type->append_child(type_ast_node_t::__methods__,
                    __method(__nm(_T("Equals")), __decorate(access_value_t::public_, false, !__is_struct && !__derived && !__sealed), __system_type(_T("Boolean")),
                             { __param(__nm(_T("other")), __self_type()) }, { __return(result) }));

                if (__derived)
                {
                    // Equals(Base other): the object that is a Name is compared as a Name.
                    ast_node_t * test = __binary(__is(__name_exp(__nm(_T("other"))), __self_type()), __t::logic_and,
                                                 __call(__this(), _T("Equals"), { __cast(__self_type(), __name_exp(__nm(_T("other")))) }));
                    type->append_child(type_ast_node_t::__methods__,
                        __method(__nm(_T("Equals")), __decorate(access_value_t::public_, false, false, true), __system_type(_T("Boolean")),
                                 { __param(__nm(_T("other")), __bases[0]) }, { __return(test) }));
                }
                else
                {
                    ast_node_t * test = __binary(__is(__name_exp(__nm(_T("obj"))), __self_type()), __t::logic_and,
                                                 __call(__this(), _T("Equals"), { __cast(__self_type(), __name_exp(__nm(_T("obj")))) }));
                    type->append_child(type_ast_node_t::__methods__,
                        __method(__nm(_T("Equals")), __virtual_decorate(), __system_type(_T("Boolean")),
                                 { __param(__nm(_T("obj")), __system_type(_T("Object"), {}, true)) }, { __return(test) }));
                }
            }

            // public Int32 GetHashCode(): RecordSupport.Mix(RecordSupport.Mix(17, RecordSupport.Hash(this.P)), RecordSupport.Hash(this.Q))
            void __make_hash_code(type_ast_node_t * type)
            {
                ast_node_t * hash = __derived? __call_base(_T("GetHashCode"), {}) : __int(17);

                for (param_ast_node_t * param : __params)
                {
                    if (__is_own(param))
                        hash = __support(_T("Mix"), { hash, __support(_T("Hash"), { __member(__this(), param->name) }) });
                }

                type->append_child(type_ast_node_t::__methods__,
                    __method(__nm(_T("GetHashCode")), __virtual_decorate(), __system_type(_T("Int32")), {}, { __return(hash) }));
            }

            // The operators: left == right, and left != right.
            void __make_operators(type_ast_node_t * type)
            {
                ast_node_t * equal;
                if (__is_struct)
                    equal = __call(__name_exp(__nm(_T("left"))), _T("Equals"), { __name_exp(__nm(_T("right"))) });
                else
                    equal = __condition(__support(_T("IsNull"), { __name_exp(__nm(_T("left"))) }), __support(_T("IsNull"), { __name_exp(__nm(_T("right"))) }),
                                        __call(__name_exp(__nm(_T("left"))), _T("Equals"), { __name_exp(__nm(_T("right"))) }));

                std::vector<ast_node_t *> params = { __param(__nm(_T("left")), __self_type()), __param(__nm(_T("right")), __self_type()) };
                auto * equal_method = __method(name_t::null, __decorate(access_value_t::public_, true), __system_type(_T("Boolean")), params, { __return(equal) });
                __set_operator(equal_method, operator_t::equal);
                type->append_child(type_ast_node_t::__methods__, equal_method);

                ast_node_t * not_equal = __not(__binary(__name_exp(__nm(_T("left"))), __t::equal, __name_exp(__nm(_T("right")))));
                std::vector<ast_node_t *> params2 = { __param(__nm(_T("left")), __self_type()), __param(__nm(_T("right")), __self_type()) };
                auto * not_equal_method = __method(name_t::null, __decorate(access_value_t::public_, true), __system_type(_T("Boolean")), params2, { __return(not_equal) });
                __set_operator(not_equal_method, operator_t::not_equal);
                type->append_child(type_ast_node_t::__methods__, not_equal_method);
            }

            void __set_operator(method_ast_node_t * method, operator_t op)
            {
                method->set_operator(get_system_operator_property(op), __name_token);
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_records_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        return __record_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_records
