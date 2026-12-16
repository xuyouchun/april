#ifndef __LANG_LM_TREE_H__
#define __LANG_LM_TREE_H__

#include <lang_lm.h>

namespace X_ROOT_NS::modules::lang_lm {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of lm to the patterns of a file that has more languages: the rules of lm as a segment of its own (not its root: the root is the one of
    // the file), the queries, spawn and join are elements of an expression (`$+primary`), the loops and the parallel branches are statements (`$+statement`).
    // `params`: the parameters of lm (`block`: the form of the bodies); without them the ones of cs are meant.
    void merge_lm_analyze_pattern(string_t & pattern, bool block = false, const lang_params_t * params = nullptr);

    // The name that the segment of lm has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const lm_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keywords of lm: names in the code of cs, keywords in a construct of Loom. The codes are numbered by lm alone
    // (1, 2, ...): the value of a token is its code in the range of the language (lang_token_range_t), lm does not know the
    // codes of the other languages.
    X_ENUM_(lm_token_t, sizeof(int16_t))

        k_par,          k_step,     k_spawn,    k_join,
        k_map,          k_filter,   k_flat,     k_take,     k_skip,     k_sort,     k_desc,     k_by,       k_group,
        k_distinct,     k_scan,     k_sum,      k_count,    k_min,      k_max,      k_avg,
        k_any,          k_all,      k_reduce,   k_collect,

        // The words that the host has too (for, foreach, in of cs): the language names them, so they are its own (docs/lang-vb.md).
        k_for,          k_foreach,  k_in,

        // The words that end a construct where the host has no braces (Next, End Par: `block: end`).
        k_next,         k_end,

        // The symbols of lm: the bar between the stages of a query (lm_bar) and the dots of a range (lm_dots). They are read by the probe of lm itself, not
        // borrowed from the host: a host that has no bar (vb) has them too, and the bar of the bits is not the one of a query. They are not words.
        k_lm_bar,       k_lm_dots,

    X_ENUM_END

    // Returns the token of lm of the name, or lm_token_t::__unknown__ when the name is not one of lm.
    lm_token_t find_lm_token(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // The branches of the grammar of lm. The codes are numbered by lm alone (1, 2, ...): the value of a branch is its code in
    // the range of the language (lang_branch_range_t).
    X_ENUM_(lm_branch_t, sizeof(int16_t))

        lm_stage,

        lm_query,

        lm_range,

        lm_for,

        lm_do,

        lm_spawn,

        lm_join,

        lm_block,

    X_ENUM_END

    // Returns the branch of lm of the name, or lm_branch_t::__unknown__ when the name is not one of lm.
    lm_branch_t find_lm_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of lm. In a file (`in_file`) the loops and the parallel branches are statements: the expression is wrapped in an
    // expression statement.
    ast_node_t * build_lm_ast(ast_context_t & context, lang_ast_build_args_t & args, bool in_file = false);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

#endif  // __LANG_LM_TREE_H__
