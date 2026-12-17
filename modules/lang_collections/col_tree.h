#ifndef __LANG_COLLECTIONS_TREE_H__
#define __LANG_COLLECTIONS_TREE_H__

#include <lang_collections.h>

namespace X_ROOT_NS::modules::lang_collections {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root
    // is the one of the file).
    void merge_collections_analyze_pattern(string_t & pattern, bool block = false, const lang_params_t * params = nullptr);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const collections_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The symbol of the language: the dots of `..a`, the items of a collection that are added (read by the language itself, the host does not have to have `..`:
    // vb has not). It is not a word. The codes are numbered by the language alone.
    X_ENUM_(collections_token_t, sizeof(int16_t))

        k_dots,

    X_ENUM_END

    // Returns the token of the name, or collections_token_t::__unknown__ when the name is not one of the language.
    collections_token_t find_collections_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its
    // code in the range of the language (lang_branch_range_t).
    X_ENUM_(collections_branch_t, sizeof(int16_t))

        col_index_init,
        col_nested_init,
        col_list,

    X_ENUM_END

    // Returns the branch of the name, or collections_branch_t::__unknown__ when the name is not one of the language.
    collections_branch_t find_collections_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_collections_ast(ast_context_t & context, lang_ast_build_args_t & args, collections_branch_t branch);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_collections

#endif  // __LANG_COLLECTIONS_TREE_H__
