#ifndef __APRIL_COMPILER_H__
#define __APRIL_COMPILER_H__

namespace X_ROOT_NS::modules::april {

    namespace
    {
        using namespace core;
        using namespace compile;

        using namespace rt;
        using namespace exec;
    }

    ////////// ////////// ////////// ////////// /////////

    // April compiler.
    class april_compiler_t : public object_t, public no_copy_ctor_t
    {
    public:

        // Constructor.
        april_compiler_t(const string_t & solution_name = _T("solution1"),
                         method_compile_controller_t * controller = nullptr);

        // Begins a project.
        project_t * begin_project(const string_t & name = _T(""));

        // Adds file to current project.
        void add_file(const lib::path_t & file, const string_t & name = _T(""));

        // Adds files to current project (the paths, and the names): they are read by many threads.
        void add_files(const std::vector<std::pair<lib::path_t, string_t>> & items);

        // Sets the languages of the files that are added to the current project (`using language` of the project): they are the languages of
        // each file of cs, after them are those that the file says.
        void set_project_languages(const std::vector<string_t> & languages) { __project_languages = languages; }

        // Sets the namespaces that all the files that are added to the current project use (<usings> of the project).
        void set_project_usings(const std::vector<string_t> & usings) { __project_usings = usings; }

        // Defines a package of languages (<packages> of a project): the same package can be defined again with the same members.
        void add_language_package(const string_t & name, const std::vector<string_t> & members);

        // Commits project.
        void commit_project();

        // Adds assembly.
        void add_assembly(file_ref_assembly_t * ref_assembly);

        // Adds a language that is written in April (a class of System.Compiler.Languages): its names are valid in the code that
        // embeds it (<%name ... %>) from now on. The host translates its code.
        lang_id_t add_apl_language(const lang_apl::apl_language_def_t & def, core::apl_language_host_t * host);

        // Compiles.
        bool compile(const string_t & output_path);

        // Sets solution name.
        void set_solution_name(const string_t & name);

        // Returns global context.
        global_context_t & global_context() { return __global_context(); }

        X_TO_STRING_IMPL(_T("april_compiler_t"))

    private:
        xheap_t                 __xheap;            // Memory management.
        compiler_t *            __compiler;         // Compiler.
        simple_lang_factory_t   __lang_factory;     // Language factory.
        solution_t *            __solution;         // Solution.
        project_t *             __current_project = nullptr;    // Current project.
        std::vector<string_t>   __project_languages;            // The languages that the project says.
        std::vector<string_t>   __project_usings;               // The namespaces that the project says that every file uses.

        method_compile_controller_t * __controller; // Method compile controller.

        // The engine of the languages that are written in April (the package apl gives it to the factory).
        lang_apl::apl_engine_t & __apl_engine();

        // Returns global context.
        global_context_t & __global_context() { return __compiler->get_context(); }

        // Returns memory.
        memory_t * __get_memory() { return &__xheap; }

        // Creates new object.
        template<typename t, typename ... args_t> t * __new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(&__xheap, std::forward<args_t>(args) ...);
        }

        // Returns default project name.
        string_t __get_default_project_name(project_t * project);

        // Returns default output path.
        string_t __get_default_output_path();
    };

    ////////// ////////// ////////// ////////// /////////
    // Class april_xcompiler_t

    typedef april_options_t::compile_options_t __compile_options_t;

    // April compiler with multipy sub copilers.
    class april_xcompiler_t : public object_t
    {
    public:

        // Constructor.
        april_xcompiler_t(const __compile_options_t & options);

        // Enables the analysis of the null states for the files of the project.
        void __enable_nullable(project_t * project, bool project_nullable);

        // Defines the symbols of the project and of the option -D for the files of the project.
        void __define_symbols(project_t * project, const std::vector<string_t> & project_defines);

        // Compiles, returns true if succeed: the assemblies are made in the output directory.
        bool compile();

        // Compiles and builds a native executable: the output is its path. Returns true if
        // succeed.
        bool compile_native();

        // `build --jit`: makes a program that starts the assemblies with the JIT of april (it has the name of the program, not april's): the output is its path.
        bool compile_jit();

        // Makes the object file that the JIT runs, when the build has none (the first start of a program that was built with --jit is not slow). Returns false when there is no JIT.
        bool warm_jit();

        // Makes the unit of System that the builds of this machine use (the precompiled code of the library: the program only has its own code), when
        // it is not there, or force. Returns false when there is no JIT.
        bool make_unit(bool force);

        // Runs the program: it is built, native, in the directory of the builds, and it is
        // built again only when the sources (or the compiler) have changed. By default it
        // is run with the JIT, else native, else with the interpreter; the modes jit, native and interpret take their way only.
        bool run(run_mode_t mode = run_mode_t::automatic, const std::vector<std::string> & args = { });

        // Checks the files: they are compiled, into a directory that is removed after. Returns true if there is no error.
        bool check();

        // Shows the LLVM IR of the program (kind "ir": to the standard output, or to the file of -o), or the xils of the methods that have
        // the text in their names (kind "xil", an empty text is all of them).
        bool dump(const std::string & kind, const std::string & filter);

        // Shows the languages that are written in April: dump languages.
        bool __dump_languages();

        // Verifies the assemblies that were just built (the compiler must not make an assembly that the runtime refuses).
        bool __self_check();

        // `april lang`: the action (list, info, document), the name of the language, the language of the document, the section, the format (md, json), and
        // whether the languages and the sections are wanted, not the text.
        bool lang(const std::string & action, const std::string & name, const std::string & culture, const std::string & section,
                  const std::string & format, bool list, const std::string & code = std::string(), bool statement = false,
                  const std::string & prelude = std::string(), bool html = false, bool open = false, const std::string & output = std::string());

        X_TO_STRING_IMPL(_T("april_xcompiler_t"))

    private:
        class __cassembly_t;
        class __raw_cassembly_t;
        class __project_cassembly_t;
        class __method_compile_controller_t;

        __compile_options_t __options;
        string_t                __config_doc;                       // The documents that the configuration says (a project can say another).

        // Takes the settings of the configuration (-c, the default of the solution, Debug) into the options: what the command line said is kept.
        void __apply_configuration();
        bool                    __windows_application = false;      // A project is of the type forms: the native program has no console.
        bool                    __library_project = false;          // A project is of the type library.
        std::vector<lib::path_t> __assemblies;

        // Determines the compile type: the assemblies that are given are recorded.
        compile_file_type_t __determine_compile_type();

        // Determines the compile type, and adds System.apl, that every program uses, except
        // when it is what is compiled.
        compile_file_type_t __prepare();

        // Returns whether it is the project System that is compiled.
        bool __is_system_project();

        // Reads the kinds of the projects and records the assemblies that they import.
        void __scan_projects();

        // Compiles the files of the type.
        bool __compile_type(compile_file_type_t type);

        // Enums all files.
        template<typename f_t> void __each_files(f_t f);

        // Compile solutions.
        bool __compile_solutions();

        // Compile specified solution.
        bool __compile_solution(solution_config_t * solution_config);

        // Compile projects.
        bool __compile_projects();

        // Adds a project.
        __project_cassembly_t * __add_project(april_compiler_t & compiler,
                                project_config_t * project_config);

        // Compiles sources.
        bool __compile_sources();

        // The first file that is compiled (not an assembly).
        lib::path_t __first_file();

        // The directory of the output: -o, or the directory of the first file.
        string_t __output_path();

        // Initialize compiler.
        void __init_compiler(april_compiler_t & compiler);

        // Finds the languages that are written in April in the assemblies of the references, and adds them to the compiler.
        void __discover_languages(april_compiler_t & compiler);

        // Records an assembly.
        __raw_cassembly_t * __record_assembly(const lib::path_t & path);

        // Records a project.
        __project_cassembly_t * __record_project(project_t * project);

        // A build in the directory of the builds: the assemblies, and the executable.
        struct __build_t
        {
            lib::path_t     dir;                // The directory of the build.
            lib::path_t     main;               // The assembly that is run.
            std::vector<std::pair<string_t, lib::path_t>> assemblies;   // All the assemblies.
            std::vector<string_t> executables;  // The names of the projects that are programs: each has its own program that starts it.
        };

        // Returns the key of the build: it is the same when the sources are.
        std::string __cache_key(compile_file_type_t type);

        // Compiles into the directory of the builds, if it was not, returns false if it fails.
        bool __prepare_build(__build_t & build);

        bool __every_program = false;       // The build makes a program for each project that is one (the main one is the first).

        // Returns the path that `build -o` names: the file, or the directory (then it has the name of the first file); `extension` is that of the program.
        std::filesystem::path __output_target(const string_t & output, const __build_t & build, const std::string & extension, const std::string & name = std::string());

        // Returns the path of the executable of the build, it is built if it was not.
        std::string __native_executable(const __build_t & build);

        // Returns the LLVM IR of the build, and writes it next to it.
        std::string __generate_ir(const __build_t & build);
        void __tell_trim(const native::trim_options_t & trim);

        // Returns the path of the object file of the build, that the JIT runs: it is made
        // if it was not.
        std::vector<std::string> __native_object(const __build_t & build, native::jit_backend_t * jit);

        // The assemblies of the unit of a build: System, and the other libraries of april that are next to System.apl (name and path).
        // `with_given`: also the libraries that were given from other directories (see the definition).
        std::vector<std::pair<std::string, std::filesystem::path>> __unit_assemblies(const __build_t & build, bool with_given = true);

        // The names of the assemblies that an assembly file refers to (read from its metadata; kept by file and time).
        std::vector<std::string> __assembly_references(const std::filesystem::path & file);
        void __collect_imports(const std::string & name, std::set<std::string> & seen, std::vector<std::string> & order);
        std::vector<string_t> __usings_of(project_config_t * config);
        std::map<std::string, std::vector<std::string>> __references_cache;

        // The key of a unit of this machine: the compiler, the JIT, its assemblies and the level of optimization. Empty when
        // there is no JIT.

        // The key of each unit of the chain `set` (the unit of an assembly is made over the ones before it, so its key has all their files).
        std::vector<std::string> __unit_keys(const std::vector<std::pair<std::string, std::filesystem::path>> & set);

        // The directories of the units that the build uses, in the order of the chain (as many as are made, from the first; empty when there is none, or
        // APRIL_NATIVE_UNIT=off).
        std::vector<std::filesystem::path> __unit_directories(const __build_t & build);

        // Makes the unit `index` of the chain of the build (the ones before it are made).
        bool __make_one_unit(const __build_t & whole, size_t index, bool force);

        // A big program was compiled without the unit of its libraries: makes the unit in the background (once), for the next builds.
        void __precompile_in_background(const __build_t & build);

        bool        __making_unit = false;      // The build is the one that makes the unit.
        size_t      __making_index = 0;         // ... the place of the unit in the chain.

        // Assembly.Load of a program that the JIT runs: makes the code of the assembly as a unit over the program (and the units and the assemblies that
        // were loaded before), adds it to the program that runs, and starts it. Gives the handle of the assembly (the member of reflection that
        // Type.Assembly gives).
        struct __dynamic_t;
        bool __load_dynamic(const __build_t & build, native::jit_backend_t * jit, __dynamic_t & state, const std::string & path, void ** handle, std::string & error);

        // Runs the main assembly of the build with the interpreter.
        bool __run_interpreter(const __build_t & build, const std::vector<std::string> & args);

        // Memory manager.
        xheap_t __xheap;

        // The interpreters that run the languages that were found (the translation of their code needs them): they live as long as the compiler,
        // and they use its heap: they are after it, so they are destroyed before it.
        std::vector<std::shared_ptr<void>> __language_sessions;

        // Creates a new object.
        template<typename _t, typename ... _args_t>
        _t * __new_obj(_args_t && ... args)
        {
            return memory_t::new_obj<_t>(&__xheap, std::forward<_args_t>(args) ...);
        }

        enum __cassembly_from_t { __from_project, __from_assembly };
        enum __cassembly_executable_t { __executable_yes, __executable_no, __executable_unknown };

        //-------- ---------- ---------- ---------- ----------

        // Base class for assembly information.
        class __cassembly_t : public object_t
        {
        public:

            // Constructor.
            __cassembly_t(const string_t & name, __cassembly_from_t from)
                : name(name), from(from)
           { }

            string_t            name;
            __cassembly_from_t  from;

            // Returns whether it's exeutable.
            bool executable();

            // Returns assembly path.
            virtual lib::path_t get_assembly_path() const = 0;

            // Commits it.
            virtual void commit() = 0;

            X_TO_STRING_IMPL(_T("__cassembly_t"))

        protected:
            virtual __cassembly_executable_t is_executable() = 0;

        private:
            __cassembly_executable_t __executable = __executable_unknown;
        };

        //-------- ---------- ---------- ---------- ----------

        // Information for raw assembly.
        class __raw_cassembly_t : public __cassembly_t
        {
            typedef __cassembly_t __super_t;

        public:

            // Constructor.
            __raw_cassembly_t(const string_t & name, const lib::path_t & path)
                : __super_t(name, __from_assembly), path(path)
            { }

            lib::path_t path;

            // Gets assembly path.
            virtual lib::path_t get_assembly_path() const override { return path; }

            // Commits it.
            virtual void commit() override { }

            virtual const string_t to_string() const override
            {
                return _F(_T("raw assembly: %1%"), get_assembly_path());
            }

        protected:

            // Returns whether it's executable.
            virtual __cassembly_executable_t is_executable() override;
        };

        //-------- ---------- ---------- ---------- ----------

        // Information for project.
        class __project_cassembly_t : public __cassembly_t
        {
            typedef __cassembly_t __super_t;

        public:

            // Constructor.
            __project_cassembly_t(project_t * project)
                : __super_t(project->name, __from_project), project(project)
            { }

            project_t * project;

            // Gets assembly path.
            virtual lib::path_t get_assembly_path() const override;

            // Commits it.
            virtual void commit() override;

            virtual const string_t to_string() const override
            {
                return _F(_T("project assembly: %1%"), get_assembly_path());
            }

        protected:

            // Returns whether it's executable.
            virtual __cassembly_executable_t is_executable() override;

        private:
            __cassembly_executable_t __executable = __executable_unknown;
            lib::path_t __assembly_path;
        };

        //-------- ---------- ---------- ---------- ----------

        // Assembly informations.
        class __cassemblies_t : public std::vector<__cassembly_t *>
        {
        public:

            // Commits it.
            void commit();
        };

        //-------- ---------- ---------- ---------- ----------

        // Method compile controller.
        class __method_compile_controller_t : public method_compile_controller_t
        {
        public:
            __method_compile_controller_t(const __compile_options_t & options)
                : __options(options)
            { }

            // Returns whether specified code need optimized.
            virtual bool optimize(int code) override;

        private:
            const __compile_options_t & __options;
        };

        // The controller of the files and the projects: the legacy optimizations of -O are not given to them (most of the test
        // programs fail with them, see docs/xil.md), the passes of the xils are, from -O1.
        class __file_compile_controller_t : public method_compile_controller_t
        {
        public:
            __file_compile_controller_t(const __compile_options_t & options)
                : __options(options)
            { }

            // Returns whether specified code need optimized.
            virtual bool optimize(int code) override
            {
                return code == xil_optimize_code && __options.optimize >= 1;
            }

        private:
            const __compile_options_t & __options;
        };

        //-------- ---------- ---------- ---------- ----------

        std::vector<__cassembly_t *> __cassemblies;

        // Gets default execute assembly.
        __cassembly_t * __pick_default_execute_assembly();

        // Gets assembly of speicified name.
        __cassembly_t * __get_assembly(const string_t & name);

        // Method compile controller.
        __method_compile_controller_t __controller;
        __file_compile_controller_t __file_controller;
    };

    ////////// ////////// ////////// ////////// /////////

    // What april finds in the system (`april env`).
    bool april_show_environment();

    // The builds of the programs that were run (`april cache`): action is list, path or clean; clean removes those that are older than the days
    // (all of them when it is negative).
    bool april_manage_cache(const std::string & action, int older_than_days, const std::string & assemblies = std::string());

    // `april precompile`: makes the unit of System for this machine (see april_xcompiler_t::make_unit). Returns whether there is one.
    bool april_precompile(bool progress, bool force, const std::vector<std::string> & libraries);

    // Writes the sample tree of the tests of the languages that are written in April (lang_tree.h) to a file.
    bool april_write_lang_tree_sample(const string_t & path);

    // Writes the tokens that a lexicon (lang_lexicon.h) reads from a code: the files are the lexicon and the code, the literals are the literals
    // of the pattern, separated by spaces.
    bool april_dump_lexicon(const std::vector<string_t> & files, const string_t & literals);

    ////////// ////////// ////////// ////////// /////////

}   // X_ROOT_NS::modules::april

#endif // __APRIL_COMPILER_H__
