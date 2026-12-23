#include <compile.h>
#include <compile_docs.h>
#include <lib.h>
#include <mutex>
#include <map>
#include <filesystem>
#include <set>

// The documents of the types and of the members (docs/documents.md): the comments `/// <summary>` that are written before the declarations are kept while the
// code is walked, and become the documents of the project when it is done. The library april_docs does the text; this file knows the declarations and gives each
// of them its id.
namespace X_ROOT_NS::modules::compile {

    using namespace core;

    namespace
    {
        std::mutex          __lock;
        doc_mode_t          __mode = doc_mode_t::none;
        string_t            __language;
        bool                __language_set = false;
        bool                __mode_given = false;       // The command line gave the mode: the project files do not change it.

        std::vector<std::pair<string_t, string_t>>  __translations;     // (language, path) of the project
        std::vector<std::pair<bool, string_t>>      __problems;
        std::map<const assembly_t *, string_t>      __paths;            // the files that the assemblies were read from

        struct __note_t
        {
            general_type_t * type = nullptr;
            member_t * member = nullptr;
            string_t comment;
        };

        std::vector<__note_t>   __notes;
        docs::doc_set_t         __project;      // what the comments say
        docs::doc_set_t         __combined;     // with the translations of the project over it
        bool                    __dirty = true;

        // The documents of the assemblies that were loaded: the resources of them, read once.
        std::map<const assembly_t *, docs::doc_set_t> __loaded;

        general_type_t * __general_of(type_t * type)
        {
            if (type == nullptr)
                return nullptr;

            if (type->this_gtype() == gtype_t::general)
                return static_cast<general_type_t *>(type);

            if (type->this_gtype() == gtype_t::generic)
                return static_cast<generic_type_t *>(type)->template_;

            return nullptr;
        }

        string_t __param_types(params_t * params)
        {
            string_t text;
            if (params == nullptr)
                return text;

            bool first = true;
            for (param_t * param : *params)
            {
                if (!first)
                    text += _T(",");

                first = false;

                type_t * type = nullptr;
                try { type = to_type(param->type_name); } catch (...) { }

                text += type == nullptr? string_t(_T("?")) : type->to_full_name();
                if (param->ptype != param_type_t::__default__)
                    text += _T("&");
            }

            return text;
        }

        const assembly_t * __assembly_of(type_t * type)
        {
            general_type_t * general = __general_of(type);
            return general == nullptr? nullptr : general->assembly;
        }

        void __fill_loaded(const assembly_t * assembly, docs::doc_set_t & set)
        {
            for (const assembly_resource_t & resource : assembly->resources)
            {
                string_t lang;
                if (!docs::is_doc_resource_name(resource.name, &lang))
                    continue;

                set.add_xml(docs::doc_set_t::from_utf8((const char *)resource.data.data(), resource.data.size()), lang);
            }

            // The files next to the assembly: `<name>.xml` and `<name>.<lang>.xml` (they say more than what is inside).
            auto path = __paths.find(assembly);
            if (path == __paths.end() || path->second.empty())
                return;

            namespace fs = std::filesystem;
            std::error_code ec;
            fs::path file(path->second);
            fs::path dir = file.parent_path();
            if (dir.empty())
                dir = ".";

            auto stem_native = file.stem().native();
            string_t stem(stem_native.begin(), stem_native.end());
            for (fs::directory_iterator it(dir, ec), end; !ec && it != end; it.increment(ec))
            {
                auto name_native = it->path().filename().native();
                string_t name(name_native.begin(), name_native.end());
                if (name.size() < stem.size() + 4 || name.compare(0, stem.size(), stem) != 0 || name.compare(name.size() - 4, 4, _T(".xml")) != 0)
                    continue;

                // `.xml` (the default language), or `.<lang>.xml`.
                string_t middle = name.substr(stem.size(), name.size() - stem.size() - 4);
                if (!middle.empty() && middle[0] != _T('.'))
                    continue;

                string_t lang = middle.empty()? string_t() : middle.substr(1);
                if (lang.find(_T('.')) != string_t::npos)
                    continue;

                try
                {
                    auto bytes = lib::read_all_bytes(lib::path_t(it->path().string()));
                    set.add_xml(docs::doc_set_t::from_utf8((const char *)bytes.data(), bytes.size()), lang);
                }
                catch (...) { }
            }
        }

        // The documents of the assembly that has the type; null when it has none.
        const docs::doc_set_t * __documents_of(const assembly_t * assembly)
        {
            if (assembly == nullptr)
                return nullptr;

            auto it = __loaded.find(assembly);
            if (it == __loaded.end())
            {
                docs::doc_set_t set;
                __fill_loaded(assembly, set);
                it = __loaded.insert(std::make_pair(assembly, std::move(set))).first;
            }

            return it->second.empty()? nullptr : &it->second;
        }

        void __flush_notes()
        {
            for (const __note_t & note : __notes)
            {
                string_t id = note.type != nullptr? doc_id_of_type(note.type) : doc_id_of_member(note.member);
                __project.add(id, note.comment);
            }

            __notes.clear();
        }

        // The documents that are asked for: the comments, and over them the translations of the project (they are read again when comments were added).
        void __rebuild()
        {
            if (!__dirty)
                return;

            __flush_notes();
            __dirty = false;
            __combined = __project;
            __problems.clear();

            std::set<string_t> own;
            for (const string_t & id : __project.ids())
                own.insert(id);

            for (const auto & item : __translations)
            {
                docs::doc_set_t translated;
                try
                {
                    auto bytes = lib::read_all_bytes(lib::path_t(item.second));
                    if (!translated.add_xml(docs::doc_set_t::from_utf8((const char *)bytes.data(), bytes.size()), item.first))
                        throw 0;
                }
                catch (...)
                {
                    __problems.push_back(std::make_pair(false, item.second));
                    continue;
                }

                for (const string_t & id : translated.ids())
                    if (own.find(id) == own.end())
                        __problems.push_back(std::make_pair(true, id));

                __combined.merge(translated);
            }
        }
    }

    void doc_set_mode(doc_mode_t mode)
    {
        std::lock_guard<std::mutex> guard(__lock);
        __mode = mode;
        __mode_given = true;
    }

    doc_mode_t doc_mode()
    {
        return __mode;
    }

    void doc_set_language(const string_t & lang)
    {
        std::lock_guard<std::mutex> guard(__lock);
        __language = lang;
        __language_set = true;
    }

    string_t doc_language()
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__language_set)
        {
            if (const char * env = std::getenv("APRIL_DOC_LANG"))
                __language = to_host_string(utf8_to_ustring(env));

            __language_set = true;
        }

        return __language;
    }

    bool doc_collecting()
    {
        return __mode != doc_mode_t::none || symbol_query_enabled();
    }

    void doc_note_type(general_type_t * type, const code_unit_t * cu)
    {
        if (type == nullptr || cu == nullptr || cu->file == nullptr || cu->s == nullptr || !doc_collecting())
            return;

        string_t comment = docs::extract_doc_comment(cu->file->get_source_code(), cu->s);
        if (comment.empty())
            return;

        std::lock_guard<std::mutex> guard(__lock);
        __note_t note;
        note.type = type;
        note.comment = std::move(comment);
        __notes.push_back(std::move(note));
        __dirty = true;
    }

    void doc_note_member(member_t * member, const code_unit_t * cu)
    {
        if (member == nullptr || cu == nullptr || cu->file == nullptr || cu->s == nullptr || !doc_collecting())
            return;

        string_t comment = docs::extract_doc_comment(cu->file->get_source_code(), cu->s);
        if (comment.empty())
            return;

        std::lock_guard<std::mutex> guard(__lock);
        __note_t note;
        note.member = member;
        note.comment = std::move(comment);
        __notes.push_back(std::move(note));
        __dirty = true;
    }

    string_t doc_id_of_type(type_t * type)
    {
        general_type_t * general = __general_of(type);
        return general == nullptr? string_t() : _T("T:") + general->to_full_name();
    }

    string_t doc_id_of_member(member_t * member)
    {
        if (member == nullptr)
            return string_t();

        general_type_t * host = __general_of(member->host_type);
        if (host == nullptr)
            return string_t();

        string_t name = (string_t)member->get_name();
        string_t prefix = host->to_full_name() + _T(".");

        switch (member->this_type())
        {
            case member_type_t::field:
                return _T("F:") + prefix + name;

            case member_type_t::event:
                return _T("E:") + prefix + name;

            case member_type_t::property: {
                property_t * property = static_cast<property_t *>(member);
                string_t id = _T("P:") + prefix + name;
                if (property->params != nullptr && property->params->size() > 0)
                    id += _T("(") + __param_types(property->params) + _T(")");

                return id;
            }

            case member_type_t::method: {
                method_t * method = static_cast<method_t *>(member);
                string_t id = _T("M:") + prefix + (name == (string_t)host->get_name()? string_t(_T("#ctor")) : name);
                id += _T("(") + __param_types(method->params) + _T(")");
                return id;
            }

            default:
                return string_t();
        }
    }

    const docs::doc_set_t & doc_project_set()
    {
        std::lock_guard<std::mutex> guard(__lock);
        __rebuild();
        return __combined;
    }

    bool doc_find(type_t * type, docs::doc_entry_t & entry)
    {
        string_t id = doc_id_of_type(type);
        if (id.empty())
            return false;

        string_t lang = doc_language();
        const docs::doc_set_t & project = doc_project_set();
        if (project.find(id, lang, entry))
            return true;

        std::lock_guard<std::mutex> guard(__lock);
        const docs::doc_set_t * set = __documents_of(__assembly_of(type));
        return set != nullptr && set->find(id, lang, entry);
    }

    bool doc_find(member_t * member, docs::doc_entry_t & entry)
    {
        if (member == nullptr)
            return false;

        string_t id = doc_id_of_member(member);
        if (id.empty())
            return false;

        string_t lang = doc_language();
        const docs::doc_set_t & project = doc_project_set();
        if (project.find(id, lang, entry))
            return true;

        std::lock_guard<std::mutex> guard(__lock);
        const docs::doc_set_t * set = __documents_of(__assembly_of(member->host_type));
        return set != nullptr && set->find(id, lang, entry);
    }

    void doc_embed(assembly_t * assembly)
    {
        if (assembly == nullptr || __mode != doc_mode_t::embed)
            return;

        const docs::doc_set_t & set = doc_project_set();
        string_t name = assembly->name == nullptr? string_t() : (string_t)*assembly->name;
        for (const string_t & lang : set.languages())
        {
            std::string bytes = docs::doc_set_t::to_utf8(set.to_xml(name, lang));

            assembly_resource_t resource;
            resource.name = docs::doc_resource_name(name, lang);
            resource.data.assign((const byte_t *)bytes.data(), (const byte_t *)bytes.data() + bytes.size());
            assembly->resources.push_back(std::move(resource));
        }
    }

    void doc_write_files(assembly_t * assembly, const string_t & assembly_path)
    {
        if (assembly == nullptr || __mode != doc_mode_t::xml || assembly_path.empty())
            return;

        const docs::doc_set_t & set = doc_project_set();
        string_t name = assembly->name == nullptr? string_t() : (string_t)*assembly->name;

        // `<path without the extension>.xml`, `.<lang>.xml` for the other languages.
        string_t base = assembly_path;
        size_t dot = base.find_last_of(_T('.'));
        size_t slash = base.find_last_of(_T("/\\"));
        if (dot != string_t::npos && (slash == string_t::npos || dot > slash))
            base = base.substr(0, dot);

        for (const string_t & lang : set.languages())
        {
            std::string bytes = docs::doc_set_t::to_utf8(set.to_xml(name, lang));
            string_t path = base + (lang.empty()? string_t(_T(".xml")) : _T(".") + lang + _T(".xml"));
            lib::write_all_bytes(lib::path_t(path), (const byte_t *)bytes.data(), bytes.size());
        }
    }

    void doc_begin_project(const string_t & mode, const std::vector<std::pair<string_t, string_t>> & files)
    {
        std::lock_guard<std::mutex> guard(__lock);
        if (!__mode_given)
            __mode = mode == _T("embed")? doc_mode_t::embed : mode == _T("xml")? doc_mode_t::xml : doc_mode_t::none;

        __translations = files;
        __dirty = true;
    }

    void doc_set_assembly_path(const assembly_t * assembly, const string_t & path)
    {
        std::lock_guard<std::mutex> guard(__lock);
        __paths[assembly] = path;
        __loaded.erase(assembly);
    }

    std::vector<std::pair<bool, string_t>> doc_take_problems()
    {
        std::lock_guard<std::mutex> guard(__lock);
        __rebuild();
        std::vector<std::pair<bool, string_t>> problems = __problems;
        return problems;
    }

    void doc_clear()
    {
        std::lock_guard<std::mutex> guard(__lock);
        __notes.clear();
        __problems.clear();
        __translations.clear();
        __project = docs::doc_set_t();
        __combined = docs::doc_set_t();
        __dirty = true;
        __loaded.clear();
    }

}   // namespace X_ROOT_NS::modules::compile
