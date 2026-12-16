#ifndef __LANG_ASYNC_TREE_H__
#define __LANG_ASYNC_TREE_H__

#include <lang_async.h>

namespace X_ROOT_NS::modules::lang_async {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root
    // is the one of the file).
    void merge_async_analyze_pattern(string_t & pattern, bool block = false);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const async_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keywords of the language: names in the code of cs, keywords where the language is read. The codes are numbered by the language alone
    // (1, 2, ...): the value of a token is its code in the range of the language (lang_token_range_t).
    X_ENUM_(async_token_t, sizeof(int16_t))

        k_await,    k_async,

    X_ENUM_END

    // Returns the token of the name, or async_token_t::__unknown__ when the name is not one of the language.
    async_token_t find_async_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its
    // code in the range of the language (lang_branch_range_t).
    X_ENUM_(async_branch_t, sizeof(int16_t))

        asy_await,

    X_ENUM_END

    // Returns the branch of the name, or async_branch_t::__unknown__ when the name is not one of the language.
    async_branch_t find_async_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_async_ast(ast_context_t & context, lang_ast_build_args_t & args, async_branch_t branch);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_async

#endif  // __LANG_ASYNC_TREE_H__
