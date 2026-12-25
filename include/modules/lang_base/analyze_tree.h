#ifndef __LANG_BASE_ANALYZE_TREE_H__
#define __LANG_BASE_ANALYZE_TREE_H__

#include <modules/lang_base.h>
#include <compile.h>

namespace X_ROOT_NS::modules::lang_base {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns node value. The rules of the patterns that build the nodes of the common contract are named by the branch that they build: a rule of a language
    // that has the prefix `cs_` (or `ap_`, the rules of april) is built as the branch that follows it (`cs_function` is the branch `function`), and the languages
    // that build as it does (vb: `vb_x` as `cs_x`) say it with that name.
    analyze_node_value_t get_node_value(const string_t & name, analyze_node_type_t node_type);

    // Returns node name.
    const string_t get_node_name(analyze_node_key_t node_key);

    ////////// ////////// ////////// ////////// //////////

    X_BRANCH_ENUM(base_branch_type_t)

        tuple_args,

        local_function_st,

        deconstruct_st,

        deconstruct_var_st,

        deconstruct_assign_st,

        label_st,

        lock_st,

        // The public rule of a list of expressions: a node of its own, since the places that name it (for: initialize:, condition:, increase:)
        // need a node that carries the name.
        expression_list,

        _decorate_complex,
        
        _attribute_group,

        _attribute_group_item,

        _attribute_group_assign,

        _assembly_group,

        _assembly_group_item,

        _assembly_group_assign,

        with_exp,

        with_assign,

        _attribute_type_name,

        _defination_st_item,

        _fake_method,

        _enum_fields,

        _enum_fields_item,

        _fields_item,

        _expression,

        _function_name_expression,

        _operator,

    X_BRANCH_ENUM_END

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_base

#endif  // __LANG_BASE_ANALYZE_TREE_H__
