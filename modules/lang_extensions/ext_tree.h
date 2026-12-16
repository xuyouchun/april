#ifndef __LANG_EXTENSIONS_TREE_H__
#define __LANG_EXTENSIONS_TREE_H__

#include <lang_extensions.h>

namespace X_ROOT_NS::modules::lang_extensions {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root is the one
    // of the file). The extension block is an alternative of the public rules $namespace_item, $declaration and $member (the text.src has them).
    // `params`: the parameters of the language (`block`: the form of the body); without them the ones of cs are meant.
    void merge_extensions_analyze_pattern(string_t & pattern, bool block = false, const lang_params_t * params = nullptr);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const extensions_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keyword of the language: a name in the code of cs, the keyword of a block. The codes are numbered by the language alone (1, 2, ...): the
    // value of a token is its code in the range of the language (lang_token_range_t).
    X_ENUM_(extensions_token_t, sizeof(int16_t))

        k_extension,

        // The word that ends a block where the host has no braces (End Extension, `block: end`).
        k_end,

    X_ENUM_END

    // Returns the token of the name, or extensions_token_t::__unknown__ when the name is not one of the language.
    extensions_token_t find_extensions_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its code in the range of the
    // language (lang_branch_range_t).
    X_ENUM_(extensions_branch_t, sizeof(int16_t))

        ext_decl,

    X_ENUM_END

    // Returns the branch of the name, or extensions_branch_t::__unknown__ when the name is not one of the language.
    extensions_branch_t find_extensions_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language: the members of an extension block.
    ast_node_t * build_extensions_ast(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_extensions

#endif  // __LANG_EXTENSIONS_TREE_H__
