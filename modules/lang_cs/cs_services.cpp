#include <modules/lang_cs/services.h>
#include <modules/lang_april.h>
#include <modules/lang_cs/cs_analyze_tree.h>

namespace X_ROOT_NS::modules::lang_cs {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Returns analyze pattern.
    const string_t cs_lang_service_t::get_analyze_pattern(global_context_t & context)
    {
        return get_analyze_tree_pattern();
    }

    // Adds the rules of cs to the patterns of a file that has many languages.
    void cs_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        pattern += get_cs_segment_pattern();
    }

    // The patterns of cs as the language of a block: its rules and the root of the block (the statements; cs has no form of an expression: ``cs is not read by vb).
    bool cs_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_analyze_pattern(context, pattern);
        pattern += _T("$: $statement* code_end? ;\n");
        return true;
    }

    // cs in a file with others: the names of the rules and of the tokens of its segment have its name before them (csharp::name), the layer takes it off.
    analyze_node_value_t cs_member_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        static const string_t prefix = string_t(cs_owner_name) + _T("::");
        if (name.compare(0, prefix.length(), prefix) == 0)
            return lang_service_extension_t::get_node_value(context, name.substr(prefix.length()), node_type);

        return lang_service_extension_t::get_node_value(context, name, node_type);
    }

    lang_service_base_t * cs_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        return context.new_obj<cs_member_service_t>(base);
    }

}   // namespace X_ROOT_NS::modules::lang_cs
