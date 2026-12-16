#ifndef __LANG_RECORDS_TREE_H__
#define __LANG_RECORDS_TREE_H__

#include <lang_records.h>

namespace X_ROOT_NS::modules::lang_records {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of the language to the patterns of a file that has more languages: the rules as a segment of its own (not its root: the root is the one
    // of the file). The record is an alternative of the public rules $namespace_item, $declaration and $member (the text.src has them).
    // `params` are the parameters of the language (`block`: the form of the end of a declaration); without them the ones of cs are meant.
    void merge_records_analyze_pattern(string_t & pattern, bool block = false, const lang_params_t * params = nullptr);

    // The name that the segment of the language has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const records_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The contextual keyword of the language: a name in the code of cs, the keyword in a record. The codes are numbered by the language alone (1, 2, ...): the
    // value of a token is its code in the range of the language (lang_token_range_t).
    X_ENUM_(records_token_t, sizeof(int16_t))

        k_record,

        // The words that the host has too (class, struct of cs): the language names them, so they are its own (docs/lang-vb.md).
        k_class,    k_struct,

        // The word that ends a declaration that has a body where the host has no braces (End Record, `block: end`).
        k_end,

    X_ENUM_END

    // Returns the token of the name, or records_token_t::__unknown__ when the name is not one of the language.
    records_token_t find_records_token(const string_t & name);

    // The branches of the grammar of the language. The codes are numbered by the language alone (1, 2, ...): the value of a branch is its code in the range of the
    // language (lang_branch_range_t).
    X_ENUM_(records_branch_t, sizeof(int16_t))

        rec_decl,

    X_ENUM_END

    // Returns the branch of the name, or records_branch_t::__unknown__ when the name is not one of the language.
    records_branch_t find_records_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language: the class (or the struct) of a record.
    ast_node_t * build_records_ast(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_records

#endif  // __LANG_RECORDS_TREE_H__
