#include <modules/lang_base/analyze_tree.h>
#include <modules/lang_base.h>

namespace X_ROOT_NS::modules::lang_base {

    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // The private rules of cs have the prefix cs_ in the patterns (the rules that have no prefix are the public ones, see common.src): `cs_expression` is the
    // branch `_expression` (the rules that began with an underscore lose it in the patterns).
    static string_t __branch_name_of_rule(const string_t & name)
    {
        static const char_t * const underscored[] = {
            _T("function_name_expression"), _T("attribute_type_name"), _T("single_expression"), _T("attribute_group"), _T("assembly_group"),
            _T("enum_fields"), _T("fake_method"), _T("expression"), _T("init_args"), _T("operator"), _T("init_arg"), _T("fields"),
        };

        // The rules of april (ap_using) are built by cs for now.
        if (name.compare(0, 3, _T("cs_")) != 0 && name.compare(0, 3, _T("ap_")) != 0)
            return name;

        string_t rest = name.substr(3);
        string_t head = rest.substr(0, rest.find(_T('.')));

        for (const char_t * item : underscored)
        {
            if (head == item)
                return string_t(_T("_")) + rest;
        }

        return rest;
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

        X_C(_attribute_group,           _T("_attribute group"), _T("attributes"))
        X_C(_attribute_group_item,      _T("_attribute_group.__item"), _T("attribute"))
        X_C(_attribute_group_assign,    _T("_attribute_group.__assign"))
        X_C(_assembly_group,            _T("_assembly_group"))
        X_C(_assembly_group_item,       _T("_assembly_group.__item"), _T("attribute"))
        X_C(_assembly_group_assign,     _T("_assembly_group.__assign"))
        X_C(with_exp,                   _T("with_exp"))
        X_C(with_assign,                _T("with_exp.__assign"))
        X_C(_attribute_type_name,       _T("_attribute_type_name"))

        X_C(_decorate_complex,          _T("decorate.__complex"))
        X_C(_defination_st_item,        _T("defination_st.__item"))
        X_C(tuple_args,                 _T("tuple_args"))
        X_C(local_function_st,          _T("local_function_st"))
        X_C(deconstruct_st,             _T("deconstruct_st"))
        X_C(deconstruct_var_st,         _T("deconstruct_var_st"))
        X_C(deconstruct_assign_st,      _T("deconstruct_assign_st"))
        X_C(label_st,                   _T("label_st"))
        X_C(lock_st,                    _T("lock_st"))
        X_C(expression_list,            _T("expression_list"))
        X_C(_fake_method,               _T("_fake_method"))

        X_C(_enum_fields,               _T("_enum_fields"), _T("enum fields"))
        X_C(_enum_fields_item,          _T("_enum_fields.__item"), _T("enum field"))

        X_C(_fields_item,               _T("_fields.__item"), _T("field"))

        X_C(_expression,                _T("_expression"), _T("expression"))
        X_C(_function_name_expression,  _T("_function_name_expression"), _T("function name"))

        X_C(_operator,                  _T("_operator"), _T("operator"))

    X_BRANCH_ENUM_INFO_END

    // The branches of the other languages are in the ranges that follow those of the base (see lang_branch_range_t).
    static_assert((int)base_branch_type_t::__end__ <= lang_branch_range_t::size + (int)xbranch_value_t::__user_defined__,
                                    "the branches of the base have to be fewer than the size of the range of a language");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_base
