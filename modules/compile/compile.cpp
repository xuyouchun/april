
#include <compile.h>
#include <compile_docs.h>
#include <compile_debug.h>
#include <lib.h>
#include <algorithm.h>
#include <phase_times.h>
#include <parallel.h>
#include <array>
#include "utils.h"
#include "controller.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    ////////// ////////// ////////// ////////// //////////

    // Compile error codes.
    X_ENUM_INFO(compile_error_code_t)

        // Unknown language.
        X_C(unknown_lang,                   _T("unknown language name"))

        // Empty language.
        X_C(empty_lang,                     _T("language name empty"))

        // Format error.
        X_C(format_error,                   _T("format error"))

        // Service not supported.
        X_C(service_not_supported,          _T("service not supported"))

        // Assembly curcular referenced.
        X_C(assembly_circular_reference,    _T("assembly circular reference"))

        // Assembly not found.
        X_C(assembly_not_found,             _T("assembly_not_found"))

        // Compile field.
        X_C(compile_failed,                 _T("an error occured while compiling"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    X_ENUM_INFO(log_info_type_t)

        X_C(message,        _T("message"))

        X_C(flag,           _T("flag"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    // Compile optimize codes.
    X_ENUM_INFO(compile_optimize_code_t)

        // Remove unreached codes.
        X_D(remove_unreached_codes, _T("Remove unreached codes."))

        // Converts switch to if statement when case lables is too little.
        X_D(convert_switch_to_if_statement,
                _T("Converts switch to if statement when case lables is too little."))

        // Auto determine constant variables, even thought it is not marked as const.
        X_D(auto_determine_constant_variables,
                _T("Auto determine const variables, even thought it is not marked as const."))

        // Compute constant values while compiling.
        X_D(compute_constant_values,
                _T("Auto compute constant values while compiling."))

        // Optimize basic algorithm.
        X_D(optimize_basic_algorighm, _T("Optimize basic algorithm"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    // Analyze node types
    X_ENUM_INFO(analyze_node_type_t)

        // Empty node.
        X_C(empty,          _T("empty"))

        // Token node.
        X_C(token,          _T("token"))

        // Branch node.
        X_C(branch,         _T("branch"))

        // Branch ref node.
        X_C(branch_ref,     _T("branch_ref"))

        // End node.
        X_C(end,            _T("end"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Analyze element types
    X_ENUM_INFO(analyze_element_type_t)

        X_C(empty,      _T("empty"))

        // A token.
        X_C(token,      _T("token"))

        // A ast node.
        X_C(ast_node,   _T("ast_node"))

        // Readings that disagree.
        X_C(fork,       _T("fork"))

    X_ENUM_INFO_END

    //-------- ---------- ---------- ---------- ----------

    // Returns code unit.
    const code_unit_t * analyze_element_t::code_unit() const
    {
        code_element_t * element = this->code_element();

        if (element != nullptr)
            return element->get_code_unit();

        return nullptr;
    }

    // Returns code element.
    code_element_t * analyze_element_t::code_element() const
    {
        switch (type)
        {
            case analyze_element_type_t::token:
                return token;

            case analyze_element_type_t::ast_node:
                return ast_node;

            default:
                return nullptr;
        }
    }

    // Converts to a string.
    analyze_element_t::operator string_t() const
    {
        switch (type)
        {
            case analyze_element_type_t::token:
                return (string_t)*token;

            case analyze_element_type_t::ast_node:
                return (string_t)*ast_node;

            default:
                return _T("");
        }
    }

    const analyze_element_t analyze_element_t::empty;

    ////////// ////////// ////////// ////////// //////////

    typedef code_object_metadata_key_t __mt_key_t;

    // Returns entity of code_object.
    template<typename mt_t>
    mt_t & __mt_obj(code_object_t * code_object)
    {
        __mt_key_t key = mt_t::key;
        return code_object->metadata.get<mt_t>(key, true);
    }

    //-------- ---------- ---------- ---------- ----------

    // Compile file.
    struct __mt_compile_file_t
    {
        static const __mt_key_t key = (__mt_key_t)1979;

        ast_file_t * ast_file;
    };

    ////////// ////////// ////////// ////////// //////////

    // Code object metadata key.
    X_ENUM_INFO(code_object_metadata_key_t)

        // Path
        X_C(path,   _T("path"))

        // Title
        X_C(title,  _T("title"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Reads the `using language x;` statements that are at the head of the code of a file (after its imports and usings, the comments): the names
    // of the languages. The grammar needs them to be made (the loader reads them before it), and the statements stay in the code: april has the rule of them
    // (the node does nothing).
    // A language that the file says, with its parameters: using language lq(case: insensitive);
    struct __using_language_t
    {
        string_t        name;
        lang_params_t   params;
        string_t        alias;      // `using language xx = Full.Name;`: the name that the file gives to the language (the name is the full name).
    };

    static std::vector<__using_language_t> __take_using_languages(const string_t & code, bool vb = false, size_t * head_end = nullptr)
    {
        std::vector<__using_language_t> names;
        size_t p = 0, n = code.length();

        // (In vb a statement ends with the line: inside one the end of the line is not a space.)
        bool in_line = false;
        auto is_space = [&](char_t c) { return c == _T(' ') || c == _T('\t') || c == _T('\r') || (c == _T('\n') && !in_line) || c == 0xFEFF; };
        auto is_word  = [](char_t c) { return c == _T('_') || c == _T('.') || (c >= _T('0') && c <= _T('9'))
                                           || (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c > 127; };

        // Skips the spaces and the comments.
        auto skip = [&]() {
            while (p < n)
            {
                if (is_space(code[p]))
                    p++;
                else if (vb && code[p] == _T('\''))    // A comment of vb.
                    while (p < n && code[p] != _T('\n')) p++;
                else if ((code[p] == _T('/') && p + 1 < n && code[p + 1] == _T('/')) || code[p] == _T('#'))   // A comment, or a directive (#nullable enable).
                    while (p < n && code[p] != _T('\n')) p++;
                else if (code[p] == _T('/') && p + 1 < n && code[p + 1] == _T('*'))
                {
                    size_t end = code.find(_T("*/"), p + 2);
                    p = end == string_t::npos? n : end + 2;
                }
                else
                    break;
            }
        };

        auto read_word = [&]() {
            size_t begin = p;
            while (p < n && is_word(code[p])) p++;
            return code.substr(begin, p - begin);
        };

        while (true)
        {
            skip();
            size_t begin = p;
            string_t word = read_word();

            // vb has no case, its statements end with the line: Import System, Imports System, Imports Language lq
            if (vb)
                word = fold_case(word);

            if (vb? (word != _T("import") && word != _T("imports")) : (word != _T("import") && word != _T("using") && word != _T("from")))
                break;

            size_t end = vb? code.find(_T('\n'), p) : code.find(_T(';'), p);
            if (end == string_t::npos)
            {
                if (!vb)
                    break;

                end = n;
            }

            // using language x;
            if (word == _T("using") || (vb && word == _T("imports")))
            {
                in_line = vb;
                skip();
                string_t second = read_word();
                if (vb)
                    second = fold_case(second);

                if (second == _T("language"))
                {
                    skip();
                    string_t name = read_word();
                    skip();

                    // xx = Full.Name: the name that the file gives to the language, when the names of two of them are the same.
                    string_t alias;
                    if (!name.empty() && p < end && code[p] == _T('='))
                    {
                        alias = name;
                        p++;
                        skip();
                        name = read_word();
                        skip();
                    }

                    // The parameters: (key: value, key: value). A value is a word, or a text in quotes.
                    lang_params_t params;
                    bool well_formed = true;
                    if (!name.empty() && p < end && code[p] == _T('('))
                    {
                        string_t error;
                        int used = parse_lang_params(code.c_str() + p, end - p, params, error);
                        if (used < 0)
                            well_formed = false;
                        else
                            p += used;

                        skip();
                    }

                    if (vb)
                    {
                        // The end of the line (a comment of the line, the CR).
                        while (p < end && (code[p] == _T(' ') || code[p] == _T('\t') || code[p] == _T('\r')))
                            p++;

                        if (p < end && code[p] == _T('\''))
                            p = end;
                    }

                    if (well_formed && !name.empty() && p == end)
                    {
                        names.push_back(__using_language_t { name, std::move(params), alias });
                    }
                }
            }

            in_line = false;
            if (head_end != nullptr)
                *head_end = end;
            p = end + 1;
        }

        return names;
    }

    // The ids of the languages that the names stand for (the packages are expanded), without the repeated ones; the parameters that a name has are
    // the ones of the languages that it stands for.
    static std::vector<lang_id_t> __lang_ids_of(global_context_t & global_context, const std::vector<__using_language_t> & names,
                                                std::vector<lang_params_t> * params = nullptr)
    {
        std::vector<lang_id_t> ids;
        for (const __using_language_t & item : names)
        {
            for (const string_t & name : global_context.expand_lang_names(std::vector<string_t> { item.name }))
            {
                lang_id_t id = global_context.lang_id_of(name);
                if (std::find(ids.begin(), ids.end(), id) == ids.end())
                {
                    ids.push_back(id);
                    if (params != nullptr)
                        params->push_back(item.params);
                }
            }
        }

        return ids;
    }

    // Returns the id of the language of a file, from the languages of its project, those that it says (`using language`) and its extension. The order of
    // the languages is their priority (the first one wins where two of them read the same code):
    //
    //   1. the languages that the file says (in its order): a language that the file says is as if the project did not have it, so the file puts it
    //      where it wants;
    //   2. the languages of the project that the file does not say (in the order of the project): the small languages are before the language of the
    //      code of the file, so their rules win where they read the same code;
    //   3. the language of the extension (`.cs` has cs), at the end, when none of the lists has it. A list that has it (`csharp`) gives its place.
    //
    // A language that reads a whole file (cs, vb: the file has the declarations of a program) is one of a file by its extension, or when the file says it:
    // a project that has files of more than one of them (`csharp` and `vb` in <languages>) gives each language to the files of its extension. A file of the
    // extension `.ap` has no language of its own (april reads its imports and its usings).
    static bool __reads_whole_files(global_context_t & context, lang_id_t id);
    static bool __says_with_imports(global_context_t & context, lang_id_t id);
    static lang_id_t __lang_id_of_extension(global_context_t & context, const string_t & extension);
    static void __add_default_usings(global_context_t & context, lang_id_t id, std::vector<string_t> & usings);

    static lang_id_t __file_lang_id(global_context_t & global_context, const std::vector<string_t> & project_names,
                                    const std::vector<__using_language_t> & file_names, const char_t * extension_lang)
    {
        std::vector<__using_language_t> project_items;
        for (const string_t & name : project_names)
            project_items.push_back(__using_language_t { name, lang_params_t(), string_t() });

        std::vector<lang_id_t> project = __lang_ids_of(global_context, project_items);
        std::vector<lang_params_t> own_params;
        std::vector<lang_id_t> own     = __lang_ids_of(global_context, file_names, &own_params);

        std::vector<lang_id_t> members;
        std::vector<lang_params_t> params;
        auto has = [](const std::vector<lang_id_t> & ids, lang_id_t id) { return std::find(ids.begin(), ids.end(), id) != ids.end(); };

        members.insert(members.end(), own.begin(), own.end());
        params.insert(params.end(), own_params.begin(), own_params.end());

        lang_id_t extension_id = al::is_empty(extension_lang)? 0 : global_context.lang_id_of(extension_lang);
        for (lang_id_t id : project)
        {
            if (has(own, id))
                continue;

            // A language of the project that reads whole files is of the files of its extension; a file that has the language of its extension is
            // read by it (a file of april has no such language: it has the ones of the project).
            if (extension_id != 0 && id != extension_id && __reads_whole_files(global_context, id))
                continue;

            members.push_back(id);
            params.emplace_back();
        }

        // The language of the extension (cs for `.cs`, vb for `.vb`): the main language of the file.
        if (!al::is_empty(extension_lang))
        {
            lang_id_t main_id = global_context.lang_id_of(extension_lang);
            if (!has(members, main_id))
            {
                members.push_back(main_id);
                params.emplace_back();
            }
        }

        return global_context.merged_lang_id_of(members, params);
    }

    // Load source file by path and name.
    file_t * file_t::load(global_context_t & global_context,
            memory_t * memory, const lib::path_t & path, const char_t * lang, const char_t * name,
            const std::vector<string_t> & languages, string_t * preloaded, const std::vector<string_t> & usings)
    {
        _A(memory != nullptr);

        string_t code = preloaded != nullptr? std::move(*preloaded) : lib::read_all_text(path);
        string_t s_name = !al::is_empty(name)? string_t(name) : lib::filename(path);
        string_t s_lang = !al::is_empty(lang)? string_t(lang) : lib::fileext(path);

        file_t * file = memory_t::new_obj<file_t>(memory, global_context, lib::to_str(path), s_name);
        file->default_usings = usings;

        // The file of cs (`.cs`) or of april (`.ap`) has the languages that the project says, those of its head, and cs when it is a `.cs` (the order is the
        // one of __file_lang_id).
        lang_id_t lang_id;
        std::vector<std::pair<string_t, lang_id_t>> file_aliases;
        lang_id_t extension_lang_id = __lang_id_of_extension(global_context, s_lang);
        if (s_lang == _T("ap") || __reads_whole_files(global_context, extension_lang_id))
        {
            std::vector<__using_language_t> said = __take_using_languages(code, __says_with_imports(global_context, extension_lang_id));
            lang_id = __file_lang_id(global_context, languages, said, s_lang == _T("ap")? _T("") : s_lang.c_str());

            // The names that the languages of the file give to every file of them (the functions of vb).
            __add_default_usings(global_context, lang_id, file->default_usings);

            // The names that the file gives to the languages (`xx = Full.Name`): the language has them in the code that it embeds (<%xx ... %>), and
            // the names that it had are not names of it in the file any more.
            for (const __using_language_t & item : said)
            {
                if (!item.alias.empty())
                    file_aliases.push_back({ item.alias, global_context.lang_id_of(item.name) });
            }

            // The forms of literals are those of the language literals, when the file has it.
            lang_id_t literals_id = global_context.lang_factory->get_lang_id(_T("literals"));
            const std::vector<lang_id_t> * members = global_context.merged_members_of(lang_id);

            // Whether some language of the file compares its names without the case: each language says it for its own nodes.
            {
                auto * lang = dynamic_cast<lang_base_t *>(global_context.lang_of(lang_id));
                auto * build = lang == nullptr || lang->get_base_service() == nullptr? nullptr : dynamic_cast<lang_ast_build_service_t *>(lang->get_base_service());
                file->no_case = build != nullptr && build->has_languages_without_case();
            }

            file->literal_forms = literals_id != unknown_lang_id
                && (lang_id == literals_id || (members != nullptr
                        && std::find(members->begin(), members->end(), literals_id) != members->end()));
        }
        else
        {
            lang_id = global_context.lang_id_of(s_lang);
        }
        file->code = memory_t::new_obj<code_t>(memory, global_context, std::move(code),
                                                                        lang_id, file);

        lang_scope_t scope;
        for (auto & item : file_aliases)
        {
            scope.aliases[item.first] = item.second;
            for (const string_t & short_name : global_context.lang_factory->get_lang_short_names(item.second))
                scope.hidden.insert(short_name);
        }

        // The editors ask which languages the file can write as a block (<%x ... %>): the ones that are registered, with the names that the file gives.
        if (symbol_query_enabled())
            symbol_query_languages(lib::to_str(path), global_context.lang_factory, scope);

        if (!file_aliases.empty())
            global_context.set_lang_scope(file->code, std::move(scope));

        return file;
    }

    // Returns source code.
    const char_t * file_t::source_code() const
    {
        if (code == nullptr)
            return nullptr;

        return code->code.c_str();
    }

    ////////// ////////// ////////// ////////// //////////
    // code_section_t

    // Returns code file.
    const code_file_t * code_section_t::file() const
    {
        return code? code->file : nullptr;
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns code sections.
    range_t<code_t::__itor_t> code_t::sections()
    {
        if (!__sections.size())
        {
            code_section_builder_t(global_context, this, lang, __sections, __pool,
                                                            __section_errors).build();
        }

        return _range(__sections);
    }

    // Builds ast nodes.
    ast_node_t * code_t::build_ast(compile_context_t & context)
    {
        // The code is analyzed, and its diagnostics are kept: when it fails on a word, a language of the ones that the file does not say can be the one that has it.
        compile_context_t * first = context.new_child();
        diagnostics_buffer_t first_text;
        ast_node_t * root = nullptr;
        {
            diagnostics_capture_t capture(first_text);
            root = analyze_ast(*first, this);
        }

        const compile_log_t * error = first->logs.first_error();
        // The word of the code that fails: a syntax error that is of the languages of the file.
        auto word_of = [this](const compile_log_t * e, code_unit_t * place = nullptr) -> string_t {
            string_t word;
            if (e != nullptr && e->element != nullptr && (e->lang == nullptr || e->lang->get_id() == lang)
                && (e->code == (int)compile_log_code_t::unexpected_token || e->code == (int)compile_log_code_t::expected_element || e->code == (int)compile_log_code_t::unexpected_token_expected))
            {
                const code_unit_t * cu = e->element->get_code_unit();
                // The code that fails: a word or a sign (not a number, not a string: the code of a language is not told apart by them, and the brackets are the ones that the
                // code is wrong about).
                // An element that is missing has no length: the word that is at its place (after the blanks) is the one that fails.
                code_unit_t at_place;
                if (cu != nullptr && cu->s != nullptr && cu->length == 0)
                {
                    const char_t * p = cu->s;
                    while (*p != 0 && (*p == _T(' ') || *p == _T('\t') || *p == _T('\r') || *p == _T('\n')))
                        p++;
                    const char_t * q = p;
                    while (*q != 0 && (std::iswalnum((wint_t)*q) || *q == _T('_')))
                        q++;
                    if (q == p && *q != 0)
                        q++;
                    if (q > p)
                    {
                        at_place = code_unit_t(p, (int32_t)(q - p), cu->file);
                        cu = &at_place;
                    }
                }
                if (cu != nullptr && cu->s != nullptr && cu->length > 0 && cu->length <= 32)
                {
                    word.assign(cu->s, (size_t)cu->length);
                    if (place != nullptr)
                        *place = *cu;
                    char_t first = word[0];
                    bool letter = (first >= _T('a') && first <= _T('z')) || (first >= _T('A') && first <= _T('Z')) || first == _T('_');
                    bool sign = !letter && !(first >= _T('0') && first <= _T('9')) && first != _T('"') && first != _T('\'') && first != _T('(') && first != _T(')')
                             && first != _T('[') && first != _T(']') && first != _T('{') && first != _T('}') && first != _T(';') && first != _T(',') && first > 32;
                    if (!letter && !sign)
                        word.clear();
                    else if (letter)
                    {
                        for (size_t k = 1; k < word.length(); k++)
                        {
                            char_t c = word[k];
                            if (!((c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_') || (c >= _T('0') && c <= _T('9'))))
                            {
                                word.clear();
                                break;
                            }
                        }
                    }
                }
            }
            return word;
        };

        code_unit_t word_place;
        string_t word = word_of(error, &word_place);

        std::vector<std::pair<string_t, lang_id_t>> found;
        if (!word.empty())
        {
            global_context_t & global = context.global_context;
            std::vector<lang_id_t> members;
            if (const std::vector<lang_id_t> * existing = global.merged_members_of(lang))
                members = *existing;
            else
                members.push_back(lang);

            // The languages of any file are tried: the built-in ones, and the ones of a library, as main language or as the ones that are tried.
            std::vector<lang_catalog_item_t> catalog = global.lang_factory->get_lang_catalog();


            // Only a file that can say its languages (`using language`, `Imports Language`: the files of cs, vb and ap, file_t::load) is told what it is missing: the file of
            // another language (a dialect, the file of a library language) has no place where to say one.
            string_t extension = this->file != nullptr? string_t(lib::fileext(lib::path_t(this->file->get_file_path()))) : string_t();
            bool can_say = extension == _T("ap") || __reads_whole_files(global, __lang_id_of_extension(global, extension));

            // A language that translates makes the text of the file its source from now on: what the file was is put back after each try.
            file_t * owner = const_cast<file_t *>(dynamic_cast<const file_t *>(this->file));
            code_t * saved_code = owner != nullptr? owner->code : nullptr;
            auto * saved_origin = owner != nullptr? owner->origin : nullptr;
            auto restore = [&]() {
                if (owner != nullptr)
                {
                    owner->code = saved_code;
                    owner->origin = saved_origin;
                }
            };

            symbol_query_pause(true);
            for (const lang_catalog_item_t & item : catalog)
            {
                lang_id_t id = global.lang_factory->get_lang_id(item.name);
                if (!can_say || id == unknown_lang_id || std::find(members.begin(), members.end(), id) != members.end())
                    continue;

                try
                {
                    // The language goes before the last one (the language of the extension is the last).
                    std::vector<lang_id_t> with = members;
                    with.insert(with.size() > 1? with.end() - 1 : with.end(), id);
                    lang_id_t merged = global.merged_lang_id_of(with, std::vector<lang_params_t>(with.size()));
                    if (merged == unknown_lang_id)
                        continue;

                    code_t * trial = memory_t::new_obj<code_t>(context.get_memory(), global, string_t(this->code), merged, this->file);
                    compile_context_t * child = context.new_child();
                    diagnostics_buffer_t text;
                    {
                        diagnostics_capture_t capture(text);
                        analyze_ast(*child, trial);
                    }

                    restore();
                    if (child->error_count() == 0)
                        found.push_back(std::make_pair(item.name, merged));
                }
                catch (...)
                {
                    restore();
                }
            }

            symbol_query_pause(false);
        }

        if (found.empty())
        {
            diagnostics_write(first_text.text.str());
            context.merge_child(first);
            return root;
        }

        // One of the languages reads it: it is told what is missing, and the code is taken as that language reads it.
        // One language: the language and its using; many: any of them.
        string_t names, usings;
        // How a file says a language: `Imports Language x` in vb, `using language x;` in the others.
        // (The language of the extension of the file says it: a file has one way to say its languages.)
        bool is_vb = __says_with_imports(context.global_context, __lang_id_of_extension(context.global_context,
            this->file != nullptr? string_t(lib::fileext(lib::path_t(this->file->get_file_path()))) : string_t()));
        for (size_t k = 0; k < found.size(); k++)
        {
            names += (k > 0? _T(", ") : _T("")) + found[k].first;
            usings += (k > 0? _T(" or ") : _T("")) + (is_vb? string_t(_T("`Imports Language ")) + found[k].first + _T("`") : string_t(_T("`using language ")) + found[k].first + _T(";`"));
        }

        string_t message = _F(_desc(compile_log_code_t::missing_using_language), word, (found.size() > 1? _T("the languages ") : _T("the language ")) + names, usings);

        // What the editors can do about it: write the language at the head of the file (after the imports and the usings that are there).
        std::vector<std::pair<string_t, string_t>> fix_options;
        size_t fix_line = 1;
        {
            size_t head_end = (size_t)-1;
            __take_using_languages(this->code, is_vb, &head_end);
            if (head_end != (size_t)-1)
                fix_line = (size_t)std::count(this->code.begin(), this->code.begin() + std::min<size_t>(head_end, this->code.length()), _T('\n')) + 2;

            for (const auto & item : found)
            {
                string_t text = (is_vb? string_t(_T("Imports Language ")) + item.first : string_t(_T("using language ")) + item.first + _T(";"));
                fix_options.push_back(std::make_pair(text, text));
            }
        }

        symbol_query_fix(&word_place, fix_options, fix_line);
        {
            multipy_logger_t logger(context, nullptr);
            logger.log(error->element, log_level_t::error, _title(compile_log_code_t::missing_using_language),
                (int)compile_log_code_t::missing_using_language, message);
            output_code_description(logger, error->element);
        }

        // The other syntax errors of the code (the analysis told the first one of each line): the language that reads the file explains them too, each one with its
        // word.
        for (const compile_log_t * other : first->logs.all())
        {
            if (other == error || other->level != log_level_t::error)
                continue;

            code_unit_t other_place;
            string_t other_word = word_of(other, &other_place);
            if (other_word.empty())
                continue;

            symbol_query_fix(&other_place, fix_options, fix_line);

            string_t other_message = _F(_desc(compile_log_code_t::missing_using_language), other_word, (found.size() > 1? _T("the languages ") : _T("the language ")) + names, usings);
            multipy_logger_t other_logger(context, nullptr);
            other_logger.log(other->element, log_level_t::error, _title(compile_log_code_t::missing_using_language),
                (int)compile_log_code_t::missing_using_language, other_message);
            output_code_description(other_logger, other->element);
        }

        // The code is taken as the language that reads it reads it (the hint is the only error: what the other lines say of the languages that are missing is the same thing,
        // and the names and the types of the whole file are known to the editors).
        if (found.size() == 1)
        {
            file_t * second_owner = const_cast<file_t *>(dynamic_cast<const file_t *>(this->file));
            code_t * second_saved_code = second_owner != nullptr? second_owner->code : nullptr;
            auto * second_saved_origin = second_owner != nullptr? second_owner->origin : nullptr;
            code_t * second_code = memory_t::new_obj<code_t>(context.get_memory(), context.global_context, string_t(this->code), found[0].second, this->file);
            compile_context_t * second = context.new_child();
            diagnostics_buffer_t second_text;
            ast_node_t * second_root = nullptr;
            try
            {
                diagnostics_capture_t capture(second_text);
                // (The places of what is told are in the text that is read: the file has it from here.)
                if (second_owner != nullptr)
                    second_owner->code = second_code;
                symbol_query_pending_keywords(true);
                second_root = analyze_ast(*second, second_code);
                symbol_query_pending_keywords(false);
            }
            catch (...)
            {
                symbol_query_pending_keywords(false);
                second_root = nullptr;
            }

            if (second_root != nullptr && second->error_count() == 0)
            {
                // The text of the file is the one that was read (the places of the elements are in it).
                if (second_owner != nullptr)
                    second_owner->code = second_code;

                context.merge_child(second);
                return second_root;
            }

            // (The file is as before when it does not: the code that was repaired is the one that is analyzed.)
            if (second_owner != nullptr)
            {
                second_owner->code = second_saved_code;
                second_owner->origin = second_saved_origin;
            }
        }

        first->forward_to(&context);
        return root;
    }

    ////////// ////////// ////////// ////////// //////////

    // Appends a file.
    void project_t::append_file(file_t * file)
    {
        _A(file != nullptr);

        __file_map[file->path] = file;
        __files.push_back(file);
    }

    // Gets a file.
    file_t * project_t::get_file(const string_t & path) const
    {
        auto it = __file_map.find(path);
        if (it != __file_map.end())
            return it->second;

        return nullptr;
    }

    // Gets a file at index.
    file_t * project_t::at(size_t index) const
    {
        _A(index < file_count());

        return __files[index];
    }

    // Returns whether a path exists in the project.
    bool project_t::exists(const string_t & path) const
    {
        return get_file(path) != nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // ref_assembly_t

    // Converts ref_assembly_t to a stirng.
    X_DEFINE_TO_STRING(ref_assembly_t)
    {
        if (package.empty())
            return name;

        return _F(_T("%1%.%2%"), package, name);
    }

    ////////// ////////// ////////// ////////// //////////
    // ref_assemblies_t

    // Appends a ref of assembly.
    void ref_assemblies_t::append_ref_assembly(ref_assembly_t * ref_assembly)
    {
        _A(ref_assembly != nullptr);

        __ref_assembly_key_t key(ref_assembly->package, ref_assembly->name);
        if (__ref_assemblies.find(key) != __ref_assemblies.end())
        {
            if (ref_assembly->package.empty())
                throw _ECF(invalid_operation, _T("duplicate assembly '%1%'"), ref_assembly);
        }

        __ref_assemblies[key] = ref_assembly;
    }

    // Gets a ref of assembly.
    ref_assembly_t * ref_assemblies_t::get_ref_assembly(const string_t & package,
                                                        const string_t & name)
    {
        __ref_assembly_key_t key(package, name);

        auto it = __ref_assemblies.find(key);
        if (it != __ref_assemblies.end())
            return it->second;

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // file_ref_assembly_t

    // Read assembly bytes.
    size_t file_ref_assembly_t::read(byte_t * buffer, size_t size)
    {
        __ensure_open();

        return __file_stream.read(buffer, size);
    }

    // Completed notify.
    void file_ref_assembly_t::completed()
    {
        __file_stream.completed();
    }

    // Ensures file is opened.
    void file_ref_assembly_t::__ensure_open()
    {
        if (!__opened)
        {
            typedef std::ios_base __i;
            typedef std::ios_base::openmode __open_mode_t;

            __open_mode_t mode = __i::in | __i::binary;
            __file_stream.open(lib::to_str(__path), mode);

            __opened = true;
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // Appends a project.
    void solution_t::append_project(project_t * project)
    {
        _A(project != nullptr);

        auto name = project->name;
        __project_map[name] = project;
        __projects.push_back(project);
    }

    // Gets a project by a name.
    project_t * solution_t::get_project(const string_t & name) const
    {
        auto it = __project_map.find(name);
        if (it != __project_map.end())
            return it->second;

        return nullptr;
    }

    // Returns project at specified index.
    project_t * solution_t::at(size_t index) const
    {
        _A(index < project_count());

        return __projects[index];
    }

    ////////// ////////// ////////// ////////// //////////

    // Language service types.
    X_ENUM_INFO(lang_service_type_t)

        // Token reader service.
        X_C(token_read)

        // Token property service.
        X_C(token_property)

        // Operator property service.
        X_C(operator_property)

        // Expression build service.
        X_C(expression_build)

        // Statement analyze service.
        X_C(statement_analyze)

        // Build ast service.
        X_C(ast_build)

        // Analyze service.
        X_C(analyze)

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Constructor.
    global_context_t::global_context_t(lang_factory_t * lang_factory)
        : lang_factory(lang_factory), xpool(&__heap), __heap(_T("global_context"))
    {
        _A(lang_factory != nullptr);

        // The syntax of the files is read by many threads: the allocations of this heap take a lock then (concurrent_mode).
        __heap.set_thread_safe();

        xpool.mname_cache = from_cache<mname_cache_t>();
        xpool.generic_type_cache = from_cache<generic_type_cache_t>();
        xpool.array_type_cache = from_cache<array_type_cache_t>();
        xpool.generic_method_cache = from_cache<generic_method_cache_t>();
        xpool.assembly_reference_cache = from_cache<assembly_reference_cache_t>();

        xpool.initialize();
    }

    ////////// ////////// ////////// ////////// //////////
    // merged_lang_t

    namespace
    {
        // The service of a file that has many languages: the services of the languages are one over the other (the service of cs is the lowest one, it has
        // what all the languages share: the lexer, the expressions, the builders; each language is made over the ones before it, and says what it has: the
        // others are what the ones before it do). The patterns are the common ones, with the rules of each language by the order of the languages.
        class __merged_service_t : public lang_service_extension_t
        {
            typedef lang_service_extension_t __super_t;

        public:
            __merged_service_t(lang_service_base_t * top, std::vector<lang_service_base_t *> members, std::vector<lang_params_t> params, bool block = false, int form = 0)
                : __super_t(top), __members(std::move(members)), __params(std::move(params)), __block(block), __form(form)
            { }

            // lang_statement_analyze_service_t
            virtual const string_t get_analyze_pattern(global_context_t & context) override
            {
                // The common patterns and the root of the file (the root of a block is the root of its language: its segment has it), then the rules of
                // the languages by their order (cs is one of them, a segment as the others).
                string_t pattern = string_t(get_common_analyze_pattern()) + _T("\n");
                if (!__block)
                    pattern += string_t(get_file_root_pattern()) + _T("\n");

                // april is the first language of every file: it is not one of the members (the imports and the usings are its rules), the lowest service gives it.
                this->merge_head_pattern(context, pattern);

                for (size_t k = 0; k < __members.size(); k++)
                {
                    if (__block && k == 0)
                    {
                        bool done = __members[0]->merge_block_analyze_pattern_for_form(context, pattern, __form);
                        _A(done);
                    }
                    else
                    {
                        __members[k]->merge_analyze_pattern_with_params(context, pattern, __params[k]);
                    }
                }

                return pattern;
            }

            // lang_token_read_service_t: the languages that read their tokens in a way of their own read the code at the same places, when all of
            // them can (docs/common-lexer.md); else the reader of the languages one over the other.
            virtual token_reader_t * create_token_reader(token_reader_context_t & context) override
            {
                std::vector<merged_token_member_t> readers;

                for (size_t k = 0; k < __members.size(); k++)
                {
                    if (__members[k]->has_own_lexer())
                        readers.push_back(merged_token_member_t { __members[k]->create_member_token_reader(context, __params[k]) });
                }

                if (readers.size() > 1 && merged_token_reader_t::can_read_all(readers))
                {
                    return context.new_obj<merged_token_reader_t>(context, std::move(readers), [this](token_value_t value) {
                        return this->get_token_string(value);
                    });
                }

                return __super_t::create_token_reader(context);
            }


            // lang_ast_build_service_t: the nodes of a language compare their names as the language says (its rank: 0 the common rules, 1 april, then the
            // members in their order). The nodes of the common rules and of april say nothing: they take it from their parents.
            virtual int get_case_mode_of_rank(uint8_t rank) override
            {
                // In a block, the rules of the common patterns and of april belong to the language of the block (the first one): its root is a rule of them.
                if (rank < 2 && __block && !__members.empty())
                    return __members[0]->ignores_case(__params[0])? 2 : 1;

                if (rank < 2 || (size_t)rank - 2 >= __members.size())
                    return 0;

                return __members[rank - 2]->ignores_case(__params[rank - 2])? 2 : 1;
            }

            virtual bool has_languages_without_case() override
            {
                for (size_t k = 0; k < __members.size(); k++)
                {
                    if (__members[k]->ignores_case(__params[k]))
                        return true;
                }

                return false;
            }

            X_TO_STRING_IMPL(_T("__merged_service_t"))

        private:
            std::vector<lang_service_base_t *> __members;
            std::vector<lang_params_t> __params;        // The final parameters of each member (the keys that it declares).
            bool __block;
            int __form;
        };

        // The language of a file that has many languages.
        class __merged_lang_t : public lang_base_t
        {
        public:
            __merged_lang_t(global_context_t & context, lang_id_t lang_id, const string_t & name,
                                                    const std::vector<lang_id_t> & members, const std::vector<lang_params_t> * given,
                                                    const lang_params_t & env, bool block = false, int form = 0)
                : lang_base_t(lang_id, name.c_str(), name.c_str())
            {
                auto service_of = [&](lang_id_t id) {
                    auto * member = dynamic_cast<lang_base_t *>(context.lang_of(id));
                    lang_service_base_t * service = member == nullptr? nullptr : member->get_base_service();
                    _A(service != nullptr);

                    return service;
                };

                // The services that are made over each other: the lowest is the base service (the builders of the nodes of the common contract, the lexer of
                // the common vocabulary, the rules of april: what every language is made on). cs is one of the languages of the file as the others, its
                // grammar is in the file only when it is said.
                std::vector<lang_service_base_t *> services;
                lang_service_base_t * top = new_base_service(lang_create_args_t { lang_id });

                // The services are put one over the other: in a file the last language is the top one; in a block the language of the block (the first one)
                // is, so that it sees the tokens that the others read (its keywords are names there).
                std::vector<lang_id_t> order = members;
                if (block)
                    std::reverse(order.begin(), order.end());

                std::vector<lang_service_base_t *> made(members.size(), nullptr);   // The services that were made for the members (the ones that take parameters).

                for (lang_id_t member_id : order)
                {
                    lang_service_base_t * service = service_of(member_id);

                    top = service->create_merged_service(context, top, member_id);
                    made[std::find(members.begin(), members.end(), member_id) - members.begin()] = top;
                    if (top == nullptr)
                    {
                        throw _E(compile_error_code_t::unknown_lang, sprintf(
                            _T("language \"%1%\" cannot be one of the languages of a file (`using language`): its code is written in a block, <%%%1% ... %%>"),
                            context.lang_factory->get_lang_name(member_id)
                        ));
                    }
                }

                for (lang_id_t member_id : members)
                    services.push_back(service_of(member_id));

                // The parameters of each member: what the file (or the block) says, else what the environment gives (the main language of the code, and the
                // languages of the blocks that have it), else its own default.
                const lang_params_t & defaults = env;

                std::vector<lang_params_t> params(services.size());
                for (size_t k = 0; k < services.size(); k++)
                {
                    std::vector<lang_param_decl_t> decls;
                    services[k]->declare_params(decls);

                    for (const lang_param_decl_t & decl : decls)
                    {
                        const lang_params_t * said = given != nullptr && k < given->size()? &(*given)[k] : nullptr;
                        auto from_file = said == nullptr? lang_params_t::const_iterator() : said->find(decl.key);
                        auto allowed = [&](const string_t & value) {
                            return std::find(decl.values.begin(), decl.values.end(), value) != decl.values.end();
                        };

                        if (said != nullptr && from_file != said->end())
                            params[k][decl.key] = from_file->second;
                        else if (defaults.count(decl.key) > 0 && allowed(defaults.at(decl.key)))
                            params[k][decl.key] = defaults.at(decl.key);
                        else
                            params[k][decl.key] = decl.default_value;
                    }

                    if (made[k] != nullptr)
                        made[k]->apply_params(params[k]);
                }

                set_service(new_obj<__merged_service_t>(top, std::move(services), std::move(params), block, form));
            }
        };
    }

    // The service of a language (null for one that has none).
    static lang_service_base_t * __service_of_lang(global_context_t & context, lang_id_t lang_id)
    {
        if (lang_id == unknown_lang_id)
            return nullptr;

        auto * lang = dynamic_cast<lang_base_t *>(context.lang_of(lang_id));
        return lang == nullptr? nullptr : lang->get_base_service();
    }

    // Whether a language reads a whole file (cs, vb).
    static bool __reads_whole_files(global_context_t & context, lang_id_t id)
    {
        lang_service_base_t * service = __service_of_lang(context, id);
        return service != nullptr && service->is_main_language();
    }

    // The language of an extension of files (`cs`, `vb`): unknown_lang_id when no language has it (`ap` has none).
    static lang_id_t __lang_id_of_extension(global_context_t & context, const string_t & extension)
    {
        if (extension.empty() || extension == _T("ap"))
            return unknown_lang_id;

        try { return context.lang_id_of(extension); }
        catch (...) { return unknown_lang_id; }
    }

    // The language of the extension of a file (`.vb` is vb): the language that its author wrote it in (unknown_lang_id when the file has none).
    lang_id_t main_lang_id_of_file(global_context_t & context, const code_file_t * file)
    {
        if (file == nullptr)
            return unknown_lang_id;

        return __lang_id_of_extension(context, string_t(lib::fileext(lib::path_t(file->get_file_path()))));
    }

    // Whether a file of the language says its languages as `Imports Language x`.
    static bool __says_with_imports(global_context_t & context, lang_id_t id)
    {
        lang_service_base_t * service = __service_of_lang(context, id);
        return service != nullptr && service->says_languages_with_imports();
    }

    // The names that the languages of a file give to every file of them (the members of the language, or the language itself).
    static void __add_default_usings(global_context_t & context, lang_id_t id, std::vector<string_t> & usings)
    {
        const std::vector<lang_id_t> * members = context.merged_members_of(id);
        std::vector<lang_id_t> own = members != nullptr? *members : std::vector<lang_id_t> { id };

        for (lang_id_t member : own)
        {
            if (lang_service_base_t * service = __service_of_lang(context, member))
                service->publish_default_usings(usings);
        }
    }

    // The environment of the code: the values that its languages give by default to the languages written in it. Each language of the code says its own
    // (cs, vb ...); for a key that many say, the language that comes first in the order of the code decides. A code whose languages say none (a `.ap`
    // file) has the values of cs.
    static lang_params_t __main_env_of(global_context_t & context, const std::vector<lang_id_t> & members)
    {
        lang_params_t env;
        for (lang_id_t id : members)
        {
            lang_service_base_t * service = __service_of_lang(context, id);
            if (service == nullptr)
                continue;

            lang_params_t given;
            service->publish_default_params(given);
            for (auto & item : given)
                env.insert(item);       // The first one that says the key keeps it.
        }

        if (env.empty())
        {
            if (lang_service_base_t * fallback = __service_of_lang(context, context.lang_id_of(_T("cs"))))
                fallback->publish_default_params(env);
        }

        return env;
    }

    // The text of the parameters that a language is given (`k=v;` for each, in the order of the keys): the keys and the values that the language does
    // not have are an error. Empty when there are none.
    static string_t __params_text(global_context_t & context, lang_id_t lang_id, const lang_params_t & given)
    {
        if (given.empty())
            return string_t();

        lang_service_base_t * service = __service_of_lang(context, lang_id);
        std::vector<lang_param_decl_t> decls;
        if (service != nullptr)
            service->declare_params(decls);

        string_t lang_name = context.lang_factory->get_lang_name(lang_id);
        string_t key_text;
        for (const auto & item : given)
        {
            auto decl = std::find_if(decls.begin(), decls.end(), [&](const lang_param_decl_t & d) { return d.key == item.first; });
            if (decl == decls.end())
            {
                throw _E(compile_error_code_t::unknown_lang, sprintf(
                    _T("language \"%1%\" has no parameter \"%2%\" (using language %1%(%2%: ...))"), lang_name, item.first));
            }

            if (std::find(decl->values.begin(), decl->values.end(), item.second) == decl->values.end())
            {
                throw _E(compile_error_code_t::unknown_lang, sprintf(
                    _T("the parameter \"%2%\" of the language \"%1%\" has no value \"%3%\""), lang_name, item.first, item.second));
            }

            key_text += item.first + _T("=") + item.second + _T(";");
        }

        return key_text;
    }

    static string_t __env_text(const lang_params_t & env)
    {
        string_t text;
        for (const auto & item : env)
            text += item.first + _T("=") + item.second + _T(";");

        return text;
    }

    // Returns the id of the language of a file that has the languages.
    lang_id_t global_context_t::merged_lang_id_of(const std::vector<lang_id_t> & members)
    {
        return merged_lang_id_of(members, std::vector<lang_params_t>());
    }

    // Returns the id of the language of a file that has the languages, with the parameters that the file gives to them.
    lang_id_t global_context_t::merged_lang_id_of(const std::vector<lang_id_t> & members, const std::vector<lang_params_t> & given)
    {
        // The parameters that the file says: the keys and the values that the language does not have are an error.
        std::vector<string_t> param_keys;
        bool has_params = false;
        for (size_t k = 0; k < members.size() && k < given.size(); k++)
        {
            param_keys.push_back(__params_text(*this, members[k], given[k]));
            if (!given[k].empty())
                has_params = true;
        }

        // cs alone: its own. (A file that has no language, a `.ap` that says none, has the rules of april only.)
        if (members.size() == 1 && members[0] == lang_id_of(_T("cs")))
            return members[0];

        _L(__merged_lock);

        if (has_params)
        {
            auto key = std::make_pair(members, param_keys);
            auto found = __merged_param_ids.find(key);
            if (found != __merged_param_ids.end())
                return found->second;

            string_t name = _T("ap(");
            for (size_t k = 0; k < members.size(); k++)
                name += (k > 0? _T("+") : _T("")) + lang_factory->get_lang_name(members[k]) + (k < param_keys.size() && !param_keys[k].empty()? _T("[") + param_keys[k] + _T("]") : string_t());

            lang_id_t lang_id = lang_factory->register_merged_lang(name + _T(")"));
            if (lang_id == unknown_lang_id)
                throw _E(compile_error_code_t::unknown_lang, _T("the languages of the file cannot be merged"));

            __merged_param_ids[key] = lang_id;
            __merged_members[lang_id] = members;
            __merged_params[lang_id] = given;

            return lang_id;
        }

        auto it = __merged_ids.find(members);
        if (it != __merged_ids.end())
            return it->second;

        string_t name = _T("ap(");
        for (size_t k = 0; k < members.size(); k++)
            name += (k > 0? _T("+") : _T("")) + lang_factory->get_lang_name(members[k]);

        lang_id_t lang_id = lang_factory->register_merged_lang(name + _T(")"));
        if (lang_id == unknown_lang_id)
            throw _E(compile_error_code_t::unknown_lang, _T("the languages of the file cannot be merged"));

        __merged_ids[members] = lang_id;
        __merged_members[lang_id] = members;

        return lang_id;
    }

    // Returns the id of the language of a block.
    lang_id_t global_context_t::block_lang_id_of(lang_id_t block_lang, lang_id_t host_lang, const lang_params_t & site, int form)
    {
        if (block_lang == unknown_lang_id)
            return block_lang;

        // Whether the language has the form of a block (its service says it): found once.
        bool known = false, capable = false;
        {
            _L(__merged_lock);
            auto it = __block_capable.find(block_lang);
            if (it != __block_capable.end())
                known = true, capable = it->second;
        }

        if (!known)
        {
            auto * lang = dynamic_cast<lang_base_t *>(lang_of(block_lang));
            lang_service_base_t * service = lang == nullptr? nullptr : lang->get_base_service();

            string_t probe;
            capable = service != nullptr && service->merge_block_analyze_pattern(*this, probe);

            _L(__merged_lock);
            __block_capable[block_lang] = capable;
        }

        if (!capable)
        {
            // A language that has no form of a block is read as a language of its own: the parameters of the block have no place to go.
            if (!site.empty())
            {
                throw _E(compile_error_code_t::unknown_lang, sprintf(
                    _T("language \"%1%\" is read as a language of its own in a block: it takes no parameters there (<%%%1%(%2%: ...) ... %%>)"),
                    lang_factory->get_lang_name(block_lang), site.begin()->first));
            }

            return block_lang;
        }

        // The languages of the code that has the block: the members of its language, or the language itself.
        std::vector<lang_id_t> members;
        members.push_back(block_lang);

        // The block of a language that reads whole files (vb in a file of cs) starts again from its own grammar: the languages of the host that read whole files
        // are not in it (their rules would read the same code as its own do); the small languages of the host are.
        bool own_grammar = __reads_whole_files(*this, block_lang);

        if (const std::vector<lang_id_t> * host = merged_members_of(host_lang))
        {
            for (lang_id_t id : *host)
            {
                if (id != block_lang && !(own_grammar && __reads_whole_files(*this, id)))
                    members.push_back(id);
            }
        }
        else if (host_lang != unknown_lang_id && host_lang != block_lang && !(own_grammar && __reads_whole_files(*this, host_lang)))
        {
            members.push_back(host_lang);
        }

        // The parameters of each member: the language of the block takes what the block says, else what the file says for it (`using language lq(...)`);
        // the others keep what the file says. The ones that nobody says come from the environment (below).
        std::vector<lang_params_t> given(members.size());
        {
            const std::vector<lang_params_t> * host_given = merged_params_of(host_lang);
            const std::vector<lang_id_t> * host_members = merged_members_of(host_lang);
            if (host_given != nullptr && host_members != nullptr)
            {
                for (size_t k = 0; k < members.size(); k++)
                {
                    auto at = std::find(host_members->begin(), host_members->end(), members[k]);
                    size_t j = at - host_members->begin();
                    if (at != host_members->end() && j < host_given->size())
                        given[k] = (*host_given)[j];
                }
            }

            for (const auto & item : site)
                given[0][item.first] = item.second;
        }

        std::vector<string_t> keys;
        for (size_t k = 0; k < members.size(); k++)
            keys.push_back(__params_text(*this, members[k], given[k]));

        // The environment of the block: the one of its host, with the values that the language of the block takes for the keys that it declares (the
        // code that is inside the block gets them by default).
        lang_params_t env = merged_env_of(host_lang);
        {
            std::vector<lang_param_decl_t> decls;
            lang_service_base_t * owner = __service_of_lang(*this, block_lang);
            if (owner != nullptr)
                owner->declare_params(decls);

            for (const lang_param_decl_t & decl : decls)
            {
                auto said = given[0].find(decl.key);
                auto inherited = env.find(decl.key);
                bool inherited_ok = inherited != env.end()
                    && std::find(decl.values.begin(), decl.values.end(), inherited->second) != decl.values.end();

                env[decl.key] = said != given[0].end()? said->second : inherited_ok? inherited->second : decl.default_value;
            }
        }

        // The block of a language that is a main language starts its environment again from the values that the language gives (docs/lang-params.md).
        {
            lang_service_base_t * owner = __service_of_lang(*this, block_lang);
            lang_params_t own;
            if (owner != nullptr)
                owner->publish_default_params(own);

            for (const auto & item : own)
                env[item.first] = item.second;
        }

        // The two forms of a block of a language that has them are two languages.
        bool has_forms = false;
        {
            lang_service_base_t * owner = __service_of_lang(*this, block_lang);
            has_forms = owner != nullptr && owner->block_has_forms();
        }

        string_t env_text = __env_text(env);
        keys.push_back(env_text + (has_forms? string_t(_T("form=")) + (form == 1? _T("expression") : _T("statement")) + _T(";") : string_t()));

        _L(__merged_lock);

        auto key = std::make_pair(members, keys);
        auto it = __block_ids.find(key);
        if (it != __block_ids.end())
            return it->second;

        string_t name = _T("block(");
        for (size_t k = 0; k < members.size(); k++)
            name += (k > 0? _T("+") : _T("")) + lang_factory->get_lang_name(members[k]) + (!keys[k].empty()? _T("[") + keys[k] + _T("]") : string_t());

        if (env_text != __env_text(__main_env_of(*this, members)))
            name += _T("@") + env_text;

        if (has_forms)
            name += form == 1? _T("#expression") : _T("#statement");

        lang_id_t lang_id = lang_factory->register_merged_lang(name + _T(")"));
        if (lang_id == unknown_lang_id)
            throw _E(compile_error_code_t::unknown_lang, _T("the languages of the block cannot be merged"));

        __block_ids[key] = lang_id;
        __merged_members[lang_id] = members;
        __merged_params[lang_id] = given;
        __block_envs[lang_id] = env;
        __block_langs.insert(lang_id);
        __block_forms[lang_id] = has_forms && form == 1? 1 : 0;

        return lang_id;
    }

    // The environment of a language: what its main language gives (cs for the code of a file that has none), changed by the languages of the blocks.
    lang_params_t global_context_t::merged_env_of(lang_id_t lang_id)
    {
        {
            _L(__merged_lock);

            auto it = __block_envs.find(lang_id);
            if (it != __block_envs.end())
                return it->second;
        }

        const std::vector<lang_id_t> * members = merged_members_of(lang_id);
        return __main_env_of(*this, members != nullptr? *members : std::vector<lang_id_t> { lang_id });
    }

    // The names of the languages that the names stand for: the packages are replaced by their members.
    std::vector<string_t> global_context_t::expand_lang_names(const std::vector<string_t> & names)
    {
        std::vector<string_t> result;
        std::vector<string_t> path;     // The packages that are being expanded.

        std::function<void (const string_t &)> expand = [&](const string_t & name) {
            const std::vector<string_t> * members = lang_factory->get_lang_package(name);
            if (members == nullptr)
            {
                // The first one of the repeated names stays.
                if (std::find(result.begin(), result.end(), name) == result.end())
                    result.push_back(name);

                return;
            }

            if (std::find(path.begin(), path.end(), name) != path.end())
            {
                string_t chain;
                for (const string_t & item : path)
                    chain += item + _T(" -> ");

                throw _E(compile_error_code_t::unknown_lang,
                    sprintf(_T("the package of languages \"%1%\" includes itself (%2%%1%)"), name, chain));
            }

            path.push_back(name);
            for (const string_t & member : *members)
            {
                // The members of a package are named by their full names, so that the name of a language of another package cannot be taken for it.
                if (lang_factory->get_lang_package(member) == nullptr && member.find(_T('.')) == string_t::npos)
                {
                    throw _E(compile_error_code_t::unknown_lang,
                        sprintf(_T("the member \"%2%\" of the package of languages \"%1%\" is not a full name (the namespace and the name of the language)"),
                                name, member));
                }

                expand(member);
            }

            path.pop_back();
        };

        for (const string_t & name : names)
            expand(name);

        return result;
    }

    // Returns the parameters that the file gave to the members of a merged language.
    const std::vector<lang_params_t> * global_context_t::merged_params_of(lang_id_t lang_id)
    {
        _L(__merged_lock);

        auto it = __merged_params.find(lang_id);
        return it == __merged_params.end()? nullptr : &it->second;
    }

    // Returns the members of a language that was made of many.
    const std::vector<lang_id_t> * global_context_t::merged_members_of(lang_id_t lang_id)
    {
        _L(__merged_lock);

        auto it = __merged_members.find(lang_id);
        return it == __merged_members.end()? nullptr : &it->second;
    }

    // Returns language of specified id.
    lang_t * global_context_t::lang_of(lang_id_t lang_id)
    {
        al::concurrent_lock_t<std::recursive_mutex> lock(__lang_lock);

        return al::map_get(__lang_map, lang_id, [lang_id, this]() -> lang_t * {
            {
                _L(__merged_lock);

                auto it = __merged_members.find(lang_id);
                if (it != __merged_members.end())
                {
                    bool block = __block_langs.count(lang_id) > 0;
                    auto given = __merged_params.find(lang_id);
                    auto block_env = __block_envs.find(lang_id);
                    lang_params_t env = block_env != __block_envs.end()? block_env->second : __main_env_of(*this, it->second);
                    auto form = __block_forms.find(lang_id);
                    return new_obj<__merged_lang_t>(*this, lang_id, lang_factory->get_lang_name(lang_id), it->second,
                                                    given == __merged_params.end()? nullptr : &given->second, env, block,
                                                    form == __block_forms.end()? 0 : form->second);
                }
            }

            return lang_factory->create_lang(&__heap, lang_create_args_t { lang_id });
        });
    }

    // Returns language id of specified name.
    lang_id_t global_context_t::lang_id_of(const string_t & lang_name)
    {
        lang_id_t lang_id = lang_factory->get_lang_id(lang_name);
        if (lang_id == unknown_lang_id)
        {
            throw _E(compile_error_code_t::unknown_lang,
                sprintf(_T("unknown lang \"%1%\""), lang_name)
            );
        }

        return lang_id;
    }

    // Sets the names of the languages that the file chooses.
    void global_context_t::set_lang_scope(const code_t * code, lang_scope_t && scope)
    {
        _L(__lang_scope_lock);

        // The directives of the head are read twice (the loader, the code sections): what is given is added to what is there.
        lang_scope_t & scopes = __lang_scopes[code];
        for (auto & item : scope.aliases)
            scopes.aliases[item.first] = item.second;

        scopes.hidden.insert(scope.hidden.begin(), scope.hidden.end());
    }

    // Returns the id of the language that a name has in the code of a file.
    lang_id_t global_context_t::lang_id_in(const code_t * code, const string_t & lang_name)
    {
        {
            _L(__lang_scope_lock);

            auto it = __lang_scopes.find(code);
            if (it != __lang_scopes.end())
            {
                auto alias = it->second.aliases.find(lang_name);
                if (alias != it->second.aliases.end())
                    return alias->second;

                if (it->second.hidden.count(lang_name) > 0)
                    return unknown_lang_id;
            }
        }

        return lang_factory->get_lang_id(lang_name);
    }

    ////////// ////////// ////////// ////////// //////////

    enum class __assembly_status_t { init, loading, completed };

    // Assembly
    class compiler_t::__assembly_t : public assembly_t
    {
    public:
        using assembly_t::assembly_t;

        __assembly_status_t status = __assembly_status_t::init;
    };

    ////////// ////////// ////////// ////////// //////////

    // Context for building asts.
    class compiler_t::__building_context_t
    {
    public:

        // Constructor.
        __building_context_t(assemblies_t * assemblies) : assemblies(assemblies) { }

        // Assemblies
        assemblies_t * assemblies;

        // Begin compile.
        bool begin_compile(ast_project_t * cproject)
        {
            _A(cproject != nullptr);

            return __compiling_assemblies.insert(to_sid(cproject->name)).second;
        }

        // End compile.
        void end_compile(__assembly_t * assembly)
        {
            _A(assembly != nullptr);

            __compiling_assemblies.erase(to_sid(assembly->name));
            assemblies->append(assembly);
        }

        // Returns whether the project is compiling.
        bool is_compiling(const mname_t * name)
        {
            return __compiling_assemblies.find(to_sid(name)) != __compiling_assemblies.end();
        }

        // Returns whether the project is compiled.
        bool is_compiled(const mname_t * name)
        {
            return assemblies->get(name) != nullptr;
        }

        // Returns assembly of specified package and name.
        __assembly_t * get_ref_assembly(const mname_t * package, const mname_t * name)
        {
            __ref_assembly_key_t key(to_sid(package), to_sid(name));

            auto it = __ref_assemblies.find(key);
            if (it == __ref_assemblies.end())
                return nullptr;

            return it->second;
        }

        // Add reference of assembly.
        void add_ref_assembly(const mname_t * package, const mname_t * name, __assembly_t * assembly)
        {
            _A(assembly != nullptr);

            __ref_assembly_key_t key(to_sid(package), to_sid(name));
            __ref_assemblies[key] = assembly;
        }

    private:
        std::set<sid_t> __compiling_assemblies;

        typedef std::tuple<sid_t, sid_t> __ref_assembly_key_t;
        std::map<__ref_assembly_key_t, __assembly_t *> __ref_assemblies;
    };

    ////////// ////////// ////////// ////////// //////////

    // Assembly loader.
    class compiler_t::__assembly_loader_t : public assembly_loader_t
    {
    public:

        // Constructor.
        __assembly_loader_t(__building_context_t & bctx, compiler_t * compiler,
                compile_context_t & context, ast_solution_t * csolution,
                ref_assemblies_t * ref_assemblies)
            : __bctx(bctx), __compiler(compiler), __context(context), __csolution(csolution)
            , __ref_assemblies(ref_assemblies)
        { }

        // Load assembly.
        virtual assembly_t * load_assembly(const mname_t * package_name,
                                           const mname_t * assembly_name) override
        {
            _A(assembly_name != nullptr);

            __assembly_key_t key(to_sid(package_name), to_sid(assembly_name));
            assembly_t * assembly = al::map_get(__assemblies, key,
                [this, package_name, assembly_name] {
                    return __load_assembly(package_name, assembly_name);
                }
            );

            if (assembly == nullptr)
                throw _E(compile_error_code_t::assembly_not_found);

            return assembly;
        }

    private:
        __building_context_t & __bctx;
        compiler_t           * __compiler;
        compile_context_t    & __context;
        ast_solution_t       * __csolution;
        ref_assemblies_t     * __ref_assemblies;

        typedef sid_t __package_sid_t, __assembly_sid_t;
        typedef std::tuple<__package_sid_t, __assembly_sid_t> __assembly_key_t;
        std::map<__assembly_key_t, __assembly_t *> __assemblies;

        xpool_t & __xpool() { return __context.global_context.xpool; }

        // Loads assembly.
        __assembly_t * __load_assembly(const mname_t * package_name, const mname_t * assembly_name)
        {
            if (package_name == nullptr)
                return __load_assembly(assembly_name);

            return __load_assembly_from_package(package_name, assembly_name);
        }

        // Loads assembly.
        __assembly_t * __load_assembly(const mname_t * assembly_name)
        {
            assembly_t * assembly = __bctx.assemblies->get(assembly_name);
            if (assembly != nullptr)
                return (__assembly_t *)assembly;

            ast_project_t * cproject = __csolution->get_project(assembly_name);
            if (cproject != nullptr)
                return __build_project(cproject);

            return __load_assembly_from_package(nullptr, assembly_name);
        }

        // Loads assembly from package.
        __assembly_t * __load_assembly_from_package(const mname_t * package_name,
                                                    const mname_t * assembly_name)
        {
            __assembly_t * assembly = __bctx.get_ref_assembly(package_name, assembly_name);
            if (assembly != nullptr)
                return assembly;

            if (__ref_assemblies == nullptr)
                return nullptr;

            ref_assembly_t * ref_assembly = __ref_assemblies->get_ref_assembly(
                package_name? (string_t)*package_name : empty_str,
                assembly_name? (string_t)*assembly_name : empty_str
            );

            if (ref_assembly == nullptr)
                return nullptr;

            try
            {
                assembly = __context.new_obj<__assembly_t>(assembly_name);
                assembly->load(*ref_assembly, this);
                doc_set_assembly_path(assembly, ref_assembly->file_path());
            }
            catch (error_t & e)
            {
                // TODO:
                throw;
            }

            ref_assembly->completed();
            return assembly;
        }

        // Builds project.
        __assembly_t * __build_project(ast_project_t * cproject)
        {
            return __compiler->__compile_project(__bctx, __context, cproject, this);
        }
    };

    ////////// ////////// ////////// ////////// //////////
    // console_logger_t

    // The settings of the diagnostics.
    diagnostics_settings_t & diagnostics_settings()
    {
        static diagnostics_settings_t settings;
        return settings;
    }

    namespace
    {
        // The ANSI sequence of a color.
        const char_t * __ansi_of(lib::console_color_t color)
        {
            switch (color)
            {
                case lib::console_color_t::light_red:       return _T("\033[01;31m");
                case lib::console_color_t::yellow:          return _T("\033[01;33m");
                case lib::console_color_t::light_green:     return _T("\033[01;32m");
                default:                                    return _T("\033[22;37m");
            }
        }

        // The text as a JSON string (with the quotes).
        string_t __json_string(const string_t & text)
        {
            string_t result = _T("\"");

            for (char_t c : text)
            {
                switch (c)
                {
                    case _T('"'):   result += _T("\\\""); break;
                    case _T('\\'):  result += _T("\\\\"); break;
                    case _T('\n'):  result += _T("\\n"); break;
                    case _T('\r'):  result += _T("\\r"); break;
                    case _T('\t'):  result += _T("\\t"); break;

                    default:
                        if ((unsigned)c < 0x20)
                        {
                            char_t buffer[8];
                            std::swprintf(buffer, 8, L"\\u%04x", (unsigned)c);
                            result += buffer;
                        }
                        else
                        {
                            result += c;
                        }
                        break;
                }
            }

            return result + _T("\"");
        }
    }

    // The buffer that this thread keeps the diagnostics in (null: they are written).
    static thread_local diagnostics_buffer_t * __diagnostics_buffer = nullptr;

    // Writes what was kept to the output of the diagnostics.
    void diagnostics_buffer_t::flush()
    {
        std::wstring kept = text.str();
        text.str(std::wstring());

        if (!kept.empty())
        {
            std::wostream & out = diagnostics_settings().to_stderr? std::wcerr : std::wcout;
            out << kept;
            out.flush();
        }
    }

    // Writes text to the diagnostics.
    void diagnostics_write(const std::wstring & text)
    {
        if (text.empty())
            return;

        if (__diagnostics_buffer != nullptr)
        {
            __diagnostics_buffer->text << text;
            return;
        }

        std::wostream & out = diagnostics_settings().to_stderr? std::wcerr : std::wcout;
        out << text;
        out.flush();
    }

    // Opens a capture on this thread.
    diagnostics_capture_t::diagnostics_capture_t(diagnostics_buffer_t & buffer)
        : __previous(__diagnostics_buffer)
    {
        __diagnostics_buffer = &buffer;
    }

    // Closes the capture.
    diagnostics_capture_t::~diagnostics_capture_t()
    {
        __diagnostics_buffer = __previous;
    }

    void console_logger_t::log(code_element_t * element, log_level_t level,
                            const string_t & name, int code, const string_t & message)
    {
        diagnostics_settings_t & settings = diagnostics_settings();
        std::wostream & out = __diagnostics_buffer != nullptr? (std::wostream &)__diagnostics_buffer->text
                                : settings.to_stderr? std::wcerr : std::wcout;

        __color_t color = __get_console_color(level, name);

        string_t msg, file_path;
        size_t line = 0, column = 0;
        const code_unit_t * cu;
        code_unit_t resolved_unit;

        if (element != nullptr && (cu = element->get_code_unit()) != nullptr)
        {
            // A file that has parts made by languages: the place is told in the text that the user wrote.
            if (cu->file != nullptr)
            {
                resolved_unit = cu->file->resolve(*cu);
                cu = &resolved_unit;
            }

            const code_file_t * file = cu->file;

            if ((file = cu->file) != nullptr)
            {
                codepos_helper_t h(file->get_source_code());
                codepos_t pos = h.pos_of(cu->s);

                // Avoid to report errors at the same lines.
                if (!__logged_lines.insert(pos.line).second)
                {
                    // Also output when it is info.
                    if (level >= log_level_t::warning || pos.line == __last_invisibled_line)
                    {
                        __last_invisibled_line = pos.line;
                        // return;
                    }
                }
                else
                {
                    __last_invisibled_line = __empty_line;
                }

                file_path = file->get_file_path();
                line = pos.line;
                column = pos.col;

                msg = _F(_T("\n%1%:%2%:%3%"), file->get_file_path(), pos.line, pos.col);
            }
        }

        // One JSON object a line.
        if (settings.format == diagnostics_format_t::json)
        {
            string_t code_text;
            if (level >= log_level_t::warning)
            {
                stringstream_t cs;
                cs << _T("AP");
                cs.fill('0');
                cs << std::setw(4) << code;
                code_text = cs.str();
            }

            out << _T("{\"level\":") << __json_string(sprintf(_T("%1%"), level))
                << _T(",\"code\":") << __json_string(code_text)
                << _T(",\"message\":") << __json_string(message);

            if (!file_path.empty())
                out << _T(",\"file\":") << __json_string(file_path) << _T(",\"line\":") << line << _T(",\"column\":") << column;

            out << _T("}") << std::endl;
            return;
        }

        auto set_style = [&]() { if (settings.color) out << __ansi_of(color); };
        auto reset_style = [&]() { if (settings.color) out << _T("\033[0m"); };

        if (level >= log_level_t::warning)
        {
            set_style();
            out << sprintf(_T("* %1%"), level);
            reset_style();

            // The codes of the diagnostics are the same for all the languages: AP0001.
            stringstream_t ss;
            ss << _T(" AP");

            ss.fill('0');
            ss << std::setw(4) << code << _T(": ") << message.c_str();
            ss << msg.c_str();

            out << ss.str() << std::endl;
        }
        else
        {
            set_style();
            out << message << std::endl;
            reset_style();
        }
    }

    console_logger_t::__color_t
    console_logger_t::__get_console_color(log_level_t level, const string_t & name)
    {
        switch (level)
        {
            case log_level_t::error:
                return __color_t::light_red;

            case log_level_t::warning:
                return __color_t::yellow;

            case log_level_t::info:
                #define __Cmp(_code)                                                \
                    (al::stricmp(name.c_str(), _title(log_info_type_t::_code))      \
                                                            == cmp_t::equals)

                if (__Cmp(flag))
                    return __color_t::light_green;

                return __color_t::gray;

                #undef __Cmp

            default:
                return __color_t::gray;
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // Creates an assembly output stream.
    xostream_t * file_assembly_writer_t::new_stream(
                            compile_context_t & ctx, ast_project_t * cproject)
    {
        if (cproject->name == nullptr)
            throw _EC(unexpected, _T("project name empty"));

        string_t name = (string_t)*cproject->name;
        string_t path = lib::path_combine(__directory, name);
        path = lib::path_add_extension(path, JC_ASSEMBLY_EXT);

        file_xostream_t * fs = ctx.new_obj<file_xostream_t>();
        typedef std::ios_base __i;

        fs->open(path, __i::out | __i::trunc | __i::binary);
        cproject->assembly_path = path;

        return fs;
    }   

    ////////// ////////// ////////// ////////// //////////

    // Creates an assembly output stream for a project.
    xostream_t * compile_context_t::create_output_stream(ast_project_t * project)
    {
        if (__writer == nullptr)
            return nullptr;

        return __writer->new_stream(*this, project);
    }

    // An empty assembly output stream.
    class __empty_xostream_t : public xostream_t
    {
    public:
        virtual void write(const byte_t * buffer, size_t size) override { }
        virtual void completed() override { }
    } __empty_xostream;

    ////////// ////////// ////////// ////////// //////////

    // Converts name to a mname.
    const mname_t * __to_mname(global_context_t & gctx, const string_t & name)
    {
        return mname_t::parse(
            to_mname_operate_context(), name
        );
    }

    // Whether the syntax of the code of a file can be read by a thread with other threads: the languages of the file are those of the compiler (cs, c,
    // lq, lm), that have nothing that the threads share and write. The languages that are written in April run code of April, that is for one thread.
    static bool __read_in_parallel(global_context_t & global_context, code_t * code)
    {
        std::vector<lang_id_t> native;
        for (const char_t * name : { _T("cs"), _T("c"), _T("lq"), _T("lm") })
        {
            lang_id_t id = global_context.lang_factory->get_lang_id(name);
            if (id != unknown_lang_id)
                native.push_back(id);
        }

        auto is_native = [&](lang_id_t id) {
            return std::find(native.begin(), native.end(), id) != native.end();
        };

        // The languages of the file.
        if (const std::vector<lang_id_t> * members = global_context.merged_members_of(code->lang))
        {
            for (lang_id_t member : *members)
            {
                if (!is_native(member))
                    return false;
            }
        }
        else if (!is_native(code->lang))
        {
            return false;
        }

        const char_t * text = code->code.c_str();
        size_t length = code->code.length();

        for (size_t p = 0; p + 1 < length; p++)
        {
            // The code of other languages in the code of the file: <%lq ... %>.
            if (text[p] == _T('<') && text[p + 1] == _T('%'))
            {
                size_t begin = p + 2, end = begin;
                while (end < length && !al::is_whitespace(text[end]))
                    end++;

                string_t name(text + begin, end - begin);
                lang_id_t id = name.empty()? unknown_lang_id : global_context.lang_factory->get_lang_id(name);

                // A name that is not a language is an error that is told when the code is cut, by the code of the compiler.
                if (id != unknown_lang_id && !is_native(id))
                    return false;

                p = end;
            }

            // `using lang xx = Full.Name;` gives the language a name that the file chooses: it can be one of April.
            else if (text[p] == _T('u') && length - p > 11 && std::char_traits<char_t>::compare(text + p, _T("using lang"), 10) == 0
                        && al::is_whitespace(text[p + 10]))
            {
                return false;
            }
        }

        return true;
    }

    // Builds the ast nodes of the files. Each file has a context of its own (its heap, its logs, its error count): the contexts are merged in
    // the order of the files, so what is told and what is made are the same whatever number of threads works. Many files, and much code, are
    // built by many threads (parallel_jobs).
    void compiler_t::__build_files(compile_context_t & context, const std::vector<file_t *> & files,
                                                                    std::vector<ast_node_t *> & roots)
    {
        size_t count = files.size();
        roots.assign(count, nullptr);

        std::vector<compile_context_t *> children(count);
        for (size_t k = 0; k < count; k++)
        {
            _A(files[k]->code != nullptr);
            children[k] = context.new_child();
        }

        // The files that are read by threads, the largest first.
        std::vector<size_t> parallel;
        size_t jobs = parallel_jobs(), total = 0;

        for (size_t k = 0; k < count; k++)
            total += files[k]->code->code.length();

        if (jobs > 1 && count > 1 && total >= 32 * 1024)
        {
            for (size_t k = 0; k < count; k++)
            {
                if (__read_in_parallel(__global_context, files[k]->code))
                    parallel.push_back(k);
            }

            std::stable_sort(parallel.begin(), parallel.end(), [&](size_t a, size_t b) {
                return files[a]->code->code.length() > files[b]->code->code.length();
            });
        }

        // Few files: one after the other, what is told is written when it happens.
        if (parallel.size() < 2)
        {
            for (size_t k = 0; k < count; k++)
            {
                roots[k] = files[k]->code->build_ast(*children[k]);
                context.merge_child(children[k]);
            }

            return;
        }

        std::vector<diagnostics_buffer_t> buffers(count);
        std::vector<std::exception_ptr> errors(count);

        auto build = [&](size_t k) {
            diagnostics_capture_t capture(buffers[k]);

            try
            {
                roots[k] = files[k]->code->build_ast(*children[k]);
            }
            catch (...)
            {
                errors[k] = std::current_exception();
            }
        };

        {
            phase_scope_t scope("    syntax of the files, in parallel");

            struct __concurrent_t
            {
                __concurrent_t() { al::set_concurrent_mode(true); }
                ~__concurrent_t() { al::set_concurrent_mode(false); }
            } concurrent;

            parallel_for(parallel.size(), jobs, [&](size_t index) { build(parallel[index]); });
        }

        // The other files, by this thread.
        {
            phase_scope_t scope("    syntax of the other files");

            std::vector<bool> done(count, false);
            for (size_t k : parallel)
                done[k] = true;

            for (size_t k = 0; k < count; k++)
            {
                if (!done[k])
                    build(k);
            }
        }

        for (size_t k = 0; k < count; k++)
        {
            buffers[k].flush();
            context.merge_child(children[k]);

            if (errors[k])
                std::rethrow_exception(errors[k]);
        }
    }

    // Builds ast nodes.
    ast_solution_t * compiler_t::build_ast(compile_context_t & context, solution_t * solution)
    {
        _A(solution != nullptr);

        ast_solution_t * csolution = context.new_obj<ast_solution_t>(
            __to_mname(__global_context, solution->name)
        );

        __code_relation_map[csolution] = solution;

        // The files of all the projects: their ast nodes are built together.
        std::vector<file_t *> files;
        for (project_t * project : solution->projects())
        {
            for (file_t * file : project->files())
                files.push_back(file);
        }

        std::vector<ast_node_t *> roots;
        __build_files(context, files, roots);

        size_t first = 0;
        for (project_t * project : solution->projects())
        {
            ast_project_t * cproject = __build_project(context, project, roots, first);
            first += project->files().size();

            __code_relation_map[cproject] = project;
            csolution->add_project(cproject);
        }

        return csolution;
    }

    // Builds project.
    ast_project_t * compiler_t::__build_project(compile_context_t & context, project_t * project,
                                                    const std::vector<ast_node_t *> & roots, size_t first)
    {
        ast_project_t * cproject = context.new_obj<ast_project_t>(
            __to_mname(__global_context, project->name)
        );

        size_t index = first;
        for (file_t * file : project->files())
        {
            ast_file_t * cfile = context.new_obj<ast_file_t>(
                __to_mname(__global_context, file->name), roots[index++]
            );

            cproject->add_file(cfile);
            __code_relation_map[cfile] = file;
        }

        for (const project_t::resource_t & resource : project->resources)
            cproject->resources.push_back(std::make_pair(resource.name, resource.path));

        cproject->doc_mode = project->doc_mode;
        cproject->doc_files = project->doc_files;
        cproject->debug_mode = project->debug_mode;

        return cproject;
    }

    // Compiles a solution.
    static project_progress_t __project_progress;
    static std::atomic<size_t> __projects_done(0), __projects_total(0);

    void set_project_progress(project_progress_t progress)
    {
        __project_progress = std::move(progress);
    }

    compiler_result_t compiler_t::compile(compile_context_t & context, ast_solution_t * csolution,
                                                        ref_assemblies_t * ref_assemblies)
    {
        _A(csolution != nullptr);

        size_t project_count = 0;
        for (ast_project_t * cproject : *csolution)
        {
            (void)cproject;
            project_count++;
        }

        __projects_done = 0;
        __projects_total = project_count;

        // The analysis of the null states of the references.
        core::nullable_analyzer = &core::analyze_nullable;
        core::flow_analyzer = &core::analyze_flow;

        assemblies_t * assemblies = context.new_obj<assemblies_t>();

        __building_context_t bctx(assemblies);
        __assembly_loader_t assembly_loader(bctx, this, context, csolution, ref_assemblies);

        for (ast_project_t * cproject : *csolution)
        {
            if (!bctx.is_compiling(cproject->name) && !bctx.is_compiled(cproject->name))
            {
                assembly_t * assembly = __compile_project(bctx, context, cproject, &assembly_loader);
            }
        }

        return compiler_result_t(assemblies, context.error_count());
    }

    // Compiles solution.
    compiler_result_t compiler_t::compile(memory_t * memory, solution_t * solution,
                                                        const string_t & output_path)
    {
        file_assembly_writer_t * writer = memory_t::new_obj<file_assembly_writer_t>(
            memory, output_path
        );

        return compile(memory, solution, writer);
    }

    // Calls the static constructors of all types at the beginning of the entry point.
    static void __call_static_constructors(compile_context_t & context, assembly_t * assembly)
    {
        method_t * entry_point = assembly->entry_point;
        if (entry_point == nullptr || entry_point->body == nullptr)
            return;

        statements_t calls;
        assembly->types.each_general_types([&](general_type_t * type) {

            if (type->params != nullptr && type->params->size() > 0)   // generic template
                return;

            for (method_t * method : type->methods)
            {
                if (method->trait != method_trait_t::static_constructor)
                    continue;

                calls.push_back(context.new_obj<expression_statement_t>(
                    context.new_obj<system_expression_t<function_expression_t>>(method, nullptr)
                ));
            }
        });

        if (calls.size() > 0)
            entry_point->body->push_front(calls);
    }

    // Compiles project.
    compiler_t::__assembly_t * compiler_t::__compile_project(__building_context_t & bctx,
        compile_context_t & context, ast_project_t * cproject, assembly_loader_t * assembly_loader)
    {
        if (!bctx.begin_compile(cproject))
            throw _E(compile_error_code_t::assembly_circular_reference);

        __assembly_t * assembly = context.new_obj<__assembly_t>(cproject->name);

        multipy_logger_t logger(context);
        ast_walk_context_t walk_context(*assembly, assembly_loader, logger);

        std::vector<ast_node_t *> nodes;
        for (ast_file_t * cfile : *cproject)
        {
            ast_node_t * root = cfile->root;
            _A(root != nullptr);

            nodes.push_back(root);
        }

        // The code that has syntax errors is not analyzed: the errors of its meaning would be
        // those of the code that was repaired.
        // (The code with syntax errors is analyzed too, with what was repaired: its names and types are known to the editors, and what it says that is wrong on the
        // lines of the syntax errors is not told.)
        if (context.error_count() != context.recovered_error_count())
            context.begin_after_syntax_errors();

        // The documents of the project are those of its comments (the ones of the project before are not).
        doc_clear();
        doc_begin_project(cproject->doc_mode, cproject->doc_files);
        debug_begin_project(cproject->debug_mode);

        {
            phase_scope_t scope("  walk (types, members, bodies)");

            // The parts of the partial types have one type.
            merge_partial_types(nodes, logger);

            // A program without a method that has EntryPoint: its Main has it (without Main it is a package).
            mark_default_entry_point(nodes);

            ast_walk<__module_ast_node_t>(walk_context, nodes);
            symbol_query_run_deferred();
        }

        if (context.error_count() == 0)
        {
            __call_static_constructors(context, assembly);

            // The fields that cannot be null of the types that have no constructor.
            if (nullable_directive_seen)
                analyze_nullable_constructors(assembly, logger);

            // The documents (the comments `///`): a resource of the assembly, or a file next to it, as the mode of the build says.
            doc_embed(assembly);
            for (const auto & problem : doc_take_problems())
                { if (problem.first) xlogger_t(logger).logf(nullptr, __c_t::doc_translation_unused, problem.second); else xlogger_t(logger).logf(nullptr, __c_t::doc_file_unreadable, problem.second); }

            // The files that are embedded in the assembly.
            for (const auto & resource : cproject->resources)
            {
                assembly_resource_t item;
                item.name = resource.first;

                try
                {
                    auto bytes = lib::read_all_bytes(lib::path_t(resource.second));
                    item.data.assign(bytes.begin(), bytes.end());
                }
                catch (...)
                {
                    context.log(__l_t::error, __c_t::resource_file_unreadable, resource.second);
                    continue;
                }

                assembly->resources.push_back(std::move(item));
            }

            xostream_t * stream = nullptr;
            if (assembly->name == nullptr || assembly->name->sid == sid_t::null)
                context.log(__l_t::warning, __c_t::no_assembly_name);
            else
                stream = context.create_output_stream(cproject);

            if (stream == nullptr)
                stream = &__empty_xostream;

            {
                phase_scope_t scope("  write (xil, assembly)");
                assembly->write(*stream, logger, __get_controller());
                stream->completed();
            }

            // (The path of the assembly is known when its stream is made.)
            doc_write_files(assembly, cproject->assembly_path);
            debug_write_file(assembly, cproject->assembly_path);
        }

        bctx.end_compile(assembly);

        if (__project_progress)
            __project_progress(cproject->name == nullptr? string_t() : (string_t)*cproject->name, ++__projects_done, __projects_total);

        project_t * project = (project_t *)__code_relation_map[cproject];
        _A(project != nullptr);

        project->assembly      = assembly;
        project->assembly_path = cproject->assembly_path;

        return assembly;
    }

    // Compiles solution.
    compiler_result_t compiler_t::compile(memory_t * memory, solution_t * solution,
                                                    assembly_writer_t * writer)
    {
        _A(solution != nullptr);

        compile_context_t * context = new_compile_context(memory, writer);
        ast_solution_t * csolution;

        {
            phase_scope_t scope("  tokens, syntax, ast nodes");
            csolution = build_ast(*context, solution);
        }

        return compile(*context, csolution, &solution->ref_assemblies);
    }

    // Creates a new compile context.
    compile_context_t * compiler_t::new_compile_context(memory_t * memory,
                                                    assembly_writer_t * writer)
    {
        return memory_t::new_obj<compile_context_t>(memory, __global_context, writer);
    }

    // Returns method compile controller.
    method_compile_controller_t * compiler_t::__get_controller()
    {
        if (controller != nullptr)
            return controller;

        return default_controller();
    }

    ////////// ////////// ////////// ////////// //////////
    // Compile log
    
    // Compile log codes.
    X_ENUM_INFO(compile_log_code_t)

        // A syntax error that nothing tells more.
        X_D(syntax_error, _T("syntax error"))

        // A token that cannot be there.
        X_D(unexpected_token, _T("unexpected token \"%1%\""))

        // An element that is missing.
        X_D(expected_element, _T("expected %1%"))

        // The code ends before a block, a statement or a call is complete.
        X_D(unexpected_end_of_file, _T("unexpected end of file"))

        // Two ways to match the code, nothing tells apart.
        X_D(ambiguous_syntax, _T("ambiguous syntax: %1%"))

        // A token that cannot be there, and what is expected.
        X_D(unexpected_token_expected, _T("unexpected token \"%1%\", expected %2%"))

        // The code can be read in more ways that the grammar accepts.
        X_D(ambiguous_reading, _T("the code can be read in more ways: %1%"))
        X_D(ambiguous_language, _T("this code is read as the code of %1%, the code of %2% can read it too: the language that is first in the file is taken"))

        // The code has the keyword of a language that the file does not say.
        X_D(missing_using_language, _T("\"%1%\" is read by %2%: add %3%"))

        // A multiline comment has no end.
        X_D(unterminated_comment, _T("unterminated comment, \"*/\" is expected"))

        // A string literal is wrong.
        X_D(string_literal_error, _T("%1%"))

        // A character literal is wrong.
        X_D(char_literal_error, _T("%1%"))

        // A numeric literal is wrong.
        X_D(numeric_literal_error, _T("invalid numeric literal"))

        // A numeric literal does not fit its type.
        X_D(numeric_literal_overflow, _T("the numeric literal is too large"))

        // The language of an embedded code is not known.
        X_D(unknown_embedded_language, _T("unknown embedded language \"%1%\""))

        // The code of an embedded language is missing.
        X_D(embedded_code_missing, _T("the code of \"%1%\" is expected"))

        // The end flag of an embedded code is missing.
        X_D(embedded_end_missing, _T("end flag \"%%>\" missing, \"<%%%1%\" is not closed"))

        // The directive using lang is wrong.
        X_D(using_lang_error, _T("using lang: %1%"))

        // The code of an embedded language cannot be translated.
        X_D(embedded_translate_error, _T("%1%"))
        X_D(dialect_error, _T("%1%"))
        X_D(embedded_translate_info, _T("%1%"))
        X_D(embedded_translate_warning, _T("%1%"))

        // Writes assembly error.
        X_D(write_assembly_error, _T("failed to write assembly %1%: %2%"))

        // No assembly name.
        X_D(no_assembly_name, _T("failed to write assembly: the assembly has no name"))

        // A method cannot be compiled.
        X_D(method_compile_failed, _T("the method \"%1%\" cannot be compiled: %2%"))

        // A file of the resources cannot be read.
        X_D(resource_file_unreadable, _T("the resource file \"%1%\" cannot be read"))

        // A file of the translated documents cannot be read.
        X_D(doc_file_unreadable, _T("the document file \"%1%\" cannot be read"))

        // A translated document is for a declaration that the code does not have.
        X_D(doc_translation_unused, _T("the translated document \"%1%\" is for a declaration that does not exist"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Creates a language with specified arguments.
    lang_t * simple_lang_factory_t::create_lang(memory_t * memory, const lang_create_args_t & args)
    {
        _A(memory != nullptr);

        if (args.lang_id == unknown_lang_id)
            throw _E(compile_error_code_t::unknown_lang);

        auto creator_it = __creators.find(args.lang_id);
        if (creator_it == __creators.end())
        {
            throw _E(compile_error_code_t::unknown_lang, 
                sprintf(_T("unknown language \"%1%\""), get_lang_name(args.lang_id))
            );
        }

        lang_creator_t * creator = creator_it->second;
        lang_t * lang = creator->create(memory, args);

        _A(lang != nullptr);
        return lang;
    }

    // Registes a language with name and creator.
    lang_id_t simple_lang_factory_t::register_lang(const char_t * name, lang_creator_t * creator)
    {
        _A(!al::is_empty(name));
        _A(creator != nullptr);

        _L(__lock);

        if (__packages.count(name) != 0)
            throw _E(compile_error_code_t::unknown_lang, sprintf(_T("language name \"%1%\" is the name of a package of languages"), name));

        string_t folded = fold_case(string_t(name));
        auto folded_it = __folded_names.find(folded);
        if (folded_it != __folded_names.end())
            throw _E(compile_error_code_t::unknown_lang, sprintf(_T("language name \"%1%\" is used twice (the names of the languages are not sensitive to the case: give one of them a name with `Imports Language x = Full.Name`)"), name));

        lang_id_t lang_id = __next_lang_id();
        __creators[lang_id] = creator;
        __id_name_map[lang_id] = name;
        __name_id_map[name] = lang_id;
        __folded_names[folded] = lang_id;

        return lang_id;
    }

    // Gives an id and a name to the language of a file that has many languages: the name is not one that a code can use (it is not found by
    // get_lang_id), the language is made by the global context.
    lang_id_t simple_lang_factory_t::register_merged_lang(const string_t & name)
    {
        _L(__lock);

        lang_id_t lang_id = __next_lang_id();
        __id_name_map[lang_id] = name;

        return lang_id;
    }

    // Gives another name to a language.
    void simple_lang_factory_t::add_lang_alias(lang_id_t lang_id, const char_t * alias, bool full_name)
    {
        _A(lang_id != unknown_lang_id);
        _A(!al::is_empty(alias));

        _L(__lock);

        if (__packages.count(alias) != 0)
            throw _E(compile_error_code_t::unknown_lang, sprintf(_T("language name \"%1%\" is the name of a package of languages"), alias));

        // A name belongs to one language.
        auto it = __name_id_map.find(alias);
        if (it != __name_id_map.end() && it->second != lang_id)
            throw _E(compile_error_code_t::unknown_lang, sprintf(_T("language name \"%1%\" is used twice"), alias));

        if (!full_name)
        {
            string_t folded = fold_case(string_t(alias));
            auto folded_it = __folded_names.find(folded);
            if (folded_it != __folded_names.end() && folded_it->second != lang_id)
                throw _E(compile_error_code_t::unknown_lang, sprintf(_T("language name \"%1%\" is used twice (the names of the languages are not sensitive to the case: give one of them a name with `Imports Language x = Full.Name`)"), alias));

            __folded_names[folded] = lang_id;
        }

        __name_id_map[alias] = lang_id;

        if (full_name)
            __full_names.insert(alias);
    }

    // Registers a package of languages.
    void simple_lang_factory_t::add_lang_package(const char_t * name, const std::vector<string_t> & members)
    {
        _A(!al::is_empty(name));

        _L(__lock);

        // The names of the languages and of the packages are one set of names.
        if (__name_id_map.count(name) != 0 || __packages.count(name) != 0)
            throw _E(compile_error_code_t::unknown_lang, sprintf(_T("the name \"%1%\" of a package of languages is used twice"), name));

        __packages[name] = members;
    }

    // Returns the members of a package of languages.
    const std::vector<string_t> * simple_lang_factory_t::get_lang_package(const string_t & name)
    {
        _L(__lock);

        auto it = __packages.find(name);
        if (it != __packages.end())
            return &it->second;

        // (The name of a package is not sensitive to the case, as the names of the languages.)
        string_t folded = fold_case(name);
        for (auto & package : __packages)
        {
            if (fold_case(package.first) == folded)
                return &package.second;
        }

        return nullptr;
    }

    // Says that a language was given by a library.
    void simple_lang_factory_t::set_lang_from_assembly(lang_id_t lang_id, bool has_entries)
    {
        _L(__lock);
        __from_assembly[lang_id] = has_entries;
    }

    // The languages that are registered (not the ones that a file makes of many), with their names.
    std::vector<lang_catalog_item_t> simple_lang_factory_t::get_lang_catalog()
    {
        _L(__lock);

        std::vector<lang_catalog_item_t> items;
        for (auto & creator : __creators)
        {
            lang_catalog_item_t item;
            item.id = creator.first;
            auto from = __from_assembly.find(item.id);
            item.from_assembly = from != __from_assembly.end();
            item.mergeable = !item.from_assembly || from->second;
            auto name_it = __id_name_map.find(item.id);
            item.name = name_it == __id_name_map.end()? string_t() : name_it->second;

            for (auto & name : __name_id_map)
            {
                if (name.second != item.id || name.first == item.name)
                    continue;

                (__full_names.count(name.first) > 0? item.full_names : item.aliases).push_back(name.first);
            }

            items.push_back(std::move(item));
        }

        return items;
    }

    std::vector<string_t> simple_lang_factory_t::get_lang_package_names()
    {
        _L(__lock);

        std::vector<string_t> names;
        for (auto & package : __packages)
            names.push_back(package.first);

        return names;
    }

    // Sets an extension of the factory (what a package gives besides its languages).
    void simple_lang_factory_t::set_extension(const string_t & name, std::shared_ptr<void> extension)
    {
        _L(__lock);

        __extensions[name] = std::move(extension);
    }

    // Returns an extension of the factory.
    void * simple_lang_factory_t::get_extension(const string_t & name)
    {
        _L(__lock);

        auto it = __extensions.find(name);
        return it == __extensions.end()? nullptr : it->second.get();
    }

    // Returns the names of a language that are not full names.
    std::vector<string_t> simple_lang_factory_t::get_lang_short_names(lang_id_t lang_id)
    {
        _L(__lock);

        std::vector<string_t> names;
        for (auto & it : __name_id_map)
        {
            if (it.second == lang_id && __full_names.count(it.first) == 0)
                names.push_back(it.first);
        }

        return names;
    }

    // Returns language id of name.
    lang_id_t simple_lang_factory_t::get_lang_id(const string_t & name)
    {
        al::concurrent_lock_t<std::mutex> lock(__lock);

        auto it = __name_id_map.find(name);
        if (it != __name_id_map.end())
            return it->second;

        // The name and the aliases are not sensitive to the case, the full name is.
        auto folded = __folded_names.find(fold_case(name));
        return folded != __folded_names.end()? folded->second : unknown_lang_id;
    }

    // Returns language name of language id.
    const string_t simple_lang_factory_t::get_lang_name(lang_id_t lang_id)
    {
        al::concurrent_lock_t<std::mutex> lock(__lock);

        auto it = __id_name_map.find(lang_id);
        return it != __id_name_map.end()? it->second : string_t(_T(""));
    }

    const detect_missing_element_result detect_missing_element_result::empty(
        analyze_element_t::empty, empty_str
    );

    ////////// ////////// ////////// ////////// //////////
    // lang_service_helper_t

    #define __RequireService(service) (require_service<lang_##service##_service_t>())

    // Token read service
    token_reader_t * lang_service_helper_t::create_token_reader(token_reader_context_t & context)
    {
        return __RequireService(token_read)->create_token_reader(context);
    }

    // Token property service, get property of token.
    const token_property_t * lang_service_helper_t::get_token_property(token_value_t value)
    {
        // The token that ends the code of an embedded language: it is not seen, it is not an operator.
        static const token_property_t code_end_property = { false, false, false };

        if (value == code_end_token_value)
            return &code_end_property;

        // The token of a character that no language reads: it is not an operator and it is seen; the syntax tells it.
        static const token_property_t unreadable_property = { false, false, false };

        if (value == unreadable_token_value)
            return &unreadable_property;

        return __RequireService(token_property)->get_token_property(value);
    }

    // Token property service, whether the token is a kind of words.
    bool lang_service_helper_t::is_token_kind(token_value_t value)
    {
        if (value == code_end_token_value || value == unreadable_token_value)
            return false;

        return __RequireService(token_property)->is_token_kind(value);
    }

    // Token property service, get string description of token.
    const string_t lang_service_helper_t::get_token_string(token_value_t value)
    {
        if (value == code_end_token_value)
            return _T("the end of the code");

        if (value == unreadable_token_value)
            return _T("an unknown character");

        return __RequireService(token_property)->get_token_string(value);
    }

    // Token property service, get string description of branch.
    const string_t lang_service_helper_t::get_branch_string(analyze_node_value_t value)
    {
        return __RequireService(token_property)->get_branch_string(value);
    }

    // Token property service, get string description of node.
    const string_t lang_service_helper_t::get_element_string(const analyze_element_t & element)
    {
        switch (element.type)
        {
            case analyze_element_type_t::token:
                return get_token_string(element.token->value);

            case analyze_element_type_t::ast_node:
                return get_branch_string(element.ast_node->value());

            default:
                return _T("?");
        }
    }

    // Operator property service
    const operator_property_t * lang_service_helper_t::get_operator_property(token_value_t value)
    {
        return __RequireService(operator_property)->get_operator_property(value);
    }

    // Expression build service
    const expression_box_property_t * lang_service_helper_t::get_expression_box_property(
                                                                        token_value_t value)
    {
        return __RequireService(expression_build)->get_expression_box_property(value);
    }

    // Building expressions.
    expression_t * lang_service_helper_t::build_expression(
        lang_expression_build_context_t & ctx, const lang_expression_build_args_t & args)
    {
        return __RequireService(expression_build)->build_expression(ctx, args);
    }

    // Statement analyze service
    const string_t lang_service_helper_t::get_analyze_pattern(global_context_t & context)
    {
        return __RequireService(statement_analyze)->get_analyze_pattern(context);
    }

    // Returns node value.
    analyze_node_value_t lang_service_helper_t::get_node_value(global_context_t & context,
                                const string_t & name, analyze_node_type_t node_type)
    {
        return __RequireService(statement_analyze)->get_node_value(context, name, node_type);
    }

    // Ast build service
    ast_node_t * lang_service_helper_t::build_ast(ast_context_t & context, 
                                                            lang_ast_build_args_t & args)
    {
        return __RequireService(ast_build)->build_ast(context, args);
    }

    // Detect which element is missing.
    detect_missing_element_result lang_service_helper_t::detect_missing_element(
                ast_context_t & ast_context, analyzer_element_reader_t & reader,
                const analyze_node_keys_t & possible_keys, const code_unit_t * cu)
    {
        return __RequireService(analyze)->detect_missing_element(ast_context,
                                             reader, possible_keys, cu);
    }

    ////////// ////////// ////////// ////////// //////////

    static string_t __to_prefix_space(const char_t * s, size_t length)
    {
        stringstream_t ss;

        for (const char_t * s_end = s + length; s < s_end; s++)
        {
            switch (*s)
            {
                case _T('\t'):
                    ss << *s;
                    break;

                default:
                    ss << _T(' ');
                    break;
            }
        }

        return ss.str();
    }

    // Returns format error line.
    string_t format_code_line(const code_unit_t * cu, string_t & out_flag_msg)
    {
        _A(cu != nullptr);

        code_unit_t resolved_unit;
        if (cu->file != nullptr)
        {
            resolved_unit = cu->file->resolve(*cu);
            cu = &resolved_unit;
        }

        const code_file_t * file = cu->file;
        string_t line;

        if (file != nullptr)
        {
            codepos_helper_t h(file->get_source_code());
            codepos_t pos = h.pos_of(cu->s);

            auto pair = cu->current_line_pos();

            // Only the first line of the code is shown, the marks stop at the end of it (without the line break and the spaces
            // at the end): when the code goes on to the next lines, the end of the code is not on this line.
            const char_t * line_end = cu->s;
            while (*line_end != _T(' ') && !al::is_lineend(*line_end))
                line_end++;

            line = string_t(pair.first, line_end);

            const char_t * mark_end = line_end;
            while (mark_end > cu->s && (mark_end[-1] == _T(' ') || mark_end[-1] == _T('	')))
                mark_end--;

            size_t mark_length = cu->s + cu->length > mark_end? (size_t)(mark_end - cu->s) : cu->length;
            if (mark_length == 0 && cu->length != 0)
                mark_length = 1;

            out_flag_msg = _F(_T("%1%%2%"), __to_prefix_space(pair.first, cu->s - pair.first),
                cu->length == 0? _T("^") : string_t(mark_length, _T('~'))
            );
        }

        return line;
    }

    // Output code description for compile.
    void output_code_description(logger_t & logger, code_element_t * ce, const code_unit_t * cu)
    {
        // An element that is not in the code (the code of a block that is empty ends before it has an element) has no place to show.
        if (ce == nullptr)
            return;

        if (cu == nullptr && (cu = ce->get_code_unit()) == nullptr)
            return;

        string_t flag_msg;
        string_t line = format_code_line(cu, flag_msg);

        xlogger_t xlogger(logger);

        if (!line.empty())
            xlogger.log_info(ce, log_info_type_t::message, line);

        if (!flag_msg.empty())
            xlogger.log_info(ce, log_info_type_t::flag, flag_msg);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

