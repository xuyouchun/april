
#include "lq_service.h"

namespace X_ROOT_NS::modules::lang_lq {

    using namespace core;
    using namespace compile;

    typedef lang_cs::cs_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // Token enumerator of lq: the names that are keywords of lq are marked.
        class __lq_token_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __lq_token_enumerator_t(token_reader_context_t & context, token_enumerator_t * base,
                                                    const std::vector<lq_keyword_t> & keywords)
                : __context(context), __base(base), __keywords(keywords)
            { }

            // Reads the next token.
            virtual token_t * next() override
            {
                token_t * token = __base->next();

                if (token != nullptr && token->value == (token_value_t)__cs_token_t::name)
                    __mark(token);

                return token;
            }

            X_TO_STRING_IMPL(_T("lq_token_enumerator_t"))

        private:
            token_reader_context_t &            __context;
            token_enumerator_t *                __base;
            const std::vector<lq_keyword_t> &   __keywords;

            // Marks the name that is a keyword.
            void __mark(token_t * token)
            {
                const code_unit_t & cu = token->code_unit;

                for (const lq_keyword_t & keyword : __keywords)
                {
                    if ((size_t)cu.length != keyword.length
                            || !std::equal(keyword.text, keyword.text + keyword.length, cu.s))
                        continue;

                    token_data_t * data = token->data != nullptr?
                        __context.new_obj<token_data_t>(*token->data)
                      : __context.new_obj<token_data_t>();

                    data->possible_values = keyword.values;

                    token->data  = data;
                    token->value = unknown_token_value;
                    return;
                }
            }
        };

        // Token reader of lq.
        class __lq_token_reader_t : public token_reader_t, public object_t
        {
        public:
            __lq_token_reader_t(token_reader_context_t & context, token_reader_t * base,
                                                    const std::vector<lq_keyword_t> & keywords)
                : __context(context), __base(base), __keywords(keywords)
            { }

            virtual token_enumerator_t * read(const char_t * code, size_t length,
                                              const code_file_t * file) override
            {
                return __context.new_obj<__lq_token_enumerator_t>(
                    __context, __base->read(code, length, file), __keywords
                );
            }

            X_TO_STRING_IMPL(_T("lq_token_reader_t"))

        private:
            token_reader_context_t &            __context;
            token_reader_t *                    __base;
            const std::vector<lq_keyword_t> &   __keywords;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the words of the keywords are the titles of the tokens, the values are the codes in the range of the language.
    lq_lang_service_t::lq_lang_service_t(lang_service_base_t * cs_service, lang_id_t lang_id)
        : __super_t(cs_service), __range(lang_id), __branches(lang_id)
    {
        for (int code = (int)lq_token_t::k_select; code < (int)lq_token_t::__end__; code++)
        {
            const char_t * text = _title((lq_token_t)code);

            // The token is a keyword or a name: the analyzer takes the one that fits.
            __keywords.push_back(lq_keyword_t {
                text, (size_t)string_t(text).length(),
                { __range.value(code), (token_value_t)__cs_token_t::name, unknown_token_value }
            });
        }
    }

    // Returns token reader.
    token_reader_t * lq_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<__lq_token_reader_t>(
            context, __super_t::create_token_reader(context), __keywords
        );
    }

    // The tokens of lq are keywords: they are not operators, they are seen.
    static const token_property_t __keyword_property = { false, false, false };

    // Returns token property.
    const token_property_t * lq_lang_service_t::get_token_property(token_value_t value)
    {
        if (__range.contains(value))
            return &__keyword_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t lq_lang_service_t::get_token_string(token_value_t value)
    {
        if (__range.contains(value))
            return _title((lq_token_t)__range.code(value));

        return __super_t::get_token_string(value);
    }

    // Returns string description of branch.
    const string_t lq_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
            return _title((lq_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    // Returns analyze pattern.
    const string_t lq_lang_service_t::get_analyze_pattern(global_context_t & context)
    {
        return get_lq_analyze_pattern();
    }

    // Gets node value.
    analyze_node_value_t lq_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        if (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref)
        {
            lq_branch_t branch = find_lq_branch(name);
            if (branch != lq_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        // The keywords of a query.
        if (node_type == analyze_node_type_t::token)
        {
            lq_token_t token = find_lq_token(name);
            if (token != lq_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        return __super_t::get_node_value(context, name, node_type);
    }

    // Detect missing element: the keyword select is what a query that goes on lacks.
    detect_missing_element_result lq_lang_service_t::detect_missing_element(
                ast_context_t & ast_context, analyzer_element_reader_t & reader,
                const analyze_node_keys_t & possible_keys, const code_unit_t * cu)
    {
        for (const analyze_node_key_t & key : possible_keys)
        {
            if (key.type == analyze_node_type_t::branch_ref
                    && key.value == (analyze_node_value_t)__branches.value(lq_branch_t::lq_select))
            {
                token_t * token = ast_context.compile_context.new_obj<token_t>(
                    __range.value(lq_token_t::k_select), cu
                );

                return detect_missing_element_result(token, _T("select"));
            }
        }

        return __super_t::detect_missing_element(ast_context, reader, possible_keys, cu);
    }

    // Builds ast node.
    ast_node_t * lq_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_lq_ast(context, args);

        return __super_t::build_ast(context, args);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lq
