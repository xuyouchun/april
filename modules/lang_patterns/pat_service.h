#ifndef __LANG_PATTERNS_SERVICE_H__
#define __LANG_PATTERNS_SERVICE_H__

#include <lang_patterns.h>
#include "pat_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_patterns {

    ////////// ////////// ////////// ////////// //////////

    // The services of the language: the services of cs, with the patterns, the values of the nodes and the building of the
    // ast nodes of the patterns. It has no token of its own (not, and, or are the tokens of the C family that the
    // lexer gives, see cfamily_token_reader.cpp).
    class patterns_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        patterns_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id);

        // The service of the language over the services of the languages before it in a file, and its patterns as a segment of the patterns of the file.
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The patterns of the language as the language of a block: its rules and its root.
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // lang_token_property_service_t
        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_statement_analyze_service_t
        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context,
                                                    lang_ast_build_args_t & args) override;

        X_TO_STRING_IMPL(_T("patterns_lang_service_t"))

    private:
        lang_branch_range_t         __branches;         // The range of the values of the branches of the language.
        bool                        __merged = false;   // Made over the services of other languages, in a file.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_patterns

#endif  // __LANG_PATTERNS_SERVICE_H__
