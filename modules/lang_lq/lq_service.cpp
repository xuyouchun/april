
#include "lq_service.h"

namespace X_ROOT_NS::modules::lang_lq {

    using namespace core;
    using namespace compile;

    typedef lang_cs::cs_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the words of the keywords are the titles of the tokens, the values are the codes in the range of the language.
    lq_lang_service_t::lq_lang_service_t(lang_service_base_t * cs_service, lang_id_t lang_id)
        : __super_t(cs_service), __range(lang_id), __branches(lang_id)
        , __keywords((token_value_t)__cs_token_t::name)
    {
        for (int code = (int)lq_token_t::k_select; code < (int)lq_token_t::__end__; code++)
            __keywords.add(_title((lq_token_t)code), __range.value(code));
    }

    // Returns token reader.
    token_reader_t * lq_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<contextual_keyword_reader_t>(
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
