
#ifndef __LANG_C_SERVICE_H__
#define __LANG_C_SERVICE_H__

#include <lang_c.h>
#include "c_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_c {

    ////////// ////////// ////////// ////////// //////////

    // The token reader of c: the common reader, and the words of c (sizeof, stackalloc, nint, nuint: names in the code of cs, keywords of c) and the symbol `->`
    // that c reads itself (the characters - and > that are together; the `-` that the host reads is dropped). The tokens are read at the places that its probe
    // says, as the readers of the other languages of a file.
    class c_token_reader_t : public common_token_reader_t
    {
        typedef common_token_reader_t __super_t;

    public:
        // The keywords must live as long as the reader.
        c_token_reader_t(token_reader_context_t & context, token_value_t ptr_member, token_value_t amp, const contextual_keywords_t & keywords)
            : __super_t(context, nullptr), __ptr_member(ptr_member), __amp(amp), __keywords(keywords)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override;

        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override;

    private:
        token_value_t                   __ptr_member;
        token_value_t                   __amp;
        const contextual_keywords_t &   __keywords;
    };

    // The services of c: the services of cs, but the patterns, the values of the nodes and the building of the
    // ast nodes of the syntax of the pointers.
    class c_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        c_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id);

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        // It reads the token -> (c_token_reader_t).
        virtual bool has_own_lexer() override { return true; }

        // A language of a file reads the tokens of the common vocabulary in its own range (the name that it reads is its own): the rules of its segment name them so.
        virtual token_value_t read_common_token(token_value_t kind) override { return __merged? __range.common_value((element_value_t)kind) : kind; }

        // The parameter `case`: the case of its words (docs/lang-params.md).
        virtual void declare_params(std::vector<lang_param_decl_t> & decls) override { declare_case_param(decls); }
        virtual void apply_params(const lang_params_t & params) override { __keywords.set_ignore_case(params_ignore_case(params)); }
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

        // The service of c over the services of the languages before it, and its patterns in the patterns of the file.
        // The semantic of the mark -> of the public rule $accessor.
        virtual bool expand_accessor(ast_context_t & context, token_t * token, common_expression_sink_t & sink) override;

        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base,
                                                                            lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The patterns of the language as the language of a block: its rules and its root.
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) override;

        X_TO_STRING_IMPL(_T("c_lang_service_t"))

    private:
        lang_token_range_t  __range;        // The range of the values of the tokens of c.
        bool                __merged = false;   // Made over the services of other languages, in a file.
        lang_branch_range_t __branches;     // The range of the values of the branches of c.
        void __add_keywords(contextual_keywords_t & keywords);

        contextual_keywords_t __keywords;   // The words of c.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_c

#endif  // __LANG_C_SERVICE_H__
