
#ifndef __LANG_VB_TREE_H__
#define __LANG_VB_TREE_H__

#include <lang_vb.h>

namespace X_ROOT_NS::modules::lang_vb {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Adds the patterns of vb to the patterns of a file (its rules as a segment of its own: the root of the file is the common one).
    void merge_vb_analyze_pattern(string_t & pattern);

    // The name that the segment of vb has in a file (the rules of the segment are private to it: owner::name).
    extern const char_t * const vb_owner_name;

    ////////// ////////// ////////// ////////// //////////

    // The branches of vb that have a builder of their own (the other rules, vb_x, are built by the builder of the rule cs_x of cs). The codes are numbered by vb
    // alone (1, 2, ...): the value of a branch is its code in the range of the language (lang_branch_range_t).
    X_ENUM_(vb_branch_t, sizeof(int16_t))

        // Module: a class that has only static members. It is the node of a class (cs_type).
        vb_module,
        vb_type,
        vb_imports,
        vb_void,
        vb_fields,
        vb_property,
        vb_auto_property,
        vb_generic_param,
        vb_with_st,
        vb_with_dot,
        vb_generic_params,
        vb_method,
        vb_generic_name,
        vb_fields_item,
        vb_assign,
        vb_block,
        vb_elseif,
        vb_exit_st,
        vb_dim,
        vb_dim_item,
        vb_for_each_st,
        vb_for_st,
        vb_do_st,
        vb_statements,
        vb_array_type,
        vb_new_type,
        vb_new_array,
        vb_new_sized_array,
        vb_inline_st,
        vb_implements_item,
        vb_pow,
        vb_implements,
        vb_lambda_block,
        vb_dim_new,
        vb_case_range,
        vb_case_relation,
        vb_array_bound,
        vb_array_lengths,
        vb_array_lengths_empty,
        vb_try_cast,
        vb_typeof_is,

        vb_is_pattern,

        vb_type_pattern,
        vb_if_expression,
        vb_address_of,
        vb_param,
        vb_select_value,
        vb_event,
        vb_declare,
        vb_delegate,
        vb_using_st,
        vb_erase_st,
        vb_on_error_st,
        vb_chain_call,
        vb_like,
        vb_cvalue,
        vb_argument,
        vb_static_st,
        vb_static_item,
        vb_redim_st,
        vb_end_st,
        vb_nameof,
        vb_operator,
        vb_conversion,
        vb_event_accessor,
        vb_raise_st,
        vb_handler_st,
        vb_dim_brace,
        vb_fake_method,
        vb_case_expression,
        vb_switch_st,

    X_ENUM_END

    // Returns the branch of vb of the name, or vb_branch_t::__unknown__ when the name is not one of vb.
    vb_branch_t find_vb_branch(const string_t & name);

    // The token of cs that a word of vb is, when it means what the word of cs means (Class: class, Public: public ...): the builders of cs know the tokens of cs. -1
    // when the word is one of vb only (Sub, End ...).
    int vb_cs_token_of(const string_t & word);

    ////////// ////////// ////////// ////////// //////////

    // The lexicon of vb (lang_lexicon.h): the end of a line is a token, `_` continues a line, the comments (' and Rem), the strings with "", the words are not sensitive
    // to the case.
    const string_t & vb_lexicon_text();

    // The literals of vb that the lexicon has: the words (Module, End ...) and the punctuation. The words are the tokens of vb; the punctuation is that of the common
    // vocabulary (the small languages name it too).
    const std::vector<string_t> & vb_literals();

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

#endif  // __LANG_VB_TREE_H__
