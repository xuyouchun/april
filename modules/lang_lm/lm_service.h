#ifndef __LANG_LM_SERVICE_H__
#define __LANG_LM_SERVICE_H__

#include <lang_lm.h>
#include "lm_tree.h"
#include "../lang_cs/services.h"

namespace X_ROOT_NS::modules::lang_lm {

    ////////// ////////// ////////// ////////// //////////

    // A word of the code of cs that is a keyword of lm: the token is one of the values, or a name.
    struct lm_keyword_t
    {
        const char_t *  text;
        size_t          length;
        token_value_t   values[3];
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
        std::vector<lm_keyword_t>   __keywords;     // The words that are keywords of lm.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

#endif  // __LANG_LM_SERVICE_H__
