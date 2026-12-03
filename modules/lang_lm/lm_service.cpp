#include "lm_service.h"

namespace X_ROOT_NS::modules::lang_lm {

    using namespace core;
    using namespace compile;

    typedef lang_cs::cs_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // Token enumerator of lm: the names that are keywords of lm are marked.
        class __lm_token_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __lm_token_enumerator_t(token_reader_context_t & context, token_enumerator_t * base,
                                                    const std::vector<lm_keyword_t> & keywords)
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

            X_TO_STRING_IMPL(_T("lm_token_enumerator_t"))

        private:
            token_reader_context_t &            __context;
            token_enumerator_t *                __base;
            const std::vector<lm_keyword_t> &   __keywords;

            // Marks the name that is a keyword.
            void __mark(token_t * token)
            {
                const code_unit_t & cu = token->code_unit;

                for (const lm_keyword_t & keyword : __keywords)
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

        // Token reader of lm.
        class __lm_token_reader_t : public token_reader_t, public object_t
        {
        public:
            __lm_token_reader_t(token_reader_context_t & context, token_reader_t * base,
                                                    const std::vector<lm_keyword_t> & keywords)
                : __context(context), __base(base), __keywords(keywords)
            { }

            virtual token_enumerator_t * read(const char_t * code, size_t length,
                                              const code_file_t * file) override
            {
                return __context.new_obj<__lm_token_enumerator_t>(
                    __context, __base->read(code, length, file), __keywords
                );
            }

            X_TO_STRING_IMPL(_T("lm_token_reader_t"))

        private:
            token_reader_context_t &            __context;
            token_reader_t *                    __base;
            const std::vector<lm_keyword_t> &   __keywords;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the words of the keywords are the titles of the tokens, the values are the codes in the range of the language.
    lm_lang_service_t::lm_lang_service_t(lang_service_base_t * cs_service, lang_id_t lang_id)
        : __super_t(cs_service), __range(lang_id), __branches(lang_id)
    {
        for (int code = (int)lm_token_t::k_par; code < (int)lm_token_t::__end__; code++)
        {
            const char_t * text = _title((lm_token_t)code);

            // The token is a keyword or a name: the analyzer takes the one that fits.
            __keywords.push_back(lm_keyword_t {
                text, (size_t)string_t(text).length(),
                { __range.value(code), (token_value_t)__cs_token_t::name, unknown_token_value }
            });
        }
    }

    // Returns token reader.
    token_reader_t * lm_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<__lm_token_reader_t>(
            context, __super_t::create_token_reader(context), __keywords
        );
    }

    // The tokens of lm are keywords: they are not operators, they are seen.
    static const token_property_t __keyword_property = { false, false, false };

    // Returns token property.
    const token_property_t * lm_lang_service_t::get_token_property(token_value_t value)
    {
        if (__range.contains(value))
            return &__keyword_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t lm_lang_service_t::get_token_string(token_value_t value)
    {
        if (__range.contains(value))
            return _title((lm_token_t)__range.code(value));

        return __super_t::get_token_string(value);
    }

    // Returns string description of branch.
    const string_t lm_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
            return _title((lm_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    // Returns analyze pattern.
    const string_t lm_lang_service_t::get_analyze_pattern(global_context_t & context)
    {
        return get_lm_analyze_pattern();
    }

    // Gets node value.
    analyze_node_value_t lm_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        if (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref)
        {
            lm_branch_t branch = find_lm_branch(name);
            if (branch != lm_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        // The keywords of Loom.
        if (node_type == analyze_node_type_t::token)
        {
            lm_token_t token = find_lm_token(name);
            if (token != lm_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        return __super_t::get_node_value(context, name, node_type);
    }

    // Builds ast node.
    ast_node_t * lm_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_lm_ast(context, args);

        return __super_t::build_ast(context, args);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm
