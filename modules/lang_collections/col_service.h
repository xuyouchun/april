#ifndef __LANG_COLLECTIONS_SERVICE_H__
#define __LANG_COLLECTIONS_SERVICE_H__

#include <lang_collections.h>
#include "col_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_collections {

    ////////// ////////// ////////// ////////// //////////

    // The token reader of the language: the common reader and the symbol `..` that the language reads itself (its probe).
    class collections_token_reader_t : public common_token_reader_t
    {
        typedef common_token_reader_t __super_t;

    public:
        collections_token_reader_t(token_reader_context_t & context, const contextual_keywords_t & keywords, token_value_t dots)
            : __super_t(context, nullptr), __keywords(keywords), __dots(dots)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override;
        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override;

    private:
        const contextual_keywords_t &   __keywords;
        token_value_t                   __dots;
    };

    // The services of the language: the services of cs, with the patterns of the language, the values of the nodes and the building of the
    // ast nodes of its forms.
    class collections_lang_service_t : public lang_service_extension_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        collections_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id);

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;
        virtual bool has_own_lexer() override { return true; }

        // A language of a file reads the tokens of the common vocabulary in its own range (the name that it reads is its own): the rules of its segment name them so.
        virtual token_value_t read_common_token(token_value_t kind) override { return __merged? __range.common_value((element_value_t)kind) : kind; }

        // The reader of the language as a member of a file (it has the common vocabulary in its range).
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context) override;

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;
        virtual const string_t get_token_string(token_value_t value) override;

        // The service of the language over the services of the languages before it in a file, and its collections as a segment of the collections of the file.
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;

        // The brackets of the keys and of a collection depend on `index`: the text of the patterns is made with the parameters.
        virtual void declare_params(std::vector<lang_param_decl_t> & decls) override
        {
            decls.push_back(lang_param_decl_t { _T("index"), { _T("square"), _T("paren") }, _T("square") });
        }

        virtual void merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params) override;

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

        X_TO_STRING_IMPL(_T("collections_lang_service_t"))

    private:
        lang_token_range_t          __range;            // The range of the values of the tokens of the language.
        contextual_keywords_t       __keywords;         // None: the language has no words.
        lang_branch_range_t         __branches;         // The range of the values of the branches of the language.
        bool                        __merged = false;   // Made over the services of other languages, in a file.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_collections

#endif  // __LANG_COLLECTIONS_SERVICE_H__
