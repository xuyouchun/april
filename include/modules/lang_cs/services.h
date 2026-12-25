#ifndef __LANG_CS_SERVICES_H__
#define __LANG_CS_SERVICES_H__

#include <modules/lang_cs.h>
#include <modules/common_service.h>
#include <modules/lang_cs/cs_analyze_tree.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    ////////// ////////// ////////// ////////// //////////

    class cs_lang_service_t : public common_lang_service_t
    {
    public:
        cs_lang_service_t(lang_t * lang) : common_lang_service_t(lang), __lang(lang)
        {
            _A(lang != nullptr);
        }

        // Returns string description of branch.
        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_expression_build_service_t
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

        // cs in a file with others: its service is the one under them, the base service has what cs gives to the others (the builders of the common contract).
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override { return base; }

        // cs is a main language: it takes no parameters, and the languages that are written in it get these values by default (docs/lang-params.md).
        virtual bool is_main_language() override { return true; }
        virtual void publish_default_params(lang_params_t & defaults) override
        {
            defaults[_T("case")]    = _T("sensitive");
            defaults[_T("block")]   = _T("brace");
            defaults[_T("phrases")] = _T("joined");
            defaults[_T("index")]   = _T("square");
        }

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
        lang_t * __lang;

        // Creates a new ast node of specified branch value.
        detect_missing_element_result __build_ast_node(ast_context_t & ast_context,
                                                       cs_branch_type_t branch);
    };

    ////////// ////////// ////////// ////////// //////////

    // The language cs: the service of cs is its service. The languages of April that are made over it get the service with create_cs_service.
    class cs_lang_t : public lang_base_t
    {
    public:
        cs_lang_t(const lang_create_args_t & args)
            : lang_base_t(args.lang_id, _T("csharp"), __default_name__)
        {
            set_service(new_obj<cs_lang_service_t>(this));
        }

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("cs_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // The service of cs for the languages that are made over it (the languages of April): the package of cs gives it to the compiler when it is loaded
    // (set_base_service_creator).
    lang_service_base_t * create_cs_service(memory_t * memory, const lang_create_args_t & args);

}   // namespace X_ROOT_NS::modules::lang_cs

#endif //__LANG_CS_SERVICES_H__
