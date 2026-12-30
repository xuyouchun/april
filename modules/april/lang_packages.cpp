#include "lang_packages.h"

#include <modules/lang_package.h>
#include <os_library.h>
#include <os_process.h>

#include <cstdlib>
#include <filesystem>
#include <map>
#include <mutex>

#ifdef APRIL_STATIC_LANGUAGES

// The build that links the languages in the program (no shared libraries): the packages are not loaded, their functions are called.
extern "C" {
    void april_language_package_cs(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_apl(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_c(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_lq(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_lm(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_patterns(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_records(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_layout(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_collections(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_ranges(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_literals(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_extensions(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_dynamic(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_async(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
    void april_language_package_vb(X_ROOT_NS::modules::compile::simple_lang_factory_t * factory);
}

#endif

namespace X_ROOT_NS::modules::april {

    namespace fs = std::filesystem;

    ////////// ////////// ////////// ////////// /////////

    namespace
    {
        // The packages that every build has: the languages that are built over cs.
        const char * const __default_packages[] = { "c", "lq", "lm", "patterns", "records", "layout", "collections", "ranges", "literals", "extensions", "dynamic", "async", "vb" };

        // The path of the library of a package: in the subdirectory languages of the directory of the program, or of ../lib (as the JIT
        // library is looked for).
        std::string __package_path(const std::string & name)
        {
            std::string exe = os::executable_path();
            if (exe.empty())
                return std::string();

            std::string file = os::shared_library_file_name(X_LANG_PACKAGE_LIBRARY_PREFIX + name);
            fs::path dir = fs::path(exe).parent_path();
            std::error_code ec;

            for (const fs::path & candidate : { dir / "languages" / file, dir / ".." / "lib" / "languages" / file })
            {
                if (fs::is_regular_file(candidate, ec))
                    return candidate.lexically_normal().string();
            }

            return std::string();
        }

        // The libraries that were loaded (a library is loaded once, the handle is kept).
        std::mutex                              __libraries_mutex;
        std::map<std::string, os::library_t>    __libraries;
    }

    // The packages that are the base of the others: cs (the builders of C#, the base that the other languages are made over) and apl (the languages that are written in
    // April). They come first, always: the other packages are built over them, and the ids of the languages follow the order of the loading.
    std::vector<std::string> mandatory_language_packages()
    {
        return { "cs", "apl" };
    }

    // The packages to load.
    std::vector<std::string> language_packages_to_load(bool & explicit_list)
    {
        std::vector<std::string> names;
        const char * env = std::getenv("APRIL_LANG_PACKAGES");

        explicit_list = env != nullptr && *env != 0;
        if (!explicit_list)
        {
            for (const char * name : __default_packages)
                names.push_back(name);

            return names;
        }

        std::string current;
        for (const char * p = env; ; p++)
        {
            if (*p == 0 || *p == ',' || *p == ';')
            {
                if (!current.empty() && current != "cs" && current != "apl")     // cs and apl are loaded always, first
                    names.push_back(current);

                current.clear();

                if (*p == 0)
                    break;
            }
            else if (*p != ' ')
            {
                current += *p;
            }
        }

        return names;
    }

    // Loads a package and registers its languages.
    bool load_language_package(compile::simple_lang_factory_t & factory, const std::string & name, std::string & error)
    {
    #ifdef APRIL_STATIC_LANGUAGES
        if (name == "cs")
            april_language_package_cs(&factory);
        else if (name == "apl")
            april_language_package_apl(&factory);
        else if (name == "c")
            april_language_package_c(&factory);
        else if (name == "lq")
            april_language_package_lq(&factory);
        else if (name == "lm")
            april_language_package_lm(&factory);
        else if (name == "patterns")
            april_language_package_patterns(&factory);
        else if (name == "records")
            april_language_package_records(&factory);
        else if (name == "layout")
            april_language_package_layout(&factory);
        else if (name == "collections")
            april_language_package_collections(&factory);
        else if (name == "ranges")
            april_language_package_ranges(&factory);
        else if (name == "literals")
            april_language_package_literals(&factory);
        else if (name == "extensions")
            april_language_package_extensions(&factory);
        else if (name == "dynamic")
            april_language_package_dynamic(&factory);
        else if (name == "async")
            april_language_package_async(&factory);
        else if (name == "vb")
            april_language_package_vb(&factory);
        else
        {
            error = "the package '" + name + "' is not one of this build";
            return false;
        }

        return true;
    #else
        std::lock_guard<std::mutex> guard(__libraries_mutex);

        os::library_t library = nullptr;
        auto it = __libraries.find(name);

        if (it != __libraries.end())
        {
            library = it->second;
        }
        else
        {
            std::string path = __package_path(name);
            if (path.empty())
            {
                error = "the library " + os::shared_library_file_name(X_LANG_PACKAGE_LIBRARY_PREFIX + name) + " of the package '" + name
                        + "' is not in the directory languages of the program";
                return false;
            }

            std::string reason;
            library = os::library_open(path, &reason);
            if (library == nullptr)
            {
                error = "cannot load '" + path + "': " + reason;
                return false;
            }

            __libraries[name] = library;
        }

        auto entry = (compile::lang_package_entry_t)os::library_symbol(library, X_LANG_PACKAGE_ENTRY_PREFIX + name);
        if (entry == nullptr)
        {
            error = "the library of the package '" + name + "' has no function " + X_LANG_PACKAGE_ENTRY_PREFIX + name;
            return false;
        }

        entry(&factory);
        return true;
    #endif
    }

    ////////// ////////// ////////// ////////// /////////

}   // X_ROOT_NS::modules::april
