
#ifndef __LANG_LQ_TREE_H__
#define __LANG_LQ_TREE_H__

#include <lang_lq.h>

namespace X_ROOT_NS::modules::lang_lq {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of lq to the patterns of a file that has more languages: the rules of lq as a segment of its own (not its root: the root is the
    // one of the file), and the query is an element of an expression (`$+primary`).
    void merge_lq_analyze_pattern(string_t & pattern, bool block = false);

    // The name that the segment of lq has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const lq_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keywords of lq: names in the code of cs, keywords in a query. The codes are numbered by lq alone (1, 2,
    // ...): the value of a token is its code in the range of the language (lang_token_range_t), lq does not know the codes
    // of the other languages.
    X_ENUM_(lq_token_t, sizeof(int16_t))

        k_select,   k_orderby,  k_group,    k_by,       k_let,      k_join,
        k_on,       k_equals,   k_into,     k_ascending, k_descending,

        // The words that the host has too (from, in, where of cs): the language names them, so they are its own (docs/lang-vb.md).
        k_from,     k_in,       k_where,

    X_ENUM_END

    // Returns the token of lq of the name, or lq_token_t::__unknown__ when the name is not one of lq.
    lq_token_t find_lq_token(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // The branches of the grammar of lq. The codes are numbered by lq alone (1, 2, ...): the value of a branch is its code in
    // the range of the language (lang_branch_range_t).
    X_ENUM_(lq_branch_t, sizeof(int16_t))

        lq_query,

        lq_from,

        lq_let,

        lq_where,

        lq_join,

        lq_ordering,

        lq_orderby,

        lq_select,

        lq_group,

        lq_into,

    X_ENUM_END

    // Returns the branch of lq of the name, or lq_branch_t::__unknown__ when the name is not one of lq.
    lq_branch_t find_lq_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of lq.
    ast_node_t * build_lq_ast(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lq

#endif  // __LANG_LQ_TREE_H__
