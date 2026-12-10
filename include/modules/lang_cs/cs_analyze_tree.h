
#ifndef __LANG_CS_ANALYZE_TREE_H__
#define __LANG_CS_ANALYZE_TREE_H__

#include <lang_cs.h>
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

    // Returns the patterns of a language that is embedded in cs: those of cs, with the patterns of the language (that have
    // its root).
    const string_t get_embedded_analyze_pattern(const char_t * patterns);
    const string_t get_embedded_extension_pattern(const char_t * owner, const char_t * patterns);

    ////////// ////////// ////////// ////////// //////////

    X_BRANCH_ENUM(cs_branch_type_t)

        tuple_args,

        local_function_st,

        deconstruct_st,

        deconstruct_var_st,

        deconstruct_assign_st,

        label_st,

        _decorate_complex,
        
        _attribute_group,

        _attribute_group_item,

        _attribute_group_assign,

        _assembly_group,

        _assembly_group_item,

        _assembly_group_assign,

        new_assign,

        with_exp,

        with_assign,

        _attribute_type_name,

        _defination_st_item,

        _fake_method,

        _enum_fields,

        _enum_fields_item,

        _fields,

        _fields_item,

        _single_expression,

        _expression,

        _function_name_expression,

        _operator,

        _members,

    X_BRANCH_ENUM_END

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_ANALYZE_TREE_H__

