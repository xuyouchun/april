#ifndef __LANG_PATTERNS_TREE_H__
#define __LANG_PATTERNS_TREE_H__

#include <lang_patterns.h>

namespace X_ROOT_NS::modules::lang_patterns {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root
    // is the one of the file), and the form that follows `is` is an alternative of the public rule $is_pattern.
    void merge_patterns_analyze_pattern(string_t & pattern, bool block = false);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const patterns_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The words of the language: names in the code of cs, keywords where the language is read. The codes are numbered by the language alone (1, 2,
    // ...): the value of a token is its code in the range of the language (lang_token_range_t). switch and when are words of cs too (its statements have
    // them): the language names them, so they are its own (docs/lang-vb.md).
    X_ENUM_(patterns_token_t, sizeof(int16_t))

        k_switch,   k_when,     k_and,      k_or,       k_not,

        // The arrow of an arm of a switch: the symbol of the language (read by the language, the host does not have to have `=>`). It is not a word.
        k_arrow,

    X_ENUM_END

    // Returns the token of the name, or patterns_token_t::__unknown__ when the name is not one of the language.
    patterns_token_t find_patterns_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its
    // code in the range of the language (lang_branch_range_t).
    X_ENUM_(patterns_branch_t, sizeof(int16_t))

        pat_top,
        pat_switch,
        pat_case,

    X_ENUM_END

    // Returns the branch of the name, or patterns_branch_t::__unknown__ when the name is not one of the language.
    patterns_branch_t find_patterns_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language: it has the expression that tests the pattern.
    ast_node_t * build_patterns_ast(ast_context_t & context, lang_ast_build_args_t & args, patterns_branch_t branch);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_patterns

#endif  // __LANG_PATTERNS_TREE_H__
