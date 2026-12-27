#ifndef __LANG_VB_SERVICE_H__
#define __LANG_VB_SERVICE_H__

#include <lang_vb.h>
#include <lang_lexicon.h>
#include "vb_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_vb {

    ////////// ////////// ////////// ////////// //////////

    // The services of vb over the services of the languages before it (the lowest is cs: its builders and the common vocabulary). The tokens of the lexicon are
    // the words (the tokens of vb), the name, the constants, the end of a line and the punctuation (the tokens of the common vocabulary).
    class vb_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        vb_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id);

        // vb is a main language (as cs is): it takes no parameters, and the languages that are written in it get these values by default (docs/lang-params.md).
        virtual bool is_main_language() override { return true; }
        virtual bool ignores_case(const lang_params_t & params) override { return true; }
        virtual void publish_default_usings(std::vector<string_t> & usings) override;
        virtual bool says_languages_with_imports() override { return true; }

        // The code of vb in a block: `<%vb ... %>` is statements, `` `vb ... `` is an expression.
        virtual bool block_has_forms() override { return true; }
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) override;
        virtual bool merge_block_analyze_pattern_for_form(global_context_t & context, string_t & pattern, int form) override;
        virtual void publish_default_params(lang_params_t & defaults) override;

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        // It reads the code with its own lexicon.
        virtual bool has_own_lexer() override { return true; }

        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // lang_token_property_service_t
        virtual token_value_t read_common_token(token_value_t kind) override { return __range.common_value((element_value_t)kind); }

        // The `=` of vb is a comparison in an expression: where the code is a statement of cs, the other languages read an assignment.
        virtual string_t get_ambiguous_token_note(token_value_t chosen, token_value_t other) override;
        virtual const token_property_t * get_token_property(token_value_t value) override;

        virtual const string_t get_token_string(token_value_t value) override;

        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_statement_analyze_service_t
        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        ast_node_t * __as_statement(ast_context_t & context, ast_node_t * node);
        ast_node_t * __system_type(ast_context_t & context, const char_t * name, const std::vector<ast_node_t *> & types, ast_node_t * position, const code_file_t * file);
        ast_node_t * __expression_statement(ast_context_t & context, ast_node_t * expression);
        ast_node_t * __assign_statement(ast_context_t & context, token_t * name_token, ast_node_t * value);
        ast_node_t * __forward_as_statement(ast_context_t & context, lang_ast_build_args_t & args, const char_t * cs_rule);

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context, lang_ast_build_args_t & args) override;
        ast_node_t * __build_ast_core(ast_context_t & context, lang_ast_build_args_t & args);
        bool __has_delimiters(ast_context_t & context, analyze_node_value_t value);

        // lang_marker_service_t: the markers are looked for in the code only (see skip_non_code).
        virtual bool find_marker(const char_t * code, size_t length, size_t start,
                const char_t * const * markers, size_t marker_count,
                size_t & position, size_t & marker_index) override;

    protected:
        // What is not code for the markers <% %>: a comment ('...), a string ("..."), an XML literal (<a><%= x %></a>: its <%= is not a block of a language).
        virtual size_t skip_non_code(const char_t * code, size_t length, size_t position) override;

    public:
        X_TO_STRING_IMPL(_T("vb_lang_service_t"))

    private:
        lang_token_range_t          __range;            // The range of the values of the tokens of vb.
        analyze_node_value_t        __expression_value = 0;    // The value of the node of an expression.
        lang_branch_range_t         __branches;         // The range of the values of the branches of vb.
        bool                        __merged = false;   // Made over the services of other languages, in a file.
        std::vector<analyze_node_value_t> __delimited_values;   // The rules that have the words that end them (End If, Next ...): the debugger stops at them.
        bool                        __delimited_ready = false;

        // A rule vb_x that has no builder of its own is built by the builder of the rule base_x: it has a value of its own (the same value of two rules is
        // one rule, and a file that has cs has the rule base_x too), and the builder is asked with the value of base_x.
        std::map<string_t, analyze_node_value_t> __alias_values;            // The name of the rule -> its value.
        std::map<analyze_node_value_t, analyze_node_value_t> __alias_target;    // Its value -> the value of the rule that builds it.
        std::map<analyze_node_value_t, string_t> __alias_names;             // Its value -> its name.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

#endif  // __LANG_VB_SERVICE_H__
