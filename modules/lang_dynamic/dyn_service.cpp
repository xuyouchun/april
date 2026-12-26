#include "dyn_service.h"

namespace X_ROOT_NS::modules::lang_dynamic {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    dynamic_lang_service_t::dynamic_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __range(lang_id), __branches(lang_id)
        , __keywords(read_common_token((token_value_t)__cs_token_t::name))
    {
        __add_keywords(__keywords);
    }

    // Adds the words of the language.
    void dynamic_lang_service_t::__add_keywords(contextual_keywords_t & keywords)
    {
        keywords.add(_title(dynamic_token_t::k_dynamic), __range.value(dynamic_token_t::k_dynamic));
    }

    // The reader of the language as a member: with the case that the parameters say its words are read (a file has its own keywords for it).
    token_reader_t * dynamic_lang_service_t::create_member_token_reader(token_reader_context_t & context, const lang_params_t & params)
    {
        // The words (with the case that the parameters say), the symbols, and the common vocabulary: all of them are read in the range of the language.
        auto * holder = context.new_obj<owned_keywords_t>(__range.common_value((element_value_t)__cs_token_t::name));
        __add_keywords(holder->keywords);
        if (params_ignore_case(params))
            holder->keywords.set_ignore_case(true);

        return new_member_token_reader(context, __range.base, context.new_obj<dynamic_token_reader_t>(context, holder->keywords));
    }

    // Returns token reader.
    token_reader_t * dynamic_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        // In a file the code is read by the readers of the languages before it: the names that are keywords of the language are marked.
        if (__merged)
        {
            token_reader_t * below = __super_t::create_token_reader(context);
            return new_layered_token_reader(context, below, create_member_token_reader(context, lang_params_t()), context.new_obj<contextual_keyword_reader_t>(context, below, __keywords));
        }

        return context.new_obj<dynamic_token_reader_t>(context, __keywords);
    }

    // The service of the language over the services of the languages before it in a file.
    lang_service_base_t * dynamic_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        auto * service = context.new_obj<dynamic_lang_service_t>(base, lang_id);
        service->__merged = true;

        return service;
    }

    // Adds the patterns of the language to the patterns of a file.
    void dynamic_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_dynamic_analyze_pattern(pattern);
    }

    // The patterns of the language as the language of a block (<%dynamic ... %>): the segment keeps its root.
    bool dynamic_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_dynamic_analyze_pattern(pattern, true);
        return true;
    }

    // The keyword is not an operator, it is seen.
    static const token_property_t __keyword_property = { false, false, false };

    // Returns token property.
    const token_property_t * dynamic_lang_service_t::get_token_property(token_value_t value)
    {
        if (__range.contains(value))
            return &__keyword_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t dynamic_lang_service_t::get_token_string(token_value_t value)
    {
        if (__range.contains(value))
            return _title((dynamic_token_t)__range.code(value));

        return __super_t::get_token_string(value);
    }

    // Returns string description of branch.
    const string_t dynamic_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
            return _title((dynamic_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    // Gets node value.
    analyze_node_value_t dynamic_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        // In a file the rules and the tokens of the segment of the language have its name before them (owner::name); the names that have no owner are those of
        // the languages before it, and the names of other owners are not ours.
        string_t own = name;
        bool mine = !__merged;

        if (__merged)
        {
            string_t prefix = string_t(dynamic_owner_name) + _T("::");
            if (name.compare(0, prefix.length(), prefix) == 0)
            {
                own = name.substr(prefix.length());
                mine = true;
            }
        }

        if (mine && (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref))
        {
            dynamic_branch_t branch = find_dynamic_branch(own);
            if (branch != dynamic_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        if (mine && node_type == analyze_node_type_t::token)
        {
            dynamic_token_t token = find_dynamic_token(own);
            if (token != dynamic_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        analyze_node_value_t value = __super_t::get_node_value(context, own, node_type);

        // The tokens of the common vocabulary that a rule of the language names are the ones that it reads (in its range).
        if (mine && __merged && node_type == analyze_node_type_t::token && (int)value >= 0 && (int)value < lang_token_range_t::common_size)
            return (analyze_node_value_t)__range.common_value((element_value_t)value);

        return value;
    }

    // Builds ast node.
    ast_node_t * dynamic_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_dynamic_ast(context, args);

        return __super_t::build_ast(context, args);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dynamic
