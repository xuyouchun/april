#include "col_service.h"

namespace X_ROOT_NS::modules::lang_collections {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    collections_lang_service_t::collections_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __range(lang_id), __keywords(read_common_token((token_value_t)common_token_value_t::name)), __branches(lang_id)
    { }

    // The tokens, read at the places that the probes say: the tokens of the common reader and the ones of the language.
    token_enumerator_t * collections_token_reader_t::read(const char_t * code, size_t length, const code_file_t * file)
    {
        std::vector<merged_token_member_t> members = {
            { __context.new_obj<common_token_reader_t>(__context, nullptr) },
            { this },
        };

        return __context.new_obj<merged_token_reader_t>(__context, std::move(members))->read(code, length, file);
    }

    token_probe_t * collections_token_reader_t::probe(const char_t * code, size_t length, const code_file_t * file)
    {
        // `...` is the one of the host.
        return new_contextual_symbol_probe(__context, __keywords, { { _T(".."), __dots, _T(".") } }, code, length, file);
    }

    // Returns token reader.
    token_reader_t * collections_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        if (__merged)
        {
            token_reader_t * below = __super_t::create_token_reader(context);
            return new_layered_token_reader(context, below, create_member_token_reader(context), context.new_obj<contextual_keyword_reader_t>(context, below, __keywords));
        }

        return context.new_obj<collections_token_reader_t>(context, __keywords, read_common_token((token_value_t)common_token_value_t::dot_dot));
    }

    // The reader of the language as a member of a file: the common vocabulary and the symbols of collections, in its range.
    token_reader_t * collections_lang_service_t::create_member_token_reader(token_reader_context_t & context)
    {
        auto * holder = context.new_obj<owned_keywords_t>(__range.common_value((element_value_t)common_token_value_t::name));

        return new_member_token_reader(context, __range.base, context.new_obj<collections_token_reader_t>(context, holder->keywords,
            __range.common_value((element_value_t)common_token_value_t::dot_dot)));
    }

    // The tokens of the language are symbols: they are not operators, they are seen.
    static const token_property_t __symbol_property = { false, false, false };

    const token_property_t * collections_lang_service_t::get_token_property(token_value_t value)
    {
        if (__range.contains(value))
            return &__symbol_property;

        return __super_t::get_token_property(value);
    }

    const string_t collections_lang_service_t::get_token_string(token_value_t value)
    {
        if (__range.contains(value))
            return _title((collections_token_t)__range.code(value));

        return __super_t::get_token_string(value);
    }

    // The service of the language over the services of the languages before it in a file.
    lang_service_base_t * collections_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        auto * service = context.new_obj<collections_lang_service_t>(base, lang_id);
        service->__merged = true;

        return service;
    }

    // Adds the collections of the language to the collections of a file.
    void collections_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_collections_analyze_pattern(pattern);
    }

    // Adds the patterns of the language to the patterns of a file, with its parameters.
    void collections_lang_service_t::merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params)
    {
        merge_collections_analyze_pattern(pattern, false, &params);
    }

    // The patterns of the language as the language of a block (<%collections ... %>): the segment keeps its root.
    bool collections_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_collections_analyze_pattern(pattern, true);
        return true;
    }

    // Returns string description of branch.
    const string_t collections_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
            return _title((collections_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    // Gets node value.
    analyze_node_value_t collections_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        // In a file the rules of the segment of the language have its name before them (owner::name); the names that have no owner are those
        // of the languages before it, and the names of other owners are not ours.
        string_t own = name;
        bool mine = !__merged;

        if (__merged)
        {
            string_t prefix = string_t(collections_owner_name) + _T("::");
            if (name.compare(0, prefix.length(), prefix) == 0)
            {
                own = name.substr(prefix.length());
                mine = true;
            }
        }

        if (mine && (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref))
        {
            collections_branch_t branch = find_collections_branch(own);
            if (branch != collections_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        if (mine && node_type == analyze_node_type_t::token)
        {
            collections_token_t token = find_collections_token(own);

            // The dots are the `..` of the common vocabulary (ranges and lm read the same token).
            if (token == collections_token_t::k_dots)
                return (analyze_node_value_t)read_common_token((token_value_t)common_token_value_t::dot_dot);

            if (token != collections_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        analyze_node_value_t value = __super_t::get_node_value(context, own, node_type);

        // The tokens of the common vocabulary that a rule of the language names are the ones that it reads (in its range).
        if (mine && __merged && node_type == analyze_node_type_t::token && (int)value >= 0 && (int)value < lang_token_range_t::common_size)
            return (analyze_node_value_t)__range.common_value((element_value_t)value);

        return value;
    }

    // Builds ast node.
    ast_node_t * collections_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_collections_ast(context, args, (collections_branch_t)__branches.code(args.node_value));

        return __super_t::build_ast(context, args);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_collections
