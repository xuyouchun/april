#ifndef __LANG_LM_SERVICE_H__
#define __LANG_LM_SERVICE_H__

#include <lang_lm.h>
#include "lm_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_lm {

    ////////// ////////// ////////// ////////// //////////

    // The token reader of lm: the common reader, and the names that are the keywords of lm are marked (the contextual keywords: the
    // token has the keyword and the name as its values, the analyzer takes the one that fits). Its probe (a file that has lm) gives the keywords.
    class lm_token_reader_t : public common_token_reader_t
    {
        typedef common_token_reader_t __super_t;

    public:
        // The keywords must live as long as the reader. `bar` and `dots` are the values of the symbols of lm.
        lm_token_reader_t(token_reader_context_t & context, const contextual_keywords_t & keywords, token_value_t bar, token_value_t dots)
            : __super_t(context, nullptr), __keywords(keywords), __bar(bar), __dots(dots)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override;

        // The words of lm, and its symbols (the bar of a query, the dots of a range): lm reads them itself, the host does not have to.
        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override;

    private:
        const contextual_keywords_t &   __keywords;
        token_value_t                   __bar;
        token_value_t                   __dots;
    };

    // The services of lm: the services of cs, but the patterns, the values of the nodes and the
    // building of the ast nodes of the constructs of Loom, and the contextual keywords of lm.
    class lm_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        lm_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id);

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        // It reads the keywords of lm in a file that has it (the probe of lm_token_reader_t).
        virtual bool has_own_lexer() override { return true; }

        // A language of a file reads the tokens of the common vocabulary in its own range (the name that it reads is its own): the rules of its segment name them so.
        virtual token_value_t read_common_token(token_value_t kind) override { return __merged? __range.common_value((element_value_t)kind) : kind; }

        // The parameter `case`: the case of its words (docs/lang-params.md).
        virtual void declare_params(std::vector<lang_param_decl_t> & decls) override
        {
            declare_case_param(decls);
            decls.push_back(lang_param_decl_t { _T("block"), { _T("brace"), _T("end") }, _T("brace") });
        }

        // The bodies depend on `block`: the text of the patterns is made with the parameters.
        virtual void merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params) override;
        virtual void apply_params(const lang_params_t & params) override { __keywords.set_ignore_case(params_ignore_case(params)); }
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context, const lang_params_t & params) override;

        // The service of lm over the services of the languages before it in a file, and its patterns as a segment of the patterns of the file.
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The patterns of the language as the language of a block: its rules and its root.
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;

        virtual const string_t get_token_string(token_value_t value) override;

        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_statement_analyze_service_t
        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context,
                                                    lang_ast_build_args_t & args) override;

        X_TO_STRING_IMPL(_T("lm_lang_service_t"))

    private:
        lang_token_range_t          __range;        // The range of the values of the tokens of lm.
        lang_branch_range_t         __branches;     // The range of the values of the branches of lm.
        void __add_keywords(contextual_keywords_t & keywords);

        contextual_keywords_t       __keywords;     // The words that are keywords of lm.
        bool                        __merged = false;   // Made over the services of other languages, in a file.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

#endif  // __LANG_LM_SERVICE_H__
