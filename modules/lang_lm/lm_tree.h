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

    // Returns the patterns of the language: those of cs, with the patterns of lm.
    const string_t get_lm_analyze_pattern();

    ////////// ////////// ////////// ////////// //////////

    // The contextual keywords of lm: names in the code of cs, keywords in a construct of Loom. The codes are numbered by lm alone
    // (1, 2, ...): the value of a token is its code in the range of the language (lang_token_range_t), lm does not know the
    // codes of the other languages.
    X_ENUM_(lm_token_t, sizeof(int16_t))

        k_par,          k_step,     k_spawn,    k_join,
        k_map,          k_filter,   k_flat,     k_take,     k_skip,     k_sort,     k_desc,     k_by,       k_group,
        k_distinct,     k_scan,     k_sum,      k_count,    k_min,      k_max,      k_avg,
        k_any,          k_all,      k_reduce,   k_collect,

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

    X_ENUM_END

    // Returns the branch of lm of the name, or lm_branch_t::__unknown__ when the name is not one of lm.
    lm_branch_t find_lm_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of lm.
    ast_node_t * build_lm_ast(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

#endif  // __LANG_LM_TREE_H__
