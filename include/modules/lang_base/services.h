#ifndef __LANG_BASE_SERVICES_H__
#define __LANG_BASE_SERVICES_H__

#include <modules/lang_base.h>
#include <modules/common_service.h>
#include <modules/lang_base/analyze_tree.h>

namespace X_ROOT_NS::modules::lang_base {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // The base service: the service that every merged language is made on. It has what the common contract needs and no language gives: the builders of the
    // nodes of common.src, the expressions of the common vocabulary, the rules of april (the imports and the usings of a file), and what is left when a
    // language has no word of its own (the end of the missing elements, the comments and the strings that are not code). It is part of the compiler:
    // cs is a language that is put on it, as the others.
    class base_lang_service_t : public common_lang_service_t
    {
    public:
        base_lang_service_t(lang_t * lang) : common_lang_service_t(lang), __lang(lang)
        {
            _A(lang != nullptr);
        }

        // Returns string description of branch.
        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_expression_build_service_t
        virtual expression_t * build_expression(lang_expression_build_context_t & ctx,
                                    const lang_expression_build_args_t & args) override;

        // lang_statement_analyze_service_t
        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // The patterns that every file has: those of april (its nodes are built here).
        virtual void merge_head_pattern(global_context_t & context, string_t & pattern) override;

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context,
                                                    lang_ast_build_args_t & args) override;

        // Detect missing element when compile format error.
        virtual detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu) override;

        X_TO_STRING_IMPL(_T("base_lang_service_t"))

    protected:

        // Skips the comments, the strings and the chars: they are not code.
        virtual size_t skip_non_code(const char_t * code, size_t length, size_t position) override;

    private:
        lang_t * __lang;

        // Creates a new ast node of specified branch value.
        detect_missing_element_result __build_ast_node(ast_context_t & ast_context,
                                                       base_branch_type_t branch);
    };

    ////////// ////////// ////////// ////////// //////////

    // The language of the base service: it is not a language that a file says, it only has the service.
    class base_lang_t : public lang_base_t
    {
    public:
        base_lang_t(const lang_create_args_t & args)
            : lang_base_t(args.lang_id, _T("base"), _T("base"))
        {
            set_service(new_obj<base_lang_service_t>(this));
        }

        X_TO_STRING_IMPL(_T("base_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // Makes the base service (the service that the languages are made over), in the memory.
    lang_service_base_t * create_base_service(memory_t * memory, const lang_create_args_t & args);

}   // namespace X_ROOT_NS::modules::lang_base

#endif //__LANG_BASE_SERVICES_H__
