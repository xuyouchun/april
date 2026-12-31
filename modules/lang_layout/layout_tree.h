#ifndef __LANG_LAYOUT_TREE_H__
#define __LANG_LAYOUT_TREE_H__

#include <lang_layout.h>

namespace X_ROOT_NS::modules::lang_layout {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root is the one
    // of the file). The declaration is an alternative of the public rules $namespace_item, $declaration and $member (the text.src has them).
    // `params` are the parameters of the language (the case of the words); without them the default ones are meant.
    void merge_layout_analyze_pattern(string_t & pattern, bool block = false, const lang_params_t * params = nullptr);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const layout_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keyword of the language: a name in the code of cs, the keyword in a declaration. The codes are numbered by the language alone (1, 2, ...): the
    // value of a token is its code in the range of the language (lang_token_range_t).
    X_ENUM_(layout_token_t, sizeof(int16_t))

        k_union,    k_packed,   k_align,    k_pad,      k_next,

        // The word that the host has too (struct of cs): the language names it, so it is its own (docs/lang-vb.md).
        k_struct,

    X_ENUM_END

    // Returns the token of the name, or layout_token_t::__unknown__ when the name is not one of the language.
    layout_token_t find_layout_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its code in the range of the
    // language (lang_branch_range_t).
    X_ENUM_(layout_branch_t, sizeof(int16_t))

        lay_decl,       lay_decl_gcc,

    X_ENUM_END

    // Returns the branch of the name, or layout_branch_t::__unknown__ when the name is not one of the language.
    layout_branch_t find_layout_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language: the struct that a declaration is.
    ast_node_t * build_layout_ast(ast_context_t & context, lang_ast_build_args_t & args, bool gcc);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_layout

#endif  // __LANG_LAYOUT_TREE_H__
