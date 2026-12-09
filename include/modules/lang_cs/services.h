#ifndef __LANG_CS_SERVICES_H__
#define __LANG_CS_SERVICES_H__

#include <modules/lang_cs.h>
#include <modules/lang_cs/cs_analyze_tree.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    class cs_lang_service_t : public lang_service_base_t
    {
    public:
        cs_lang_service_t(cs_lang_t * lang) : __lang(lang)
        {
            _A(lang != nullptr);
        }

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        virtual bool has_own_lexer() override { return true; }

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;

        // Returns string description of a token.
        virtual const string_t get_token_string(token_value_t value) override;

        // Returns string description of branch.
        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_operator_property_service_t
        virtual const operator_property_t * get_operator_property(token_value_t value) override;

        // lang_expression_build_service_t
        virtual const expression_box_property_t * get_expression_box_property(
                                                            token_value_t value) override;

        virtual expression_t * build_expression(lang_expression_build_context_t & ctx,
                                    const lang_expression_build_args_t & args) override;

        // lang_statement_analyze_service_t
        virtual const string_t get_analyze_pattern(global_context_t & context) override;

        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // Merging: the rules of cs are a segment of the patterns of the file (`%language csharp`), as the rules of the other languages.
        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The patterns that every file has: those of april (the language is built on cs for now: its nodes are built by lang_april).
        virtual void merge_head_pattern(global_context_t & context, string_t & pattern) override;

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context,
                                                    lang_ast_build_args_t & args) override;

        // Detect missing element when compile format error.
        virtual detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu) override;

        X_TO_STRING_IMPL(_T("cs_lang_service_t"))

    protected:

        // Skips the comments, the strings and the chars: they are not code.
        virtual size_t skip_non_code(const char_t * code, size_t length, size_t position) override;

    private:
        cs_lang_t * __lang;

        // Creates a new ast node of specified branch value.
        detect_missing_element_result __build_ast_node(ast_context_t & ast_context,
                                                       cs_branch_type_t branch);
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_cs

#endif //__LANG_CS_SERVICES_H__
