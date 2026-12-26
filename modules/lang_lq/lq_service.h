
#ifndef __LANG_LQ_SERVICE_H__
#define __LANG_LQ_SERVICE_H__

#include <lang_lq.h>
#include "lq_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_lq {

    ////////// ////////// ////////// ////////// //////////

    // The token reader of lq: the common reader, and the names that are the keywords of lq are marked (the contextual keywords: the
    // token has the keyword and the name as its values, the analyzer takes the one that fits). Its probe (a file that has lq) gives the keywords.
    class lq_token_reader_t : public common_token_reader_t
    {
        typedef common_token_reader_t __super_t;

    public:
        // The keywords must live as long as the reader.
        lq_token_reader_t(token_reader_context_t & context, const contextual_keywords_t & keywords)
            : __super_t(context, nullptr), __keywords(keywords)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
        {
            return new_contextual_keyword_enumerator(__context, __super_t::read(code, length, file), __keywords);
        }

        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
        {
            return new_contextual_keyword_probe(__context, __keywords, code, length, file);
        }

    private:
        const contextual_keywords_t &   __keywords;
    };

    // The services of lq: the services of cs, but the patterns, the values of the nodes and the
    // building of the ast nodes of the clauses of a query, and the contextual keywords of lq.
    class lq_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        lq_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id);

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        // It reads the keywords of lq in a file that has it (the probe of lq_token_reader_t).
        virtual bool has_own_lexer() override { return true; }

        // A language of a file reads the tokens of the common vocabulary in its own range (the name that it reads is its own): the rules of its segment name them so.
        virtual token_value_t read_common_token(token_value_t kind) override { return __merged? __range.common_value((element_value_t)kind) : kind; }

        // The service of lq over the services of the languages before it in a file, and its patterns as a segment of the patterns of the file (a query is an
        // element of an expression).
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The patterns of the language as the language of a block: its rules and its root.
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The parameters of lq: the case of its words (from, where, select ...). `insensitive` is what a query in a language that does not tell the
        // case of its words has (`From x In xs Select x`).
        virtual void declare_params(std::vector<lang_param_decl_t> & decls) override;
        virtual void apply_params(const lang_params_t & params) override;

        // The reader of lq as a member of a file or a block: the words that it reads have the case that the parameters say.
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context, const lang_params_t & params) override;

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

        // Detect missing element when compile format error: select is the first that a query needs.
        virtual detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu) override;

        X_TO_STRING_IMPL(_T("lq_lang_service_t"))

    private:
        void __add_keywords(contextual_keywords_t & keywords);

        lang_token_range_t          __range;        // The range of the values of the tokens of lq.
        lang_branch_range_t         __branches;     // The range of the values of the branches of lq.
        contextual_keywords_t       __keywords;     // The words that are keywords of lq.
        bool                        __merged = false;   // Made over the services of other languages, in a file.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lq

#endif  // __LANG_LQ_SERVICE_H__
