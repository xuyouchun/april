
#ifndef __LANG_C_SERVICE_H__
#define __LANG_C_SERVICE_H__

#include <lang_c.h>
#include "c_tree.h"
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_c {

    ////////// ////////// ////////// ////////// //////////

    // The token reader of c: the common reader that has the token -> (the characters - and > that are together). It has no probe yet, so
    // the readers of a file are not put together when c is one of its languages (the `->` would be a reading that cs does not have: the order of
    // `using language` would take the `-` of cs): the file is read by the reader of c alone.
    class c_token_reader_t : public common_token_reader_t
    {
        typedef common_token_reader_t __super_t;

    public:
        // The keywords must live as long as the reader.
        c_token_reader_t(token_reader_context_t & context, token_value_t ptr_member, const contextual_keywords_t & keywords)
            : __super_t(context, nullptr, make_options(ptr_member)), __keywords(keywords)
        { }

        // The words of c (sizeof, stackalloc, nint, nuint) are marked: names in the code of cs, keywords of c.
        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
        {
            return new_contextual_keyword_enumerator(__context, __super_t::read(code, length, file), __keywords);
        }

        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
        {
            return nullptr;
        }

    private:
        static common_reader_options_t make_options(token_value_t ptr_member)
        {
            common_reader_options_t options;
            options.arrow = ptr_member;
            return options;
        }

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
        lang_branch_range_t __branches;     // The range of the values of the branches of c.
        contextual_keywords_t __keywords;   // The words of c.
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_c

#endif  // __LANG_C_SERVICE_H__
