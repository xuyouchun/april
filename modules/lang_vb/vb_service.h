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
        virtual void publish_default_params(lang_params_t & defaults) override;

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        // It reads the code with its own lexicon.
        virtual bool has_own_lexer() override { return true; }

        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;

        virtual const string_t get_token_string(token_value_t value) override;

        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_statement_analyze_service_t
        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        ast_node_t * __as_statement(ast_context_t & context, ast_node_t * node);
        ast_node_t * __forward_as_statement(ast_context_t & context, lang_ast_build_args_t & args, const char_t * cs_rule);

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context, lang_ast_build_args_t & args) override;

        X_TO_STRING_IMPL(_T("vb_lang_service_t"))

    private:
        lang_token_range_t          __range;            // The range of the values of the tokens of vb.
        analyze_node_value_t        __expression_value = 0;    // The value of the node of an expression.
        lang_branch_range_t         __branches;         // The range of the values of the branches of vb.
        bool                        __merged = false;   // Made over the services of other languages, in a file.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

#endif  // __LANG_VB_SERVICE_H__
