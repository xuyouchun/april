#ifndef __LANG_APL_SERVICE_H__
#define __LANG_APL_SERVICE_H__

#include <modules/lang_apl.h>
#include <lang_tree.h>
#include <modules/common_service.h>

namespace X_ROOT_NS::modules::lang_apl {

    ////////// ////////// ////////// ////////// //////////

    // The ast node of a branch of the pattern of a language of April: the elements (tokens and nodes) that the branch matched, in order. The
    // root has the rule "". The code of the block is not turned to nodes of C#: the node is a tree that is given to the language (lang_tree.h).
    class apl_ast_node_t : public single_ast_node_t
    {
    public:
        apl_ast_node_t(ast_context_t & context) : __value(0) { }

        apl_ast_node_t(ast_context_t & context, ast_value_t value, const string_t & rule)
            : rule(rule), __value(value)
        { }

        struct element_t
        {
            token_t *       token = nullptr;    // A token, or
            ast_node_t *    node = nullptr;     // a node.
        };

        string_t                rule;           // The name of the branch.
        std::vector<element_t>  elements;

        virtual ast_value_t value() const override { return __value; }

        virtual const string_t to_string() const override { return _T("[apl ast]"); }

    private:
        ast_value_t __value;
    };

    //-------- ---------- ---------- ---------- ----------

    // The operator of C# that an operator of a lexicon (`name binary "*" = "**" ;`) is like: the same text, and the same count of operands. Null when C# has none.
    const operator_property_t * apl_operator_like(const string_t & arity, const string_t & like);

    //-------- ---------- ---------- ---------- ----------

    // The services of a language of April: the services of cs, but the tokens (of its lexicon), the branches (of its pattern) and the
    // pattern are those of the language. A lexicon that is `base csharp` leaves the tokens to cs. The code of a block is translated by the
    // language (C# text).
    class apl_lang_service_t : public lang_service_extension_t, public lang_translate_service_t
    {
        typedef lang_service_extension_t __super_t;

    public:
        apl_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id,
                                                        const apl_language_data_t * data);

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override;

        virtual bool has_own_lexer() override;

        // The reader of the language as a member of a file: the one of its lexicon alone (a block of a language that names the public rules of cs reads cs too).
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context) override;

        // The service of the language over the ones before it in a file (docs/merged-languages-phase5.md), and its pattern as a segment of the pattern of the file.
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base,
                                                                            lang_id_t lang_id) override;

        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) override;
        virtual void declare_params(std::vector<lang_param_decl_t> & decls) override;

        // The case of the words (`nocase when case == insensitive`) depends on the parameters.
        virtual void apply_params(const lang_params_t & params) override;
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context, const lang_params_t & params) override;
        virtual void merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params) override;

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override;

        virtual const string_t get_token_string(token_value_t value) override;

        virtual bool is_token_kind(token_value_t value) override;

        // lang_operator_property_service_t: the tokens of the lexicon that are operators of the language (`binary "*"`).
        virtual const operator_property_t * get_operator_property(token_value_t value) override;

        // The code of an operator of the language in a file: the operator and its operands.
        virtual ast_node_t * build_operator_entry(ast_context_t & context, const analyze_operator_site_t & site, lang_id_t & lang, string_t & kind) override;

        virtual const string_t get_branch_string(analyze_node_value_t value) override;

        // lang_statement_analyze_service_t
        virtual const string_t get_analyze_pattern(global_context_t & context) override;

        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override;

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context,
                                                    lang_ast_build_args_t & args) override;

        // lang_marker_service_t
        virtual bool find_marker(const char_t * code, size_t length, size_t start,
                const char_t * const * markers, size_t marker_count,
                size_t & position, size_t & marker_index) override;

        // lang_translate_service_t
        virtual ast_node_t * build_root(ast_context_t & context, lang_ast_build_args_t & args) override;

        virtual bool translate(ast_node_t * root, const code_unit_t & block, const lang_translate_info_t & info, string_t & text,
                                                        lang_translate_error_t & error) override;

        X_TO_STRING_IMPL(_T("apl_lang_service_t"))

    private:
        const apl_language_data_t * __data;
        bool                        __merged = false;   // Made over the services of other languages, in a file.
        lang_id_t                   __lang_id = unknown_lang_id;    // The language (the member of the file) when it is merged.
        lang_token_range_t          __range;        // The range of the values of the tokens.
        lang_branch_range_t         __branches;     // The range of the values of the branches.

        contextual_keywords_t       __keywords;     // The words of a `base csharp` lexicon: names in the code of the file, keywords of the language.
        bool                        __ignore_case = false;  // The words (and the keywords of the lexicon) are read without the case of their letters.

        // The operators of the lexicon (`name binary "*" = "**" ;`) by the code of the kind (from 1): the property that they have, and binary, prefix or postfix.
        struct __operator_t
        {
            const operator_property_t * property = nullptr;
            string_t                    arity;
        };

        std::vector<__operator_t>   __operators;
        std::deque<operator_property_t> __owned_operators;     // The properties of the operators that are placed relative to another one (`>`, `<`, left, right).

        // The operator of a value of the range, or null.
        const __operator_t * __operator_of(token_value_t value) const;

        // Whether the code of a value of the range is a word of the language (a base lexicon has no other tokens).
        bool __is_word_code(int code) const { return code >= 1 && (size_t)code <= __data->lexicon->words().size(); }

        // The value of a word (the codes of the range, from 1, in the order that the lexicon says them), or -1 when the text is not one.
        analyze_node_value_t __word_value(const string_t & text) const;

        std::map<string_t, int>     __branch_codes; // The code of a branch (from 1) by its name.
        std::vector<string_t>       __branch_names; // The name of a branch by its code - 1.

        // The name of the branch of the value.
        string_t __branch_name_of(ast_value_t value);

        // The code that a language writes in a file (an entry, docs/merged-languages-phase5.md 4.3): the records of it are kept, and the node of cs that
        // takes its place until the code is translated.
        ast_node_t * __build_entry(ast_context_t & context, lang_ast_build_args_t & args, const string_t & rule);
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

#endif  // __LANG_APL_SERVICE_H__
