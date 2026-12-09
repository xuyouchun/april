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

    // Returns the patterns of the language: those of cs, with the patterns of the language.
    const string_t get_collections_analyze_pattern();

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root
    // is the one of the file).
    void merge_collections_analyze_pattern(string_t & pattern);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const collections_owner_name;

    ////////// ////////// ////////// ////////// //////////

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
