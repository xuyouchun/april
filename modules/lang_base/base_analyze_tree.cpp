#include <modules/lang_base/analyze_tree.h>
#include <modules/lang_base.h>

namespace X_ROOT_NS::modules::lang_base {

    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // The rules that build the branches of the common contract have the prefix base_ in the patterns (the rules that have no prefix are the public ones, see
    // common.src): `base_function` is the branch `function`. The rules of the branches that only an implementation has are named with impl_ after it:
    // `base_impl_expression` is the branch `impl_expression` (a public rule can have the same name without it: `expression`).
    static string_t __branch_name_of_rule(const string_t & name)
    {
        if (name.compare(0, 5, _T("base_")) != 0)
            return name;

        return name.substr(5);
    }

    // Returns node value.
    analyze_node_value_t get_node_value(const string_t & name, analyze_node_type_t node_type)
    {
        typedef analyze_node_value_t __node_value_t;
        #define __NodeKeyOfName(type_t, name) ((__node_value_t)(type_t)X_ET(type_t, name))

        switch (node_type)
        {
            case __node_type_t::token:
                return __NodeKeyOfName(common_token_value_t, name);

            case __node_type_t::branch:
            case __node_type_t::branch_ref:
                return __NodeKeyOfName(base_branch_type_t, __branch_name_of_rule(name));

            default:
                return -1;
        }

        #undef __NodeKeyOfName
    }

    // Returns node name.
    const string_t get_node_name(analyze_node_key_t node_key)
    {
        switch (node_key.type)
        {
            case __node_type_t::token:
                return get_common_token_string((common_token_value_t)node_key.value);

            case __node_type_t::branch:
            case __node_type_t::branch_ref:
                return _title((base_branch_type_t)node_key.value);

            default:
                return _T("?");
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // The branches of the common contract that the common rules do not have.
    X_BRANCH_ENUM_INFO(base_branch_type_t)

        X_C(impl_attribute_group,           _T("impl_attribute_group"), _T("attributes"))
        X_C(impl_attribute_group_item,      _T("impl_attribute_group.__item"), _T("attribute"))
        X_C(impl_attribute_group_assign,    _T("impl_attribute_group.__assign"))
        X_C(impl_assembly_group,            _T("impl_assembly_group"))
        X_C(impl_assembly_group_item,       _T("impl_assembly_group.__item"), _T("attribute"))
        X_C(impl_assembly_group_assign,     _T("impl_assembly_group.__assign"))
        X_C(with_exp,                       _T("with_exp"))
        X_C(with_assign,                    _T("with_exp.__assign"))
        X_C(impl_attribute_type_name,       _T("impl_attribute_type_name"))

        X_C(impl_decorate_complex,          _T("decorate.__complex"))
        X_C(impl_defination_st_item,        _T("defination_st.__item"))
        X_C(tuple_args,                     _T("tuple_args"))
        X_C(local_function_st,              _T("local_function_st"))
        X_C(deconstruct_st,                 _T("deconstruct_st"))
        X_C(deconstruct_var_st,             _T("deconstruct_var_st"))
        X_C(deconstruct_assign_st,          _T("deconstruct_assign_st"))
        X_C(label_st,                       _T("label_st"))
        X_C(lock_st,                        _T("lock_st"))
        X_C(expression_list,                _T("expression_list"))
        X_C(impl_fake_method,               _T("impl_fake_method"))

        X_C(impl_enum_fields,               _T("impl_enum_fields"), _T("enum fields"))
        X_C(impl_enum_fields_item,          _T("impl_enum_fields.__item"), _T("enum field"))

        X_C(impl_fields_item,               _T("impl_fields.__item"), _T("field"))

        X_C(impl_expression,                _T("impl_expression"), _T("expression"))
        X_C(impl_function_name_expression,  _T("impl_function_name_expression"), _T("function name"))

        X_C(impl_operator,                  _T("impl_operator"), _T("operator"))

    X_BRANCH_ENUM_INFO_END

    // The branches of the other languages are in the ranges that follow those of the base (see lang_branch_range_t).
    static_assert((int)base_branch_type_t::__end__ <= lang_branch_range_t::size + (int)xbranch_value_t::__user_defined__,
                                    "the branches of the base have to be fewer than the size of the range of a language");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_base
