
#include "lq_service.h"

namespace X_ROOT_NS::modules::lang_lq {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the words of the keywords are the titles of the tokens, the values are the codes in the range of the language.
    lq_lang_service_t::lq_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __range(lang_id), __branches(lang_id)
        , __keywords(read_common_token((token_value_t)__cs_token_t::name))
    {
        __add_keywords(__keywords);
    }

    // Adds the words of lq.
    void lq_lang_service_t::__add_keywords(contextual_keywords_t & keywords)
    {
        for (int code = (int)lq_token_t::k_select; code < (int)lq_token_t::__end__; code++)
            keywords.add(_title((lq_token_t)code), __range.value(code));
    }

    // The reader of lq as a member: with the case that the parameters say its words are read (a file has its own keywords for it).
    token_reader_t * lq_lang_service_t::create_member_token_reader(token_reader_context_t & context, const lang_params_t & params)
    {
        // The words (with the case that the parameters say), the symbols, and the common vocabulary: all of them are read in the range of the language.
        auto * holder = context.new_obj<owned_keywords_t>(__range.common_value((element_value_t)__cs_token_t::name));
        __add_keywords(holder->keywords);
        if (params_ignore_case(params))
            holder->keywords.set_ignore_case(true);

        return new_member_token_reader(context, __range.base, context.new_obj<lq_token_reader_t>(context, holder->keywords));
    }

    // Returns token reader.
    token_reader_t * lq_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        // In a file the code is read by the readers of the languages before it (when they are not read at a place): the names that are keywords of lq are marked.
        if (__merged)
        {
            token_reader_t * below = __super_t::create_token_reader(context);
            return new_layered_token_reader(context, below, create_member_token_reader(context, lang_params_t()), context.new_obj<contextual_keyword_reader_t>(context, below, __keywords));
        }

        return context.new_obj<lq_token_reader_t>(context, __keywords);
    }

    // The service of lq over the services of the languages before it in a file.
    lang_service_base_t * lq_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        auto * service = context.new_obj<lq_lang_service_t>(base, lang_id);
        service->__merged = true;

        return service;
    }

    // Adds the patterns of lq to the patterns of a file.
    void lq_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_lq_analyze_pattern(pattern);
    }

    // The patterns of the language as the language of a block (<%lq ... %>): the segment keeps its root.
    bool lq_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_lq_analyze_pattern(pattern, true);
        return true;
    }

    // The parameters of lq.
    void lq_lang_service_t::declare_params(std::vector<lang_param_decl_t> & decls)
    {
        declare_case_param(decls);
    }

    // The words of lq are read with the case that the parameter says.
    void lq_lang_service_t::apply_params(const lang_params_t & params)
    {
        __keywords.set_ignore_case(params_ignore_case(params));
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

    // Gets node value.
    analyze_node_value_t lq_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        // In a file the rules and the tokens of the segment of lq have its name before them (owner::name); the names that have no owner are those of the
        // languages before it, and the names of other owners are not ours.
        string_t own = name;
        bool mine = !__merged;

        if (__merged)
        {
            string_t prefix = string_t(lq_owner_name) + _T("::");
            if (name.compare(0, prefix.length(), prefix) == 0)
            {
                own = name.substr(prefix.length());
                mine = true;
            }
        }

        if (mine && (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref))
        {
            lq_branch_t branch = find_lq_branch(own);
            if (branch != lq_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        // The keywords of a query.
        if (mine && node_type == analyze_node_type_t::token)
        {
            lq_token_t token = find_lq_token(own);
            if (token != lq_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        analyze_node_value_t value = __super_t::get_node_value(context, own, node_type);

        // The tokens of the common vocabulary that a rule of the language names are the ones that it reads (in its range).
        if (mine && __merged && node_type == analyze_node_type_t::token && (int)value >= 0 && (int)value < lang_token_range_t::common_size)
            return (analyze_node_value_t)__range.common_value((element_value_t)value);

        return value;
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
