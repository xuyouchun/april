#ifndef __COMMON_SERVICE_H__
#define __COMMON_SERVICE_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    // The service of the common vocabulary: the reader of the tokens, the properties of the tokens and the operators (common_token_property.h) and the
    // names of the common branches. A language that has its own service (lq, lm, c ...) is made over it when it is alone; in a file it is made over the
    // services of the languages before it, and the one that provides the rules of the expressions (cs) is the lowest.
    class common_lang_service_t : public lang_service_base_t
    {
    public:
        common_lang_service_t(lang_t * lang) : __lang(lang) { _A(lang != nullptr); }

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        virtual bool has_own_lexer() override { return true; }

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;

        virtual const string_t get_token_string(token_value_t value) override;

        virtual bool is_token_kind(token_value_t value) override;

        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_operator_property_service_t
        virtual const operator_property_t * get_operator_property(token_value_t value) override;

        // lang_expression_build_service_t
        virtual const expression_box_property_t * get_expression_box_property(token_value_t value) override;

        virtual expression_t * build_expression(lang_expression_build_context_t & ctx,
                                    const lang_expression_build_args_t & args) override;

        // lang_statement_analyze_service_t: the public rules of common.src.
        virtual const string_t get_analyze_pattern(global_context_t & context) override;

        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // lang_ast_build_service_t: the nodes of the common vocabulary are made by the language that gives the rules.
        virtual ast_node_t * build_ast(ast_context_t & context, lang_ast_build_args_t & args) override;

        X_TO_STRING_IMPL(_T("common_lang_service_t"))

    private:
        lang_t * __lang;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

#endif  // __COMMON_SERVICE_H__
