#include "lm_service.h"

namespace X_ROOT_NS::modules::lang_lm {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the words of the keywords are the titles of the tokens, the values are the codes in the range of the language.
    lm_lang_service_t::lm_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __range(lang_id), __branches(lang_id)
        , __keywords(read_common_token((token_value_t)__cs_token_t::name))
    {
        __add_keywords(__keywords);
    }

    // Adds the words of the language (the symbols, lm_bar and lm_dots, are not words).
    void lm_lang_service_t::__add_keywords(contextual_keywords_t & keywords)
    {
        for (int code = (int)lm_token_t::k_par; code <= (int)lm_token_t::k_end; code++)
            keywords.add(_title((lm_token_t)code), __range.value(code));
    }

    ////////// ////////// ////////// ////////// //////////

    // The tokens of lm, read at the places that the probes say: the tokens of the common reader and the ones of lm (a code that is of lm alone).
    token_enumerator_t * lm_token_reader_t::read(const char_t * code, size_t length, const code_file_t * file)
    {
        std::vector<merged_token_member_t> members = {
            { __context.new_obj<common_token_reader_t>(__context, nullptr) },
            { this },
        };

        return __context.new_obj<merged_token_reader_t>(__context, std::move(members))->read(code, length, file);
    }

    token_probe_t * lm_token_reader_t::probe(const char_t * code, size_t length, const code_file_t * file)
    {
        // The bar of a query and the dots of a range are the symbols of lm (`||`, `|=` and `...` are the ones of the host).
        return new_contextual_symbol_probe(__context, __keywords, {
            { _T("|"), __bar, _T("|=") }, { _T(".."), __dots, _T(".") }
        }, code, length, file);
    }

    ////////// ////////// ////////// ////////// //////////

    // The reader of the language as a member: with the case that the parameters say its words are read (a file has its own keywords for it).
    token_reader_t * lm_lang_service_t::create_member_token_reader(token_reader_context_t & context, const lang_params_t & params)
    {
        // The words (with the case that the parameters say), the symbols, and the common vocabulary: all of them are read in the range of the language.
        auto * holder = context.new_obj<owned_keywords_t>(__range.common_value((element_value_t)__cs_token_t::name));
        __add_keywords(holder->keywords);
        if (params_ignore_case(params))
            holder->keywords.set_ignore_case(true);

        return new_member_token_reader(context, __range.base, context.new_obj<lm_token_reader_t>(context, holder->keywords, (token_value_t)__range.value(lm_token_t::k_lm_bar),
                                                                            __range.common_value((element_value_t)__cs_token_t::dot_dot)));
    }

    // Returns token reader.
    token_reader_t * lm_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        // In a file the code is read by the readers of the languages before it (when they are not read at a place): the names that are keywords of lm are marked.
        if (__merged)
        {
            token_reader_t * below = __super_t::create_token_reader(context);
            return new_layered_token_reader(context, below, create_member_token_reader(context, lang_params_t()), context.new_obj<contextual_keyword_reader_t>(context, below, __keywords));
        }

        return context.new_obj<lm_token_reader_t>(context, __keywords, (token_value_t)__range.value(lm_token_t::k_lm_bar),
                                                                       read_common_token((token_value_t)__cs_token_t::dot_dot));
    }

    // The service of lm over the services of the languages before it in a file.
    lang_service_base_t * lm_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        auto * service = context.new_obj<lm_lang_service_t>(base, lang_id);
        service->__merged = true;

        return service;
    }

    // Adds the patterns of lm to the patterns of a file.
    void lm_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_lm_analyze_pattern(pattern);
    }

    // Adds the patterns of lm to the patterns of a file, with its parameters.
    void lm_lang_service_t::merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params)
    {
        merge_lm_analyze_pattern(pattern, false, &params);
    }

    // The patterns of the language as the language of a block (<%lm ... %>): the segment keeps its root.
    bool lm_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_lm_analyze_pattern(pattern, true);
        return true;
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

    // Gets node value.
    analyze_node_value_t lm_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        // In a file the rules and the tokens of the segment of lm have its name before them (owner::name); the names that have no owner are those of the
        // languages before it, and the names of other owners are not ours.
        string_t own = name;
        bool mine = !__merged;

        if (__merged)
        {
            string_t prefix = string_t(lm_owner_name) + _T("::");
            if (name.compare(0, prefix.length(), prefix) == 0)
            {
                own = name.substr(prefix.length());
                mine = true;
            }
        }

        if (mine && (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref))
        {
            lm_branch_t branch = find_lm_branch(own);
            if (branch != lm_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        // The keywords of Loom.
        if (mine && node_type == analyze_node_type_t::token)
        {
            lm_token_t token = find_lm_token(own);

            // The dots of a range are the `..` of the common vocabulary (ranges and collections read the same token).
            if (token == lm_token_t::k_lm_dots)
                return (analyze_node_value_t)read_common_token((token_value_t)__cs_token_t::dot_dot);

            if (token != lm_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        analyze_node_value_t value = __super_t::get_node_value(context, own, node_type);

        // The tokens of the common vocabulary that a rule of the language names are the ones that it reads (in its range).
        if (mine && __merged && node_type == analyze_node_type_t::token && (int)value >= 0 && (int)value < lang_token_range_t::common_size)
            return (analyze_node_value_t)__range.common_value((element_value_t)value);

        return value;
    }

    // Builds ast node.
    ast_node_t * lm_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_lm_ast(context, args, __merged);

        return __super_t::build_ast(context, args);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm
