#include "col_service.h"

namespace X_ROOT_NS::modules::lang_collections {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    collections_lang_service_t::collections_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __branches(lang_id)
    { }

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

        return __super_t::get_node_value(context, own, node_type);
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
