#ifndef __LANG_LM_SERVICE_H__
#define __LANG_LM_SERVICE_H__

#include <lang_lm.h>
#include "lm_tree.h"
#include "../lang_cs/services.h"

namespace X_ROOT_NS::modules::lang_lm {

    ////////// ////////// ////////// ////////// //////////

    // The token reader of lm: the reader of the C family, and the names that are the keywords of lm are marked (the contextual keywords: the
    // token has the keyword and the name as its values, the analyzer takes the one that fits). It has no probe yet (docs/merged-languages-step7.md).
    class lm_token_reader_t : public lang_cfamily::cfamily_token_reader_t
    {
        typedef lang_cfamily::cfamily_token_reader_t __super_t;

    public:
        // The keywords must live as long as the reader.
        lm_token_reader_t(token_reader_context_t & context, const contextual_keywords_t & keywords)
            : __super_t(context, nullptr), __keywords(keywords)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
        {
            return new_contextual_keyword_enumerator(__context, __super_t::read(code, length, file), __keywords);
        }

        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
        {
            return nullptr;
        }

    private:
        const contextual_keywords_t &   __keywords;
    };

    // The services of lm: the services of cs, but the patterns, the values of the nodes and the
    // building of the ast nodes of the constructs of Loom, and the contextual keywords of lm.
    class lm_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        lm_lang_service_t(lang_service_base_t * cs_service, lang_id_t lang_id);

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;

        virtual const string_t get_token_string(token_value_t value) override;

        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_statement_analyze_service_t
        virtual const string_t get_analyze_pattern(global_context_t & context) override;

        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context,
                                                    lang_ast_build_args_t & args) override;

        X_TO_STRING_IMPL(_T("lm_lang_service_t"))

    private:
        lang_token_range_t          __range;        // The range of the values of the tokens of lm.
        lang_branch_range_t         __branches;     // The range of the values of the branches of lm.
        contextual_keywords_t       __keywords;     // The words that are keywords of lm.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

#endif  // __LANG_LM_SERVICE_H__
