
#ifndef __LANG_CS_ANALYZE_TREE_H__
#define __LANG_CS_ANALYZE_TREE_H__

#include <modules/lang_cs.h>
#include <compile.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns node value.
    analyze_node_value_t get_node_value(const string_t & name, analyze_node_type_t node_type);

    // Returns node name.
    const string_t get_node_name(analyze_node_key_t node_key);

    const char_t * get_analyze_tree_pattern();

    // Returns the rules of cs as a segment of the patterns of a file that has many languages (the directive %language csharp, then the rules, no root): the
    // rules of cs are private to it, as those of the other languages.
    const string_t get_cs_segment_pattern();

    // The name of cs in the patterns of a file that has many languages (the owner of its rules).
    extern const char_t * const cs_owner_name;


    ////////// ////////// ////////// ////////// //////////

    X_BRANCH_ENUM(cs_branch_type_t)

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

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_ANALYZE_TREE_H__

