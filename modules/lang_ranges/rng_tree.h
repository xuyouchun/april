#ifndef __LANG_RANGES_TREE_H__
#define __LANG_RANGES_TREE_H__

#include <lang_ranges.h>

namespace X_ROOT_NS::modules::lang_ranges {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root
    // is the one of the file).
    void merge_ranges_analyze_pattern(string_t & pattern, bool block = false);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const ranges_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The symbols of the language: the dots of a range and the hat of an index from the end (read by the language itself: the host does not have to have
    // `..` and the prefix `^`; the `^` of vb is the power). They are not words.
    X_ENUM_(ranges_token_t, sizeof(int16_t))

        k_dots,     k_hat,

    X_ENUM_END

    // Returns the token of the name, or ranges_token_t::__unknown__ when the name is not one of the language.
    ranges_token_t find_ranges_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its
    // code in the range of the language (lang_branch_range_t).
    X_ENUM_(ranges_branch_t, sizeof(int16_t))

        rng_range, rng_arg, rng_group, rng_index,

    X_ENUM_END

    // Returns the branch of the name, or ranges_branch_t::__unknown__ when the name is not one of the language.
    ranges_branch_t find_ranges_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_ranges_ast(ast_context_t & context, lang_ast_build_args_t & args, ranges_branch_t branch);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_ranges

#endif  // __LANG_RANGES_TREE_H__
