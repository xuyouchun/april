
#include <compile.h>
#include <compile_docs.h>
#include "__analyze_utils.h"
#include <fstream>
#include <sstream>
#include <map>
#include <set>
#include <array>
#include <mutex>

// The symbol query: while the code is walked, what each name, member and call of the files means is kept (kind, type, where it is
// declared); `april check --symbols=<file>` writes it, a JSON object a line. The editors ask it for the type of a name, the place of
// its declaration and the members of a type.
namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;

        struct __place_t
        {
            string_t file;
            size_t   line = 0, col = 0, length = 0;
            bool valid() const { return line != 0; }
        };

        struct __use_t
        {
            __place_t       place;
            const void *    key = nullptr;
            string_t        kind, name, type, signature;
        };

        std::mutex                          __lock;
        bool                                __enabled = false;
        thread_local int                    __paused = 0;                // While it is not 0 this thread keeps nothing (the trials of the analysis).

        bool __on() { return __enabled && __paused == 0; }
        std::map<std::pair<string_t, size_t>, size_t> __use_index;
        std::vector<__use_t>                __uses;
        std::map<const void *, __place_t>   __defs;
        std::vector<string_t>               __lists;                // The completion lines.
        std::map<string_t, std::pair<const char_t *, bool>> __expected_best;   // The place of the line of each file in __lists, and whether it tells something.
        std::map<const code_file_t *, std::shared_ptr<codepos_helper_t>> __helpers;
        std::map<const code_file_t *, const char_t *> __helper_sources;   // The text that each helper was made for (the text of a file can be read again).

        // The place of a code unit as the user wrote it.
        __place_t __place_of(const code_unit_t * cu, size_t offset = 0, size_t length = (size_t)-1)
        {
            __place_t r;
            if (cu == nullptr || cu->file == nullptr || cu->s == nullptr)
                return r;

            code_unit_t unit = cu->file->resolve(*cu);
            const code_file_t * file = unit.file;
            if (file == nullptr || unit.s == nullptr)
                return r;

            auto & helper = __helpers[file];
            auto & helper_source = __helper_sources[file];
            if (helper == nullptr || helper_source != file->get_source_code())
            {
                helper = std::make_shared<codepos_helper_t>(file->get_source_code());
                helper_source = file->get_source_code();
            }

            codepos_t pos = helper->pos_of(unit.s + offset);
            r.file = file->get_file_path();
            r.line = pos.line;
            r.col  = pos.col;
            r.length = length == (size_t)-1? (size_t)unit.length - offset : length;
            return r;
        }

        bool __is_word(char_t c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || (unsigned)c > 127;
        }

        string_t __json(const string_t & text)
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
                        if ((unsigned)c < 0x20) result += _T(' ');
                        else result += c;
                        break;
                }
            }
            return result + _T("\"");
        }

        void __utf8(std::string & out, const string_t & text)
        {
            for (size_t i = 0; i < text.size(); i++)
            {
                uint32_t c = (uint32_t)text[i];
                if (c >= 0xD800 && c < 0xDC00 && i + 1 < text.size() && ((uint32_t)text[i + 1] & 0xFC00) == 0xDC00)
                    c = 0x10000 + ((c - 0xD800) << 10) + ((uint32_t)text[++i] - 0xDC00);

                if (c < 0x80) out += (char)c;
                else if (c < 0x800) { out += (char)(0xC0 | (c >> 6)); out += (char)(0x80 | (c & 63)); }
                else if (c < 0x10000) { out += (char)(0xE0 | (c >> 12)); out += (char)(0x80 | ((c >> 6) & 63)); out += (char)(0x80 | (c & 63)); }
                else { out += (char)(0xF0 | (c >> 18)); out += (char)(0x80 | ((c >> 12) & 63)); out += (char)(0x80 | ((c >> 6) & 63)); out += (char)(0x80 | (c & 63)); }
            }
        }

        string_t __type_text(type_t * type)
        {
            return type == nullptr? string_t() : type->to_prototype();
        }
    }

    static symbol_query_adjuster_t __adjuster;

    void symbol_query_set_adjuster(symbol_query_adjuster_t adjuster)
    {
        __adjuster = std::move(adjuster);
    }

    // What can follow the end of the code of a file (the grammar tells, where the code is not complete): the farthest place of each file is kept.
    void symbol_query_expected_at(const code_unit_t * end, const string_t & lang, const std::vector<std::pair<string_t, string_t>> & given)
    {
        if (!__on() || end == nullptr || end->file == nullptr)
            return;

        std::vector<std::pair<string_t, string_t>> items = given;
        if (__adjuster)
        {
            try { __adjuster(lang, items); } catch (...) { }
        }

        std::lock_guard<std::mutex> guard(__lock);
        __place_t p = __place_of(end, 0, 0);
        if (!p.valid())
            return;

        std::wostringstream line;
        line << _T("{\"kind\":\"expected\",\"lang\":") << __json(lang) << _T(",\"file\":") << __json(p.file) << _T(",\"line\":") << p.line << _T(",\"column\":") << p.col << _T(",\"items\":[");
        for (size_t k = 0; k < items.size(); k++)
            line << (k > 0? _T(",") : _T("")) << _T("{\"text\":") << __json(items[k].first) << _T(",\"kind\":") << __json(items[k].second.substr(0, items[k].second.find(_T(':'))))
                << (items[k].second.find(_T(':')) == string_t::npos? string_t() : _T(",\"as\":") + __json(items[k].second.substr(items[k].second.find(_T(':')) + 1))) << _T("}");

        line << _T("]}");

        // The farthest place of a file is kept; at the same place the first that tells something (the rules that are deeper in the code find nothing at the end).
        auto & best = __expected_best;
        const char_t * at = end->s;
        bool told = !items.empty();
        string_t head = string_t(_T("{\"kind\":\"expected\",\"lang\":")) + __json(lang) + _T(",\"file\":") + __json(p.file);
        string_t best_key = lang + _T("|") + p.file;

        auto it = best.find(best_key);
        if (it != best.end())
        {
            bool better = at > it->second.first || (at == it->second.first && told && !it->second.second);
            if (!better)
                return;

            for (string_t & old : __lists)
            {
                if (old.compare(0, head.size(), head) == 0)
                {
                    old = line.str();
                    it->second = std::make_pair(at, told);
                    return;
                }
            }
        }

        best[best_key] = std::make_pair(at, told);
        __lists.push_back(line.str());
    }

    // The languages that a file can name (<%x ... %>, `using language x`): every registered language with its names, the packages, and what the file changes:
    // the names that it gives (`using language xx = Full.Name;`) and the names that it hides for that.
    void symbol_query_languages(const string_t & file, lang_factory_t * factory, const lang_scope_t & scope)
    {
        if (!__on() || factory == nullptr)
            return;

        auto list = [](const std::vector<string_t> & names) {
            string_t text = _T("[");
            for (size_t k = 0; k < names.size(); k++)
                text += (k > 0? _T(",") : _T("")) + __json(names[k]);
            return text + _T("]");
        };

        std::wostringstream line;
        line << _T("{\"kind\":\"languages\",\"file\":") << __json(file) << _T(",\"items\":[");

        std::vector<lang_catalog_item_t> items = factory->get_lang_catalog();
        for (size_t k = 0; k < items.size(); k++)
            line << (k > 0? _T(",") : _T("")) << _T("{\"name\":") << __json(items[k].name) << _T(",\"aliases\":") << list(items[k].aliases)
                 << _T(",\"full\":") << list(items[k].full_names) << _T("}");

        line << _T("],\"packages\":") << list(factory->get_lang_package_names()) << _T(",\"given\":[");

        bool first = true;
        for (auto & given : scope.aliases)
        {
            line << (first? _T("") : _T(",")) << _T("{\"name\":") << __json(given.first) << _T(",\"language\":") << __json(factory->get_lang_name(given.second)) << _T("}");
            first = false;
        }

        line << _T("],\"hidden\":") << list(std::vector<string_t>(scope.hidden.begin(), scope.hidden.end())) << _T("}");

        std::lock_guard<std::mutex> guard(__lock);
        __lists.push_back(line.str());
    }

    static std::map<string_t, std::set<std::array<size_t, 3>>> __keywords;      // by file: the line, the column and the length of each keyword
    static std::map<string_t, std::set<std::array<size_t, 3>>> __pending_keywords;  // The words that are keywords of a language that the file does not say (it is told it needs it).
    static thread_local bool __pending_mode = false;

    // What an editor can do about a mistake of a place: a few ways to write the code (the text is put before the line `insert_line`).
    struct __fix_t
    {
        size_t line, column, length;
        std::vector<std::pair<string_t, string_t>> options;     // The title and the text.
        size_t insert_line;
    };

    static std::map<string_t, std::vector<__fix_t>> __fixes;
    static std::map<string_t, std::vector<string_t>> __type_docs;    // by file: the documents of the types that the next line of the types tells
    static std::map<string_t, string_t> __types;      // by file: the line of the types that its code can name (told for the files that are completed)
    static std::map<std::pair<string_t, size_t>, size_t> __fix_starts;   // The first column of a fix of each line: what follows it is read as the language that is missing reads it.

    // The place of a code unit as the user wrote it: the file and the line.
    bool compile_place_of(const code_unit_t * cu, string_t & file, size_t & line)
    {
        std::lock_guard<std::mutex> guard(__lock);
        __place_t place = __place_of(cu);
        if (!place.valid())
            return false;

        file = place.file;
        line = place.line;
        return true;
    }

    // Keeps a word that the grammar took as a keyword.
    void symbol_query_keyword(const code_unit_t * cu)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__on())
            return;

        __place_t place = __place_of(cu);
        if (!place.valid())
            return;

        // The words that the languages of the file did not read as keywords: they are the ones of the language that is missing.
        if (__pending_mode)
        {
            // The words of a line that is fixed, from the place of the fix: the languages of the file read them as they could (the names), the language that is missing reads them as keywords.
            auto start = __fix_starts.find(std::make_pair(place.file, place.line));
            bool after_fix = start != __fix_starts.end() && place.col >= start->second;
            auto known = __keywords.find(place.file);
            if (known != __keywords.end() && known->second.count({ place.line, place.col, place.length }) != 0)
            {
                if (!after_fix)
                    return;

                known->second.erase({ place.line, place.col, place.length });
            }

            __pending_keywords[place.file].insert({ place.line, place.col, place.length });
            return;
        }

        __keywords[place.file].insert({ place.line, place.col, place.length });
    }

    static std::vector<std::function<void ()>> __deferred;

    // Something that is told when the project has been walked (what it needs is known then).
    void symbol_query_defer(std::function<void ()> action)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (__on())
            __deferred.push_back(std::move(action));
    }

    // Tells what was deferred.
    void symbol_query_run_deferred()
    {
        std::vector<std::function<void ()>> actions;
        {
            std::lock_guard<std::mutex> guard(__lock);
            actions.swap(__deferred);
        }

        for (auto & action : actions)
        {
            try { action(); } catch (...) { }
        }
    }

    // Whether the types that the code of the file can name are wanted: the file has a place that is completed.
    bool symbol_query_wants_types(const code_unit_t * cu)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__on())
            return false;

        __place_t place = __place_of(cu, 0, 0);
        if (!place.valid() || __types.count(place.file) != 0)
            return false;

        string_t suffix = string_t(_T("|")) + place.file;
        for (const auto & entry : __expected_best)
        {
            if (entry.first.size() >= suffix.size() && entry.first.compare(entry.first.size() - suffix.size(), suffix.size(), suffix) == 0)
                return true;
        }

        return false;
    }

    // The types that the code of the file can name: the name, the namespace, the kind (c class, s struct, i interface, e enum) and the count of the generic params.
    void symbol_query_types(const code_unit_t * cu, const std::vector<std::tuple<string_t, string_t, char_t, int>> & types, const std::vector<string_t> & used)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__on())
            return;

        __place_t place = __place_of(cu, 0, 0);
        if (!place.valid())
            return;

        std::vector<string_t> type_docs;
        auto pending = __type_docs.find(place.file);
        if (pending != __type_docs.end())
        {
            type_docs = std::move(pending->second);
            __type_docs.erase(pending);
        }

        std::wostringstream line;
        line << _T("{\"kind\":\"types\",\"file\":") << __json(place.file) << _T(",\"items\":[");
        for (size_t k = 0; k < types.size(); k++)
        {
            line << (k > 0? _T(",") : _T("")) << _T("[") << __json(std::get<0>(types[k])) << _T(",") << __json(std::get<1>(types[k])) << _T(",")
                 << __json(string_t(1, std::get<2>(types[k]))) << _T(",") << std::get<3>(types[k])
                 << (k < type_docs.size() && !type_docs[k].empty()? _T(",") + type_docs[k] : string_t()) << _T("]");
        }

        line << _T("],\"used\":[");
        for (size_t k = 0; k < used.size(); k++)
            line << (k > 0? _T(",") : _T("")) << __json(used[k]);

        line << _T("]}");
        __types[place.file] = line.str();
    }

    void symbol_query_type_docs(const code_unit_t * cu, const std::vector<string_t> & docs)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__on())
            return;

        __place_t place = __place_of(cu, 0, 0);
        if (place.valid())
            __type_docs[place.file] = docs;
    }

    // From here the keywords that are told are the ones that the languages of the file did not tell (until it is false again).
    void symbol_query_pending_keywords(bool on)
    {
        __pending_mode = on;
    }

    // A place where the code can be fixed: the options are the title and the text that is put before the line.
    void symbol_query_fix(const code_unit_t * cu, const std::vector<std::pair<string_t, string_t>> & options, size_t insert_line)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__on())
            return;

        __place_t place = __place_of(cu);
        if (!place.valid())
            return;

        __fixes[place.file].push_back(__fix_t { place.line, place.col, place.length, options, insert_line });

        auto & start = __fix_starts[std::make_pair(place.file, place.line)];
        start = start == 0? place.col : std::min(start, place.col);
    }

    static std::set<const void *> __namespace_keys;

    bool symbol_query_wants_namespaces(const void * key)
    {
        std::lock_guard<std::mutex> guard(__lock);
        return __on() && __namespace_keys.insert(key).second;
    }

    // The namespaces that a file can name, for `using x.`: all of them, with every part of a name (System, System.Collections ...).
    void symbol_query_namespaces(const code_unit_t * cu, const std::vector<string_t> & names)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__on())
            return;

        __place_t place = __place_of(cu);
        if (place.file.empty())
            return;

        std::wostringstream line;
        line << _T("{\"kind\":\"namespaces\",\"file\":") << __json(place.file) << _T(",\"items\":[");
        for (size_t k = 0; k < names.size(); k++)
            line << (k > 0? _T(",") : _T("")) << __json(names[k]);

        line << _T("]}");
        __lists.push_back(line.str());
    }

    // Sets whether the symbols are kept.
    void symbol_query_enable(bool enabled)
    {
        std::lock_guard<std::mutex> guard(__lock);
        __enabled = enabled;
    }

    bool symbol_query_enabled() { return __on(); }

    // The analysis that is tried (and thrown away) does not tell what it finds.
    void symbol_query_pause(bool pause)
    {
        __paused += pause? 1 : -1;
    }

    bool symbol_query_paused() { return __paused > 0; }

    // Keeps where a member, a param or a local variable is declared: the name is looked for in the code of the declaration.
    void symbol_query_define(const void * key, const code_unit_t * cu, name_t name)
    {
        if (!__on() || key == nullptr || cu == nullptr || cu->s == nullptr)
            return;

        string_t text = (string_t)name;
        size_t n = text.length(), best = (size_t)-1;

        for (size_t i = 0; i + n <= (size_t)cu->length; i++)
        {
            if (std::char_traits<char_t>::compare(cu->s + i, text.c_str(), n) != 0)
                continue;
            if ((i > 0 && __is_word(cu->s[i - 1])) || (i + n < (size_t)cu->length && __is_word(cu->s[i + n])))
                continue;

            if (best == (size_t)-1)
                best = i;

            size_t j = i + n;
            while (j < (size_t)cu->length && (cu->s[j] == ' ' || cu->s[j] == '\t'))
                j++;

            char_t c = j < (size_t)cu->length? cu->s[j] : _T(';');
            if (c == '(' || c == '<' || c == '=' || c == ';' || c == '{' || c == ',' || c == ':' || c == ')' || c == '\r' || c == '\n')
            {
                best = i;
                break;
            }
        }

        std::lock_guard<std::mutex> guard(__lock);
        if (__defs.count(key) == 0)
        {
            __place_t p = __place_of(cu, best == (size_t)-1? 0 : best, n);
            if (p.valid())
                __defs[key] = p;
        }
    }

    namespace
    {
        void __add_use(const code_unit_t * cu, const void * key, const char_t * kind, name_t name, type_t * type, const string_t & signature)
        {
            if (cu == nullptr || cu->file == nullptr)
                return;

            __use_t u;
            u.place = __place_of(cu);
            if (!u.place.valid())
                return;

            u.key = key;
            u.kind = kind;
            u.name = (string_t)name;
            u.type = __type_text(type);
            u.signature = signature;

            auto id = std::make_pair(u.place.file, u.place.line * 100000 + u.place.col);
            auto it = __use_index.find(id);
            if (it != __use_index.end())
                __uses[it->second] = u;
            else
            {
                __use_index[id] = __uses.size();
                __uses.push_back(u);
            }
        }

        void __use_variable(const code_unit_t * cu, variable_t * v, name_t name)
        {
            if (v == nullptr)
                return;

            type_t * type = v->get_type();

            if (auto * f = dynamic_cast<field_variable_t *>(v))
                __add_use(cu, f->field, _T("field"), name, type, _T(""));
            else if (auto * p = dynamic_cast<property_variable_t *>(v))
                __add_use(cu, p->property, _T("property"), name, type, _T(""));
            else if (auto * e = dynamic_cast<event_variable_t *>(v))
                __add_use(cu, e->event, _T("event"), name, type, _T(""));
            else if (auto * m = dynamic_cast<method_variable_t *>(v))
                __add_use(cu, m->method, _T("method"), name, nullptr, m->method->to_prototype());
            else if (auto * pa = dynamic_cast<param_variable_t *>(v))
                __add_use(cu, pa->param, _T("param"), name, type, _T(""));
            else
                __add_use(cu, v, _T("local"), name, type, _T(""));
        }
    }

    // Keeps what an expression that was walked means.
    void symbol_query_use(expression_t * exp)
    {
        if (!__on() || exp == nullptr)
            return;

        std::lock_guard<std::mutex> guard(__lock);

        switch (exp->this_family())
        {
            case expression_family_t::name: {
                auto * n = (name_expression_t *)exp;
                if (n->expression_type == name_expression_type_t::variable)
                    __use_variable(exp->get_code_unit(), n->variable, n->name);
                else if (n->expression_type == name_expression_type_t::type && n->type != nullptr)
                    __add_use(exp->get_code_unit(), n->type, _T("type"), n->name, n->type, n->type->to_prototype());
                break;
            }

            case expression_family_t::function: {
                auto * f = (function_expression_t *)exp;
                auto * m = f->get_ftype() == function_expression_type_t::method? dynamic_cast<method_t *>(f->get_method()) : nullptr;
                const code_unit_t * cu = f->namex != nullptr? f->namex->get_code_unit() : exp->get_code_unit();
                if (m != nullptr)
                    __add_use(cu, m, _T("method"), m->name, m->get_type(), m->to_prototype());
                break;
            }

            default:
                break;
        }
    }

    // Keeps the type that a type name means: the place is the last name of it (System.Text.Encoding: Encoding).
    void symbol_query_type_use(code_element_t * element, name_t last_name, type_t * type)
    {
        if (!__on() || element == nullptr || type == nullptr)
            return;

        const code_unit_t * cu = element->get_code_unit();
        if (cu == nullptr || cu->s == nullptr)
            return;

        string_t text = (string_t)last_name;
        size_t n = text.length(), at = (size_t)-1;
        for (size_t i = 0; i + n <= (size_t)cu->length; i++)
        {
            if (std::char_traits<char_t>::compare(cu->s + i, text.c_str(), n) == 0
                    && (i == 0 || !__is_word(cu->s[i - 1])) && (i + n >= (size_t)cu->length || !__is_word(cu->s[i + n])))
                at = i;
            if (at != (size_t)-1 && (cu->s[i] == '<' ))
                break;
        }

        if (at == (size_t)-1)
            return;

        std::lock_guard<std::mutex> guard(__lock);
        code_unit_t part(cu->s + at, (int32_t)n, cu->file);
        __add_use(&part, type, _T("type"), last_name, type, type->to_prototype());
    }

    namespace
    {
        // What the documents say of a member: {"summary":..,"params":[[name,text]],"returns":..} (what is empty is not told).
        string_t __doc_json(const docs::doc_entry_t & doc)
        {
            std::wostringstream s;
            s << _T("{");
            bool first = true;
            auto field = [&](const char_t * name, const string_t & value) {
                if (value.empty())
                    return;

                s << (first? _T("") : _T(",")) << _T("\"") << name << _T("\":") << __json(value);
                first = false;
            };
            auto list = [&](const char_t * name, const std::vector<std::pair<string_t, string_t>> & items) {
                if (items.empty())
                    return;

                s << (first? _T("") : _T(",")) << _T("\"") << name << _T("\":[");
                for (size_t i = 0; i < items.size(); i++)
                    s << (i > 0? _T(",") : _T("")) << _T("[") << __json(items[i].first) << _T(",") << __json(items[i].second) << _T("]");

                s << _T("]");
                first = false;
            };

            field(_T("summary"), doc.summary);
            list(_T("params"), doc.params);
            list(_T("typeparams"), doc.typeparams);
            field(_T("returns"), doc.returns);
            field(_T("value"), doc.value);
            field(_T("remarks"), doc.remarks);
            list(_T("exceptions"), doc.exceptions);
            field(_T("example"), doc.example);
            s << _T("}");
            return s.str();
        }
    }

    string_t symbol_query_doc_json(const docs::doc_entry_t & doc)
    {
        return __doc_json(doc);
    }

    // Keeps the members that can follow a point (the editor puts the name __april_complete__ there): the members of the type and of its
    // super types, the ones that are static when the object is a type.
    void symbol_query_members(const code_unit_t * marker, type_t * type, bool is_static, type_t * from, bool scope)
    {
        if (!__on() || marker == nullptr || type == nullptr)
            return;

        std::vector<type_t *> types;
        types.push_back(type);
        type->each_super_type([&](type_t * super) { types.push_back(super); return false; });

        std::set<string_t> seen;
        std::vector<std::pair<string_t, member_t *>> entries;       // The text of an item (without its end), and the member that it is of: the documents are told later.

        for (type_t * t : types)
        {
            members_t members;
            try { t->get_all_members(members); } catch (...) { continue; }

            for (member_t * m : members)
            {
                if (m == nullptr)
                    continue;

                string_t name = (string_t)m->get_name();
                if (name.empty() || name[0] == '.' || name[0] == '<' || name.find(_T("__")) == 0 || name.find(_T("op_")) == 0
                        || name.find(_T("get_")) == 0 || name.find(_T("set_")) == 0 || name.find(_T("add_")) == 0
                        || name.find(_T("remove_")) == 0 || name.find(_T("raise_")) == 0 || name.find(_T("init_")) == 0)
                    continue;

                if (m->this_type() == member_type_t::method && m->host_type != nullptr && (string_t)m->host_type->get_name() == name)
                    continue;       // A constructor.

                access_value_t access = m->get_access_value();
                // What the code that asks can reach: inside a type, its private members too (the fields that the form language makes).
                if (from != nullptr ? !check_access(from, m) : (access == access_value_t::private_))
                    continue;

                member_type_t mt = m->this_type();
                const char_t * kind = mt == member_type_t::field? _T("field") : mt == member_type_t::method? _T("method")
                                    : mt == member_type_t::property? _T("property") : mt == member_type_t::event? _T("event")
                                    : mt == member_type_t::type? _T("type") : nullptr;
                if (kind == nullptr)
                    continue;

                bool member_static = m->is_static() || mt == member_type_t::type;
                if (!scope && member_static != is_static && mt != member_type_t::type)
                    continue;

                string_t key = string_t(kind) + _T(":") + name + _T(":") + (mt == member_type_t::method? m->to_prototype() : string_t());
                if (!seen.insert(key).second)
                    continue;

                type_t * mtype = nullptr;
                try { mtype = mt == member_type_t::method? ((method_t *)m)->get_type() : m->get_type(); } catch (...) { }

                // The params of a method: [name, type, mode (ref, out, params or empty)] (the editors write them as the language does).
                string_t parameters;
                if (mt == member_type_t::method && ((method_t *)m)->params != nullptr)
                {
                    for (param_t * param : *((method_t *)m)->params)
                    {
                        type_t * ptype = nullptr;
                        try { ptype = param->get_type(); } catch (...) { }
                        const char_t * mode = param->ptype == param_type_t::ref? _T("ref") : param->ptype == param_type_t::out? _T("out")
                                            : param->ptype == param_type_t::params? _T("params") : _T("");
                        parameters += (parameters.empty()? string_t() : string_t(_T(","))) + _T("[") + __json((string_t)param->name) + _T(",")
                                    + __json(__type_text(ptype)) + _T(",") + __json(string_t(mode)) + _T("]");
                    }
                }

                std::wostringstream item;
                item << _T("{\"name\":") << __json(name) << _T(",\"kind\":") << __json(kind) << _T(",\"type\":") << __json(__type_text(mtype))
                     << _T(",\"signature\":") << __json(mt == member_type_t::method? m->to_prototype() : string_t())
                     << _T(",\"static\":") << (member_static? _T("true") : _T("false"));
                if (mt == member_type_t::method)
                    item << _T(",\"parameters\":[") << parameters << _T("]");

                entries.push_back(std::make_pair(item.str(), m));
            }
        }

        // The documents of the members come from the comments of all the files: the line is made when the code has been walked.
        string_t type_text = __type_text(type);
        symbol_query_defer([marker, type_text, entries, scope]() {
            std::wostringstream items;
            bool first = true;
            for (const auto & entry : entries)
            {
                if (!first)
                    items << _T(",");
                first = false;

                items << entry.first;

                docs::doc_entry_t doc;
                if (doc_find(entry.second, doc))
                    items << _T(",\"doc\":") << __doc_json(doc);

                items << _T("}");
            }

            std::lock_guard<std::mutex> guard(__lock);
            __place_t p = __place_of(marker);
            if (!p.valid())
                return;

            std::wostringstream line;
            line << _T("{\"kind\":\"") << (scope? _T("scope") : _T("members")) << _T("\",\"file\":") << __json(p.file) << _T(",\"line\":") << p.line << _T(",\"column\":") << p.col
                 << _T(",\"type\":") << __json(type_text) << _T(",\"items\":[") << items.str() << _T("]}");
            __lists.push_back(line.str());
        });
    }

    namespace
    {
        std::set<string_t> __only;

        // The path with "/", the "." and ".." folded, in lower case.
        string_t __canonical(const string_t & path)
        {
            std::vector<string_t> kept;
            string_t part;
            string_t text = path + _T("/");

            for (char_t c : text)
            {
                if (c == '\\')
                    c = '/';

                if (c != '/')
                {
                    part += (c >= 'A' && c <= 'Z')? (char_t)(c + 32) : c;
                    continue;
                }

                if (part == _T(".."))
                {
                    if (!kept.empty() && kept.back() != _T(".."))
                        kept.pop_back();
                    else
                        kept.push_back(part);
                }
                else if (part != _T("."))
                {
                    kept.push_back(part);
                }

                part.clear();
            }

            string_t r;
            for (size_t i = 0; i < kept.size(); i++)
                r += (i > 0? _T("/") : _T("")) + kept[i];

            return r;
        }
    }

    // Only the names of these files (separated by ;) are written.
    void symbol_query_only(const string_t & paths)
    {
        std::lock_guard<std::mutex> guard(__lock);
        __only.clear();

        string_t item;
        for (char_t c : paths + _T(";"))
        {
            if (c == ';')
            {
                if (!item.empty())
                    __only.insert(__canonical(item));
                item.clear();
            }
            else
                item += c;
        }
    }

    // Writes the symbols that were kept: {"file","line","column","length","kind","name","type","signature","defFile","defLine","defColumn","defLength"}.
    // The query as UTF-8 lines (the same that symbol_query_write writes).
    bool symbol_query_text(std::string & bytes)
    {
        std::lock_guard<std::mutex> guard(__lock);

        std::wostringstream out;

        for (const __use_t & u : __uses)
        {
            if (!__only.empty() && __only.count(__canonical(u.place.file)) == 0)
                continue;

            out << _T("{\"file\":") << __json(u.place.file) << _T(",\"line\":") << u.place.line << _T(",\"column\":") << u.place.col
                << _T(",\"length\":") << u.place.length << _T(",\"kind\":") << __json(u.kind) << _T(",\"name\":") << __json(u.name)
                << _T(",\"type\":") << __json(u.type) << _T(",\"signature\":") << __json(u.signature);

            auto it = __defs.find(u.key);
            if (it != __defs.end())
                out << _T(",\"defFile\":") << __json(it->second.file) << _T(",\"defLine\":") << it->second.line
                    << _T(",\"defColumn\":") << it->second.col << _T(",\"defLength\":") << it->second.length;

            out << _T("}\n");
        }

        // The files that have words that are told (the pending ones are in the same line as the keywords).
        for (const auto & entry : __pending_keywords)
            __keywords[entry.first];

        // The keywords of each file, one line a file: {"kind":"keywords","file":..,"items":[[line,column,length],...],"pending":[[line,column,length],...]}
        for (const auto & entry : __keywords)
        {
            if (!__only.empty() && __only.count(__canonical(entry.first)) == 0)
                continue;

            out << _T("{\"kind\":\"keywords\",\"file\":") << __json(entry.first) << _T(",\"items\":[");
            bool first = true;
            for (const auto & k : entry.second)
            {
                out << (first? _T("") : _T(",")) << _T("[") << k[0] << _T(",") << k[1] << _T(",") << k[2] << _T("]");
                first = false;
            }

            out << _T("],\"pending\":[");
            first = true;
            auto pending = __pending_keywords.find(entry.first);
            if (pending != __pending_keywords.end())
            {
                for (const auto & k : pending->second)
                {
                    out << (first? _T("") : _T(",")) << _T("[") << k[0] << _T(",") << k[1] << _T(",") << k[2] << _T("]");
                    first = false;
                }
            }

            out << _T("]}\n");
        }

        // The types that the files that are completed can name, one line a file.
        for (const auto & entry : __types)
        {
            if (!__only.empty() && __only.count(__canonical(entry.first)) == 0)
                continue;

            out << entry.second << _T("\n");
        }

        // The places that can be fixed, one line a file: {"kind":"fixes","file":..,"items":[{"line":..,"column":..,"length":..,"insertLine":..,"options":[{"title":..,"text":..}]}]}
        for (const auto & entry : __fixes)
        {
            if (!__only.empty() && __only.count(__canonical(entry.first)) == 0)
                continue;

            out << _T("{\"kind\":\"fixes\",\"file\":") << __json(entry.first) << _T(",\"items\":[");
            bool first_item = true;
            for (const __fix_t & fix : entry.second)
            {
                out << (first_item? _T("") : _T(",")) << _T("{\"line\":") << fix.line << _T(",\"column\":") << fix.column << _T(",\"length\":") << fix.length
                    << _T(",\"insertLine\":") << fix.insert_line << _T(",\"options\":[");
                bool first_option = true;
                for (const auto & option : fix.options)
                {
                    out << (first_option? _T("") : _T(",")) << _T("{\"title\":") << __json(option.first) << _T(",\"text\":") << __json(option.second) << _T("}");
                    first_option = false;
                }

                out << _T("]}");
                first_item = false;
            }

            out << _T("]}\n");
        }

        __only.clear();

        for (const string_t & line : __lists)
            out << line << _T("\n");

        __utf8(bytes, out.str());
        return true;
    }

    bool symbol_query_write(const string_t & path)
    {
        std::string bytes;
        if (!symbol_query_text(bytes))
            return false;

        std::string narrow;
        __utf8(narrow, path);
        std::ofstream file(narrow, std::ios::binary);
        if (!file)
            return false;

        file.write(bytes.data(), (std::streamsize)bytes.size());
        return true;
    }

    void symbol_query_clear()
    {
        std::lock_guard<std::mutex> guard(__lock);
        __uses.clear();
        __use_index.clear();
        __defs.clear();
        __lists.clear();
        __helpers.clear();
        __helper_sources.clear();
        __expected_best.clear();
        __namespace_keys.clear();
        __keywords.clear();
        __pending_keywords.clear();
        __fixes.clear();
        __types.clear();
        __deferred.clear();
        __fix_starts.clear();
    }
}
