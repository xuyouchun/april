#include "c_service.h"

namespace X_ROOT_NS::modules::lang_c {

    using namespace core;
    using namespace compile;

        ////////// ////////// ////////// ////////// //////////

    // Returns token reader.
    token_reader_t * c_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<c_token_reader_t>(context, __range.value(c_ptr_member_token_code));
    }

    // The property of the token ->: it is not an operator, and it is not seen.
    static const token_property_t __ptr_member_property = { false, false, false };

    // Returns token property.
    const token_property_t * c_lang_service_t::get_token_property(token_value_t value)
    {
        if (value == __range.value(c_ptr_member_token_code))
            return &__ptr_member_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t c_lang_service_t::get_token_string(token_value_t value)
    {
        if (value == __range.value(c_ptr_member_token_code))
            return _T("->");

        return __super_t::get_token_string(value);
    }

    // Returns string description of branch.
    const string_t c_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
            return _title((c_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    // Returns analyze pattern.
    const string_t c_lang_service_t::get_analyze_pattern(global_context_t & context)
    {
        return get_c_analyze_pattern();
    }

    // Gets node value.
    analyze_node_value_t c_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & full_name, analyze_node_type_t node_type)
    {
        // The rules of c are in the segment of cs (see merge_c_analyze_pattern): in a file their names have the one of cs before them.
        static const string_t cs_prefix = string_t(lang_cs::cs_owner_name) + _T("::");
        const string_t name = full_name.compare(0, cs_prefix.length(), cs_prefix) == 0? full_name.substr(cs_prefix.length()) : full_name;

        if (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref)
        {
            c_branch_t branch = find_c_branch(name);
            if (branch != c_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        // The token -> .
        if (node_type == analyze_node_type_t::token && name == _T("->"))
            return (analyze_node_value_t)__range.value(c_ptr_member_token_code);

        return __super_t::get_node_value(context, name, node_type);
    }

    // Builds ast node.
    ast_node_t * c_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_c_ast(context, args);

        // A simple expression has the token -> .
        if (args.node_value == (analyze_node_value_t)lang_cs::cs_branch_type_t::_single_expression)
            return build_c_single_expression(context, args);

        return __super_t::build_ast(context, args);
    }

    // Makes the service of c over the services of the languages before it in a file.
    lang_service_base_t * c_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base,
                                                                                            lang_id_t lang_id)
    {
        return context.new_obj<c_lang_service_t>(base, lang_id);
    }

    // Adds the patterns of c to the patterns of a file: the rules of cs that c changes, and the rules of c (not its root: the root of the
    // file is the one of cs).
    void c_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_c_analyze_pattern(pattern);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_c
