#include "c_service.h"

namespace X_ROOT_NS::modules::lang_c {

    using namespace core;
    using namespace compile;

        ////////// ////////// ////////// ////////// //////////

    typedef common_token_value_t __cs_token_t;

    // Constructor: the words are the titles of the tokens, the values are the codes in the range of the language.
    c_lang_service_t::c_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __range(lang_id), __branches(lang_id)
        , __keywords(read_common_token((token_value_t)__cs_token_t::name))
    {
        __add_keywords(__keywords);
    }

    // Adds the words of c. sizeof and stackalloc are reserved where c is read (they are not names there, as they were keywords of cs); nint and nuint are names
    // everywhere else.
    void c_lang_service_t::__add_keywords(contextual_keywords_t & keywords)
    {
        for (int code = (int)c_token_t::k_sizeof; code < (int)c_token_t::__end__; code++)
            keywords.add(_title((c_token_t)code), __range.value(code), code == (int)c_token_t::k_sizeof || code == (int)c_token_t::k_stackalloc);
    }

    // The tokens of c, read at the places that the probes say: the tokens of the common reader and the ones of c (a code that is of c alone).
    token_enumerator_t * c_token_reader_t::read(const char_t * code, size_t length, const code_file_t * file)
    {
        std::vector<merged_token_member_t> members = {
            { __context.new_obj<common_token_reader_t>(__context, nullptr) },
            { this },
        };

        return __context.new_obj<merged_token_reader_t>(__context, std::move(members))->read(code, length, file);
    }

    // The words of c, and the symbol `->`.
    token_probe_t * c_token_reader_t::probe(const char_t * code, size_t length, const code_file_t * file)
    {
        return new_contextual_symbol_probe(__context, __keywords, { { _T("->"), __ptr_member, _T(""), true }, { _T("&"), __amp, _T("&=") } }, code, length, file);
    }

    // The reader of c as a member: with the case that the parameters say its words are read (a file has its own keywords for it).
    token_reader_t * c_lang_service_t::create_member_token_reader(token_reader_context_t & context, const lang_params_t & params)
    {
        // The words (with the case that the parameters say), the symbols, and the common vocabulary: all of them are read in the range of the language.
        auto * holder = context.new_obj<owned_keywords_t>(__range.common_value((element_value_t)__cs_token_t::name));
        __add_keywords(holder->keywords);
        if (params_ignore_case(params))
            holder->keywords.set_ignore_case(true);

        return new_member_token_reader(context, __range.base, context.new_obj<c_token_reader_t>(context, __range.value(c_ptr_member_token_code), __range.value(c_token_t::k_amp), holder->keywords));
    }

    // Returns token reader.
    token_reader_t * c_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        return context.new_obj<c_token_reader_t>(context, __range.value(c_ptr_member_token_code), __range.value(c_token_t::k_amp), __keywords);
    }

    // The property of the token ->: it is not an operator, and it is not seen. The words of c are keywords: they are not operators, they are seen.
    static const token_property_t __ptr_member_property = { false, false, false };
    static const token_property_t __keyword_property = { false, false, false };

    // Returns token property.
    const token_property_t * c_lang_service_t::get_token_property(token_value_t value)
    {
        if (value == __range.value(c_ptr_member_token_code))
            return &__ptr_member_property;

        if (__range.contains(value))
            return &__keyword_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t c_lang_service_t::get_token_string(token_value_t value)
    {
        if (__range.contains(value))
            return _title((c_token_t)__range.code(value));

        return __super_t::get_token_string(value);
    }

    // Returns string description of branch.
    const string_t c_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
            return _title((c_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    // Gets node value.
    analyze_node_value_t c_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & full_name, analyze_node_type_t node_type)
    {
        // In a file the rules and the tokens of the segment of c have its name before them (c::name).
        static const string_t prefix = string_t(c_owner_name) + _T("::");
        const string_t name = full_name.compare(0, prefix.length(), prefix) == 0? full_name.substr(prefix.length()) : full_name;

        if (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref)
        {
            c_branch_t branch = find_c_branch(name);
            if (branch != c_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);
        }

        // The tokens: -> and the words.
        if (node_type == analyze_node_type_t::token)
        {
            c_token_t token = find_c_token(name);
            if (token != c_token_t::__unknown__)
                return (analyze_node_value_t)__range.value(token);
        }

        analyze_node_value_t value = __super_t::get_node_value(context, name, node_type);

        // The tokens of the common vocabulary that a rule of c names are the ones that it reads (in its range).
        if (name.length() != full_name.length() && __merged && node_type == analyze_node_type_t::token && (int)value >= 0 && (int)value < lang_token_range_t::common_size)
            return (analyze_node_value_t)__range.common_value((element_value_t)value);

        return value;
    }

    // Builds ast node.
    ast_node_t * c_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
            return build_c_ast(context, args);

        return __super_t::build_ast(context, args);
    }

    // The semantic of the mark -> of the public rule $accessor: p->x is p.Value.x.
    bool c_lang_service_t::expand_accessor(ast_context_t & context, token_t * token, common_expression_sink_t & sink)
    {
        if (token->value != __range.value(c_ptr_member_token_code))
            return __super_t::expand_accessor(context, token, sink);

        typedef common_token_value_t __cs_token_t;
        sink.append_token((token_value_t)__cs_token_t::member_point, token);
        sink.append_name(_T("Value"), (token_value_t)__cs_token_t::name, token);
        sink.append_token((token_value_t)__cs_token_t::member_point, token);

        return true;
    }

    // Makes the service of c over the services of the languages before it in a file.
    lang_service_base_t * c_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base,
                                                                                            lang_id_t lang_id)
    {
        auto * service = context.new_obj<c_lang_service_t>(base, lang_id);
        service->__merged = true;

        return service;
    }

    // Adds the patterns of c to the patterns of a file: the rules of cs that c changes, and the rules of c (not its root: the root of the
    // file is the one of cs).
    void c_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_c_analyze_pattern(pattern);
    }

    // The patterns of the language as the language of a block (<%c ... %>): the segment keeps its root.
    bool c_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_c_analyze_pattern(pattern, true);
        return true;
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_c
