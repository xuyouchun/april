#include "lm_service.h"

namespace X_ROOT_NS::modules::lang_lm {

    using namespace core;
    using namespace compile;

    typedef lang_cs::cs_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the words of the keywords are the titles of the tokens, the values are the codes in the range of the language.
    lm_lang_service_t::lm_lang_service_t(lang_service_base_t * cs_service, lang_id_t lang_id)
        : __super_t(cs_service), __range(lang_id), __branches(lang_id)
        , __keywords((token_value_t)__cs_token_t::name)
    {
        for (int code = (int)lm_token_t::k_par; code < (int)lm_token_t::__end__; code++)
            __keywords.add(_title((lm_token_t)code), __range.value(code));
    }

    // Returns token reader.
    token_reader_t * lm_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<contextual_keyword_reader_t>(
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
