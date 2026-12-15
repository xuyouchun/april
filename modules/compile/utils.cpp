
#include "utils.h"
#include <algorithm.h>
#include <mutex>
#include <set>

namespace X_ROOT_NS::modules::compile {

    typedef compile_error_code_t         __e_t;
    typedef expression_compile_context_t __cctx_t;
    typedef mt_table_index_t             __tidx_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        std::mutex                          __with_init_mutex;
        std::set<const expression_t *>      __with_init_targets;
    }

    // Marks the destination of an assignment that `with` makes.
    void mark_with_init_target(const expression_t * destination)
    {
        std::lock_guard<std::mutex> guard(__with_init_mutex);
        __with_init_targets.insert(destination);
    }

    // Returns whether the destination of an assignment was marked.
    bool is_with_init_target(const expression_t * destination)
    {
        std::lock_guard<std::mutex> guard(__with_init_mutex);
        return __with_init_targets.count(destination) > 0;
    }

    ////////// ////////// ////////// ////////// //////////

    // Constructor.
    code_section_builder_t::code_section_builder_t(global_context_t & global_context,
            code_t * code, lang_id_t default_lang,
            std::vector<code_section_t *> & sections, pool_t & pool,
            std::vector<code_section_error_t> & errors)
        : __global_context(global_context), __code(code)
        , __source_code(code->source_code()), __length(code->code.length())
        , __sections(sections)
        , __default_lang(default_lang), __pool(pool), __errors(errors)
    {
        _A(code != nullptr);
    }

    // Reads the directives `using lang xx = Full.Name;` of the head of the code (the head is the comments, the imports and the usings
    // before the first thing that is not one): the file gives `xx` to the language that has the full name, and the name and the aliases
    // of the language are not names of it in the file any more. The grammar of C# reads the directive too (using_ast_node_t), the
    // names are known here because the flags of the code of the languages (<%xx ... %>) are found before it.
    void code_section_builder_t::__apply_using_lang()
    {
        const char_t * code = __source_code;
        const size_t n = __length;
        size_t p = 0;

        lang_scope_t scope;

        auto skip_space = [&]() {
            while (p < n)
            {
                if (al::is_whitespace(code[p]))
                {
                    p++;
                }
                else if (code[p] == _T('/') && p + 1 < n && code[p + 1] == _T('/'))
                {
                    while (p < n && code[p] != _T('\n'))
                        p++;
                }
                else if (code[p] == _T('/') && p + 1 < n && code[p + 1] == _T('*'))
                {
                    p += 2;
                    while (p + 1 < n && !(code[p] == _T('*') && code[p + 1] == _T('/')))
                        p++;

                    p = std::min(n, p + 2);
                }
                else
                {
                    break;
                }
            }
        };

        auto read_word = [&](size_t & q) {
            size_t begin = q;
            while (q < n && al::is_word(code[q]))
                q++;

            return string_t(code + begin, q - begin);
        };

        auto skip_blank = [&](size_t & q) {
            while (q < n && al::is_whitespace(code[q]))
                q++;
        };

        auto error = [&](size_t begin, size_t end, const string_t & message) {
            __errors.push_back(code_section_error_t {
                code + begin, end - begin, (int)compile_log_code_t::using_lang_error, message
            });
        };

        while (true)
        {
            skip_space();
            if (p >= n)
                break;

            size_t begin = p, q = p;
            string_t word = read_word(q);

            if (word != _T("using") && word != _T("import") && word != _T("from"))
                break;

            // The end of the statement.
            size_t end = q;
            while (end < n && code[end] != _T(';'))
                end++;

            if (end >= n)
                break;

            end++;

            if (word == _T("using"))
            {
                size_t r = q;
                skip_blank(r);

                string_t second = read_word(r);
                size_t after = r;
                skip_blank(after);

                // using lang = A.B; is the alias of a namespace that is named lang.
                if (second == _T("lang") && after < n && code[after] != _T('='))
                {
                    r = after;
                    string_t alias = read_word(r);
                    skip_blank(r);

                    if (alias.empty() || r >= n || code[r] != _T('='))
                    {
                        error(begin, end, _T("the directive is using lang <name> = <full name of the language>;"));
                    }
                    else
                    {
                        r++;
                        skip_blank(r);

                        size_t full_begin = r;
                        while (r < n && (al::is_word(code[r]) || code[r] == _T('.')))
                            r++;

                        string_t full_name(code + full_begin, r - full_begin);
                        skip_blank(r);

                        bool alias_ok = alias.length() <= 8 && alias[0] >= _T('a') && alias[0] <= _T('z');
                        for (char_t c : alias)
                            alias_ok = alias_ok && ((c >= _T('a') && c <= _T('z')) || (c >= _T('0') && c <= _T('9')));

                        lang_id_t lang_id = full_name.empty()? unknown_lang_id
                                                : __global_context.lang_factory->get_lang_id(full_name);

                        if (full_name.empty() || r >= n || code[r] != _T(';'))
                            error(begin, end, _T("the directive is using lang <name> = <full name of the language>;"));
                        else if (!alias_ok)
                            error(begin, end, _F(_T("the name \"%1%\" is not right: it has 1 to 8 lowercase letters or digits, and starts with a letter"), alias));
                        else if (lang_id == unknown_lang_id)
                            error(begin, end, _F(_T("the language \"%1%\" is not known"), full_name));
                        else if (scope.aliases.count(alias) > 0)
                            error(begin, end, _F(_T("the name \"%1%\" is used twice"), alias));
                        else
                        {
                            scope.aliases[alias] = lang_id;

                            for (const string_t & name : __global_context.lang_factory->get_lang_short_names(lang_id))
                                scope.hidden.insert(name);
                        }
                    }
                }
            }

            p = end;
        }

        if (!scope.aliases.empty())
            __global_context.set_lang_scope(__code, std::move(scope));
    }

    // Builds code sections.
    void code_section_builder_t::build()
    {
        __apply_using_lang();

        __build([this](const char_t * start, const char_t * end, lang_id_t lang, int depth,
                                                                bool open_ended = false) {

            code_section_t * section = __pool.new_obj<code_section_t>(__global_context,
                start, end - start, lang, depth, __code
            );

            section->open_ended = open_ended;
            this->__sections.push_back(section);

        });
    }

    // The markers of the code of an embedded language: <%lq ... %> .
    static const char_t * const __markers[] = { _T("<%"), _T("%>") };

    enum { __begin_marker = 0, __end_marker = 1 };

    // Finds a marker in the code of the language, the language knows what is not code.
    bool code_section_builder_t::__find_marker(lang_id_t lang, size_t start, size_t count,
                        size_t & position, size_t & marker_index, size_t first_marker)
    {
        lang_t * lang0 = __global_context.lang_of(lang);
        if (lang0 != nullptr)
        {
            auto * service = (lang_marker_service_t *)lang0->get_service(
                lang_service_type_t::marker
            );

            if (service != nullptr)
            {
                return service->find_marker(
                    __source_code, __length, start, __markers + first_marker, count,
                    position, marker_index
                );
            }
        }

        // The language does not tell: nothing is skipped.
        for (size_t p = start; p + 1 < __length; p++)
        {
            for (size_t k = 0; k < count; k++)
            {
                const char_t * marker = __markers[first_marker + k];
                if (__source_code[p] == marker[0] && __source_code[p + 1] == marker[1])
                {
                    position = p, marker_index = k;
                    return true;
                }
            }
        }

        return false;
    }

    // Build code sections with callback.
    template<typename callback_t>
    void code_section_builder_t::__build(callback_t callback)
    {
        size_t start = 0, position = 0;
        lang_id_t lang = __default_lang;

        while (true)
        {
            // The end flag is searched only in the code of an embedded language.
            size_t count = __lang_stack.size() > 0? 2 : 1, marker_index;

            bool found = __find_marker(lang, position, count, position, marker_index);
            if (!found)
            {
                // The embedded code is not closed: the error is told. The code of the language that
                // has it is before the start flag, the embedded code is the section after the flag,
                // that has no end flag: the reader of the elements finds where its code ends (as it
                // does for ``lq), and the code of the language that has it goes on there.
                if (__lang_stack.size() > 0)
                {
                    const string_t & name = __lang_names.front();
                    size_t begin = __begins.front();

                    __errors.push_back(code_section_error_t {
                        __source_code + begin, (size_t)(2 + name.length()),
                        (int)compile_log_code_t::embedded_end_missing, name
                    });

                    __sections.resize(__section_counts.front());

                    callback(__source_code + __host_starts.front(), __source_code + begin,
                                                                        __lang_stack.front(), 0);

                    callback(__source_code + begin + 2 + name.length(), __source_code + __length,
                        __global_context.block_lang_id_of(__global_context.lang_id_in(__code, name), __lang_stack.front()), 1, true);

                    return;
                }

                callback(__source_code + start, __source_code + __length, lang, 0);
                return;
            }

            if (marker_index == __begin_marker)
            {
                size_t name_begin = position + 2, name_end = name_begin;
                while (name_end < __length && !al::is_whitespace(__source_code[name_end]) && __source_code[name_end] != _T('('))
                    name_end++;

                string_t name(__source_code + name_begin, name_end - name_begin);
                lang_id_t embedded_lang = name.empty()? unknown_lang_id
                                            : __global_context.lang_id_in(__code, name);

                // The parameters of the language, against its name: <%lq(case: insensitive) ... %>. What is wrong with them is told as the unknown language is.
                int error_code = (int)compile_log_code_t::unknown_embedded_language;
                string_t error_argument = name;
                lang_params_t site;
                size_t content_start = name_end;

                if (embedded_lang != unknown_lang_id && name_end < __length && __source_code[name_end] == _T('('))
                {
                    string_t message;
                    int used = parse_lang_params(__source_code + name_end, __length - name_end, site, message);
                    if (used > 0)
                    {
                        content_start = name_end + used;
                    }
                    else
                    {
                        embedded_lang = unknown_lang_id;
                        error_code = (int)compile_log_code_t::embedded_translate_error;
                        error_argument = message;
                        content_start = name_end + 1;
                    }
                }

                // The language of the block is the first of the languages of the code that has it.
                if (embedded_lang != unknown_lang_id)
                {
                    try
                    {
                        embedded_lang = __global_context.block_lang_id_of(embedded_lang, lang, site);
                    }
                    catch (const logic_error_base_t & e)
                    {
                        embedded_lang = unknown_lang_id;
                        error_code = (int)compile_log_code_t::embedded_translate_error;
                        error_argument = e.message;
                    }
                }

                // The language is not known: the flag is code of the language that has it.
                if (embedded_lang == unknown_lang_id)
                {
                    // Its code is skipped to its end flag, the language that has it goes on there.
                    // Without an end flag the reader of the elements tells the error.
                    size_t end_position, end_index;
                    if (__find_marker(lang, content_start, 1, end_position, end_index, __end_marker))
                    {
                        __errors.push_back(code_section_error_t {
                            __source_code + position, (size_t)(2 + name.length()),
                            error_code, error_argument
                        });

                        callback(__source_code + start, __source_code + position, lang,
                                                                __lang_stack.size());
                        start = position = end_position + 2;
                    }
                    else
                    {
                        // No end flag: the error is told, and the code is skipped to the end of
                        // the statement (the first ;), the language that has it goes on there.
                        __errors.push_back(code_section_error_t {
                            __source_code + position, (size_t)(2 + name.length()),
                            error_code, error_argument
                        });

                        size_t semicolon = content_start;
                        while (semicolon < __length && __source_code[semicolon] != _T(';'))
                            semicolon++;

                        callback(__source_code + start, __source_code + position, lang,
                                                                __lang_stack.size());
                        start = position = semicolon;
                    }

                    continue;
                }

                __host_starts.push_back(start);
                __section_counts.push_back(__sections.size());

                callback(__source_code + start, __source_code + position, lang,
                                                                __lang_stack.size());

                __lang_stack.push_back(lang);
                __lang_names.push_back(name);
                __begins.push_back(position);

                lang = embedded_lang;
                start = position = content_start;
            }
            else
            {
                callback(__source_code + start, __source_code + position, lang,
                                                                __lang_stack.size());

                lang = __lang_stack.back();
                __lang_stack.pop_back();
                __lang_names.pop_back();
                __begins.pop_back();
                __host_starts.pop_back();
                __section_counts.pop_back();

                start = position = position + 2;
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////

    __char_properties_t __char_properties;

    // Initialize char properties.
    void char_property_t::init(enumerator_t & e)
    {
        set_flag(e, __char_flag_t::analyze_tree_token_end,
            '(', ')', '+', '*', '?', '|', ';', ' ', '\t', '\r', '\n', '\0'
        );
    }

    ////////// ////////// ////////// ////////// //////////

    // Searches method ref.
    ref_t __search_method_ref(__sctx_t & ctx, method_base_t * method)
    {
        ref_t ref = ref_t::null;

        // A static abstract (or virtual) member of an interface is used through a generic param
        // that has the interface as a constraint: its host is the param, not the interface.
        {
            decorate_t * decorate = method->get_decorate();
            type_t * host = method->get_host_type();

            if (decorate != nullptr && decorate->is_static
                    && (decorate->is_abstract || decorate->is_virtual)
                    && host != nullptr && host->this_ttype() == ttype_t::interface_)
            {
                throw _ECF(invalid_operation, _T("'%1%': a static abstract or virtual member of an "
                    "interface can be used only through a generic parameter that has the interface "
                    "as a constraint"), to_general(method)->to_prototype());
            }
        }

        switch (method->this_family())
        {
            case member_family_t::general: {
                method_t * m = (method_t *)method;

                // The method of a lambda in a generic method has the params of that method: the lambda that the code makes is that
                // of the instance that runs, so the arguments are the params themselves.
                if (m->is_lambda && m->generic_params != nullptr && m->generic_params->size() > 0)
                {
                    type_collection_t args;
                    for (generic_param_t * gp : *m->generic_params)
                        args.push_back((type_t *)gp);

                    generic_method_t * generic_method = __XPool.new_generic_method(m, args, m->host_type);
                    ref = __ref_of<__tidx_t::generic_method>(ctx, generic_method);
                    break;
                }

                ref = __is_extern(ctx, m)?
                    __ref_of<__tidx_t::method_ref>(ctx, m) :
                    __ref_of<__tidx_t::method>(ctx, m);
            }   break;

            case member_family_t::impl: {
                impl_method_t * m = (impl_method_t *)method;

                generic_method_t * generic_method;

                if (m->args.size() == 0 && m->host_args.size() > 0)
                {
                    // The method of a generic param takes the arguments of its interface, that
                    // are not those of the method.
                    generic_method = __XPool.new_obj<generic_method_t>(
                        m->raw, m->host_args, m->host_type
                    );
                }
                else
                {
                    generic_method = __XPool.new_generic_method(m->raw, m->args, m->host_type);
                }

                ref = __ref_of<__tidx_t::generic_method>(ctx, generic_method);
            }   break;

            case member_family_t::generic: {
                generic_method_t * m = (generic_method_t *)method;
                ref = __ref_of<__tidx_t::generic_method>(ctx, m);
            }   break;

            default:
                X_UNEXPECTED();
        }

        if (ref == ref_t::null)
            throw _ECF(not_found, _T("method ref of '%1%' not found"), method);

        return ref;
    }

    // Searches field ref.
    ref_t __search_field_ref(__sctx_t & ctx, field_t * field)
    {
        _A(field != nullptr);

        member_family_t family = field->this_family();

        if (family == member_family_t::impl)
            return __ref_of<__tidx_t::generic_field>(ctx, (impl_field_t *)field);

        if (family == member_family_t::position)
            return __ref_of<__tidx_t::position_field>(ctx, (position_field_t *)field);

        ref_t ref = __is_extern(ctx, field)?
            __ref_of<__tidx_t::field_ref>(ctx, field) :
            __ref_of<__tidx_t::field>(ctx, field);

        if (ref == ref_t::null)
            throw _ECF(not_found, _T("field ref of '%1%' not found"), field);

        return ref;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile

