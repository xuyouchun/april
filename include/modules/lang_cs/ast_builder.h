
#include <lang_cs.h>
#include <modules/lang_cs/utils.h>
#include <modules/lang_cs/cs_analyze_tree.h>
#include <modules/lang_cs/ast.h>
#include <algorithm.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;

        typedef cs_token_value_t __token_value_t;
    }

    ////////// ////////// ////////// ////////// //////////

    typedef cs_log_code_t           __c_t;
    typedef common_log_code_t       __cc_t;
    typedef xbranch_value_t         __xc_value_t;

    // Base class of ast builder.
    template<typename _ast_t, typename _self_t,
        typename _base_t = x_ast_builder_base_t<_ast_t, _self_t>
    >
    class __ast_builder_base_t : public _base_t
    {
    public:
        typedef _base_t __base_t;
        using __base_t::__base_t;

        template<typename element_t>
        void __log_logic_error(element_t element, const logic_error_base_t & e)
        {
            __base_t::__log(element, __c_t::__error__, _str(e));
        }

    protected:
        auto __to_mname_ast(const string_t & name, code_unit_t * code_unit = nullptr)
        {
            const ast_value_t value = (ast_value_t)cs_branch_type_t::mname;
            return this->template __to_ast<value, mname_t *>(
                this->__to_mname(name), code_unit
            );
        }

        auto __to_name_unit_ast(const string_t & name)
        {
            const ast_value_t value = (ast_value_t)cs_branch_type_t::name_unit;
            return this->template __to_ast<value, name_unit_t>(
                name_unit_t(this->__to_name(name), nullptr)
            );
        }

        // The type name System.Ref<T> of the type name of a node: what the getter of a property that returns ref T returns (the
        // node is the one of the type of the property).
        type_name_ast_node_t * __make_ref_type_name_of(type_name_ast_node_t * element)
        {
            auto * general = this->template __new_ast<general_type_name_ast_node_t>();
            general->is_ref_wrapper = true;
            general->ref_element = element;
            general->on_commit();

            auto * type_name = this->template __new_ast<type_name_ast_node_t>();
            type_name->set_child(type_name_ast_node_t::__underlying__, general);
            type_name->on_commit();

            return type_name;
        }

        // The array that an initializer of an inline array is (Byte buf[4] = { 1, 2 }): new[] { 1, 2 } without the type of the
        // items, that is given when it is walked.
        ast_node_t * __new_typeless_array(ast_node_t * initializer)
        {
            auto * array = this->template __new_ast<new_array_ast_node_t>();
            array->set_child(new_array_ast_node_t::__initializer__, initializer);
            array->set_child(new_array_ast_node_t::__lengths__,
                this->template __new_ast_with_commit<__default_array_lengths_ast_node_t>()
            );
            array->on_commit();

            return array;
        }

        // The type name System.Delegate<R, P1, P2 ...> of the type names of a return type and of the params: the type of a local function.
        type_name_ast_node_t * __make_delegate_type_name(const std::vector<ast_node_t *> & types)
        {
            auto * args = this->template __new_ast<generic_args_ast_node_t>();

            for (ast_node_t * type : types)
            {
                auto * arg = this->template __new_ast<generic_arg_ast_node_t>();
                arg->set_child(generic_arg_ast_node_t::__type_name__, type);
                arg->on_commit();

                args->append_child(generic_args_ast_node_t::__generic_args__, arg);
            }

            args->on_commit();

            auto * unit = this->template __new_ast<name_unit_ast_node_t>();
            unit->name = this->__to_name(_T("Delegate"));
            unit->set_child(name_unit_ast_node_t::__generic_args__, args);
            unit->on_commit();

            auto * general = this->template __new_ast<general_type_name_ast_node_t>();
            general->append_child(general_type_name_ast_node_t::__units__, this->__to_name_unit_ast(_T("System")));
            general->append_child(general_type_name_ast_node_t::__units__, unit);
            general->set_global_type(global_type_t::global);
            general->on_commit();

            auto * type_name = this->template __new_ast<type_name_ast_node_t>();
            type_name->set_child(type_name_ast_node_t::__underlying__, general);
            type_name->on_commit();

            return type_name;
        }

        // The type name System.Ref<T> of a type name T: what a method (or the getter of a property) that returns ref T returns,
        // the address of a T.
        type_name_ast_node_t * __make_ref_type_name(ast_node_t * element)
        {
            auto * arg = this->template __new_ast<generic_arg_ast_node_t>();
            arg->set_child(generic_arg_ast_node_t::__type_name__, element);
            arg->on_commit();

            auto * args = this->template __new_ast<generic_args_ast_node_t>();
            args->append_child(generic_args_ast_node_t::__generic_args__, arg);
            args->on_commit();

            auto * unit = this->template __new_ast<name_unit_ast_node_t>();
            unit->name = this->__to_name(_T("Ref"));
            unit->set_child(name_unit_ast_node_t::__generic_args__, args);
            unit->on_commit();

            auto * general = this->template __new_ast<general_type_name_ast_node_t>();
            general->append_child(general_type_name_ast_node_t::__units__, this->__to_name_unit_ast(_T("System")));
            general->append_child(general_type_name_ast_node_t::__units__, unit);
            general->set_global_type(global_type_t::global);
            general->is_ref_wrapper = true;
            general->on_commit();

            auto * type_name = this->template __new_ast<type_name_ast_node_t>();
            type_name->set_child(type_name_ast_node_t::__underlying__, general);
            type_name->on_commit();

            return type_name;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    #define AstBuilderName(name)    name##_ast_builder_t
    #define AstName(name)           name##_ast_node_t

    #define AstBuilder(name)                                                    \
        class AstBuilderName(name)                                              \
            : public __ast_builder_base_t<AstName(name), AstBuilderName(name)>  \
        {                                                                       \
            typedef ast_builder_completed_args_t    __completed_args_t;         \
            typedef ast_builder_apply_token_args_t  __apply_token_args_t;       \
            typedef ast_builder_apply_ast_args_t    __apply_ast_args_t;         \
        public:                                                                 \
            typedef __ast_builder_base_t<                                       \
                AstName(name), AstBuilderName(name)                             \
            > __base_t;                                                         \
            using __base_t::__base_t;                                           \
                                                                                \
            virtual void apply_token(token_t * token,                           \
                                __apply_token_args_t & args) override;          \
                                                                                \
            virtual void apply_ast(ast_node_t * node,                           \
                                __apply_ast_args_t & args) override;            \
                                                                                \
            virtual void on_completed(__completed_args_t & args) override;


    #define EndAstBuilder                                                       \
        };

    ////////// ////////// ////////// ////////// //////////

    #define __Builder(name)         AstBuilder(name)
    #define __EndBuilder            EndAstBuilder

    #define __SimpleBuilder(name)                                               \
        __Builder(name)                                                         \
        __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // expression

    __SimpleBuilder(expression)

    ////////// ////////// ////////// ////////// //////////
    // mname

    __SimpleBuilder(mname)

    ////////// ////////// ////////// ////////// //////////
    // expressions

    __SimpleBuilder(expressions)

    ////////// ////////// ////////// ////////// //////////
    // type_name

    __SimpleBuilder(type_name)

    ////////// ////////// ////////// ////////// //////////
    // name_unit

    __SimpleBuilder(name_unit)

    ////////// ////////// ////////// ////////// //////////
    // general_type_name

    __Builder(general_type_name)

        void __set_name(const string_t & name, token_t * token, bool is_root = true);

        global_type_t __global_type = global_type_t::__default__;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // array_type_name

    __Builder(array_type_name)

        ast_node_t * __last_dimension = nullptr;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // uncertain_type_name

    __SimpleBuilder(uncertain_type_name)

    ////////// ////////// ////////// ////////// //////////
    // type_def_param

    __SimpleBuilder(type_def_param)

    ////////// ////////// ////////// ////////// //////////
    // type_def_params

    __SimpleBuilder(type_def_params)

    ////////// ////////// ////////// ////////// //////////
    // type_def

    __SimpleBuilder(type_def)

    ////////// ////////// ////////// ////////// //////////
    // type_of

    __SimpleBuilder(type_of)

    ////////// ////////// ////////// ////////// //////////
    // generic_param

    __SimpleBuilder(generic_param)

    ////////// ////////// ////////// ////////// //////////
    // generic_params

    __SimpleBuilder(generic_params)

    ////////// ////////// ////////// ////////// //////////
    // generic_constraint

    __SimpleBuilder(generic_constraint)

    ////////// ////////// ////////// ////////// //////////
    // generic_constraints

    __SimpleBuilder(generic_constraints)

    ////////// ////////// ////////// ////////// //////////
    // generic_arg

    __SimpleBuilder(generic_arg)

    ////////// ////////// ////////// ////////// //////////
    // deconstruct_st, deconstruct_assign_st

    // The nodes of the statements that the deconstructions are made of.
    typedef defination_st_ast_node_t        deconstruct_st_ast_node_t;
    typedef defination_st_ast_node_t        deconstruct_var_st_ast_node_t;
    typedef statement_group_st_ast_node_t   deconstruct_assign_st_ast_node_t;

    // A local function is the definition of a variable that holds a lambda.
    typedef defination_st_ast_node_t        local_function_st_ast_node_t;

    __Builder(local_function_st)

        ast_node_t * __attributes = nullptr;
        ast_node_t * __ret = nullptr;
        ast_node_t * __params = nullptr;
        ast_node_t * __body = nullptr;
        token_t    * __name_token = nullptr;
        bool         __static_keyword = false;   // static F() ... (an error)
        name_t       __name;

    __EndBuilder

    __Builder(deconstruct_st)

        ast_node_t * __args = nullptr;
        ast_node_t * __value = nullptr;
        token_t    * __first = nullptr;

    __EndBuilder

    __Builder(deconstruct_var_st)

        std::vector<std::pair<name_t, token_t *>> __names;
        ast_node_t * __value = nullptr;
        token_t    * __first = nullptr;

    __EndBuilder

    __Builder(deconstruct_assign_st)

        std::vector<std::pair<name_t, token_t *>> __names;
        ast_node_t * __value = nullptr;
        token_t    * __first = nullptr;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // generic_args

    __Builder(generic_args)

        ast_node_t * __last_arg = nullptr;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // argument

    __SimpleBuilder(argument)

    ////////// ////////// ////////// ////////// //////////
    // arguments

    __SimpleBuilder(arguments)

    ////////// ////////// ////////// ////////// //////////
    // cvalue

    __Builder(cvalue)

        template<typename value_t>
        void __set_value(token_t * token, value_t && value);

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // _attribute_group

    __SimpleBuilder(_attribute_group)

    ////////// ////////// ////////// ////////// //////////
    // _attribute_group.__item

    __SimpleBuilder(_attribute_group_item)

    ////////// ////////// ////////// ////////// //////////
    // _attribute_group.__assign

    __SimpleBuilder(_attribute_group_assign)

    ////////// ////////// ////////// ////////// //////////
    // new.__assign

    __SimpleBuilder(new_assign)

    ////////// ////////// ////////// ////////// //////////
    // _assembly_group

    __SimpleBuilder(_assembly_group)

    ////////// ////////// ////////// ////////// //////////
    // _assembly_group.__item

    __SimpleBuilder(_assembly_group_item)

    ////////// ////////// ////////// ////////// //////////
    // _assembly_group.__assign

    __SimpleBuilder(_assembly_group_assign)

    ////////// ////////// ////////// ////////// //////////
    // _attribute_type_name

    __SimpleBuilder(_attribute_type_name)

    ////////// ////////// ////////// ////////// //////////
    // attributes

    __SimpleBuilder(attributes)

    ////////// ////////// ////////// ////////// //////////
    // _decorate_complex

    __SimpleBuilder(_decorate_complex)

    ////////// ////////// ////////// ////////// //////////
    // statement

    __SimpleBuilder(statement)

    ////////// ////////// ////////// ////////// //////////
    // method_body

    __Builder(method_body)

        bool __throw = false;       // => throw expression;
        bool __ref = false;         // => ref expression;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // property

    __Builder(property)

        bool __throw = false;       // Type Name => throw expression;
        bool __ref_ret = false;     // ref Type Name: the getter returns the address (System.Ref<Type>)
        bool __ref_arrow = false;   // Type Name => ref expression;
        bool __type_seen = false;   // The type of the property was read: a ref after it is the one of the arrow.
        type_name_ast_node_t * __ret_node = nullptr;    // The node of the type of the property.

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // event

    __SimpleBuilder(event)

    ////////// ////////// ////////// ////////// //////////
    // _single_expression

    __Builder(_single_expression)

        int __questions = 0;        // The ? that have not their colon yet.

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // _function_name_expression

    __SimpleBuilder(_function_name_expression)

    ////////// ////////// ////////// ////////// //////////
    // type_name_exp

    __SimpleBuilder(type_name_exp)

    ////////// ////////// ////////// ////////// //////////
    // declaration_exp

    __SimpleBuilder(declaration_exp)

    ////////// ////////// ////////// ////////// //////////
    // type_cast_exp

    __SimpleBuilder(type_cast_exp)

    ////////// ////////// ////////// ////////// //////////
    // function

    __SimpleBuilder(function)

    ////////// ////////// ////////// ////////// //////////
    // index

    __SimpleBuilder(index)

    ////////// ////////// ////////// ////////// //////////
    // new

    __SimpleBuilder(new)

    ////////// ////////// ////////// ////////// //////////
    // new_array

    __Builder(new_array)

        int                 __closed = 0;       // The count of the closed brackets.
        int                 __rank = 0;         // The rank of the current rank specifier.
        std::vector<int>    __ranks;            // The ranks of the rank specifiers: new T[n][][,]

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // array_initializer

    __SimpleBuilder(array_initializer)

    ////////// ////////// ////////// ////////// //////////
    // array_lengths

    __Builder(array_lengths)

        ast_node_t * __last_exp = nullptr;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // lambda

    __Builder(lambda)

        bool __throw = false;       // x => throw expression
        bool __async = false;       // async x => ...

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // default_value

    __SimpleBuilder(default_value)

    ////////// ////////// ////////// ////////// //////////
    // checked_exp

    __SimpleBuilder(checked_exp)

    ////////// ////////// ////////// ////////// //////////
    // await_exp

    __SimpleBuilder(await_exp)

    ////////// ////////// ////////// ////////// //////////
    // throw_exp

    __SimpleBuilder(throw_exp)

    ////////// ////////// ////////// ////////// //////////
    // index_range

    __Builder(index_range)

        bool __hat = false;         // ^ is written before the next expression.
        bool __dots = false;        // .. is written.

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // statements

    __SimpleBuilder(statements)

    ////////// ////////// ////////// ////////// //////////
    // expresison_st

    __SimpleBuilder(expression_st)

    ////////// ////////// ////////// ////////// //////////
    // type_def_st

    __SimpleBuilder(type_def_st)

    ////////// ////////// ////////// ////////// //////////
    // defination_st

    __SimpleBuilder(defination_st)

    ////////// ////////// ////////// ////////// //////////
    // _defination_st_item

    __SimpleBuilder(_defination_st_item)

    ////////// ////////// ////////// ////////// //////////
    // break_st

    __SimpleBuilder(break_st)

    ////////// ////////// ////////// ////////// //////////
    // continue_st

    __SimpleBuilder(continue_st)

    ////////// ////////// ////////// ////////// //////////
    // throw_st

    __SimpleBuilder(throw_st)

    ////////// ////////// ////////// ////////// //////////
    // goto_st

    __Builder(goto_st)

        bool __goto = false;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // return_st

    __SimpleBuilder(return_st)

    ////////// ////////// ////////// ////////// //////////
    // yield_st

    __SimpleBuilder(yield_st)

    ////////// ////////// ////////// ////////// //////////
    // do_while_st

    __SimpleBuilder(do_while_st)

    ////////// ////////// ////////// ////////// //////////
    // while_st

    __SimpleBuilder(while_st)

    ////////// ////////// ////////// ////////// //////////
    // for_st

    __SimpleBuilder(for_st)

    ////////// ////////// ////////// ////////// //////////
    // for_each_st

    __Builder(for_each_st)

        // foreach (var (a, b) in items): the names, and the body that is kept until the item is deconstructed.
        std::vector<std::pair<name_t, token_t *>> __names;
        bool         __deconstruct = false;
        ast_node_t * __body = nullptr;
        token_t    * __first = nullptr;

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // using_st

    __SimpleBuilder(using_st)

    ////////// ////////// ////////// ////////// //////////
    // if_st

    __SimpleBuilder(if_st)

    ////////// ////////// ////////// ////////// //////////
    // switch_st

    __SimpleBuilder(switch_st)

    ////////// ////////// ////////// ////////// //////////
    // case

    __SimpleBuilder(case)

    ////////// ////////// ////////// ////////// //////////
    // try_st

    __SimpleBuilder(try_st)

    ////////// ////////// ////////// ////////// //////////
    // catch

    __SimpleBuilder(catch)

    ////////// ////////// ////////// ////////// //////////
    // empty_st

    __SimpleBuilder(empty_st)

    ////////// ////////// ////////// ////////// //////////
    // statement_group_st

    __SimpleBuilder(statement_group_st)

    ////////// ////////// ////////// ////////// //////////
    // _fields

    __SimpleBuilder(_fields)

    ////////// ////////// ////////// ////////// //////////
    // _fields_item

    __SimpleBuilder(_fields_item)

    ////////// ////////// ////////// ////////// //////////
    // _fake_method

    __SimpleBuilder(_fake_method)

    ////////// ////////// ////////// ////////// //////////
    // method

    __Builder(method)

        _operator_ast_node_t * __operator_ast_node = nullptr;
        bool __ref_ret = false;     // ref Type Method(): it returns System.Ref<Type>

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // _operator

    __SimpleBuilder(_operator)

    ////////// ////////// ////////// ////////// //////////
    // _enum_fields

    __SimpleBuilder(_enum_fields)

    ////////// ////////// ////////// ////////// //////////
    // _enum_fields_item

    __SimpleBuilder(_enum_fields_item)

    ////////// ////////// ////////// ////////// //////////
    // type

    __SimpleBuilder(type)

    ////////// ////////// ////////// ////////// //////////
    // param

    __Builder(param)

        std::vector<ast_node_t *> __lengths;    // Int32 x[4][8]: the lengths that follow the name

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // params

    __SimpleBuilder(params)

    ////////// ////////// ////////// ////////// //////////
    // decorate

    __Builder(decorate)

        template<typename element_t>
        void __set_access(access_value_t access, element_t element);

    __EndBuilder

    ////////// ////////// ////////// ////////// //////////
    // import

    __SimpleBuilder(import)

    ////////// ////////// ////////// ////////// //////////
    // namespace

    __SimpleBuilder(namespace)

    ////////// ////////// ////////// ////////// //////////
    // using

    __SimpleBuilder(using)

    ////////// ////////// ////////// ////////// //////////

    #undef __Builder
    #undef __EndBuilder

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_cs

