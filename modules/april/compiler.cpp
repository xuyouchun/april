
#include <april.h>
#include "util.h"
#include <phase_times.h>
#include <parallel.h>
#include <rtlib.h>
#include <lang_tree.h>
#include <modules/lang_package.h>
#include <lang_host.h>
#include <verify.h>
#include <sstream>
#include <lang_lexicon.h>
#include "lang_cli.h"
#include "lang_packages.h"
#include <os_system.h>
#include <os_process.h>
#include <os_library.h>

#include <algorithm>
#include <thread>
#include <chrono>
#include <cstdlib>
#include <filesystem>
#include <fstream>
#include <map>
#include <mutex>
#include <set>
#include <functional>
#include <unordered_map>
#include <iostream>

namespace X_ROOT_NS::modules::april {

    using namespace core;
    using namespace compile;

    using namespace rt;
    using namespace exec;
    using namespace mm;

    ////////// ////////// ////////// ////////// /////////
    // april_compiler_t

    // Constructor.
    april_compiler_t::april_compiler_t(const string_t & solution_name,
                                       method_compile_controller_t * controller)
        : __xheap(_T("april_compiler")), __controller(controller)
    {
        // The languages are in packages, that are libraries of their own (the directory languages of the program). C# is one of them, as the others
        // are: it comes first, then the engine of the languages that are written in April, then the languages that are built over cs (c, lq, lm ...); the
        // ids of the languages follow the order of the loading. Each package gives the names of its languages (<%lq ... %>, <%linq ... %>,
        // <%System.Compiler.Languages.Linq ... %>). A package of the default list that is not there is skipped (its languages are then unknown);
        // one that the user asked for (APRIL_LANG_PACKAGES) and cannot be loaded is told. cs and apl are the base of the others: the compiler does not
        // work without them.
        for (const std::string & package : mandatory_language_packages())
        {
            std::string error;
            if (!load_language_package(__lang_factory, package, error))
            {
                throw _E(compile::compile_error_code_t::unknown_lang,
                    sprintf(_T("the language package \"%1%\" cannot be loaded: %2%"), string_convert<char, char_t>(package), string_convert<char, char_t>(error)));
            }
        }

        bool explicit_list = false;
        static std::mutex told_mutex;
        static std::set<std::string> told;      // A package is told once for the process (a build makes more than one compiler).

        for (const std::string & package : language_packages_to_load(explicit_list))
        {
            std::string error;
            if (!load_language_package(__lang_factory, package, error) && explicit_list)
            {
                std::lock_guard<std::mutex> guard(told_mutex);
                if (told.insert(package).second)
                    std::cerr << "warning: language package '" << package << "': " << error << std::endl;
            }
        }

        // The language of the .dialect files: the text of a language that is written in April (docs/dialect.md).
        __apl_engine().add_builtin(__lang_factory);

        // The package `modern`: the languages that add to cs the forms that the newer versions of C# have (`using language modern;`). The members are the full
        // names of the languages (patterns, records, collections and ranges now).
        __lang_factory.add_lang_package(_T("modern"), { _T("System.Compiler.Languages.Patterns"), _T("System.Compiler.Languages.Records"), _T("System.Compiler.Languages.Collections"), _T("System.Compiler.Languages.Ranges"), _T("System.Compiler.Languages.Extensions"), _T("System.Compiler.Languages.Dynamic"), _T("System.Compiler.Languages.Async") });


        __compiler = __new_obj<compiler_t>(&__lang_factory, __controller);
        __solution = __new_obj<solution_t>(__global_context(), solution_name);
    }

    // Begins a project.
    project_t * april_compiler_t::begin_project(const string_t & name)
    {
        if (__current_project != nullptr)
            throw _ED(__e_t::project_not_committed, __current_project);

        __current_project = __new_obj<project_t>(__global_context(), name);
        __project_languages.clear();
        __project_usings.clear();
        return __current_project;
    }

    // Defines a package of languages.
    void april_compiler_t::add_language_package(const string_t & name, const std::vector<string_t> & members)
    {
        const std::vector<string_t> * existing = __lang_factory.get_lang_package(name);
        if (existing != nullptr && *existing == members)
            return;

        __lang_factory.add_lang_package(name.c_str(), members);
    }

    // Adds file to current project.
    void april_compiler_t::add_file(const lib::path_t & file, const string_t & name)
    {
        add_files({ std::make_pair(file, name) });
    }

    std::map<std::string, std::string> * & session_overlay()
    {
        static std::map<std::string, std::string> * overlay = nullptr;
        return overlay;
    }

    std::string * & session_symbols()
    {
        static std::string * symbols = nullptr;
        return symbols;
    }

    std::string & session_symbol_files()
    {
        static std::string files;
        return files;
    }

    // The key of a path of the overlay: the slashes are / and the case is not told.
    static std::string __overlay_key(std::string path)
    {
        for (char & c : path)
            c = c == '\\' ? '/' : (char)std::tolower((unsigned char)c);

        return path;
    }

    // The texts that an editor holds and the disk does not (APRIL_OVERLAY is a file: a line a source, the path of the source, a tab, the path of the file that has its
    // text). The text of the source is read from that file; the errors tell the path of the source.
    static std::map<std::string, std::string> __read_overlay()
    {
        std::map<std::string, std::string> overlay;

        // The texts of an analysis in this process (session_overlay).
        if (session_overlay() != nullptr)
            return *session_overlay();

        const char * env = std::getenv("APRIL_OVERLAY");
        if (env == nullptr || *env == 0)
            return overlay;

        std::ifstream in(env, std::ios::binary);
        std::string line;
        while (std::getline(in, line))
        {
            if (!line.empty() && line.back() == '\r')
                line.pop_back();

            size_t tab = line.find('\t');
            if (tab == std::string::npos || tab == 0 || tab + 1 >= line.size())
                continue;

            overlay[__overlay_key(line.substr(0, tab))] = line.substr(tab + 1);
        }

        return overlay;
    }

    // Adds files to current project: the files are read by many threads, and added in the order that they are given.
    void april_compiler_t::add_files(const std::vector<std::pair<lib::path_t, string_t>> & items)
    {
        if (__current_project == nullptr)
            throw _ED(__e_t::no_current_project);

        struct __item_t { __path_t path; const string_t * name; };

        std::vector<__item_t> list;
        std::set<string_t> added;

        phase_mark("add_files: begin");
        phase_scope_t * scope = new phase_scope_t("    paths of the files");

        for (const auto & item : items)
        {
            std::vector<__path_t> files;
            each_files(item.first, [&](const __path_t & file_path) {
                files.push_back(file_path);
            }, true);

            std::sort(files.begin(), files.end());

            for (__path_t & file_path : files)
            {
                // The files after one that is not a source are not added (an assembly, a project).
                if (file_type_of(file_path) != compile_file_type_t::source)
                    break;

                string_t key = lib::to_str(file_path);
                if (!__current_project->exists(key) && added.insert(key).second)
                    list.push_back(__item_t { file_path, &item.second });
            }
        }

        // The texts: the open of a file waits for the system (the antivirus, the disk), many are waited together. The first error (by the order of
        // the files) is the one that is told.
        delete scope;
        scope = new phase_scope_t("    texts of the files (threads)");

        std::map<std::string, std::string> overlay = __read_overlay();

        std::vector<string_t> texts(list.size());
        std::vector<char> invalid_names(list.size(), 0);
        parallel_for(list.size(), parallel_jobs(), [&](size_t k) {
            __path_t source = list[k].path;

            if (!overlay.empty())
            {
                auto it = overlay.find(__overlay_key(string_convert<char_t, char>(lib::to_str(list[k].path))));
                if (it != overlay.end())
                {
                    // In this process the overlay has the texts, else the paths of the files that have them.
                    if (session_overlay() != nullptr)
                    {
                        texts[k] = string_convert<char, char_t>(it->second);
                        return;
                    }

                    source = __path_t(it->second);
                }
            }

            lib::text_info_t info;
            texts[k] = lib::read_all_text(source, &info);

            // A file without a byte order mark is read as UTF-8: bytes that are not UTF-8 (a text in GBK for example) become garbage.
            if (info.invalid)
                invalid_names[k] = true;
        });

        for (size_t k = 0; k < list.size(); k++)
        {
            if (invalid_names[k])
                std::cerr << "warning AP4010: " << string_convert<char_t, char>(lib::to_str(list[k].path)) << ": the file is not valid UTF-8 and has no byte order mark: "
                          << "characters that cannot be read are replaced by U+FFFD (save the file as UTF-8, or with a byte order mark)" << std::endl;
        }

        delete scope;
        scope = new phase_scope_t("    code of the files");

        for (size_t k = 0; k < list.size(); k++)
        {
            file_t * file = file_t::load(__global_context(), __get_memory(), list[k].path, list[k].name->c_str(), nullptr,
                                                                                    __project_languages, &texts[k], __project_usings);
            __current_project->append_file(file);
        }

        delete scope;
    }

    // Commits project.
    void april_compiler_t::commit_project()
    {
        if (__current_project == nullptr)
            throw _ED(__e_t::no_project_need_commit);

        if (__current_project->empty())
            throw _ED(__e_t::project_no_files, __current_project->name);

        if (__current_project->name == _T(""))
            __current_project->name = __get_default_project_name(__current_project);

        __solution->append_project(__current_project);
        __current_project = nullptr;
    }

    // Adds a language that is written in April.
    lang_id_t april_compiler_t::add_apl_language(const lang_apl::apl_language_def_t & def,
                                                        core::apl_language_host_t * host)
    {
        return __apl_engine().add(__lang_factory, def, host);
    }

    // The engine of the languages that are written in April: the package apl gives it to the factory.
    lang_apl::apl_engine_t & april_compiler_t::__apl_engine()
    {
        auto * engine = static_cast<lang_apl::apl_engine_t *>(__lang_factory.get_extension(lang_apl::apl_engine_t::extension_name()));
        _A(engine != nullptr);

        return *engine;
    }

    // Reads the names of a pattern: the engine of the languages that are written in April does it (it has no state: the one of a factory of its own,
    // that is made once and is not freed, serves).
    static void __scan_apl_pattern(const string_t & pattern, lang_apl::apl_pattern_info_t & info)
    {
        static simple_lang_factory_t * factory = nullptr;
        static std::mutex mutex;

        std::lock_guard<std::mutex> guard(mutex);
        if (factory == nullptr)
        {
            factory = new simple_lang_factory_t();
            for (const std::string & package : mandatory_language_packages())
            {
                std::string error;
                if (!load_language_package(*factory, package, error))
                    throw _E(compile::compile_error_code_t::unknown_lang, sprintf(_T("the language package \"%1%\" cannot be loaded: %2%"),
                                                                            string_convert<char, char_t>(package), string_convert<char, char_t>(error)));
            }
        }

        auto * engine = static_cast<lang_apl::apl_engine_t *>(factory->get_extension(lang_apl::apl_engine_t::extension_name()));
        _A(engine != nullptr);

        engine->scan_pattern(pattern, info);
    }

    // Adds assembly.
    void april_compiler_t::add_assembly(file_ref_assembly_t * ref_assembly)
    {
        _A(ref_assembly != nullptr);

        __solution->ref_assemblies.append_ref_assembly(ref_assembly);
    }

    // Compiles, returns true if succeed.
    bool april_compiler_t::compile(const string_t & output_path)
    {
        if (__current_project != nullptr)
            throw _ED(__e_t::project_not_committed, __current_project);

        if (__solution->empty())
            throw _ED(__e_t::no_projects);

        string_t opath = output_path;
        if (opath.length() == 0)
            opath = __get_default_output_path();

        opath = lib::to_str(__bf::absolute(opath));
        compiler_result_t r = __compiler->compile(__get_memory(), __solution, opath);

        return r.error_count == 0;
    }

    // Sets solution name.
    void april_compiler_t::set_solution_name(const string_t & name)
    {
        __solution->name = name;
    }

    // Gets default project name.
    string_t april_compiler_t::__get_default_project_name(project_t * project)
    {
        _A(project != nullptr);
        _A(!project->empty());

        file_t * file = project->at(0);
        string_t parent_path = lib::parent(file->path);
        string_t dir_name = lib::filename(parent_path);

        if (!__solution->exists(dir_name))
            return dir_name;

        for (int index = 1; ; index++)
        {
            string_t dir_name0 = _F(_T("%1%%2%"), dir_name, index);
            if (!__solution->exists(dir_name0))
                return dir_name;
        }
    }

    // Gets default output path.
    string_t april_compiler_t::__get_default_output_path()
    {
        return lib::to_str(__bf::current_path());
    }

    ////////// ////////// ////////// ////////// /////////

    // Runtime assembly provider.
    class __rt_assembly_provider_t : public rt_assembly_provider_t
    {
        typedef std::tuple<string_t, string_t> __assembly_key_t;

    public:

        // Constructor.
        __rt_assembly_provider_t(const lib::path_t & main_assembly_path)
            : __main_assembly_path(main_assembly_path)
        { }

        // Loads main assembly.
        virtual rt_assembly_t * load_main_assembly(rt_context_t & ctx) override
        {
            return __load_assembly(ctx, __main_assembly_path);
        }

        // Loads assembly.
        virtual rt_assembly_t * load_assembly(rt_context_t & ctx, const string_t & package,
                                              const string_t & name) override
        {
            auto it = __map.find(__assembly_key_t(package, name));
            if (it != __map.end())
            {
                lib::path_t path = it->second;
                return __load_assembly(ctx, path);
            }

            return __load_assembly(ctx, package, name);
        }

        // Appends a assembly with specified package and name.
        void append(const string_t & package, const string_t & name, const lib::path_t & path)
        {
            __map[__assembly_key_t(package, name)] = path;
        }

        // Appends a assembly with specified path.
        void append(const string_t & name, const lib::path_t & path)
        {
            append(_T(""), name, path);
        }

    private:
        lib::path_t     __main_assembly_path;
        std::map<__assembly_key_t, lib::path_t> __map;

        // Loads assembly by specified path.
        rt_assembly_t * __load_assembly(rt_context_t & ctx, const lib::path_t & path)
        {
            return rt::load_assembly(ctx, path.wstring());
        }

        // Loads assembly by package and name.
        rt_assembly_t * __load_assembly(rt_context_t & ctx, const string_t & package,
                                                            const string_t & name)
        {
            return rt::load_assembly(ctx,
                __main_assembly_path.parent_path().wstring(), package, name
            );
        }
    };

    ////////// ////////// ////////// ////////// /////////
    // Verifies the bodies of the methods of an assembly (meta_dump.cpp).
    bool verify_assembly_bodies(rt_context_t & ctx, rt_assembly_t * assembly, std::ostream & out,
                                const std::string & filter, memory_t * memory);

    // april_xcompiler_t

    // Gets assembly name.
    static string_t __get_assembly_name(const lib::path_t & path);

    // The time since a moment, as a short text for the messages: "<1 s", "8 s", "1 min 5 s".
    static std::string __time_text(std::chrono::steady_clock::time_point since)
    {
        double seconds = std::chrono::duration<double>(std::chrono::steady_clock::now() - since).count();
        if (seconds < 1)
            return "<1 s";

        int n = (int)(seconds + 0.5);
        return n >= 60? std::to_string(n / 60) + " min " + std::to_string(n % 60) + " s" : std::to_string(n) + " s";
    }

    // Constructor.
    april_xcompiler_t::april_xcompiler_t(const __compile_options_t & options)
        : __options(options), __xheap(_T("april_xcompiler")), __controller(__options), __file_controller(__options)
    {
        __apply_configuration();
    }

    // The settings of a configuration, after its bases.
    struct __resolved_configuration_t
    {
        int                     optimize = 0;
        string_t                debug = _T("none");
        string_t                doc = _T("none");
        std::vector<string_t>   defines;
    };

    // Resolves the configuration `name`: the built-in Debug and Release are the base of the ones of the same name, and the configurations of the solution change them.
    static bool __resolve_configuration(const std::vector<configuration_config_t> & list, const string_t & name, __resolved_configuration_t & out, int depth = 0)
    {
        if (depth > 8)
            return false;

        const configuration_config_t * found = nullptr;
        for (const configuration_config_t & item : list)
            if (item.name == name)
                found = &item;

        bool debug_builtin = name == _T("Debug"), release_builtin = name == _T("Release");
        if (found == nullptr && !debug_builtin && !release_builtin)
            return false;

        if (found != nullptr && !found->base.empty())
        {
            if (!__resolve_configuration(list, found->base, out, depth + 1))
                return false;
        }
        else if (debug_builtin)
        {
            out.optimize = 0;
            out.debug = _T("embed");
            out.defines = { _T("DEBUG"), _T("TRACE") };
        }
        else if (release_builtin)
        {
            out.optimize = 2;
            out.debug = _T("none");
            out.defines = { _T("TRACE") };
        }

        if (found != nullptr)
        {
            if (found->optimize >= 0)
                out.optimize = found->optimize;

            if (!found->debug.empty())
                out.debug = found->debug;

            if (!found->doc.empty())
                out.doc = found->doc;

            if (!found->defines.empty())
                out.defines = found->defines;
        }

        return true;
    }

    // The configuration of the build: the settings that the command line did not say come from it.
    void april_xcompiler_t::__apply_configuration()
    {
        std::vector<configuration_config_t> list;
        string_t default_name;
        bool seen = false;

        try
        {
            __each_files([&](const __path_t & path) {
                if (seen || file_type_of(path) != compile_file_type_t::solution)
                    return;

                seen = true;
                solution_config_t * solution = (solution_config_t *)parse_config(&__xheap, path);
                list = solution->configurations;
                default_name = solution->default_configuration;
            });
        }
        catch (...)
        {
            // (The file is read again when it is compiled: its error is told then.)
        }

        string_t name = !__options.configuration.empty()? __options.configuration : (!default_name.empty()? default_name : string_t(_T("Debug")));
        __resolved_configuration_t resolved;
        if (!__resolve_configuration(list, name, resolved))
            throw _ED(__e_t::config_format_error, _T("configuration ") + name);

        __options.configuration = name;
        if (!__options.optimize_given)
            __options.optimize = resolved.optimize;

        if (__options.debug_mode.empty())
            __options.debug_mode = resolved.debug;

        std::vector<string_t> defines = resolved.defines;
        defines.insert(defines.end(), __options.defines.begin(), __options.defines.end());
        __options.defines = defines;
        __config_doc = resolved.doc;
    }

    // Compiles.
    bool april_xcompiler_t::compile()
    {
        // The directory of the output (-o, else bin/<configuration>) is made when it is not there.
        string_t output = __output_path();
        if (!output.empty())
        {
            std::error_code ec;
            std::filesystem::create_directories(std::filesystem::path(output), ec);
        }

        if (!__compile_type(__prepare()))
            return false;

        if (!__self_check())
            return false;

        // Tells where the assemblies are.
        for (__cassembly_t * ca : __cassemblies)
        {
            if (ca->from != __from_project)
                continue;

            std::error_code ec;
            std::filesystem::path path = std::filesystem::absolute(std::filesystem::path(ca->get_assembly_path().string()), ec);
            std::cout << "Built " << path.lexically_normal().string() << std::endl;
        }

        return true;
    }

    // Verifies the bodies of the assemblies that were just built, so that a wrong assembly of the compiler is refused here and not
    // met when the program runs. APRIL_SELF_CHECK=0 or APRIL_VERIFY=none: not asked.
    bool april_xcompiler_t::__self_check()
    {
        const char * off = std::getenv("APRIL_SELF_CHECK");
        if (off != nullptr && std::strcmp(off, "0") == 0)
            return true;

        if (verify::verify_level() == verify::verify_level_t::none)
            return true;

        bool ok = true;

        for (__cassembly_t * ca : __cassemblies)
        {
            if (ca->from != __from_project)
                continue;

            __rt_assembly_provider_t provider(lib::path_t(ca->get_assembly_path().string()));
            for (__cassembly_t * other : __cassemblies)
            {
                if (other != ca)
                    provider.append(other->name, lib::path_t(other->get_assembly_path().string()));
            }

            rt_context_t rt_ctx(&__xheap, create_heap(&__xheap), &provider);
            rt_assembly_t * assembly = rt_ctx.assemblies.load_main_assembly();

            std::ostringstream text;
            if (!verify_assembly_bodies(rt_ctx, assembly, text, std::string(), &__xheap))
            {
                std::cerr << "error: the built assembly '" << string_convert<char_t, char>(ca->name)
                          << "' is not valid (APRIL_SELF_CHECK=0 skips this check):\n" << text.str() << std::flush;
                ok = false;
            }
        }

        return ok;
    }

    // Compiles the files of the type.
    bool april_xcompiler_t::__compile_type(compile_file_type_t type)
    {
        // The interpreters of the languages of April are for the compile only: the program that is run (it has an interpreter of its
        // own) does not start with them.
        struct __sessions_guard_t
        {
            // The last interpreter is destroyed first: they are a stack (the scopes of the garbage collector and of the threads).
            ~__sessions_guard_t()
            {
                symbol_query_set_adjuster(nullptr);
                while (!sessions.empty())
                    sessions.pop_back();
            }
            std::vector<std::shared_ptr<void>> & sessions;
        } guard { __language_sessions };

        switch (type)
        {
            case compile_file_type_t::solution:
                return __compile_solutions();

            case compile_file_type_t::project:
                return __compile_projects();

            case compile_file_type_t::source:
                return __compile_sources();

            case compile_file_type_t::none:
            default:
                throw _ED(__e_t::no_files);
        }
    }

    // Determines the compile type, and adds System.apl.
    compile_file_type_t april_xcompiler_t::__prepare()
    {
        compile_file_type_t type = __determine_compile_type();

        if (!__is_system_project())
            __record_assembly(lib::path_t(find_system_assembly().string()));

        __scan_projects();
        return type;
    }

    // A library of april that a project imports, and the libraries that it refers to (System.Forms refers to System.Drawing: the metadata of the first cannot be
    // read without the second, and its types are told with the ones of the second), the referred ones first. Only the libraries next to System.apl.
    void april_xcompiler_t::__collect_imports(const std::string & name, std::set<std::string> & seen, std::vector<std::string> & order)
    {
        if (name == "System" || !seen.insert(name).second)
            return;

        std::filesystem::path apl = find_system_assembly().parent_path() / (name + ".apl");
        std::error_code ec;
        if (!std::filesystem::is_regular_file(apl, ec))
            return;

        for (const std::string & ref : __assembly_references(apl))
            __collect_imports(ref, seen, order);

        order.push_back(name);
    }

    // Reads the kinds of the projects, and records the assemblies that they import (the apl of the same name next to System.apl, when it is not given).
    void april_xcompiler_t::__scan_projects()
    {
        auto scan = [&](project_config_t * config) {
            if (config->type == project_type_t::forms)
                __windows_application = true;
            else if (config->type == project_type_t::library)
                __library_project = true;

            for (const string_t & name : config->imports)
            {
                bool known = false;
                for (auto * cassembly : __cassemblies)
                    known = known || cassembly->name == name;

                if (known)
                    continue;

                std::set<std::string> seen;
                std::vector<std::string> order;
                __collect_imports(string_convert<char_t, char>(name), seen, order);
                for (const std::string & library : order)
                {
                    // A library that a project imported before (System.Drawing, then System.Forms that refers to it) is recorded once.
                    bool recorded = false;
                    for (auto * cassembly : __cassemblies)
                        recorded = recorded || cassembly->name == string_convert<char, char_t>(library);

                    if (recorded)
                        continue;

                    std::filesystem::path apl = find_system_assembly().parent_path() / (library + ".apl");
                    __record_assembly(lib::path_t(apl.string()));
                }
            }
        };

        __each_files([&](const __path_t & path) {
            compile_file_type_t type = file_type_of(path);
            if (type == compile_file_type_t::project)
                scan((project_config_t *)parse_config(&__xheap, path));
            else if (type == compile_file_type_t::solution)
            {
                std::vector<project_config_t *> projects = ((solution_config_t *)parse_config(&__xheap, path))->projects;

                // The assemblies of the projects have the names of the projects: two of one name cannot be made (and the compiler cannot tell them).
                for (size_t i = 0; i < projects.size(); i++)
                    for (size_t k = i + 1; k < projects.size(); k++)
                        if (projects[i]->name == projects[k]->name)
                            throw _ED(__e_t::duplicate_project_name, projects[i]->name,
                                _F(_T("%1%, %2%"), projects[i]->path.wstring(), projects[k]->path.wstring()));

                for (project_config_t * config : projects)
                    scan(config);
            }
        });
    }

    // Returns whether it is the project System that is compiled.
    bool april_xcompiler_t::__is_system_project()
    {
        bool found = false;

        __each_files([&](const __path_t & path) {
            compile_file_type_t type = file_type_of(path);

            if (type == compile_file_type_t::project)
            {
                project_config_t * config = (project_config_t *)parse_config(&__xheap, path);
                found = found || config->name == _T("System");
            }
            else if (type == compile_file_type_t::solution)
            {
                solution_config_t * config = (solution_config_t *)parse_config(&__xheap, path);
                for (project_config_t * project_config : config->projects)
                    found = found || project_config->name == _T("System");
            }
        });

        return found;
    }

    ////////// ////////// ////////// ////////// /////////
    // The builds of the programs that are run, or that are built native.

    namespace fs = std::filesystem;

    static std::vector<std::pair<string_t, lib::path_t>> __resource_files(project_config_t * config);

    // The time of a file as a number.
    static uint64_t __stamp_of(const fs::path & path)
    {
        std::error_code ec;
        auto time = fs::last_write_time(path, ec);

        return ec? 0 : (uint64_t)time.time_since_epoch().count();
    }

    // Adds the size and the time of a file.
    static void __add_stamp(hasher_t & hasher, const fs::path & path)
    {
        std::error_code ec;
        hasher.add(path.filename().string());
        hasher.add((uint64_t)fs::file_size(path, ec));
        hasher.add(__stamp_of(path));
    }

    // Adds what the compiler is to the key: its executable, its libraries (they are the compiler too).
    static void __add_compiler_stamps(hasher_t & hasher)
    {
        // The compiler: a program that is built by another one is built again.
        std::string exe = native::executable_path();
        if (!exe.empty())
        {
            __add_stamp(hasher, exe);

            // The libraries of the compiler, that are next to it: they are the compiler too.
            std::error_code ec;
            std::vector<fs::path> libraries;

            for (auto & entry : fs::directory_iterator(fs::path(exe).parent_path(), ec))
            {
                std::string name = entry.path().filename().string();
                std::string extension = entry.path().extension().string();

                if (name.compare(0, 6, "april_") == 0 && (extension == ".dll" || extension == ".so"))
                    libraries.push_back(entry.path());
            }

            std::sort(libraries.begin(), libraries.end());

            for (const fs::path & library : libraries)
                __add_stamp(hasher, library);
        }
    }

    // Returns the key of the build.
    std::string april_xcompiler_t::__cache_key(compile_file_type_t type)
    {
        hasher_t hasher;
        hasher.add(std::string("april-build-1"));

        __add_compiler_stamps(hasher);

        hasher.add((uint64_t)__options.optimize);
        hasher.add((uint64_t)__options.native_optimize);

        hasher.add((uint64_t)__options.trim);

        // The build that makes a unit (the unit that a program has is in its list of objects: see __native_object).
        hasher.add((uint64_t)__making_unit);

        // The passes over the xils that the environment asks (see xil_optimize).
        hasher.add((uint64_t)(std::getenv("APRIL_XIL_OPT") != nullptr));
        hasher.add((uint64_t)(std::getenv("APRIL_NO_XIL_OPT") != nullptr));
        hasher.add(string_convert<char_t, char>(__options.execute_assembly));
        hasher.add((uint64_t)__options.native_no_pie);
        hasher.add((uint64_t)__options.nullable);
        hasher.add(string_convert<char_t, char>(__options.doc_mode));
        hasher.add(string_convert<char_t, char>(__options.debug_mode));
        for (const string_t & define : __options.defines)
            hasher.add(define.c_str(), define.size() * sizeof(char_t));
        hasher.add(string_convert<char_t, char>(__options.native_clang));
        hasher.add(string_convert<char_t, char>(__options.native_libs));

        // The JIT library: the object files are those of its LLVM.
        std::string jit = native::jit_library_path();
        if (!jit.empty())
            __add_stamp(hasher, jit);

        // The libraries of the executables.
        try
        {
            native::build_options_t bo;
            bo.libs_dir = string_convert<char_t, char>(__options.native_libs);

            for (const std::string & lib : native::list_static_libs(native::find_libs_dir(bo)))
                __add_stamp(hasher, lib);
        }
        catch (const native::driver_error_t &)
        {
            // There is no native build then.
        }

        // The assemblies that are given, and System.apl.
        for (const lib::path_t & path : __assemblies)
        {
            hasher.add_file(path.string());
        }

        // The sources: the files, and the files of the projects and of the solutions.
        __each_files([&](const __path_t & path) {
            compile_file_type_t file_type = file_type_of(path);
            if (file_type == compile_file_type_t::assembly)
                return;

            hasher.add_file(path.string());

            if (file_type == compile_file_type_t::source)
                return;

            std::vector<std::string> sources;
            std::error_code ec;

            for (fs::recursive_directory_iterator it(fs::path(path.string()).parent_path(), ec), end;
                        !ec && it != end; it.increment(ec))
            {
                std::string ext = it->path().extension().string();
                if (it->is_regular_file(ec) && (ext == ".cs" || ext == ".vb" || ext == ".ap" || ext == ".lq" || ext == ".dialect"))
                    sources.push_back(it->path().string());
            }

            std::sort(sources.begin(), sources.end());
            for (const std::string & source : sources)
                hasher.add_file(source);

            // The files that are embedded in the assemblies.
            std::vector<project_config_t *> projects;

            if (file_type == compile_file_type_t::project)
                projects.push_back((project_config_t *)parse_config(&__xheap, path));
            else if (file_type == compile_file_type_t::solution)
                projects = ((solution_config_t *)parse_config(&__xheap, path))->projects;

            for (project_config_t * project_config : projects)
            {
                // The file of the project: its imports, languages and files change the build.
                if (!project_config->path.empty())
                    hasher.add_file(project_config->path.string());

                for (auto && resource : __resource_files(project_config))
                    hasher.add_file(resource.second.string());

                for (auto && doc : project_config->doc_files)
                    hasher.add_file(doc.second.string());

                // The sources of a project of another directory than the solution (../common/x.project) change the build too.
                for (file_config_t * file_config : project_config->files)
                    each_files(file_config->path, [&](const lib::path_t & source) { hasher.add_file(source.string()); }, true);
            }
        });

        return hasher.hex();
    }

    // The chain of units of a build: System, then the other libraries of april that are in the directory of System.apl (System.Drawing, System.Forms ...)
    // by name, as far as the last one that the build has (name and path). Every library of the chain has its unit, made over the ones before it, so a
    // library that is added to the directory at the end of the order has only a new unit. The libraries of the program are made with it.
    std::vector<std::string> april_xcompiler_t::__assembly_references(const fs::path & file)
    {
        std::error_code ec;
        std::string key = file.string() + "|" + std::to_string((long long)fs::last_write_time(file, ec).time_since_epoch().count());

        auto found = __references_cache.find(key);
        if (found != __references_cache.end())
            return found->second;

        std::vector<std::string> names;

        try
        {
            __rt_assembly_provider_t provider(lib::path_t(file.string()));
            provider.append(string_convert<char, char_t>(file.stem().string()), lib::path_t(file.string()));

            rt_context_t rt_ctx(&__xheap, create_heap(&__xheap), &provider);
            rt_assembly_t * assembly = rt_ctx.assemblies.load_assembly(_T(""), string_convert<char, char_t>(file.stem().string()));

            for (int k = 0, count = assembly == nullptr? 0 : assembly->assembly_ref_count(); k < count; k++)
                names.push_back(string_convert<char_t, char>((string_t)assembly->get_name(assembly->get_assembly_ref(ref_t(k)))));
        }
        catch (...)
        {
        }

        __references_cache[key] = names;
        return names;
    }

    std::vector<std::pair<std::string, fs::path>> april_xcompiler_t::__unit_assemblies(const __build_t & build, bool with_given)
    {
        std::vector<std::pair<std::string, fs::path>> chain;
        fs::path system;

        for (auto & assembly : build.assemblies)
        {
            if (fs::path(assembly.second.string()).filename() == "System.apl")
                system = fs::path(assembly.second.string());
        }

        if (system.empty())
        {
            for (const lib::path_t & path : __assemblies)
            {
                if (fs::path(path.string()).filename() == "System.apl")
                    system = fs::path(path.string());
            }
        }

        if (system.empty())
            return chain;

        // The libraries that the build has, in the directory of System.apl.
        std::error_code ec;
        std::set<std::string> wanted;
        for (auto & assembly : build.assemblies)
        {
            fs::path path(assembly.second.string());
            if (path.extension() == ".apl" && fs::is_regular_file(path, ec) && fs::equivalent(path.parent_path(), system.parent_path(), ec) && !ec)
                wanted.insert(string_convert<char_t, char>(assembly.first));
        }

        // The libraries that were given from other directories (and the ones that they need, that are next to them): they follow the ones of the directory
        // of System, in the order of their references (a unit is made over the ones before it). Their units are made by `precompile` only.
        std::map<std::string, fs::path> given;
        std::map<std::string, std::vector<std::string>> needs;
        if (with_given)
        {
            for (const lib::path_t & path : __assemblies)
            {
                fs::path file(path.string());
                if (file.extension() != ".apl" || file.stem() == "System" || !fs::is_regular_file(file, ec)
                        || fs::equivalent(file.parent_path(), system.parent_path(), ec) || file == fs::path(build.main.string()))
                    continue;

                given[file.stem().string()] = file;
            }

            std::vector<std::string> pending;
            for (auto & item : given)
                pending.push_back(item.first);

            while (!pending.empty())
            {
                std::string name = pending.back();
                pending.pop_back();

                fs::path file = given[name];
                for (const std::string & ref : __assembly_references(file))
                {
                    if (ref == "System")
                        continue;

                    if (fs::is_regular_file(system.parent_path() / (ref + ".apl"), ec))
                    {
                        wanted.insert(ref);
                    }
                    else if (given.count(ref) == 0 && fs::is_regular_file(file.parent_path() / (ref + ".apl"), ec))
                    {
                        given[ref] = file.parent_path() / (ref + ".apl");
                        pending.push_back(ref);
                    }

                    if (given.count(ref))
                        needs[name].push_back(ref);
                }
            }
        }

        // All the libraries of the directory, by name (System first): the chain goes to the last one that the build has.
        std::vector<std::pair<std::string, fs::path>> all;
        for (fs::directory_iterator it(system.parent_path(), ec), end; !ec && it != end; it.increment(ec))
        {
            fs::path path = it->path();
            if (path.extension() == ".apl" && path.filename() != "System.apl" && it->is_regular_file(ec))
                all.push_back({ path.stem().string(), path });
        }

        std::sort(all.begin(), all.end(), [](const auto & a, const auto & b) { return a.first < b.first; });
        all.insert(all.begin(), { "System", system });

        size_t last = 0;
        for (size_t k = 0; k < all.size(); k++)
        {
            if (wanted.count(all[k].first))
                last = k;
        }

        chain.assign(all.begin(), all.begin() + last + 1);

        // The given ones: each after the ones that it refers to (by name when it is free).
        std::set<std::string> placed;
        while (placed.size() < given.size())
        {
            bool moved = false;
            for (auto & item : given)
            {
                if (placed.count(item.first))
                    continue;

                bool ready = true;
                for (const std::string & ref : needs[item.first])
                    ready = ready && placed.count(ref) != 0;

                if (ready)
                {
                    chain.push_back({ item.first, item.second });
                    placed.insert(item.first);
                    moved = true;
                    break;
                }
            }

            // (a cycle of references: the rest is not made as units)
            if (!moved)
                break;
        }

        // The base addresses of the units are below 4 GB (see __unit_image_base).
        if (chain.size() > 28)
            chain.resize(28);

        return chain;
    }

    // The keys of the units of a chain: the same while the compiler, the JIT, the files of the libraries up to it, and the level of optimization are (the
    // object files are those of the processor of this machine: the cache is not shared between machines). Empty when there is no JIT.
    std::vector<std::string> april_xcompiler_t::__unit_keys(const std::vector<std::pair<std::string, fs::path>> & set)
    {
        std::vector<std::string> keys;
        std::string jit = native::jit_library_path();
        if (jit.empty())
            return keys;

        for (size_t last = 0; last < set.size(); last++)
        {
            hasher_t hasher;
            hasher.add(std::string("april-unit-3"));
            __add_compiler_stamps(hasher);
            __add_stamp(hasher, jit);
            hasher.add((uint64_t)__options.native_optimize);

            for (size_t k = 0; k <= last; k++)
            {
                hasher.add(set[k].first);
                hasher.add_file(set[k].second.string());
            }

            keys.push_back(hasher.hex());
        }

        return keys;
    }

    // The directories of the units that the build uses: they have the names that each defines (symbols.txt) and its object files (program.objects). The
    // chain is used as far as the units are made. APRIL_NATIVE_UNIT=<directory> takes another one (an experiment), APRIL_NATIVE_UNIT=off takes none.
    std::vector<fs::path> april_xcompiler_t::__unit_directories(const __build_t & build)
    {
        std::vector<fs::path> dirs;
        if (__making_unit)
            return dirs;

        std::vector<fs::path> candidates;

        if (const char * env = std::getenv("APRIL_NATIVE_UNIT"))
        {
            if (*env == 0 || std::string(env) == "off")
                return dirs;

            candidates.push_back(env);
        }
        else
        {
            for (const std::string & key : __unit_keys(__unit_assemblies(build)))
                candidates.push_back(cache_root() / "units" / key);
        }

        std::error_code ec;
        for (const fs::path & dir : candidates)
        {
            if (!fs::is_regular_file(dir / "symbols.txt", ec))
                break;

            // The objects must be there: a unit that lost one is none.
            std::ifstream in((dir / "program.objects").string(), std::ios::binary);
            std::string line;
            size_t count = 0;
            bool complete = true;

            while (std::getline(in, line))
            {
                if (line.empty())
                    continue;

                if (!fs::is_regular_file(line, ec))
                    complete = false;

                count++;
            }

            if (!complete || count == 0)
                break;

            dirs.push_back(dir);
        }

        return dirs;
    }

    // The lock of the background precompile of a unit: a directory of the units (it is made by one process only). It stays while the unit is made
    // (half an hour at most), and a day after a failure (it has the file `failed`); `april precompile` that ends takes it away, or marks it failed.
    static fs::path __unit_lock(const std::string & key)
    {
        return cache_root() / "units" / (key + ".lock");
    }

    // The first run of a big program has the whole System in it, and compiles it: the unit of System is made by another process meanwhile (with a low
    // priority, nothing on the screen), so the next builds and starts have only the code of their programs. It is not done when the cache is told
    // (APRIL_CACHE: the tests, the scripts), or by APRIL_NO_PRECOMPILE=1.
    void april_xcompiler_t::__precompile_in_background(const __build_t & build)
    {
        if (__making_unit || std::getenv("APRIL_NO_PRECOMPILE") != nullptr || std::getenv("APRIL_CACHE") != nullptr || std::getenv("APRIL_NATIVE_UNIT") != nullptr
                || std::getenv("APRIL_NATIVE_MAKE_UNIT") != nullptr)
            return;

        // (Only the libraries of the directory of System: the units of the others are made when it is asked.)
        auto set = __unit_assemblies(build, false);
        std::vector<std::string> keys = __unit_keys(set);
        std::string exe = native::executable_path();

        if (keys.empty() || exe.empty())
            return;

        // The lock is the one of the last unit of the chain (the one that the program needs).
        std::string key = keys.back();

        std::error_code ec;
        fs::path lock = __unit_lock(key);

        if (fs::is_directory(lock, ec))
        {
            // Another process is making it, or did and failed lately.
            auto time = fs::last_write_time(lock, ec);
            double hours = ec? 0 : std::chrono::duration<double, std::ratio<3600>>(fs::file_time_type::clock::now() - time).count();
            bool failed = fs::is_regular_file(lock / "failed", ec);

            if (hours < (failed? 24 : 0.5))
                return;

            fs::remove_all(lock, ec);
        }

        fs::create_directories(lock.parent_path(), ec);

        // The directory is the lock: only one process makes it.
        if (!fs::create_directory(lock, ec) || ec)
            return;

        // The libraries besides System are given by their files (as a program is given them).
        std::vector<std::string> command = { exe, "precompile", "--quiet" };
        for (size_t k = 1; k < set.size(); k++)
            command.push_back(set[k].second.string());

        if (!os::start_detached(command))
            fs::remove_all(lock, ec);
    }

    // Compiles into the directory of the builds.
    bool april_xcompiler_t::__prepare_build(__build_t & build)
    {
        compile_file_type_t type = __prepare();

        fs::path dir = cache_root() / __cache_key(type);
        fs::path manifest = dir / "manifest.txt";
        std::error_code ec;

        if (!fs::is_regular_file(manifest, ec))
        {
            fs::remove_all(dir, ec);
            fs::create_directories(dir, ec);

            if (ec)
                throw _ED(__e_t::cache_directory_failed, dir.wstring());

            if (type != compile_file_type_t::none)
            {
                __options.output_path = dir.wstring();

                // A solution tells its projects one by one (a project or a file is a short step: the next ones tell).
                if (__options.progress && type == compile_file_type_t::solution)
                {
                    __each_files([&](const __path_t & path) {
                        if (file_type_of(path) == compile_file_type_t::solution)
                            std::cerr << "Compiling " << fs::path(path.string()).filename().string() << " ("
                                      << ((solution_config_t *)parse_config(&__xheap, path))->projects.size() << " projects)" << std::endl;
                    });

                    set_project_progress([](const string_t & name, size_t done, size_t total) {
                        std::cerr << "  [" << done << "/" << total << "] " << string_convert<char_t, char>(name) << std::endl;
                    });
                }

                bool compiled = __compile_type(type);
                set_project_progress(nullptr);

                if (!compiled)
                {
                    fs::remove_all(dir, ec);
                    return false;
                }
            }

            // The assembly that is run, and the assemblies that are made.
            __cassembly_t * main_cassembly;
            if (__options.execute_assembly.empty())
            {
                // A build of programs (build --jit) makes one for each project that is one: the first is the main one here.
                main_cassembly = nullptr;
                if (__every_program)
                {
                    for (__cassembly_t * ca : __cassemblies)
                        if (main_cassembly == nullptr && ca->from == __from_project && ca->executable())
                            main_cassembly = ca;
                }

                if (main_cassembly == nullptr)
                    main_cassembly = __pick_default_execute_assembly();
            }
            else
                main_cassembly = __get_assembly(__options.execute_assembly);

            std::ofstream out(manifest.string(), std::ios::binary);
            out << "main=" << main_cassembly->get_assembly_path().string() << "\n";

            for (__cassembly_t * ca : __cassemblies)
            {
                // The programs of the build: each project that is one.
                if (ca->from == __from_project && ca->executable())
                    out << "exe=" << string_convert<char_t, char>(ca->name) << "\n";
            }

            for (__cassembly_t * ca : __cassemblies)
            {
                if (ca->from == __from_project)
                {
                    out << "asm=" << string_convert<char_t, char>(ca->name) << "\t"
                        << ca->get_assembly_path().string() << "\n";
                }
            }
        }

        else if (__options.progress && type == compile_file_type_t::solution)
        {
            std::cerr << "The projects are unchanged" << std::endl;
        }

        // The build: the assemblies of the manifest, and those that were given.
        build.dir = lib::path_t(dir.string());

        std::ifstream in(manifest.string(), std::ios::binary);
        std::string line;

        while (std::getline(in, line))
        {
            if (line.compare(0, 5, "main=") == 0)
            {
                build.main = lib::path_t(line.substr(5));
            }
            else if (line.compare(0, 4, "exe=") == 0)
            {
                build.executables.push_back(string_convert<char, char_t>(line.substr(4)));
            }
            else if (line.compare(0, 4, "asm=") == 0)
            {
                auto tab = line.find('\t');
                if (tab != std::string::npos)
                {
                    build.assemblies.push_back(std::make_pair(
                        string_convert<char, char_t>(line.substr(4, tab - 4)),
                        lib::path_t(line.substr(tab + 1))
                    ));
                }
            }
        }

        for (__cassembly_t * ca : __cassemblies)
        {
            if (ca->from == __from_assembly)
                build.assemblies.push_back(std::make_pair(ca->name, ca->get_assembly_path()));
        }

        return true;
    }

    // --trim: a program that finds members by name (reflection) may not have them.
    void april_xcompiler_t::__tell_trim(const native::trim_options_t & trim)
    {
        if (__options.trim && trim.reflection_by_name)
        {
            std::cerr << "Warning: the program finds members by name (reflection: Method.Invoke, GetMethod ...), and --trim removes what nothing reaches: "
                         "it may not find them. Build without --trim to keep all the code." << std::endl;
        }
    }

    // Returns the LLVM IR of the build, and writes it next to it.
    std::string april_xcompiler_t::__generate_ir(const __build_t & build)
    {
        __rt_assembly_provider_t provider(build.main);
        for (auto & assembly : build.assemblies)
            provider.append(assembly.first, assembly.second);

        // Only reads metadata: no managed objects are created, any heap will do.
        rt_context_t rt_ctx(&__xheap, create_heap(&__xheap), &provider);
        native::trim_options_t trim;
        trim.all_roots = !__options.trim;
        std::string ir = native::generate_ir(rt_ctx, &trim);
        __tell_trim(trim);

        fs::path ir_path = fs::path(build.dir.string()) / "program.ll";

        std::ofstream out(ir_path.string(), std::ios::binary);
        if (!out)
            throw _ED(__e_t::open_file_failed, ir_path.wstring());

        out << ir;
        return ir;
    }

    void april_collect_cache(const fs::path & root, const fs::path & current);

    // Returns the object files of the build, for the JIT. The program is split to parts that are compiled in
    // parallel (APRIL_NATIVE_PARTS=n sets the number of them, 1 is the whole program); the objects are listed in
    // program.objects, which is also what tells that the build is made.
    std::vector<std::string> april_xcompiler_t::__native_object(const __build_t & build,
                                                   native::jit_backend_t * jit)
    {
        fs::path dir(build.dir.string());
        fs::path manifest = dir / "program.objects";
        std::error_code ec;

        // The unit of System (see make_unit): the program does not define what it does (the names are in symbols.txt of the unit), and has the
        // objects of the unit besides its own. APRIL_NATIVE_MAKE_UNIT=<assemblies> makes a unit of other assemblies (an experiment).
        native::unit_options_t unit;
        std::vector<fs::path> unit_dirs = __unit_directories(build);
        auto unit_set = __unit_assemblies(build);

        if (__making_unit)
        {
            unit.make = true;
            unit.assemblies.push_back(unit_set.at(__making_index).first);
        }
        else if (const char * env = std::getenv("APRIL_NATIVE_MAKE_UNIT"))
        {
            unit.make = true;
            std::string names = env, name;

            for (char c : names + ",")
            {
                if (c == ',')
                {
                    if (!name.empty())
                        unit.assemblies.push_back(name);

                    name.clear();
                }
                else
                {
                    name += c;
                }
            }
        }

        if (unit.make && !__making_unit)
            unit_dirs.clear();

        // A unit that is made is over the units before it (their names are not defined again): the ones of the chain before it.
        if (__making_unit)
        {
            unit_dirs.clear();
            for (const std::string & key : __unit_keys(unit_set))
            {
                if (unit_dirs.size() == __making_index)
                    break;

                unit_dirs.push_back(cache_root() / "units" / key);
            }
        }

        // The names of the units of the program, in its list of objects.
        std::string unit_tag;
        for (const fs::path & dir : unit_dirs)
            unit_tag += (unit_tag.empty()? "" : ",") + dir.filename().string();

        if (unit.make && !__making_unit)
            unit_tag.clear();

        auto with_unit = [&](std::vector<std::string> objects) {
            for (const fs::path & unit_dir : (__making_unit? std::vector<fs::path>() : unit_dirs))
            {
                std::ifstream in((unit_dir / "program.objects").string(), std::ios::binary);
                std::string line;

                while (std::getline(in, line))
                {
                    if (!line.empty())
                        objects.push_back(line);
                }
            }

            return objects;
        };

        {
            std::ifstream in(manifest.string(), std::ios::binary);
            std::vector<std::string> objects;
            std::string line;
            bool complete = true;
            std::string listed_unit;

            while (std::getline(in, line))
            {
                if (line.empty())
                    continue;

                // The first line tells the unit that the build was made for (what the unit defines is not in the objects).
                if (line[0] == '#')
                {
                    listed_unit = line.substr(1);
                    continue;
                }

                objects.push_back(line);
                if (!fs::is_regular_file(line, ec))
                    complete = false;
            }

            if (listed_unit != unit_tag)
                complete = false;

            if (!unit.make && !fs::is_regular_file(dir / "program.symbols", ec))
                complete = false;

            if (complete && !objects.empty())
            {
                // The build is in use: its list tells when (the cache frees the builds that are not used for long).
                auto time = fs::last_write_time(manifest, ec);
                if (!ec && fs::file_time_type::clock::now() - time > std::chrono::hours(24))
                    fs::last_write_time(manifest, fs::file_time_type::clock::now(), ec);

                if (__options.progress)
                    std::cerr << "Native code is up to date" << std::endl;

                return with_unit(objects);
            }
        }

        // "Generating native code ", then a dot for each 10 % (the count of the functions grows while they are made: a dot is never taken back), and the end of the line.
        int generated_dots = 0;
        if (__options.progress)
            std::cerr << "Generating native code " << std::flush;

        for (size_t k = 0; k < unit_dirs.size(); k++)
        {
            std::ifstream in((unit_dirs[k] / "symbols.txt").string(), std::ios::binary);
            std::string line;

            while (std::getline(in, line))
            {
                if (!line.empty())
                    unit.defined.push_back(line);
            }

            // (a program starts the units: the function of each one)
            if (!__making_unit && k < unit_set.size())
                unit.inits.push_back("april.unit.init." + unit_set[k].first);
        }

        // A small program is one module. A bigger one is in a fixed number of modules (what is in a module is told by the
        // names, so it does not depend on the machine): the object of a module is kept by its content, and the modules that
        // a change did not touch are not compiled again.
        __rt_assembly_provider_t provider(build.main);
        for (auto & assembly : build.assemblies)
            provider.append(assembly.first, assembly.second);

        // The libraries of the chain that are not in the build (the ones that a given library needs, next to it).
        for (auto & item : unit_set)
        {
            bool there = false;
            for (auto & assembly : build.assemblies)
                there = there || string_convert<char_t, char>(assembly.first) == item.first;

            if (!there)
                provider.append(string_convert<char, char_t>(item.first), lib::path_t(item.second.string()));
        }

        std::vector<std::string> irs, program_symbols;
        {
            // Only reads metadata: no managed objects are created, any heap will do.
            rt_context_t rt_ctx(&__xheap, create_heap(&__xheap), &provider);

            size_t split = (size_t)(12 << 20);
            unsigned buckets = 64;

            if (const char * env = std::getenv("APRIL_NATIVE_PARTS"))
            {
                int n = std::atoi(env);
                if (n >= 1 && n <= 8192)
                {
                    buckets = (unsigned)n;
                    split = n == 1? (size_t)-1 : 0;
                }
            }

            // The assemblies of the unit are in its library: the other ones are made as they are (or trimmed, with --trim). Without a unit (the first run,
            // before it is made) System is trimmed as before.
            native::trim_options_t trim;
            trim.all_roots = !__options.trim && !unit.make;
            trim.want_symbols = !unit.make;
            if (__options.progress)
            {
                trim.progress = [&generated_dots](int made, int known) {
                    // (the last dot is for the end: the modules are shared among the buckets then)
                    for (int wanted = std::min(9, (int)((int64_t)made * 10 / std::max(known, 1))); generated_dots < wanted; generated_dots++)
                        std::cerr << "." << std::flush;
                };
            }

            if (unit_dirs.empty())
            {
                trim.except.push_back("System");
            }
            else
            {
                for (size_t k = 0; k < unit_dirs.size() && k < unit_set.size(); k++)
                    trim.except.push_back(unit_set[k].first);
            }

            irs = native::generate_ir_parts(rt_ctx, split, buckets, unit.make || !unit_dirs.empty()? &unit : nullptr, &trim);
            if (__options.progress)
            {
                for (; generated_dots < 10; generated_dots++)
                    std::cerr << ".";

                std::cerr << std::endl;
            }
            __tell_trim(trim);
            program_symbols = std::move(trim.program_symbols);
        }

        if (!unit.make)
        {
            // What the program defines: the code that it loads (Assembly.Load) has not these names.
            std::ofstream out((dir / "program.symbols").string(), std::ios::binary | std::ios::trunc);
            for (const std::string & name : program_symbols)
                out << name << "\n";
        }

        if (unit.make)
        {
            std::ofstream out((dir / "symbols.txt").string(), std::ios::binary | std::ios::trunc);
            for (const std::string & name : unit.defined)
                out << name << "\n";
        }

        size_t ir_size = 0;
        for (const std::string & ir : irs)
            ir_size += ir.size();

        // APRIL_DUMP_IR=file: the LLVM IR of the program is written to the file (to see why a build is slow); the modules of
        // a big program are file.0, file.1 ...
        if (const char * dump = std::getenv("APRIL_DUMP_IR"))
        {
            if (*dump != 0)
            {
                for (size_t k = 0; k < irs.size(); k++)
                {
                    std::ofstream out(irs.size() == 1? std::string(dump) : std::string(dump) + "." + std::to_string(k), std::ios::binary);
                    out.write(irs[k].data(), (std::streamsize)irs[k].size());
                }
            }
        }

        size_t parts = irs.size();

        fs::path base = dir / "program.o.tmp";

        std::vector<std::string> made, objects;
        std::string error;

        // A long step: tell where it is (on the standard error; a small program is one part, it is quick and says nothing). The parts that an earlier build made
        // are not compiled again: the first call tells how many are left, then a line for each 10 % or each 2 seconds.
        static std::chrono::steady_clock::time_point started, last_time;
        static size_t all_parts, ir_megabytes;
        static int last_percent;

        started = last_time = std::chrono::steady_clock::now();
        all_parts = parts;
        ir_megabytes = ir_size >> 20;
        last_percent = 0;

        // "Compiling native code", then a dot for each 10 % that is done, and the end of the line.
        void (*progress)(int, int) = !__options.progress || parts == 1? nullptr : [](int done, int total) {
            static int dots;

            if (done == 0)
            {
                if (total == 0)
                    std::cerr << "Native code is up to date (" << all_parts << " parts cached)" << std::endl;
                else
                    std::cerr << "Compiling native code " << std::flush;

                dots = 0;
                return;
            }

            for (int wanted = done * 10 / total; dots < wanted; dots++)
                std::cerr << "." << std::flush;

            if (done >= total)
                std::cerr << std::endl;
        };

        // The objects of the buckets are shared by the builds: they are named by their content.
        fs::path object_dir = dir.parent_path() / "objects";

        if (!jit->compile(irs, __options.native_optimize, base.string(), object_dir.string(), made, error, progress))
            throw native::driver_error_t(error);

        // A single object is the file of the build, with its name when it is complete.
        if (parts == 1)
        {
            fs::path object = dir / "program.0.o";

            fs::rename(made.at(0), object, ec);
            if (ec)
                throw native::driver_error_t("cannot make '" + object.string() + "': " + ec.message());

            made.assign(1, object.string());
        }

        objects = made;

        // A program that is big because it has the code of System in it: the unit makes it small.
        if (!unit.make && unit_dirs.size() < __unit_assemblies(build, false).size() && ir_size > (size_t)(12 << 20))
            __precompile_in_background(build);

        {
            std::ofstream out(manifest.string(), std::ios::binary);
            out << "#" << unit_tag << "\n";
            for (const std::string & object : objects)
                out << object << "\n";
        }

        april_collect_cache(dir.parent_path(), dir);

        return with_unit(objects);
    }

    // Returns the executable of the build.
    std::string april_xcompiler_t::__native_executable(const __build_t & build)
    {
        fs::path dir(build.dir.string());
        fs::path marker = dir / "native.txt";
        std::error_code ec;

        // It was built.
        {
            std::ifstream in(marker.string(), std::ios::binary);
            std::string exe;

            if (std::getline(in, exe) && fs::is_regular_file(exe, ec))
                return exe;
        }

        __generate_ir(build);
        fs::path ir_path = dir / "program.ll";

        native::build_options_t bo;
        bo.ir_path  = ir_path.string();

        // The object file of the JIT library: no clang is needed to compile.
        {
            std::string reason;
            if (native::jit_backend_t * jit = native::jit_backend_t::load(reason))
                bo.object_paths = __native_object(build, jit);
        }

        bo.optimize = __options.native_optimize;
        bo.no_pie   = __options.native_no_pie;
        bo.windows_application = __windows_application;
        bo.clang    = string_convert<char_t, char>(__options.native_clang);
        bo.libs_dir = string_convert<char_t, char>(__options.native_libs);

        if (__options.verbose)
            bo.log = [](const std::string & cmd) { std::cerr << cmd << std::endl; };

        std::string exe = native::build_executable(bo);

        std::ofstream marker_out(marker.string(), std::ios::binary);
        marker_out << exe << "\n";

        return exe;
    }

    // What a program that the JIT runs has of the assemblies that it loaded (Assembly.Load).
    struct april_xcompiler_t::__dynamic_t
    {
        struct item_t
        {
            std::string name;
            std::string path;
            void *      handle = nullptr;       // the member of reflection of the assembly
            int         count = 0;
            void **     types = nullptr;
        };

        std::vector<item_t>             items;
        std::vector<std::string>        defined;        // the names that the units, the program and the loaded assemblies define
        bool                            started = false;
        std::mutex                      lock;
    };

    bool april_xcompiler_t::__load_dynamic(const __build_t & build, native::jit_backend_t * jit, __dynamic_t & state, const std::string & path_text,
                                           void ** handle, std::string & error)
    {
        std::lock_guard<std::mutex> guard(state.lock);

        try
        {
            std::error_code ec;
            fs::path path = fs::weakly_canonical(fs::path(path_text), ec);
            if (!fs::is_regular_file(path, ec))
            {
                error = "the file '" + path_text + "' is not found";
                return false;
            }

            std::string name = path.stem().string();
            for (auto & item : state.items)
            {
                if (item.name == name)
                {
                    *handle = item.handle;
                    return true;
                }
            }

            for (auto & assembly : build.assemblies)
            {
                if (string_convert<char_t, char>(assembly.first) == name)
                {
                    error = "the assembly '" + name + "' is a part of the program";
                    return false;
                }
            }

            // The names that the code that runs defines: the units, the program, the assemblies that were loaded.
            if (!state.started)
            {
                state.started = true;

                for (const fs::path & dir : __unit_directories(build))
                {
                    std::ifstream in((dir / "symbols.txt").string(), std::ios::binary);
                    std::string line;
                    while (std::getline(in, line))
                    {
                        if (!line.empty() && line.back() == '\r')
                            line.pop_back();

                        if (!line.empty())
                            state.defined.push_back(line);
                    }
                }

                std::ifstream in((fs::path(build.dir.string()) / "program.symbols").string(), std::ios::binary);
                std::string line;
                while (std::getline(in, line))
                {
                    if (!line.empty() && line.back() == '\r')
                        line.pop_back();

                    if (!line.empty())
                        state.defined.push_back(line);
                }
            }

            __rt_assembly_provider_t provider(build.main);
            for (auto & assembly : build.assemblies)
                provider.append(assembly.first, assembly.second);

            // The assemblies that were loaded before, and the ones that are next to this one (it may use them).
            std::set<std::string> known;
            for (auto & item : state.items)
            {
                provider.append(string_convert<char, char_t>(item.name), lib::path_t(item.path));
                known.insert(item.name);
            }

            provider.append(string_convert<char, char_t>(name), lib::path_t(path.string()));
            known.insert(name);

            for (fs::directory_iterator it(path.parent_path(), ec), end; !ec && it != end; it.increment(ec))
            {
                std::string other = it->path().stem().string();
                if (it->path().extension() != ".apl" || known.count(other))
                    continue;

                bool in_program = other == "System";
                for (auto & assembly : build.assemblies)
                    in_program = in_program || string_convert<char_t, char>(assembly.first) == other;

                if (!in_program)
                {
                    provider.append(string_convert<char, char_t>(other), lib::path_t(it->path().string()));
                    known.insert(other);
                }
            }

            native::unit_options_t unit;
            unit.make = true;
            unit.assemblies.push_back(name);
            unit.defined = state.defined;

            native::trim_options_t trim;
            std::vector<std::string> irs;
            {
                rt_context_t rt_ctx(&__xheap, create_heap(&__xheap), &provider);
                irs = native::generate_ir_parts(rt_ctx, (size_t)-1, 4, &unit, &trim);
            }

            fs::path base = fs::path(build.dir.string()) / ("dyn." + name + ".o.tmp");
            fs::path object_dir = fs::path(build.dir.string()).parent_path() / "objects";

            std::vector<std::string> made;
            if (!jit->compile(irs, __options.native_optimize, base.string(), object_dir.string(), made, error, nullptr))
                return false;

            if (!jit->add_objects(made, error))
                return false;

            void * init = nullptr, * table = nullptr;
            if (!jit->lookup("april.unit.init." + name, &init, error) || !jit->lookup("april.assembly." + name, &table, error))
                return false;

            // The names that it defines are not defined again by the next assemblies.
            for (const std::string & defined : unit.defined)
                state.defined.push_back(defined);

            ((void (*)())init)();

            __dynamic_t::item_t item;
            item.name = name;
            item.path = path.string();
            item.handle = ((void **)table)[0];
            item.count = (int)((int64_t *)table)[1];
            item.types = (void **)((char *)table + 16);
            state.items.push_back(item);

            *handle = item.handle;
            return true;
        }
        catch (const logic_error_t<native::native_error_code_t> & e)
        {
            error = string_convert<char_t, char>(e.get_message());
        }
        catch (const native::driver_error_t & e)
        {
            error = e.what();
        }
        catch (const error_t & e)
        {
            error = string_convert<char_t, char>(e.get_message());
        }
        catch (const std::exception & e)
        {
            error = e.what();
        }

        return false;
    }

    namespace
    {
        // The state of the program that runs (one program runs in a process): the functions of the hooks of Assembly.Load are plain functions.
        april_xcompiler_t *                         __hook_compiler = nullptr;
        const void *                                __hook_build = nullptr;
        native::jit_backend_t *                     __hook_jit = nullptr;
        void *                                      __hook_state = nullptr;
    }

    // Runs the program.
    bool april_xcompiler_t::run(run_mode_t mode, const std::vector<std::string> & args)
    {
        __build_t build;
        if (!__prepare_build(build))
            return false;

        if (mode == run_mode_t::interpret)
            return __run_interpreter(build, args);

        // --jit and --native name the way: when it cannot be taken the program is not run, the interpreter is not
        // a replacement of them.
        bool strict = mode != run_mode_t::automatic;
        bool interpret = false;
        std::string exe;

        try
        {
            if (mode != run_mode_t::native)
            {
                // The JIT: the program is run in this process.
                std::string reason;
                native::jit_backend_t * jit = native::jit_backend_t::load(reason);

                if (jit != nullptr)
                {
                    std::vector<std::string> object = __native_object(build, jit);

                    int code = 0;
                    std::string error;

                    // The program may load assemblies (Assembly.Load): the code is made and added to it.
                    __dynamic_t dynamic;
                    __hook_compiler = this;
                    __hook_build = &build;
                    __hook_jit = jit;
                    __hook_state = &dynamic;

                    rtlib::native_assembly_hooks_t hooks;
                    hooks.load = [](const char * path, void ** handle, char * message, size_t size) -> bool {
                        std::string error;
                        if (__hook_compiler->__load_dynamic(*(const __build_t *)__hook_build, __hook_jit, *(__dynamic_t *)__hook_state, path, handle, error))
                            return true;

                        std::snprintf(message, size, "%s", error.c_str());
                        return false;
                    };
                    hooks.type_count = [](void * handle) -> int {
                        __dynamic_t & state = *(__dynamic_t *)__hook_state;
                        std::lock_guard<std::mutex> guard(state.lock);
                        for (auto & item : state.items)
                        {
                            if (item.handle == handle)
                                return item.count;
                        }

                        return 0;
                    };
                    hooks.type_at = [](void * handle, int index) -> void * {
                        __dynamic_t & state = *(__dynamic_t *)__hook_state;
                        std::lock_guard<std::mutex> guard(state.lock);
                        for (auto & item : state.items)
                        {
                            if (item.handle == handle)
                                return index >= 0 && index < item.count? item.types[index] : nullptr;
                        }

                        return nullptr;
                    };

                    rtlib::set_native_assembly_hooks(&hooks);
                    bool ran = jit->run(object, code, error, args);
                    rtlib::set_native_assembly_hooks(nullptr);

                    if (ran)
                    {
                        if (code != 0)
                            std::exit(code);

                        return true;
                    }

                    throw native::driver_error_t(error);
                }

                if (mode == run_mode_t::jit)
                    throw native::driver_error_t("no JIT: " + reason);

                if (__options.verbose)
                    std::cerr << "No JIT: " << reason << std::endl;
            }

            exe = __native_executable(build);
        }
        catch (const logic_error_t<native::native_error_code_t> & e)
        {
            if (strict)
            {
                std::wcerr << _T("Error: ") << e.get_message() << std::endl;
                return false;
            }

            // The output of the program is its own: tell why only when it is asked.
            if (__options.verbose)
            {
                std::wcerr << e.get_message()
                           << _T("; the program is run with the interpreter") << std::endl;
            }

            interpret = true;
        }
        catch (const native::driver_error_t & e)
        {
            if (strict)
            {
                std::cerr << "Error: " << e.what() << std::endl;
                return false;
            }

            if (__options.verbose)
            {
                std::cerr << e.what()
                          << "; the program is run with the interpreter" << std::endl;
            }

            interpret = true;
        }

        if (interpret)
            return __run_interpreter(build, args);

        int code = native::run_executable(exe, args);
        if (code != 0)
            std::exit(code);

        return true;
    }

    // Checks the files.
    bool april_xcompiler_t::check()
    {
        phase_mark("check: begin");
        std::error_code ec;

        // The assemblies are made in a directory of its own, that nothing keeps.
        fs::path dir = fs::temp_directory_path(ec) / ("april-check-" + std::to_string(
            (unsigned long long)std::chrono::steady_clock::now().time_since_epoch().count()
        ));

        fs::create_directories(dir, ec);
        if (ec)
            throw _ED(__e_t::cache_directory_failed, dir.wstring());

        __options.output_path = dir.wstring();

        // APRIL_SYMBOLS is the file that the symbol query is written to (what the names mean, where they are declared).
        const char * symbols_env = std::getenv("APRIL_SYMBOLS");
        string_t symbols_path = symbols_env != nullptr? string_t(symbols_env, symbols_env + std::strlen(symbols_env)) : string_t();
        if (session_symbols() != nullptr)
            symbols_path = _T("<memory>");
        if (!symbols_path.empty())
        {
            symbol_query_clear();
            symbol_query_enable(true);

            // APRIL_SYMBOL_FILES: the paths, separated by ;, that the names are told for (all when it is not set).
            const char * only = std::getenv("APRIL_SYMBOL_FILES");
            if (session_symbols() != nullptr)
                only = session_symbol_files().c_str();

            if (only != nullptr && *only != 0)
                symbol_query_only(string_t(only, only + std::strlen(only)));
        }

        bool ok;
        try
        {
            phase_mark("check: prepare");
            compile_file_type_t prepared = __prepare();
            phase_mark("check: prepared");
            ok = __compile_type(prepared);
        }
        catch (...)
        {
            symbol_query_enable(false);
            fs::remove_all(dir, ec);
            throw;
        }

        if (!symbols_path.empty())
        {
            if (session_symbols() != nullptr)
                symbol_query_text(*session_symbols());
            else
                symbol_query_write(symbols_path);

            symbol_query_enable(false);
            symbol_query_clear();
        }

        fs::remove_all(dir, ec);
        return ok;
    }

    // Writes the declarations of an assembly (meta_dump.cpp).
    void dump_assembly_metadata(rt_context_t & ctx, rt_assembly_t * assembly, std::ostream & out,
                                const std::string & filter);

    // Writes the xils of the methods of an assembly (meta_dump.cpp).
    void dump_assembly_xils(rt_context_t & ctx, rt_assembly_t * assembly, std::ostream & out,
                            const std::string & filter, memory_t * memory);

    // Shows the languages that are written in April that the build and its libraries have: each one with its names, its pattern and its lexicon,
    // and the text that it gives for the sample tree (lang_tree.h). It uses the host of the languages (exec), as the compiler does.
    bool april_xcompiler_t::__dump_languages()
    {
        __build_t build;
        if (!__prepare_build(build))
            return false;

        __rt_assembly_provider_t provider(build.main);
        for (auto & assembly : build.assemblies)
            provider.append(assembly.first, assembly.second);

        rt_context_t rt_ctx(&__xheap, create_gc_heap(&__xheap), &provider);
        std::unique_ptr<core::apl_language_host_t> host(exec::create_language_host(rt_ctx));

        std::vector<core::apl_language_t> languages;
        core::apl_error_t error;

        if (!host->discover(languages, error))
        {
            std::cerr << "error: " << string_convert<char_t, char>(error.message) << std::endl;
            return false;
        }

        std::vector<uint8_t> sample = compile::make_lang_tree_sample();

        for (core::apl_language_t & language : languages)
        {
            // The text as ASCII: a character that is not ASCII is written as \uXXXX (the output does not depend on a code page).
            auto text = [](const string_t & s) {
                std::string result;
                for (char_t c : s)
                {
                    if (c < 127 && (c >= 32 || c == 10 || c == 9))
                    {
                        result.push_back((char)c);
                    }
                    else
                    {
                        char buffer[16];
                        std::snprintf(buffer, sizeof(buffer), "\\u%04x", (unsigned)c);
                        result += buffer;
                    }
                }

                return result;
            };

            std::cout << "language " << language.index << ": " << text(language.class_name) << "\n";
            std::cout << "  name: " << text(language.name) << "\n";
            std::cout << "  aliases: " << text(language.aliases) << "\n";
            std::cout << "  info: " << text(language.info) << "\n";

            string_t value;
            if (host->get_pattern(language.index, value, error))
                std::cout << "  pattern: " << text(value) << "\n";
            else
                std::cout << "  pattern error: " << text(error.message) << "\n";

            if (host->get_lexicon(language.index, value, error))
                std::cout << "  lexicon: " << text(value) << "\n";
            else
                std::cout << "  lexicon error: " << text(error.message) << "\n";

            if (host->translate(language.index, sample.data(), sample.size(), apl_translate_info_t(), value, error))
                std::cout << "  translate: " << text(value) << "\n";
            else
                std::cout << "  translate error: " << error.line << ":" << error.column << " " << text(error.message) << "\n";
        }

        std::cout.flush();
        return true;
    }

    // Sets (or, with a null value, removes) a variable of the environment.
    static void __set_environment(const char * name, const char * value)
    {
        os::set_env(name, value);
    }

    // The directory of a probe that is removed when the process ends (the program that eval runs can exit it).
    static std::filesystem::path __probe_directory;

    static void __remove_probe_directory()
    {
        std::error_code ec;
        if (!__probe_directory.empty())
            std::filesystem::remove_all(__probe_directory, ec);
    }

    // The text of a token for one line: the characters that are not shown are written as escapes.
    static std::string __token_text(const std::string & text)
    {
        std::string result;
        for (char c : text)
        {
            switch (c)
            {
                case '\n': result += "\\n"; break;
                case '\r': result += "\\r"; break;
                case '\t': result += "\\t"; break;
                default:   result.push_back(c); break;
            }
        }

        return result;
    }

    // april lang tokens: the tokens that the lexicon of a language reads from a code, as `kind 'text' line:column`. `handled` is false when the language has no lexicon of its own
    // (it reads the tokens of C#): then the tokens are those that the compiler gives to its pattern.
    static bool __lang_tokens(core::apl_language_host_t & host, int index, const string_t & code, bool & handled)
    {
        handled = false;

        string_t pattern, lexicon_text;
        core::apl_error_t error;

        if (!host.get_pattern(index, pattern, error) || !host.get_lexicon(index, lexicon_text, error) || lexicon_text.empty())
            return true;

        lang_apl::apl_pattern_info_t info;
        __scan_apl_pattern(pattern, info);

        compile::lexicon_error_t lexicon_error;
        auto lexicon = compile::lexicon_t::parse(lexicon_text, info.literals, lexicon_error);

        if (lexicon == nullptr)
        {
            handled = true;
            std::cerr << "error: the lexicon of the language: " << lexicon_error.line << ":" << lexicon_error.column << " " << april_to_utf8(lexicon_error.message) << std::endl;
            return false;
        }

        if (lexicon->is_base())
            return true;

        handled = true;

        std::vector<compile::lexicon_token_t> tokens;
        bool ok = lexicon->tokenize(code.c_str(), code.length(), tokens, lexicon_error);

        for (const compile::lexicon_token_t & token : tokens)
        {
            std::cout << april_to_utf8(lexicon->kinds()[token.kind]) << " '" << __token_text(april_to_utf8(string_t(code, token.begin, token.length))) << "' "
                      << token.line << ":" << token.column << "\n";
        }

        std::cout.flush();

        if (!ok)
            std::cerr << "error: " << lexicon_error.line << ":" << lexicon_error.column << " " << april_to_utf8(lexicon_error.message) << std::endl;

        return ok;
    }

    // april lang: the languages that the files have (the sources and the projects are built, the libraries are loaded), or those of the libraries that are next to System.apl.
    bool april_xcompiler_t::lang(const std::string & action, const std::string & name, const std::string & culture, const std::string & section,
                                 const std::string & format, bool list, const std::string & code, bool statement,
                                 const std::string & prelude, bool html, bool open, const std::string & output)
    {
        // The files: when all of them are assemblies, they are loaded as they are (there is nothing to build); no file: the libraries next to System.apl (System.*.apl).
        int file_count = 0, assembly_count = 0;
        std::vector<__path_t> assemblies;

        __each_files([&](const __path_t & path) {
            file_count++;

            if (file_type_of(path) == compile_file_type_t::assembly)
            {
                assembly_count++;
                assemblies.push_back(path);
            }
        });

        __build_t build;

        if (file_count == 0 || file_count == assembly_count)
        {
            build.main = lib::path_t(find_system_assembly().string());

            if (file_count == 0)
            {
                std::error_code ec;
                for (const auto & entry : std::filesystem::directory_iterator(find_system_assembly().parent_path(), ec))
                {
                    std::string file = entry.path().filename().string();
                    std::string extension = std::string(".") + string_convert<char_t, char>(april_file_ext);

                    if (entry.is_regular_file(ec) && file.compare(0, 7, "System.") == 0 && file != "System.apl"
                            && file.size() > extension.size() && file.compare(file.size() - extension.size(), extension.size(), extension) == 0)
                    {
                        assemblies.push_back(lib::path_t(entry.path().string()));
                    }
                }

                std::sort(assemblies.begin(), assemblies.end());
            }

            for (const __path_t & path : assemblies)
            {
                if (__get_assembly_name(path) != _T("System"))
                    build.assemblies.push_back(std::make_pair(__get_assembly_name(path), path));
            }

            // A library is the main assembly of the host (System has no language, and the host needs one that is not the core library); System is its reference.
            if (!build.assemblies.empty())
            {
                build.assemblies.push_back(std::make_pair(string_t(_T("System")), build.main));
                build.main = build.assemblies.front().second;
            }
        }
        else if (!__prepare_build(build))
        {
            return false;
        }

        // Without a library there is nothing to run: only the languages of the compiler.
        bool has_host = !build.assemblies.empty();

        std::unique_ptr<__rt_assembly_provider_t> provider;
        std::unique_ptr<rt_context_t> rt_ctx_holder;
        std::unique_ptr<core::apl_language_host_t> host;

        std::vector<core::apl_language_t> found;
        core::apl_error_t error;

        if (has_host)
        {
            provider.reset(new __rt_assembly_provider_t(build.main));
            for (auto & assembly : build.assemblies)
                provider->append(assembly.first, assembly.second);

            rt_ctx_holder.reset(new rt_context_t(&__xheap, create_gc_heap(&__xheap), provider.get()));
            rt_context_t & rt_ctx = *rt_ctx_holder;

            // The libraries are loaded, the ones that the program does not use too: their languages are found.
            rt_ctx.assemblies.load_main_assembly();
            for (auto & assembly : build.assemblies)
            {
                // (The main assembly is loaded: it is a second copy, if it is loaded by its name too.)
                if (assembly.second != build.main)
                    rt_ctx.assemblies.load_assembly(_T(""), assembly.first);
            }

            host.reset(exec::create_language_host(rt_ctx));

            if (!host->discover(found, error))
            {
                std::cerr << "error: " << string_convert<char_t, char>(error.message) << std::endl;
                return false;
            }
        }

        std::vector<lang_entry_t> languages = april_builtin_languages();

        for (core::apl_language_t & language : found)
        {
            lang_entry_t entry;
            entry.name = april_to_utf8(language.name);
            entry.class_name = april_to_utf8(language.class_name);
            entry.source = april_to_utf8(language.assembly);
            entry.info = april_to_utf8(language.info);
            entry.doc = april_to_utf8(language.doc);
            entry.support = april_to_utf8(language.support);
            for (auto & assembly : build.assemblies)
            {
                if (assembly.first == language.assembly)
                    entry.path = assembly.second.string();
            }

            entry.host_index = language.index;

            // The aliases: separated by a comma or a space.
            std::string aliases = april_to_utf8(language.aliases), word;
            for (char c : aliases + ",")
            {
                if (c == ',' || c == ' ')
                {
                    if (!word.empty())
                        entry.aliases.push_back(word);

                    word.clear();
                }
                else
                {
                    word.push_back(c);
                }
            }

            languages.push_back(entry);
        }

        // translate, eval, tokens: a program that has the block is compiled by the compiler, which says what it makes of the block (APRIL_DUMP_LANG, the hooks in
        // analyze_tree.cpp and apl_service.cpp), or runs it.
        if (action == "translate" || action == "eval" || action == "tokens")
        {
            const lang_entry_t * entry = april_lang_pick(languages, name);
            if (entry == nullptr)
                return false;

            if (action == "tokens" && host != nullptr && entry->host_index >= 0)
            {
                bool handled = false;
                bool ok = __lang_tokens(*host, entry->host_index, string_convert<char, char_t>(code), handled);

                if (handled)
                    return ok;
            }

            // The languages of the compiler do not give their text or their tokens (only their value is run).
            if (action != "eval" && entry->host_index < 0)
            {
                std::cerr << "error: the " << (action == "tokens"? "tokens" : "translation") << " of the language '" << name
                          << "' cannot be shown: it is a language of the compiler, only eval can be used" << std::endl;
                return false;
            }

            // The host and its libraries are not needed any more (there is one session of the interpreter at a time).
            host.reset();
            rt_ctx_holder.reset();
            provider.reset();

            // The program: a method that has the block.
            std::string text = "import System;\n";
            std::string ns;

            if (entry->host_index >= 0)
            {
                if (!entry->source.empty())
                    text += "import " + entry->source + ";\n";

                size_t dot = entry->class_name.rfind('.');
                if (dot < 0x7FFFFFFF && dot > 0)
                    ns = entry->class_name.substr(0, dot);
            }

            text += "using System;\n";
            if (!ns.empty())
                text += "using " + ns + ";\n";

            std::string block = "<%" + april_lang_word(*entry) + " " + code + " %>";
            text += "class LangProbe\n{\n    [EntryPoint]\n    public static void Main()\n    {\n";

            if (!prelude.empty())
                text += "        " + prelude + "\n";

            text += "        ";

            if (action == "eval")
                text += statement? block + ";\n" : "Console.WriteLine(" + block + ");\n";
            else
                text += "var value = " + block + ";\n";

            text += "    }\n}\n";

            std::error_code ec;
            fs::path directory = fs::temp_directory_path(ec) / ("april-lang-" + std::to_string(
                (unsigned long long)std::chrono::steady_clock::now().time_since_epoch().count()
            ));

            fs::create_directories(directory, ec);
            if (ec)
                throw _ED(__e_t::cache_directory_failed, directory.wstring());

            __probe_directory = directory;
            std::atexit(__remove_probe_directory);

            fs::path probe = directory / "probe.cs";
            {
                std::ofstream out(probe.string(), std::ios::binary);
                out << text;
            }

            // The program is made by a process of its own (there is one session of the interpreter in a process: a second one after the host of the
            // languages was not stable).
            std::vector<std::string> command = { native::executable_path(), action == "eval"? "run" : "check" };

            if (action == "eval")
                command.push_back("--interpret");

            command.push_back(probe.string());

            for (auto & assembly : build.assemblies)
            {
                if (assembly.first != _T("System"))
                    command.push_back(assembly.second.string());
            }

            if (action == "eval")
            {
                // The builds are made in the directory of the probe: the cache of the user is not used.
                __set_environment("APRIL_CACHE", (directory / "cache").string().c_str());
            }
            else
            {
                __set_environment("APRIL_DUMP_LANG", action.c_str());
            }

            int exit_code = native::run_process(command);

            // The exit code of the program is the one of the command.
            if (exit_code != 0)
                std::exit(exit_code);

            return true;
        }

        lang_request_t request;
        request.action = action;
        request.name = name;
        request.culture = culture;
        request.section = section;
        request.format = format;
        request.list = list;
        request.html = html;
        request.open = open;
        request.output = output;

        // The documents of the languages of the compiler are resources of System.apl: the libraries that are loaded have it, else it is loaded for the reading.
        core::apl_language_host_t * host_pointer = host.get();
        std::unique_ptr<__rt_assembly_provider_t> system_provider;
        std::unique_ptr<rt_context_t> system_context;

        lang_document_reader_t reader = [&](int index, int entry, const std::string & resource, std::string & text, std::string & message) {
            if (index < 0)
            {
                rt_context_t * context = rt_ctx_holder.get();

                if (context == nullptr)
                {
                    if (system_context == nullptr)
                    {
                        system_provider.reset(new __rt_assembly_provider_t(lib::path_t(find_system_assembly().string())));
                        system_context.reset(new rt_context_t(&__xheap, create_heap(&__xheap), system_provider.get()));
                        system_context->assemblies.load_main_assembly();
                    }

                    context = system_context.get();
                }

                const byte_t * bytes = nullptr;
                size_t length = 0;

                if (!context->assemblies.find_resource(string_convert<char, char_t>(resource), &bytes, &length))
                {
                    message = "the resource is not found in System.apl";
                    return false;
                }

                text.assign((const char *)bytes, length);
                return true;
            }

            string_t value;
            core::apl_error_t read_error;

            if (!host_pointer->get_document(index, entry, value, read_error))
            {
                message = april_to_utf8(read_error.message);
                return false;
            }

            text = april_to_utf8(value);
            return true;
        };

        return april_lang_run(request, languages, reader);
    }

    // Shows the debug information of an assembly (the resource `<name>.apdb`, or the file next to it): the places of the statements and the locals of the methods.
    // The text is the one that the compiler wrote; --method keeps the methods that have its text in their ids.
    static bool __dump_debug_info(rt_context_t & rt_ctx, const lib::path_t & path, std::ostream & out, const std::string & filter)
    {
        string_t name = string_convert<char, char_t>(path.stem().string());
        const byte_t * bytes = nullptr;
        size_t length = 0;
        std::string text;

        if (rt_ctx.assemblies.find_resource(name + _T(".apdb"), &bytes, &length))
            text.assign((const char *)bytes, length);
        else
        {
            lib::path_t file = path;
            file.replace_extension(".apdb");
            std::ifstream in(file.string(), std::ios::binary);
            if (in)
                text.assign(std::istreambuf_iterator<char>(in), std::istreambuf_iterator<char>());
        }

        if (text.empty())
        {
            out << "no debug information (build with --debug embed or --debug file)" << std::endl;
            return false;
        }

        if (filter.empty())
        {
            out << text;
            return true;
        }

        // The head line, and the methods that have the filter in their ids.
        std::istringstream in(text);
        std::string line;
        bool show = true;
        while (std::getline(in, line))
        {
            if (line.compare(0, 7, "method ") == 0)
                show = line.find(filter) != std::string::npos;
            else if (line.compare(0, 5, "apdb ") != 0 && !show)
                continue;

            if (show || line.compare(0, 5, "apdb ") == 0)
                out << line << "\n";
        }

        return true;
    }

    // Shows the LLVM IR, the xils, or the metadata.
    bool april_xcompiler_t::dump(const std::string & kind, const std::string & filter)
    {
        // The files are assemblies only: the xils and the metadata are read from them, nothing is compiled.
        int file_count = 0, assembly_count = 0;
        lib::path_t system_path, first_assembly;

        __each_files([&](const __path_t & path) {
            file_count++;

            if (file_type_of(path) == compile_file_type_t::assembly)
            {
                assembly_count++;

                if (__get_assembly_name(path) == _T("System"))
                    system_path = path;
                else if (first_assembly.empty())
                    first_assembly = path;
            }
        });

        bool only_assemblies = file_count > 0 && file_count == assembly_count;

        bool from_assemblies = file_count > 0 && file_count == assembly_count;

        if (kind == "xil" && !from_assemblies)
        {
            // The compiler of the methods writes them (see xil_tools.cpp): the files are compiled, not taken from the builds.
            std::string value = filter.empty()? std::string("*") : filter;

            os::set_env("APRIL_DUMP_XIL", value.c_str());

            return check();
        }

        // The languages that the build has (and its libraries): the names, the pattern, the lexicon, and the translation of the sample tree.
        if (kind == "languages")
            return __dump_languages();

        if (kind == "meta" || kind == "xil" || kind == "verify" || kind == "debug")
        {
            string_t output = __options.output_path;

            // System.apl itself: it is not a program, it has no build.
            __build_t build;
            if (!system_path.empty())
                build.main = system_path;
            else
            {
                bool prepared = false;

                try
                {
                    prepared = __prepare_build(build);
                }
                catch (...)
                {
                    // A library that is not a program (System.ScientificComputing.apl) is read as the first of the assemblies: the others are its libraries.
                    if (!only_assemblies || first_assembly.empty())
                        throw;

                    build.main = first_assembly;
                    prepared = true;
                }

                if (!prepared)
                    return false;
            }

            __rt_assembly_provider_t provider(build.main);
            for (auto & assembly : build.assemblies)
                provider.append(assembly.first, assembly.second);

            // Only reads metadata: no managed objects are created, any heap will do.
            rt_context_t rt_ctx(&__xheap, create_heap(&__xheap), &provider);
            rt_assembly_t * main = rt_ctx.assemblies.load_main_assembly();

            bool valid = true;
            auto write = [&](std::ostream & out) {
                if (kind == "xil")
                    dump_assembly_xils(rt_ctx, main, out, filter, &__xheap);
                else if (kind == "verify")
                    valid = verify_assembly_bodies(rt_ctx, main, out, filter, &__xheap);
                else if (kind == "debug")
                    valid = __dump_debug_info(rt_ctx, build.main, out, filter);
                else
                    dump_assembly_metadata(rt_ctx, main, out, filter);
            };

            if (output.empty())
            {
                write(std::cout);
                std::cout.flush();
                return valid;
            }

            std::ofstream out(string_convert<char_t, char>(output), std::ios::binary);
            if (!out)
                throw _ED(__e_t::open_file_failed, output);

            write(out);
            return valid;
        }

        string_t output = __options.output_path;

        __build_t build;
        if (!__prepare_build(build))
            return false;

        std::string ir = __generate_ir(build);

        if (output.empty())
        {
            std::cout << ir;
            std::cout.flush();
            return true;
        }

        std::ofstream out(string_convert<char_t, char>(output), std::ios::binary);
        if (!out)
            throw _ED(__e_t::open_file_failed, output);

        out << ir;
        return true;
    }

    // Returns the path that `build -o` names.
    std::filesystem::path april_xcompiler_t::__output_target(const string_t & output, const __build_t & build, const std::string & extension, const std::string & program)
    {
        // -o is the executable, or the directory of it.
        fs::path target = string_convert<char_t, char>(output);
        std::error_code ec;

        // By default: next to the first source file or project file, with its name.
        fs::path first;
        __each_files([&](const __path_t & path) {
            if (first.empty() && file_type_of(path) != compile_file_type_t::assembly)
                first = fs::path(path.string());
        });

        std::string name = !program.empty()? program : (first.empty()? fs::path(build.main.string()) : first).stem().string();

        if (target.empty())
        {
            fs::path dir = fs::absolute(first, ec).parent_path();
            target = (first.empty()? fs::current_path() : dir) / (name + extension);
        }
        else if (fs::is_directory(target, ec))
        {
            target = target / (name + extension);
        }

        // No "." or ".." in the path.
        return fs::absolute(target, ec).lexically_normal();
    }

    // Makes the object file that the JIT runs.
    bool april_xcompiler_t::warm_jit()
    {
        __build_t build;
        if (!__prepare_build(build))
            return false;

        std::string reason;
        native::jit_backend_t * jit = native::jit_backend_t::load(reason);
        if (jit == nullptr)
            return false;

        __native_object(build, jit);
        return true;
    }

    // The unit as one shared library (see docs/unit-library.md): the objects are linked once with the linker of april, with a stub that has what the
    // library needs of itself, and the offsets of its symbols are written to `<library>.map` (sorted hashes of the names, for the JIT to look them up
    // when a program needs them). Returns false when it cannot be done (the platform, the linker, a symbol that nobody defines): the unit stays objects.
    namespace
    {
        uint64_t __unit_hash(const std::string & name)
        {
            uint64_t h = 14695981039346656037ULL;
            for (unsigned char c : name)
            {
                h ^= c;
                h *= 1099511628211ULL;
            }

            return h;
        }

        // The address that unit `index` of the chain is loaded at: below 4 GB (the units after it have its symbols as absolute addresses of 32 bits), and far
        // enough from the next one for the library that it is.
        const uint64_t __unit_base_start = 0x20000000, __unit_base_step = 0x08000000;

        uint64_t __unit_image_base(size_t index)
        {
            return __unit_base_start + index * __unit_base_step;
        }

        // The symbols of a unit that is made (the names of its symbols.txt) at the addresses where its library is loaded (`base` and the offset of the
        // symbol in its .map): added to `symbols`. False when the unit is not a library.
        bool __read_unit_symbols(const fs::path & dir, const std::string & extension, uint64_t base, std::unordered_map<std::string, uint32_t> & symbols)
        {
            std::ifstream map((dir / ("unit" + extension + ".map")).string(), std::ios::binary);
            char head[24];
            if (!map || !map.read(head, 24) || std::memcmp(head, "APRUNIT2", 8) != 0)
                return false;

            uint32_t count;
            std::memcpy(&count, head + 8, 4);

            std::unordered_map<uint64_t, uint32_t> rows;
            rows.reserve(count);
            for (uint32_t k = 0; k < count; k++)
            {
                char row[16];
                if (!map.read(row, 16))
                    return false;

                uint64_t hash;
                uint32_t offset;
                std::memcpy(&hash, row, 8);
                std::memcpy(&offset, row + 8, 4);
                rows[hash] = offset;
            }

            std::ifstream names((dir / "symbols.txt").string(), std::ios::binary);
            std::string line;
            while (std::getline(names, line))
            {
                if (!line.empty() && line.back() == '\r')
                    line.pop_back();

                auto it = rows.find(__unit_hash(line));
                if (!line.empty() && it != rows.end())
                    symbols[line] = (uint32_t)(base + it->second);
            }

            return true;
        }

        // `index`: the place of the unit in the chain; `earlier`: the symbols of the units before it (their addresses): the unit is linked against them.
        bool __link_unit_library(native::jit_backend_t * jit, const std::vector<std::string> & objects, std::vector<std::string> & symbol_names,
                                 const fs::path & directory, const fs::path & library, bool verbose,
                                 size_t index, const std::unordered_map<std::string, uint32_t> & earlier)
        {
            auto fail = [&](const std::string & why) {
                if (verbose)
                    std::cerr << "The unit is not made as a library: " << why << std::endl;

                return false;
            };

            std::string linker, sysroot;
            if (!os::bundled_toolchain(native::executable_path(), linker, sysroot))
                return fail("there is no linker");

            // What the objects define, and what they need from outside.
            std::set<std::string> defined, undefined;
            for (const std::string & object : objects)
            {
                std::vector<std::string> d, u;
                if (!os::unit_object_symbols(object, d, u))
                    return fail("cannot read the symbols of '" + object + "'");

                defined.insert(d.begin(), d.end());
                undefined.insert(u.begin(), u.end());
            }

            // The calls to the runtime go through a table; the data that the programs define are in the library (the programs only declare them).
            // (the first unit has them: the data that the programs define; the others find them in it)
            std::vector<std::string> calls;
            std::vector<std::string> data;
            if (index == 0)
                data = { "april.exception", "april.yield" };

            std::vector<std::string> absolute_names;
            std::vector<uint32_t> absolute_addresses;

            for (const std::string & name : undefined)
            {
                if (defined.count(name) != 0 || (index == 0 && (name == "april.exc_slot" || name == "april.exception" || name == "april.yield")))
                    continue;

                auto found = earlier.find(name);
                if (found != earlier.end())
                {
                    absolute_names.push_back(name);
                    absolute_addresses.push_back(found->second);
                    continue;
                }

                if (name.compare(0, 13, "april_native_") != 0)
                    return fail("'" + name + "' is not defined");

                calls.push_back(name);
            }

            std::vector<std::string> link_objects = objects;
            fs::path absolute = directory / "earlier.o";
            if (!absolute_names.empty())
            {
                if (!os::unit_absolute_object(absolute.string(), absolute_names, absolute_addresses))
                    return fail("cannot write the symbols of the units before it");

                link_objects.push_back(absolute.string());
            }

            std::string stub_ir = os::unit_stub_ir(calls, data);
            if (stub_ir.empty())
                return fail("this platform has no stub");

            std::vector<std::string> stub_objects;
            std::string error;
            fs::path stub = directory / "stub.o";
            if (!jit->compile({ stub_ir }, 0, stub.string(), std::string(), stub_objects, error, nullptr))
                return fail("the stub: " + error);

            std::vector<std::string> argv = os::unit_link_command(linker, sysroot, link_objects, stub.string(), library.string(), __unit_image_base(index));
            std::string output;
            int code = native::run_process_capture(argv, output);
            std::error_code ec;
            fs::remove(stub, ec);
            fs::remove(absolute, ec);
            if (code != 0 || !fs::is_regular_file(library, ec))
                return fail("the linker: " + output.substr(0, 2000));

            // The names of the unit: the ones that its objects define, and the data that were moved in (the first unit).
            if (index == 0)
            {
                for (const char * name : { "april.exc_slot", "april.exception", "april.yield" })
                {
                    if (std::find(symbol_names.begin(), symbol_names.end(), name) == symbol_names.end())
                        symbol_names.push_back(name);
                }
            }

            std::vector<unsigned int> offsets;
            if (!os::unit_library_offsets(library.string(), symbol_names, offsets))
                return fail("a symbol of the unit is not in the library");

            std::vector<std::pair<uint64_t, uint32_t>> rows;
            for (size_t k = 0; k < symbol_names.size(); k++)
                rows.push_back({ __unit_hash(symbol_names[k]), (uint32_t)offsets[k] });

            std::sort(rows.begin(), rows.end());
            for (size_t k = 1; k < rows.size(); k++)
            {
                if (rows[k].first == rows[k - 1].first)
                    return fail("two names have the same hash");
            }

            std::ofstream out(library.string() + ".map", std::ios::binary | std::ios::trunc);
            // The head: the name, the number of rows, and the address that the library asks to be loaded at (the JIT does not use the unit when it is somewhere else).
            uint32_t count = (uint32_t)rows.size(), zero = 0;
            uint64_t base = __unit_image_base(index);
            out.write("APRUNIT2", 8);
            out.write((const char *)&count, 4);
            out.write((const char *)&zero, 4);
            out.write((const char *)&base, 8);
            for (const auto & row : rows)
            {
                out.write((const char *)&row.first, 8);
                out.write((const char *)&row.second, 4);
                out.write((const char *)&zero, 4);
            }

            return (bool)out;
        }
    }

    // Makes the units of the libraries that were given (System, and the libraries of april up to the last one): the chain of units, each made over the
    // ones before it.
    bool april_xcompiler_t::make_unit(bool force)
    {
        __making_unit = true;
        __making_index = 0;

        __build_t build;
        if (!__prepare_build(build))
            return false;

        size_t count = __unit_assemblies(build).size();
        if (count == 0)
        {
            std::cerr << "System.apl is not found" << std::endl;
            return false;
        }

        for (size_t index = 0; index < count; index++)
        {
            if (!__make_one_unit(build, index, force))
                return false;
        }

        return true;
    }

    // Makes the unit of an assembly of the chain: the build of a program that has nothing, whose module has all that the assembly defines (and not what the
    // units before it have), in the object files of the cache. The directory units/<key> of the cache has the names that it defines and the list of its
    // objects; it is made apart and renamed when it is complete, so a build that looks for it finds it complete or not at all.
    bool april_xcompiler_t::__make_one_unit(const __build_t & whole, size_t index, bool force)
    {
        std::string reason;
        native::jit_backend_t * jit = native::jit_backend_t::load(reason);

        if (jit == nullptr)
        {
            std::cerr << "There is no JIT: " << reason << std::endl;
            return false;
        }

        __making_unit = true;
        __making_index = index;

        // Each unit has its own directory in the build (its names, its list of objects).
        __build_t build = whole;
        {
            fs::path own = fs::path(whole.dir.string()) / ("unit-" + std::to_string(index));
            std::error_code made;
            fs::create_directories(own, made);
            build.dir = lib::path_t(own.string());
        }

        auto unit_set = __unit_assemblies(build);
        std::vector<std::string> keys = __unit_keys(unit_set);
        if (keys.size() != unit_set.size() || index >= keys.size())
        {
            std::cerr << "System.apl is not found" << std::endl;
            return false;
        }

        std::string key = keys[index];
        std::string unit_names = unit_set[index].first;

        fs::path root = cache_root();
        fs::path dir = root / "units" / key;
        std::error_code ec;

        // The lock of the background precompile goes when the unit is made; when it is not, it says so (the automatic attempt waits a day).
        struct __lock_t
        {
            fs::path path;
            bool done = false;

            ~__lock_t()
            {
                std::error_code e;

                if (done)
                {
                    fs::remove_all(path, e);
                }
                else
                {
                    fs::create_directories(path, e);
                    std::ofstream(( path / "failed").string()) << "failed\n";
                }
            }
        } lock { __unit_lock(key) };

        if (!force && fs::is_regular_file(dir / "program.objects", ec))
        {
            if (__options.progress)
                std::cerr << "The unit of " << unit_names << " is made (" << dir.string() << ")" << std::endl;

            lock.done = true;
            return true;
        }

        if (__options.progress)
            std::cerr << "Making the unit of " << unit_names << " for this machine (it takes about half a minute)..." << std::endl;

        std::vector<std::string> objects = __native_object(build, jit);

        fs::path symbols = fs::path(build.dir.string()) / "symbols.txt";
        if (!fs::is_regular_file(symbols, ec) || objects.empty())
        {
            std::cerr << "Error: the unit was not made" << std::endl;
            return false;
        }

        fs::path part = dir;
        part += ".tmp";
        fs::remove_all(part, ec);
        fs::create_directories(part, ec);

        fs::copy_file(symbols, part / "symbols.txt", fs::copy_options::overwrite_existing, ec);
        if (ec)
        {
            std::cerr << "Error: cannot write '" << part.string() << "': " << ec.message() << std::endl;
            return false;
        }

        // One library instead of the objects when it can be made (APRIL_UNIT_OBJECTS=1: the objects, for comparison).
        std::vector<std::string> listed = objects;
        {
            std::vector<std::string> names;
            std::ifstream in((part / "symbols.txt").string(), std::ios::binary);
            std::string line;
            while (std::getline(in, line))
            {
                if (!line.empty() && line.back() == '\r')
                    line.pop_back();

                if (!line.empty())
                    names.push_back(line);
            }

            const char * as_objects = std::getenv("APRIL_UNIT_OBJECTS");
            std::string extension = os::shared_library_extension();
            fs::path library = part / ("unit" + extension);

            // The symbols of the units before it, at the addresses where they are loaded: this unit is linked against them.
            std::unordered_map<std::string, uint32_t> earlier;
            for (size_t k = 0; k < index; k++)
            {
                if (!__read_unit_symbols(root / "units" / keys[k], extension, __unit_image_base(k), earlier))
                {
                    std::cerr << "Error: the unit of " << unit_set[k].first << " is not a library" << std::endl;
                    return false;
                }
            }

            bool linked = (as_objects == nullptr || *as_objects == 0)
                          && __link_unit_library(jit, objects, names, part, library, __options.progress, index, earlier);

            if (!linked && index > 0)
            {
                std::cerr << "Error: the unit of " << unit_names << " cannot be made as a library" << std::endl;
                return false;
            }

            if (linked && fs::file_size(library, ec) >= __unit_base_step)
            {
                std::cerr << "Error: the library of the unit of " << unit_names << " is too big" << std::endl;
                return false;
            }

            if (linked)
            {
                // The names that the unit defines now include the data that were moved into it.
                std::ofstream out((part / "symbols.txt").string(), std::ios::binary | std::ios::trunc);
                for (const std::string & name : names)
                    out << name << "\n";

                listed = { (dir / ("unit" + extension)).string() };
            }
        }

        {
            std::ofstream out((part / "program.objects").string(), std::ios::binary);
            for (const std::string & object : listed)
                out << object << "\n";
        }

        // The stamp of the compiler and the JIT of the unit: the units of the other versions of april are not used any more (the ones of other sets of
        // libraries, or of other versions of them, stay: the newest few).
        std::string stamp;
        {
            hasher_t hasher;
            hasher.add(std::string("april-unit-stamp"));
            __add_compiler_stamps(hasher);
            __add_stamp(hasher, native::jit_library_path());
            hasher.add((uint64_t)__options.native_optimize);
            stamp = hasher.hex();
            std::ofstream(( part / "stamp.txt").string(), std::ios::binary) << stamp << "\n";
            std::ofstream(( part / "assemblies.txt").string(), std::ios::binary) << unit_names << "\n";
        }

        {
            std::vector<std::pair<fs::file_time_type, fs::path>> others;

            for (fs::directory_iterator it(root / "units", ec), end; !ec && it != end; it.increment(ec))
            {
                if (!it->is_directory(ec) || it->path() == part || it->path().extension() == ".lock")
                    continue;

                std::ifstream in((it->path() / "stamp.txt").string(), std::ios::binary);
                std::string other;
                std::getline(in, other);
                if (!other.empty() && other.back() == '\r')
                    other.pop_back();

                if (other != stamp)
                    fs::remove_all(it->path(), ec);
                else
                    others.push_back({ fs::last_write_time(it->path(), ec), it->path() });
            }

            std::sort(others.begin(), others.end(), [](const auto & a, const auto & b) { return a.first > b.first; });
            for (size_t k = 24; k < others.size(); k++)
                fs::remove_all(others[k].second, ec);
        }

        fs::rename(part, dir, ec);
        if (ec)
        {
            std::cerr << "Error: cannot make '" << dir.string() << "': " << ec.message() << std::endl;
            return false;
        }

        if (__options.progress)
            std::cerr << "The unit of " << unit_names << " is ready (" << dir.string() << ")" << std::endl;

        lock.done = true;
        return true;
    }

    // Compiles, and builds a program that starts with the JIT.
    bool april_xcompiler_t::compile_jit()
    {
        auto began = std::chrono::steady_clock::now();
        string_t output = __options.output_path;

        __build_t build;
        __every_program = true;
        if (!__prepare_build(build))
            return false;

        std::error_code ec;
        std::string ext = os::executable_extension();
        if (ext != ".exe")
            ext.clear();

        // Every project that is a program has its own program, with the name of the project (April.Ide: April.Ide.exe). `-o` names the file when there is one program.
        std::vector<std::string> names;
        if (!__options.execute_assembly.empty())
            names.push_back(string_convert<char_t, char>(__options.execute_assembly));
        else
            for (const string_t & name : build.executables)
                names.push_back(string_convert<char_t, char>(name));

        if (names.empty())
            names.push_back(std::string());

        std::vector<fs::path> targets;
        for (const std::string & name : names)
        {
            // A name of the assembly that is in a directory: the file `-o` says is taken when it is the one program.
            bool file_named = !output.empty() && names.size() == 1 && !fs::is_directory(fs::path(string_convert<char_t, char>(output)), ec);
            targets.push_back(file_named? __output_target(output, build, ext) : __output_target(output, build, ext, name));
        }

        if (names.size() > 1 && !output.empty() && !fs::is_directory(fs::path(string_convert<char_t, char>(output)), ec))
        {
            std::cerr << "Error: the build has " << names.size() << " programs, '-o' has to be a directory" << std::endl;
            return false;
        }

        fs::path target = targets[0];

        // The assemblies are next to the program, and what the program starts is in the program (--whole: the assemblies too).
        fs::path directory = target.parent_path();
        if (directory.empty())
            directory = ".";

        fs::create_directories(directory, ec);
        if (ec)
        {
            std::cerr << "Error: cannot make '" << directory.string() << "': " << ec.message() << std::endl;
            return false;
        }

        // The assemblies that the build made are copied next to the program (the times are kept: the cache of the JIT names a build by them); those that were given
        // stay where they are, the ones of the libraries of april (System.Forms.apl ...) are not carried by --whole, the others are.
        fs::path built = fs::path(build.dir.string());
        fs::path april_lib = fs::path(os::executable_path()).parent_path() / "lib";
        std::vector<std::string> launch_files, absolute_files;
        std::vector<fs::path> copies;
        std::vector<os::launcher_file_t> carried;

        auto same_content = [](const fs::path & a, const fs::path & b) {
            std::error_code e;
            if (fs::file_size(a, e) != fs::file_size(b, e) || e)
                return false;

            std::ifstream x(a.string(), std::ios::binary), y(b.string(), std::ios::binary);
            std::istreambuf_iterator<char> ix(x), iy(y), end;
            return std::equal(ix, end, iy);
        };

        auto add_assembly = [&](const fs::path & path, bool is_main) {
            std::error_code e;
            fs::path source = fs::absolute(path, e).lexically_normal();
            std::string text = source.string();

            // Compared by the elements of the paths: the separators of the two may differ (a forward slash from the cache setting, a backslash from the normal form).
            fs::path relative = source.lexically_relative(fs::absolute(built, e).lexically_normal());
            bool made = !relative.empty() && *relative.begin() != "..";

            fs::path lib_relative = source.lexically_relative(fs::absolute(april_lib, e).lexically_normal());
            bool system_library = !lib_relative.empty() && *lib_relative.begin() != "..";

            if (__options.whole && (made || !system_library))
            {
                // Carried by the program: it is where it is now for the work of this build, and taken out next to the program at its first start.
                for (const os::launcher_file_t & file : carried)
                {
                    if (file.name == source.filename().string())
                        throw native::driver_error_t("two assemblies have the name '" + file.name + "'");
                }

                carried.push_back({ source.filename().string(), text });
                launch_files.push_back("@" + source.filename().string());
            }
            else if (made)
            {
                fs::path copy = directory / source.filename();

                // An assembly of the same name that is there and is the same is left (and its time); another one (an older build, or a program of
                // the same name) is replaced without a word.
                if (!fs::exists(copy, e) || !same_content(source, copy))
                {
                    fs::copy_file(source, copy, fs::copy_options::overwrite_existing, e);
                    if (e)
                        throw native::driver_error_t("cannot write '" + copy.string() + "': " + e.message());

                    fs::last_write_time(copy, fs::last_write_time(source, e), e);
                }

                text = copy.string();
                launch_files.push_back("@" + source.filename().string());
                copies.push_back(copy);
            }
            else
            {
                launch_files.push_back(text);
            }

            // The main assembly is the first one: the program that runs them takes it, unless another is asked for.
            (void)is_main;
            absolute_files.push_back(text);
        };

        try
        {
            add_assembly(fs::path(build.main.string()), true);

            for (auto & assembly : build.assemblies)
            {
                // System.apl is every program's: it is not named.
                if (fs::path(assembly.second.string()) != fs::path(build.main.string()) && fs::path(assembly.second.string()).filename() != "System.apl")
                    add_assembly(fs::path(assembly.second.string()), false);
            }
        }
        catch (const native::driver_error_t & e)
        {
            std::cerr << "Error: " << e.what() << std::endl;
            return false;
        }

        // The april that runs the programs.
        std::string april = native::executable_path();
        std::string home = fs::path(april).parent_path().string();

        for (size_t program = 0; program < targets.size(); program++)
        {
            // With more than one program in the build each says which assembly it starts.
            std::string execute = names[program];
            if (names.size() == 1 && __options.execute_assembly.empty())
                execute.clear();

            std::vector<std::string> run_arguments = { "--jit" };
            if (!execute.empty())
            {
                run_arguments.push_back("--execute");
                run_arguments.push_back(execute);
            }

            for (const std::string & file : absolute_files)
                run_arguments.push_back(file);

            std::string launch_text;
            {
                std::ostringstream out;
                out << "april=" << home << "\n";
                out << "arg=--jit\n";

                if (!execute.empty())
                    out << "arg=--execute\narg=" << execute << "\n";

                for (const std::string & file : launch_files)
                    out << "file=" << file << "\n";

                launch_text = out.str();
            }

            std::string error;
            if (!os::make_launcher(targets[program].string(), __windows_application, launch_text, carried, run_arguments, error))
            {
                std::cerr << "Error: " << error << std::endl;
                return false;
            }

            // The first start is not slow: the object file of the program is made now (the same files, the same cache). It is made for the first program only: the JIT
            // of this process cannot make a second one; the others make theirs at their first start.
            if (program == 0)
            {
                april_options_t::compile_options_t options = __options;
                options.files.clear();
                for (const std::string & file : absolute_files)
                    options.files.push_back(string_convert<char, char_t>(file));

                options.native = false;
                options.jit = false;
                options.output_path.clear();
                options.execute_assembly = string_convert<char, char_t>(execute);

                try
                {
                    if (__options.progress)
                        std::cerr << "Preparing " << targets[program].filename().string() << " for a quick first start..." << std::endl;

                    if (!april_xcompiler_t(options).warm_jit() && __options.verbose)
                        std::cerr << "The object file of the program is made at its first start (no JIT here)" << std::endl;
                }
                catch (const logic_error_t<native::native_error_code_t> & e)
                {
                    if (__options.verbose)
                        std::wcerr << _T("The object file of the program is made at its first start: ") << e.get_message() << std::endl;
                }
                catch (...)
                {
                    if (__options.verbose)
                        std::cerr << "The object file of the program is made at its first start" << std::endl;
                }
            }
        }

        for (const fs::path & built_program : targets)
            std::cout << "Built " << built_program.string() << (&built_program == &targets.back()? " in " + __time_text(began) : std::string()) << std::endl;
        return true;
    }

    // Compiles, and builds a native executable.
    bool april_xcompiler_t::compile_native()
    {
        auto began = std::chrono::steady_clock::now();
        string_t output = __options.output_path;

        __build_t build;
        if (!__prepare_build(build))
            return false;

        std::string exe;
        try
        {
            exe = __native_executable(build);
        }
        catch (const native::driver_error_t & e)
        {
            std::cerr << "Error: " << e.what() << std::endl;
            return false;
        }

        std::string ext = fs::path(exe).extension().string();
        if (ext != ".exe")
            ext.clear();

        std::error_code ec;
        fs::path target = __output_target(output, build, ext);

        fs::copy_file(exe, target, fs::copy_options::overwrite_existing, ec);
        if (ec)
        {
            std::cerr << "Error: cannot write '" << target.string() << "': "
                      << ec.message() << std::endl;
            return false;
        }

        std::cout << "Built " << target.string() << " in " << __time_text(began) << std::endl;
        return true;
    }

    // Runs the main assembly of the build with the interpreter.
    bool april_xcompiler_t::__run_interpreter(const __build_t & build, const std::vector<std::string> & args)
    {
        // The command line of the program: its name, then its arguments.
        {
            std::vector<std::string> words = { "program" };
            words.insert(words.end(), args.begin(), args.end());

            rtlib::set_program_arguments(words);
        }

        __rt_assembly_provider_t provider(build.main);

        for (auto & assembly : build.assemblies)
            provider.append(assembly.first, assembly.second);

        // Uses the garbage collected heap by default;
        // APRIL_GC=0 switches back to the never-freeing default heap.
        const char * gc_env = std::getenv("APRIL_GC");
        rt_heap_t * heap = (gc_env != nullptr && *gc_env == '0')
                ? create_heap(&__xheap)
                : create_gc_heap(&__xheap);

        rt_context_t rt_ctx(&__xheap, heap, &provider);
        if (!exec::execute(rt_ctx))
        {
            // An exception that nothing caught.
            std::cout.flush();
            std::exit(exit_uncaught);
        }

        // The result of Main (Environment.ExitCode) is the exit code.
        int code = rtlib::program_exit_code();
        if (code != 0)
        {
            std::cout.flush();
            std::exit(code);
        }

        return true;
    }

    ////////// ////////// ////////// ////////// /////////
    // april env, april cache

    // What april finds in the system.
    // Writes the sample tree of the tests of the languages that are written in April.
    bool april_write_lang_tree_sample(const string_t & path)
    {
        if (path.empty())
        {
            std::cerr << "ERROR: the sample tree needs an output file: -o <file>" << std::endl;
            return false;
        }

        std::vector<uint8_t> block = compile::make_lang_tree_sample();
        std::ofstream out(std::filesystem::path(path), std::ios::binary);
        out.write((const char *)block.data(), (std::streamsize)block.size());

        return (bool)out;
    }

    // The text as ASCII: a character that is not ASCII is written as \uXXXX (the output does not depend on a code page).
    static std::string __ascii(const string_t & s)
    {
        std::string result;
        for (char_t c : s)
        {
            if (c < 127 && (c >= 32 || c == 10 || c == 9))
            {
                result.push_back((char)c);
            }
            else
            {
                char buffer[16];
                std::snprintf(buffer, sizeof(buffer), "\\u%04x", (unsigned)c);
                result += buffer;
            }
        }

        return result;
    }

    // Writes the tokens that a lexicon reads from a code.
    bool april_dump_lexicon(const std::vector<string_t> & files, const string_t & literals)
    {
        if (files.size() != 2)
        {
            std::cerr << "ERROR: dump lexicon needs the file of the lexicon and the file of the code" << std::endl;
            return false;
        }

        auto read = [](const string_t & path, string_t & text) {
            std::ifstream in(std::filesystem::path(path), std::ios::binary);
            if (!in)
                return false;

            std::string bytes((std::istreambuf_iterator<char>(in)), std::istreambuf_iterator<char>());
            text = string_convert<char, char_t>(bytes);
            return true;
        };

        string_t lexicon_text, code;
        if (!read(files[0], lexicon_text) || !read(files[1], code))
        {
            std::cerr << "ERROR: cannot read the files" << std::endl;
            return false;
        }

        // The literals of the pattern, separated by spaces.
        std::vector<string_t> words;
        {
            string_t word;
            for (char_t c : literals)
            {
                if (c == _T(' '))
                {
                    if (!word.empty())
                        words.push_back(word);

                    word.clear();
                }
                else
                    word.push_back(c);
            }

            if (!word.empty())
                words.push_back(word);
        }

        compile::lexicon_error_t error;
        auto lexicon = compile::lexicon_t::parse(lexicon_text, words, error);
        if (lexicon == nullptr)
        {
            std::cout << "lexicon error " << error.line << ":" << error.column << " " << __ascii(error.message) << std::endl;
            return false;
        }

        if (lexicon->is_base())
        {
            std::cout << "base " << __ascii(lexicon->base_name()) << std::endl;
            return true;
        }

        std::vector<compile::lexicon_token_t> tokens;
        bool ok = lexicon->tokenize(code.c_str(), code.length(), tokens, error);

        // APRIL_PROBE_READ=1: the code is read at a place too (lexicon_t::reader), it must give the same tokens (docs/common-lexer.md L1).
        if (std::getenv("APRIL_PROBE_READ") != nullptr)
        {
            std::unique_ptr<compile::lexicon_reader_t> reader = lexicon->reader(code.c_str(), code.length());
            compile::lexicon_state_t state;
            compile::lexicon_read_t read;
            size_t position = 0, index = 0;
            bool failed = false, same = true;

            while (reader->read_at(position, state, read))
            {
                position = read.begin + read.length;

                if (read.comment)
                    continue;

                if (read.unreadable || read.unclosed)
                {
                    failed = true;
                    break;
                }

                if (index >= tokens.size() || tokens[index].kind != read.kind || tokens[index].begin != read.begin || tokens[index].length != read.length)
                    same = false;

                index++;
                state = read.state;
            }

            if (!same || index != tokens.size() || failed == ok)
                std::cerr << "PROBE MISMATCH: " << index << " tokens read at a place, " << tokens.size() << " in a row" << std::endl;
        }

        for (const compile::lexicon_token_t & token : tokens)
        {
            std::cout << __ascii(lexicon->kinds()[token.kind]) << " '" << __ascii(string_t(code, token.begin, token.length)) << "' "
                      << token.line << ":" << token.column << "\n";
        }

        if (!ok)
            std::cout << "error " << error.line << ":" << error.column << " " << __ascii(error.message) << std::endl;

        std::cout.flush();
        return ok;
    }

    bool april_show_environment()
    {
        auto line = [](const char * name, const std::string & value) {
            std::string label = std::string(name) + ":";
            label.resize(std::max<size_t>(label.size() + 1, 14), ' ');

            std::cout << label << value << std::endl;
        };

        line("version", string_convert<char_t, char>(JC_VERSION));
        line("april", native::executable_path());

        try
        {
            line("System.apl", find_system_assembly().string());
        }
        catch (const std::exception &)
        {
            line("System.apl", "not found");
        }
        catch (const error_t &)
        {
            line("System.apl", "not found");
        }

        line("cache", cache_root().string());

        std::string jit = native::jit_library_path();
        line("jit", jit.empty()? std::string("not available") : jit);

        // The static libraries of the native executables, and clang.
        // The bundled toolchain (the linker and the libraries next to april: no compiler is needed for a native executable of the JIT), else the
        // directory of the static libraries that clang links with.
        bool bundled = false;
        {
            std::string linker, sysroot;
            if (!jit.empty() && os::bundled_toolchain(native::executable_path(), linker, sysroot))
            {
                bundled = true;
                line("native", "bundled linker (" + sysroot + ")");
            }
            else
            {
                try
                {
                    line("native libs", native::find_libs_dir(native::build_options_t()));
                }
                catch (const native::driver_error_t &)
                {
                    line("native libs", "not found");
                }
            }
        }

        {
            const char * env = std::getenv("CLANG");
            std::string clang = env != nullptr && *env != 0? std::string(env) : std::string("clang++");

            std::string version = "not found";
            try
            {
                std::string output;
                if (native::run_process_capture({ clang, "--version" }, output) == 0)
                {
                    int major = native::parse_clang_major_version(output);
                    version = major > 0? "version " + std::to_string(major) : std::string("found");
                }
            }
            catch (const native::driver_error_t &)
            {
                // Not found.
            }

            // With the bundled linker clang is not needed: it is only used when --clang or CLANG is given.
            if (bundled && version == "not found")
                line("clang", "not needed (the bundled linker links the native programs)");
            else
                line("clang", clang + " (" + version + ")");
        }

        // The variables of the environment that april reads.
        static const char * names[] = {
            "APRIL_CACHE", "APRIL_SYSTEM", "APRIL_LIBS", "CLANG", "APRIL_GC", "APRIL_GC_THRESHOLD", "APRIL_GC_STRESS", "APRIL_GC_POISON",
            "APRIL_GC_SPANS", "APRIL_DUMP_IR", "APRIL_DUMP_XIL", "APRIL_XIL_OPT", "APRIL_NO_XIL_OPT", "APRIL_VERIFY_XIL", "APRIL_XIL_STATS",
        };

        for (const char * name : names)
        {
            if (const char * value = std::getenv(name))
                line(name, value);
        }

        return true;
    }

    namespace
    {
        // A build of the cache.
        struct __cache_entry_t
        {
            fs::path        path;
            std::string     key;
            std::string     main;
            std::vector<std::string> asms;
            uint64_t        bytes = 0;
            double          days = 0;
        };

        // Returns whether the name is the key of a build: 32 hexadecimal digits.
        bool __is_build_key(const std::string & name)
        {
            if (name.size() != 32)
                return false;

            for (char c : name)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')))
                    return false;
            }

            return true;
        }

        // Removes the object files that no build of the cache has (`objects` of the root) and that were not made in the last
        // `grace_days` days (a build that is being made has them before its list). Returns the number and the bytes.
        void __remove_unreferenced_objects(const fs::path & root, double grace_days, size_t & count, uint64_t & bytes)
        {
            std::error_code ec;
            std::set<std::string> kept;

            for (fs::directory_iterator it(root, ec), end; !ec && it != end; it.increment(ec))
            {
                if (!it->is_directory(ec) || !__is_build_key(it->path().filename().string()))
                    continue;

                std::ifstream in((it->path() / "program.objects").string(), std::ios::binary);
                std::string line;
                while (std::getline(in, line))
                {
                    if (!line.empty())
                        kept.insert(fs::path(line).filename().string());
                }
            }

            // The objects of the units.
            for (fs::directory_iterator it(root / "units", ec), end; !ec && it != end; it.increment(ec))
            {
                std::ifstream in((it->path() / "program.objects").string(), std::ios::binary);
                std::string line;
                while (std::getline(in, line))
                {
                    if (!line.empty())
                        kept.insert(fs::path(line).filename().string());
                }
            }

            auto now = fs::file_time_type::clock::now();

            for (fs::directory_iterator it(root / "objects", ec), end; !ec && it != end; it.increment(ec))
            {
                if (!it->is_regular_file(ec) || kept.count(it->path().filename().string()) != 0)
                    continue;

                double days = std::chrono::duration<double, std::ratio<86400>>(now - fs::last_write_time(it->path(), ec)).count();
                if (days < grace_days)
                    continue;

                uint64_t size = (uint64_t)it->file_size(ec);
                if (fs::remove(it->path(), ec))
                {
                    count++;
                    bytes += size;
                }
            }
        }

        // The size of a number of bytes as a text.
        std::string __size_text(uint64_t bytes)
        {
            char buffer[32];
            if (bytes >= 1024ULL * 1024)
                std::snprintf(buffer, sizeof(buffer), "%.1f MB", bytes / (1024.0 * 1024));
            else
                std::snprintf(buffer, sizeof(buffer), "%.1f KB", bytes / 1024.0);

            return buffer;
        }
    }

    // The builds of the programs that were run.
    bool april_manage_cache(const std::string & action, int older_than_days, const std::string & assemblies)
    {
        fs::path root = cache_root();

        if (action == "path")
        {
            std::cout << root.string() << std::endl;
            return true;
        }

        std::vector<__cache_entry_t> entries;
        std::error_code ec;

        for (fs::directory_iterator it(root, ec), end; !ec && it != end; it.increment(ec))
        {
            std::string name = it->path().filename().string();
            if (!it->is_directory(ec) || !__is_build_key(name))
                continue;

            __cache_entry_t entry;
            entry.path = it->path();
            entry.key = name;

            for (fs::recursive_directory_iterator file(entry.path, ec), file_end; !ec && file != file_end; file.increment(ec))
            {
                if (file->is_regular_file(ec))
                    entry.bytes += (uint64_t)file->file_size(ec);
            }

            // The time of the build: the one of its manifest.
            fs::path manifest = entry.path / "manifest.txt";
            auto time = fs::last_write_time(fs::is_regular_file(manifest, ec)? manifest : entry.path, ec);
            entry.days = std::chrono::duration<double, std::ratio<86400>>(fs::file_time_type::clock::now() - time).count();

            std::ifstream in(manifest.string(), std::ios::binary);
            std::string text;
            while (std::getline(in, text))
            {
                if (text.compare(0, 5, "main=") == 0)
                    entry.main = fs::path(text.substr(5)).filename().string();
                else if (text.compare(0, 4, "asm=") == 0)
                {
                    size_t tab = text.find('\t');
                    entry.asms.push_back(text.substr(4, tab == std::string::npos? std::string::npos : tab - 4));
                }
            }

            entries.push_back(entry);
        }

        std::sort(entries.begin(), entries.end(), [](const __cache_entry_t & a, const __cache_entry_t & b) {
            return a.days < b.days;
        });

        if (action == "list")
        {
            uint64_t total = 0;

            for (const __cache_entry_t & entry : entries)
            {
                char age[32];
                std::snprintf(age, sizeof(age), "%.1f days", entry.days);

                std::cout << entry.key << "  " << __size_text(entry.bytes) << "  " << age << "  " << entry.main << std::endl;
                total += entry.bytes;
            }

            std::cout << entries.size() << " builds, " << __size_text(total) << " in " << root.string() << std::endl;

            // The object files that the builds of the big programs share (see `objects`).
            uint64_t shared_bytes = 0;
            size_t shared_count = 0;

            for (fs::directory_iterator it(root / "objects", ec), end; !ec && it != end; it.increment(ec))
            {
                if (it->is_regular_file(ec))
                {
                    shared_bytes += (uint64_t)it->file_size(ec);
                    shared_count++;
                }
            }

            if (shared_count > 0)
                std::cout << shared_count << " shared object files, " << __size_text(shared_bytes) << std::endl;

            return true;
        }

        // clean: the builds only (the directories that have the key of a build as their names).
        size_t count = 0;
        uint64_t freed = 0;

        std::vector<std::string> wanted;
        {
            std::string word;
            for (char c : assemblies + ";")
            {
                if (c == ',' || c == ';')
                {
                    if (!word.empty())
                        wanted.push_back(word);
                    word.clear();
                }
                else
                    word += c;
            }
        }

        for (const __cache_entry_t & entry : entries)
        {
            if (older_than_days >= 0 && entry.days < older_than_days)
                continue;

            if (!wanted.empty())
            {
                bool found = false;
                for (const std::string & name : entry.asms)
                    found = found || std::find(wanted.begin(), wanted.end(), name) != wanted.end();

                if (!found)
                    continue;
            }

            fs::remove_all(entry.path, ec);
            if (!ec)
            {
                count++;
                freed += entry.bytes;
            }
        }

        // The shared object files that none of the builds that are left has.
        size_t objects = 0;
        __remove_unreferenced_objects(root, 0, objects, freed);

        std::cout << "removed " << count << " builds, " << objects << " object files, " << __size_text(freed) << std::endl;
        return true;
    }

    // `april precompile`.
    bool april_precompile(bool progress, bool force, const std::vector<std::string> & libraries)
    {
        fs::path dir = cache_root() / "units";
        std::error_code ec;
        fs::create_directories(dir, ec);

        // The program that the unit is made from: it has nothing, the unit is made of the library.
        fs::path source = dir / "unit.cs";
        const std::string text = "import System;\nusing System;\n\nclass UnitProgram\n{\n    static void Main() { }\n}\n";

        {
            std::ifstream in(source.string(), std::ios::binary);
            std::string current((std::istreambuf_iterator<char>(in)), std::istreambuf_iterator<char>());

            if (current != text)
            {
                std::ofstream out(source.string(), std::ios::binary | std::ios::trunc);
                out << text;
            }
        }

        __compile_options_t options;
        options.files.push_back(string_convert<char, char_t>(source.string()));

        // The libraries that the unit has besides System: their files, as a program is given them.
        for (const std::string & library : libraries)
            options.files.push_back(string_convert<char, char_t>(library));

        options.optimize = 0;
        options.progress = progress;

        try
        {
            april_xcompiler_t compiler(options);
            return compiler.make_unit(force);
        }
        catch (const std::exception & e)
        {
            std::cerr << "Error: " << e.what() << std::endl;
            return false;
        }
    }

    // Frees the cache of what is not used any more: the builds that were not used for 30 days (APRIL_CACHE_KEEP_DAYS), then
    // the object files that none of the builds has (a day later: another build may be making them). `current` is the build
    // that is being made. Called after a program was compiled, so it costs nothing to the runs that find their builds.
    void april_collect_cache(const fs::path & root, const fs::path & current)
    {
        double keep_days = 30;
        if (const char * env = std::getenv("APRIL_CACHE_KEEP_DAYS"))
        {
            if (*env != 0)
                keep_days = std::atof(env);
        }

        std::error_code ec;
        auto now = fs::file_time_type::clock::now();

        // The days since the file or the directory was written (a very big number if it is not there).
        auto age = [&](const fs::path & path) {
            std::error_code e;
            auto time = fs::last_write_time(path, e);
            return e? 1e9 : std::chrono::duration<double, std::ratio<86400>>(now - time).count();
        };

        for (fs::directory_iterator it(root, ec), end; !ec && it != end; it.increment(ec))
        {
            std::string name = it->path().filename().string();
            if (!it->is_directory(ec) || !__is_build_key(name) || it->path() == current)
                continue;

            // A build is used when its program is run (see __native_object), or made.
            double days = std::min({ age(it->path() / "manifest.txt"), age(it->path() / "program.objects"), age(it->path()) });
            if (days >= keep_days)
                fs::remove_all(it->path(), ec);
        }

        size_t count = 0;
        uint64_t bytes = 0;
        __remove_unreferenced_objects(root, 1, count, bytes);
    }

    ////////// ////////// ////////// ////////// /////////

    // Determines the compile type.
    compile_file_type_t april_xcompiler_t::__determine_compile_type()
    {
        compile_file_type_t file_type = compile_file_type_t::none;

        __each_files([&](const __path_t & path) {

            compile_file_type_t file_type0 = file_type_of(path);
            if (file_type0 == compile_file_type_t::assembly)
            {
                // System.apl is used by every program, it is added by the compiler.
                if (__get_assembly_name(path) == _T("System"))
                    throw _ED(__e_t::system_assembly_specified, path);

                __record_assembly(path);
            }
            else
            {
                if (file_type == compile_file_type_t::none)
                    file_type = file_type0;
                else if (file_type != file_type0)
                    throw _ED(__e_t::mixture_file_types, _F(_T("%1%, %2%"), file_type, file_type0));
            }
        });

        return file_type;
    }

    // Enums all files.
    template<typename f_t> void april_xcompiler_t::__each_files(f_t f)
    {
        for (const string_t & file : __options.files)
        {
            each_files(file, f, true);
        }
    }

    // Enables the analysis of the null states for the files of the project: the project says
    // it, or the option --nullable.
    void april_xcompiler_t::__enable_nullable(project_t * project, bool project_nullable)
    {
        if (!project_nullable && !__options.nullable)
            return;

        for (file_t * file : project->files())
            core::enable_nullable_by_default(static_cast<const code_file_t *>(file));
    }

    // Defines the symbols of the project and of the option -D for the files of the project.
    void april_xcompiler_t::__define_symbols(project_t * project, const std::vector<string_t> & project_defines)
    {
        if (project_defines.empty() && __options.defines.empty())
            return;

        for (file_t * file : project->files())
        {
            core::define_symbols(static_cast<const code_file_t *>(file), project_defines);
            core::define_symbols(static_cast<const code_file_t *>(file), __options.defines);
        }
    }

    // Compile solutions.
    bool april_xcompiler_t::__compile_solutions()
    {
        bool result = true;

        __each_files([&](const __path_t & path) {
            if (file_type_of(path) == compile_file_type_t::solution)
            {
                if (!__compile_solution((solution_config_t *)parse_config(&__xheap, path)))
                    result = false;
            }
        });

        return result;
    }

    // The files of the resources of a project, with the names that Resource.GetBytes takes: the name of the project, and
    // the path from the directory of the project with . in place of the separators (System.Text.gb18030.bin); or the
    // name of the config, when the path is one file.
    static std::vector<std::pair<string_t, lib::path_t>> __resource_files(project_config_t * config)
    {
        std::vector<std::pair<string_t, lib::path_t>> result;

        for (const resource_config_t & resource : config->resources)
        {
            std::vector<lib::path_t> files;

            // A directory takes all its files, the ones of its subdirectories too (native/windows-x64/lib.dll: the native parts of a library).
            std::error_code directory_ec;
            if (fs::is_directory(fs::path(resource.path.string()), directory_ec))
            {
                for (fs::recursive_directory_iterator it(fs::path(resource.path.string()), directory_ec), end; !directory_ec && it != end; it.increment(directory_ec))
                {
                    if (it->is_regular_file() && !is_hidden_file(lib::path_t(it->path().string())))
                        files.push_back(lib::path_t(fs::absolute(it->path()).string()));
                }
            }
            else
            {
                each_files(resource.path, [&](const lib::path_t & path) { files.push_back(path); }, true);
            }

            std::sort(files.begin(), files.end());

            for (const lib::path_t & path : files)
            {
                string_t name;

                if (!resource.name.empty() && files.size() == 1)
                {
                    name = resource.name;
                }
                else
                {
                    std::error_code ec;
                    fs::path relative = fs::relative(fs::path(path.string()), fs::path(resource.base.string()), ec);
                    std::string text = ec? fs::path(path.string()).filename().generic_string() : relative.generic_string();

                    for (char & c : text)
                    {
                        if (c == '/')
                            c = '.';
                    }

                    name = config->name + _T(".") + string_convert<char, char_t>(text);
                }

                result.push_back(std::make_pair(name, path));
            }
        }

        return result;
    }

    // The usings of the project, and the assemblies that it imports (as `import X`): they are the defaults of each file.
    std::vector<string_t> april_xcompiler_t::__usings_of(project_config_t * config)
    {
        std::vector<string_t> list = config->usings;
        std::set<std::string> seen;
        std::vector<std::string> order;
        for (const string_t & name : config->imports)
            __collect_imports(string_convert<char_t, char>(name), seen, order);

        // The libraries that are not next to System.apl (a library of the program) are as the project says.
        for (const string_t & name : config->imports)
            if (seen.count(string_convert<char_t, char>(name)) == 0 || std::find(order.begin(), order.end(), string_convert<char_t, char>(name)) == order.end())
                order.push_back(string_convert<char_t, char>(name));

        for (const std::string & name : order)
            list.push_back(_T("import ") + string_convert<char, char_t>(name));

        return list;
    }

    // Adds the resources of the project config to the project.
    // The symbols of a project: its own, and the ones that it says for the configuration.
    static std::vector<string_t> __defines_of(project_config_t * config, const string_t & configuration)
    {
        std::vector<string_t> defines = config->defines;
        for (const configuration_config_t & item : config->configurations)
            if (item.name == configuration)
                defines.insert(defines.end(), item.defines.begin(), item.defines.end());

        return defines;
    }

    static void __add_resources(project_t * project, project_config_t * config, const string_t & configuration, const string_t & default_doc)
    {
        // The documents: what the project says for the configuration, what it says, what the configuration says.
        project->doc_mode = default_doc;
        if (!config->doc_mode.empty())
            project->doc_mode = config->doc_mode;

        for (const configuration_config_t & item : config->configurations)
            if (item.name == configuration && !item.doc.empty())
                project->doc_mode = item.doc;

        for (auto && doc : config->doc_files)
            project->doc_files.push_back(std::make_pair(doc.first, lib::to_str(doc.second)));

        for (auto && resource : __resource_files(config))
        {
            project_t::resource_t item;
            item.name = resource.first;
            item.path = lib::to_str(resource.second);

            project->resources.push_back(item);
        }
    }

    // Compiles solution.
    bool april_xcompiler_t::__compile_solution(solution_config_t * solution_config)
    {
        april_compiler_t compiler(solution_config->name, &__controller);
        __init_compiler(compiler);

        __cassemblies_t cas;

        for (project_config_t * project_config : solution_config->projects)
        {
            project_t * project = compiler.begin_project(project_config->name);
            for (auto & package : project_config->packages)
                compiler.add_language_package(package.first, package.second);

            compiler.set_project_languages(project_config->languages);
            compiler.set_project_usings(__usings_of(project_config));

            std::vector<std::pair<lib::path_t, string_t>> items;
            for (file_config_t * file_config : project_config->files)
                items.push_back(std::make_pair(file_config->path, file_config->name));

            compiler.add_files(items);

            compiler.commit_project();
            __add_resources(project, project_config, __options.configuration, __config_doc);
            project->debug_mode = __options.debug_mode;
            __enable_nullable(project, project_config->nullable);
            __define_symbols(project, __defines_of(project_config, __options.configuration));
            cas.push_back(__record_project(project));
        }

        bool r = compiler.compile(__output_path());
        cas.commit();

        return r;
    }

    // Compiles projects.
    bool april_xcompiler_t::__compile_projects()
    {
        april_compiler_t compiler(_T("solution1"), &__file_controller);

        {
            phase_scope_t scope("references, languages");
            __init_compiler(compiler);
        }

        __cassemblies_t cas;

        {
            phase_scope_t scope("projects (the files are added)");

            __each_files([&](const __path_t & path) {
                if (file_type_of(path) == compile_file_type_t::project)
                    cas.push_back(
                        __add_project(compiler, (project_config_t *)parse_config(&__xheap, path))
                    );
            });
        }

        bool r;

        {
            phase_scope_t scope("compile");
            r = compiler.compile(__output_path());
        }

        cas.commit();

        return r;
    }

    // Adds project.
    april_xcompiler_t::__project_cassembly_t *
        april_xcompiler_t::__add_project(april_compiler_t & compiler,
                                          project_config_t * project_config)
    {
        project_t * project = compiler.begin_project();
        for (auto & package : project_config->packages)
            compiler.add_language_package(package.first, package.second);

        compiler.set_project_languages(project_config->languages);
        compiler.set_project_usings(__usings_of(project_config));

        std::vector<std::pair<lib::path_t, string_t>> items;
        for (file_config_t * file_config : project_config->files)
            items.push_back(std::make_pair(file_config->path, file_config->name));

        compiler.add_files(items);

        compiler.commit_project();
        __add_resources(project, project_config, __options.configuration, __config_doc);
        project->debug_mode = __options.debug_mode;
        __enable_nullable(project, project_config->nullable);
        __define_symbols(project, __defines_of(project_config, __options.configuration));
        return __record_project(project);
    }

    // The first file that is compiled (not an assembly).
    lib::path_t april_xcompiler_t::__first_file()
    {
        __path_t first;

        __each_files([&](const __path_t & path) {
            if (first.empty() && file_type_of(path) != compile_file_type_t::assembly)
                first = path;
        });

        return first;
    }

    // The directory of the output: -o, or the directory of the first file.
    string_t april_xcompiler_t::__output_path()
    {
        if (!__options.output_path.empty())
            return __options.output_path;

        __path_t first = __first_file();
        if (first.empty())
            return string_t();

        // bin/<configuration>, next to the first file (the solution, the project, the source).
        std::error_code ec;
        return string_convert<char, char_t>(
            (fs::absolute(fs::path(first.string()), ec).parent_path() / "bin" / string_convert<char_t, char>(__options.configuration)).string()
        );
    }

    // Compiles sources.
    bool april_xcompiler_t::__compile_sources()
    {
        april_compiler_t compiler(_T("solution1"), &__file_controller);

        {
            phase_scope_t scope("references, languages");
            __init_compiler(compiler);
        }

        phase_mark("sources: begin project");

        // The assembly is named after the first file.
        project_t * project = compiler.begin_project(
            string_convert<char, char_t>(__first_file().stem().string())
        );

        {
            std::vector<std::pair<lib::path_t, string_t>> items;
            for (const string_t & file : __options.files)
                items.push_back(std::make_pair(lib::path_t(file), string_t()));

            phase_mark("sources: add files");
            compiler.add_files(items);
            phase_mark("sources: files added");
        }

        compiler.commit_project();
        project->debug_mode = __options.debug_mode;
        __enable_nullable(project, false);
        __define_symbols(project, std::vector<string_t>());
        __project_cassembly_t * ca = __record_project(project);

        bool r;

        {
            phase_scope_t scope("compile");
            r = compiler.compile(__output_path());
        }

        ca->commit();

        return r;
    }

    // Gets assembly name.
    static string_t __get_assembly_name(const lib::path_t & path)
    {
        string_t file_name = lib::filename(path);
        return lib::truncate_fileext(file_name);
    }

    // Initializer the compiler.
    void april_xcompiler_t::__init_compiler(april_compiler_t & compiler)
    {
        // Append assembly references
        phase_mark("init compiler: references");
        for (const lib::path_t & path : __assemblies)
        {
            string_t name = __get_assembly_name(path);

            file_ref_assembly_t * ref_assembly = memory_t::new_obj<file_ref_assembly_t>(
                &__xheap, compiler.global_context(), name, _T(""), path
            );

            compiler.add_assembly(ref_assembly);
        }

        __discover_languages(compiler);
    }

    namespace
    {
        // The interpreter of a library that has languages: the provider of the assemblies, the context, and the host of the languages.
        struct __language_session_t
        {
            __language_session_t(xheap_t * heap, const lib::path_t & main) : provider(main) { this->heap = heap; }

            xheap_t *                                   heap;
            xheap_t                                     own_heap;       // The memory of a session that goes on after the compile (an editor).
            std::vector<lang_apl::apl_language_def_t>   defs;           // What the host told, for the next compile that uses the session.
            __rt_assembly_provider_t                    provider;
            std::unique_ptr<rt_context_t>               rt_ctx;
            std::unique_ptr<core::apl_language_host_t>  host;
        };

        // Returns whether the file of an assembly may have a class of a language: the attribute that the compiler writes for it is in the
        // names of the file (as ASCII, or as UTF-16). The interpreter is started only for the assemblies that have it.
        bool __may_have_languages(const lib::path_t & path)
        {
            std::ifstream in(path.string(), std::ios::binary);
            if (!in)
                return false;

            std::string content((std::istreambuf_iterator<char>(in)), std::istreambuf_iterator<char>());

            static const char name[] = "LanguageClassAttribute";
            if (content.find(name) != std::string::npos)
                return true;

            std::string wide;
            for (const char * p = name; *p != 0; p++)
            {
                wide.push_back(*p);
                wide.push_back('\0');
            }

            return content.find(wide) != std::string::npos;
        }

        // Splits the aliases of a language (they are written with commas or spaces).
        std::vector<string_t> __split_aliases(const string_t & text)
        {
            std::vector<string_t> aliases;
            string_t current;

            for (char_t c : text)
            {
                if (c == _T(',') || c == _T(' ') || c == _T('\t') || c == _T('\r') || c == _T('\n'))
                {
                    if (!current.empty())
                        aliases.push_back(std::move(current));

                    current.clear();
                }
                else
                {
                    current.push_back(c);
                }
            }

            if (!current.empty())
                aliases.push_back(std::move(current));

            return aliases;
        }
    }

    // Finds the languages that are written in April in the assemblies of the references (the libraries that were given): one interpreter
    // runs the libraries that have a class of a language (the others are not loaded), and tells the languages that they have with their
    // patterns and lexicons.
    // The languages of April that an editor completes in: a language can change what is expected (Language.AdjustCompletion).
    static void __set_completion_adjuster(const std::shared_ptr<void> & keep, core::apl_language_host_t * host, const std::vector<lang_apl::apl_language_def_t> & defs)
    {
        struct entry_t { int index; };
        auto names = std::make_shared<std::map<string_t, int>>();
        for (const lang_apl::apl_language_def_t & def : defs)
        {
            (*names)[def.name] = def.host_index;
            (*names)[def.full_name] = def.host_index;
            for (const string_t & alias : def.aliases)
                (*names)[alias] = def.host_index;
        }

        symbol_query_set_adjuster([keep, host, names](const string_t & lang, std::vector<std::pair<string_t, string_t>> & items) {
            auto it = names->find(lang);
            if (it == names->end())
                return;

            string_t text;
            for (auto & item : items)
                text += item.second + _T("\t") + item.first + _T("\n");

            string_t result;
            core::apl_error_t error;
            if (!host->adjust_completion(it->second, text, result, error))
                return;

            items.clear();
            size_t at = 0;
            while (at < result.size())
            {
                size_t end = result.find(_T('\n'), at);
                if (end == string_t::npos)
                    end = result.size();

                string_t line = result.substr(at, end - at);
                at = end + 1;
                if (!line.empty() && line.back() == _T('\r'))
                    line.pop_back();

                size_t tab = line.find(_T('\t'));
                if (tab != string_t::npos && tab + 1 < line.size())
                    items.push_back(std::make_pair(line.substr(tab + 1), line.substr(0, tab)));
            }
        });
    }

    void april_xcompiler_t::__discover_languages(april_compiler_t & compiler)
    {
        phase_mark("languages: begin");
        symbol_query_set_adjuster(nullptr);
        std::vector<lib::path_t> libraries;
        for (const lib::path_t & path : __assemblies)
        {
            if (__get_assembly_name(path) != _T("System") && __may_have_languages(path))
                libraries.push_back(path);
        }

        phase_mark("languages: scanned");
        if (libraries.empty())
            return;

        // An editor makes one compile after another: the interpreter of the languages (and its memory) stays, so the next compile has the languages at once. The compile of
        // a command is the only one of its process, and its interpreter is destroyed before the program runs.
        const bool keep = session_overlay() != nullptr;
        static auto & kept = *new std::map<std::string, std::shared_ptr<__language_session_t>>;
        std::string key;
        if (keep)
        {
            for (const lib::path_t & path : __assemblies)
            {
                std::error_code ec;
                key += path.string() + "|" + std::to_string((long long)std::filesystem::file_size(path.string(), ec)) + "|"
                     + std::to_string((long long)std::filesystem::last_write_time(path.string(), ec).time_since_epoch().count()) + ";";
            }

            auto it = kept.find(key);
            if (it != kept.end())
            {
                for (lang_apl::apl_language_def_t & def : it->second->defs)
                    compiler.add_apl_language(def, it->second->host.get());

                __language_sessions.push_back(it->second);
                __set_completion_adjuster(it->second, it->second->host.get(), it->second->defs);
                phase_mark("languages: reused");
                return;
            }
        }

        // The first library is the main assembly, and the others are loaded with it: the host finds the languages of all the assemblies
        // that are loaded, when it starts.
        auto session = std::make_shared<__language_session_t>(&__xheap, libraries[0]);
        if (keep)
            session->heap = &session->own_heap;
        for (const lib::path_t & other : __assemblies)
            session->provider.append(__get_assembly_name(other), other);

        phase_mark("languages: context");
        session->rt_ctx.reset(new rt_context_t(session->heap, create_gc_heap(session->heap), &session->provider));
        phase_mark("languages: load main");
        session->rt_ctx->assemblies.load_main_assembly();
        phase_mark("languages: loaded");

        for (size_t k = 1; k < libraries.size(); k++)
            session->rt_ctx->assemblies.load_assembly(_T(""), __get_assembly_name(libraries[k]));

        session->host.reset(exec::create_language_host(*session->rt_ctx));
        __language_sessions.push_back(session);

        std::vector<core::apl_language_t> languages;
        core::apl_error_t error;

        auto fail = [&](const string_t & what) {
            throw _E(compile::compile_error_code_t::unknown_lang, sprintf(_T("languages of the libraries: %1%"), what));
        };

        if (!session->host->discover(languages, error))
            fail(error.message);

        for (core::apl_language_t & language : languages)
        {
            lang_apl::apl_language_def_t def;
            def.full_name = language.class_name;
            def.name = language.name;
            def.aliases = __split_aliases(language.aliases);
            def.info = language.info;
            def.host_index = language.index;

            if (!session->host->get_pattern(language.index, def.pattern, error))
                fail(error.message);

            if (!session->host->get_lexicon(language.index, def.lexicon, error))
                fail(error.message);

            if (!session->host->get_params(language.index, def.params, error))
               fail(error.message);

            session->defs.push_back(def);
            compiler.add_apl_language(def, session->host.get());
        }

        __set_completion_adjuster(session, session->host.get(), session->defs);

        if (keep)
            kept[key] = session;
    }

    // Records the assembly.
    april_xcompiler_t::__raw_cassembly_t *
        april_xcompiler_t::__record_assembly(const lib::path_t & path)
    {
        __assemblies.push_back(path);

        string_t name = __get_assembly_name(path);
        __raw_cassembly_t * cassembly = __new_obj<__raw_cassembly_t>(name, path);
        __cassemblies.push_back(cassembly);

        return cassembly;
    }

    // Records the project.
    april_xcompiler_t::__project_cassembly_t *
        april_xcompiler_t::__record_project(project_t * project)
    {
        __project_cassembly_t * cassembly = __new_obj<__project_cassembly_t>(project);
        __cassemblies.push_back(cassembly);

        return cassembly;
    }

    // Returns whether the assembly is executable.
    bool april_xcompiler_t::__cassembly_t::executable()
    {
        if (__executable == __executable_unknown)
            __executable = this->is_executable();

        return __executable == __executable_yes;
    }

    // Returns whether the assembly is executable.
    april_xcompiler_t::__cassembly_executable_t
        april_xcompiler_t::__raw_cassembly_t::is_executable()
    {
        // Reading an assembly needs the pool of the types of a compiler.
        april_compiler_t compiler;

        if (get_assembly_type(path.wstring()) == assembly_type_t::executable)
            return __executable_yes;

        return __executable_no;
    }

    // Returns whether the assembly is executable.
    april_xcompiler_t::__cassembly_executable_t
        april_xcompiler_t::__project_cassembly_t::is_executable()
    {
        return __executable;
    }

    // Gets assembly path.
    lib::path_t april_xcompiler_t::__project_cassembly_t::get_assembly_path() const
    {
        return __assembly_path;
    }

    // Commits it.
    void april_xcompiler_t::__project_cassembly_t::commit()
    {
        if (project->assembly->has_entry_point())
            __executable = __executable_yes;
        else
            __executable = __executable_no;

        __assembly_path = project->assembly_path;
    }

    // Commits it.
    void april_xcompiler_t::__cassemblies_t::commit()
    {
        for (__cassembly_t * ca : *this)
        {
            ca->commit();
        }
    }

    // Gets the default executable assembly.
    april_xcompiler_t::__cassembly_t * april_xcompiler_t::__pick_default_execute_assembly()
    {
        std::vector<__cassembly_t *> cassemblies;

        for (__cassembly_t * cassembly : __cassemblies)
        {
            if (cassembly->executable())
                cassemblies.push_back(cassembly);
        }

        if (cassemblies.empty())
            throw _ED(__e_t::no_executable_assembly);

        if (cassemblies.size() == 1)
            return cassemblies[0];

        al::sort(cassemblies, [](__cassembly_t * c1, __cassembly_t * c2) {
            return c1->from < c2->from;
        });

        __cassembly_t * c1 = cassemblies[0], * c2 = cassemblies[1];
        if (c1->from == c2->from)
        {
            // Names the programs, so that one can be chosen.
            string_t names;
            for (__cassembly_t * c : cassemblies)
            {
                if (c->from != c1->from)
                    continue;

                if (!names.empty())
                    names += _T(", ");

                names += c->name;
            }

            throw _ED(__e_t::duplicated_executable_assembly, names, c1->name);
        }

        return c1;
    }

    // Gets the apssembly by specified name.
    april_xcompiler_t::__cassembly_t * april_xcompiler_t::__get_assembly(const string_t & name)
    {
        std::vector<__cassembly_t *> cassemblies;
        bool found = false;

        for (__cassembly_t * cassembly : __cassemblies)
        {
            if (cassembly->name != name)
                continue;

            found = true;
            if (cassembly->executable())
                cassemblies.push_back(cassembly);
        }

        if (cassemblies.empty())
        {
            if (!found)
                throw _ED(__e_t::assembly_not_found, name);

            throw _ED(__e_t::assembly_cannot_executable, name);
        }

        if (cassemblies.size() == 1)
            return cassemblies[0];

        al::sort(cassemblies, [](__cassembly_t * c1, __cassembly_t * c2) {
            return c1->from < c2->from;
        });

        __cassembly_t * c1 = cassemblies[0], * c2 = cassemblies[1];
        if (c1->from == c2->from)
            throw _ED(__e_t::duplicated_executable_assembly_, name);

        return c1;
    }

    // Returns whether specified code need optimized.
    bool april_xcompiler_t::__method_compile_controller_t::optimize(int code)
    {
        int optimize_level = __options.optimize;

        #define __Case(_code, _level)                                                   \
            case compile_optimize_code_t::_code:                                        \
                return optimize_level >= _level;

        switch ((compile_optimize_code_t)code)
        {
            __Case(remove_unreached_codes,              2)
            __Case(convert_switch_to_if_statement,      2)
            __Case(auto_determine_constant_variables,   2)
            __Case(compute_constant_values,             1)
            __Case(optimize_basic_algorighm,            2)
            __Case(remove_unnecessary_expressions,      1)
            __Case(optimize_xils,                       1)

            default:
                return optimize_level >= 1;
        }
    }

    ////////// ////////// ////////// ////////// /////////

}   // X_ROOT_NS::modules::april


