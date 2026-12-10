#ifndef __LANG_DYNAMIC_TREE_H__
#define __LANG_DYNAMIC_TREE_H__

#include <lang_dynamic.h>

namespace X_ROOT_NS::modules::lang_dynamic {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns the patterns of the language: those of cs, with the patterns of the language (the code of an embedded block).
    const string_t get_dynamic_analyze_pattern();

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root is the one
    // of the file). The type `dynamic` is an alternative of the public rules $type_name and $plain_type_name (the text.src has them).
    void merge_dynamic_analyze_pattern(string_t & pattern);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const dynamic_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keyword of the language: a name in the code of cs, the type `dynamic` where a type is read. The codes are numbered by the language alone (1, 2, ...): the
    // value of a token is its code in the range of the language (lang_token_range_t).
    X_ENUM_(dynamic_token_t, sizeof(int16_t))

        k_dynamic,

    X_ENUM_END

    // Returns the token of the name, or dynamic_token_t::__unknown__ when the name is not one of the language.
    dynamic_token_t find_dynamic_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its code in the range of the
    // language (lang_branch_range_t).
    X_ENUM_(dynamic_branch_t, sizeof(int16_t))

        dyn_type,

    X_ENUM_END

    // Returns the branch of the name, or dynamic_branch_t::__unknown__ when the name is not one of the language.
    dynamic_branch_t find_dynamic_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language: the type `dynamic`.
    ast_node_t * build_dynamic_ast(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dynamic

#endif  // __LANG_DYNAMIC_TREE_H__
