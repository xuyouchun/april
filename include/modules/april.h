
#ifndef __APRIL_H__
#define __APRIL_H__

#include <common.h>
#include <arch.h>
#include <lib.h>
#include <algorithm.h>
#include <modules/compile.h>
#include <modules/rt.h>
#include <modules/mm.h>
#include <modules/lang_apl_api.h>
#include <modules/exec.h>
#include <modules/native.h>

#include <external/cmdline/cmdline.h>

namespace X_ROOT_NS::modules::april {

    typedef cmdline::parser __cmdline_parser_t;

    ////////// ////////// ////////// ////////// /////////
    
    // Constants.
    const char_t april_name[]           = _T("april");
    const char_t solution_file_ext[]    = _T("solution");
    const char_t project_file_ext[]     = _T("project");
    const char_t april_file_ext[]       = JC_ASSEMBLY_EXT;

    ////////// ////////// ////////// ////////// /////////
    
    // April commands.
    X_ENUM(april_command_t)

        // Build: sources, projects and solutions to assemblies (and a native executable).
        build,

        // Run.
        run,

        // Check: the front end only, nothing is written.
        check,

        // Dump: the LLVM IR or the xils of a program.
        dump,

        // Env: what april finds in the system.
        env,

        // Cache: the builds of the programs that were run.
        cache,

        // Precompile: the unit of System for this machine.
        precompile,
        crashes,

        // Lang: the languages that can be embedded.
        lang,

        // Version.
        version,

        // Help.
        help,

    X_ENUM_END

    ////////// ////////// ////////// ////////// /////////

    // The exit codes of april (the one of a program that is run is its own).
    constexpr int exit_ok       = 0;
    constexpr int exit_failed   = 1;    // The build or the program failed.
    constexpr int exit_usage    = 2;    // The command line is wrong.
    constexpr int exit_internal = 3;    // The compiler failed (a bug).
    constexpr int exit_uncaught = 70;   // The program ended with an exception that nothing caught (EX_SOFTWARE).

    // How `april run` runs the program.
    enum class run_mode_t
    {
        automatic,      // The JIT, else a native executable, else the interpreter.
        interpret,      // The interpreter.
        jit,            // The JIT: no other way when it cannot.
        native,         // A native executable (clang): no other way when it cannot.
    };

    ////////// ////////// ////////// ////////// /////////

    // April error codes.
    X_ENUM(april_error_code_t)

        // No files.
        no_files,

        // Project not committed.
        project_not_committed,

        // No project need commit.
        no_project_need_commit,

        // No current project.
        no_current_project,

        // File not exists.
        file_not_exists,

        // No projects.
        no_projects,

        // Mixture file types.
        mixture_file_types,

        // Open file failed.
        open_file_failed,

        // Unknown file type.
        unknown_file_type,

        // Configurate format error.
        config_format_error,

        // Project has no files.
        project_no_files,

        // Assembly not found.
        assembly_not_found,

        // Assembly cannot executable.
        assembly_cannot_executable,

        // Duplicated executable assembly.
        duplicated_executable_assembly_,

        // Duplicated executable assembly.
        duplicated_executable_assembly,

        // No executable assembly.
        no_executable_assembly,

        // Optimize argument error.
        optimize_argument_error,

        // System.apl is given: every program has it.
        system_assembly_specified,
        duplicate_project_name,

        // System.apl is not found.
        system_assembly_not_found,

        // The directory of the builds cannot be made.
        cache_directory_failed,

    X_ENUM_END

    ////////// ////////// ////////// ////////// /////////

    // Compile file types.
    X_ENUM(compile_file_type_t)

        none = __default__,

        // Source.
        source,

        // Project.
        project,

        // Solution.
        solution,

        // Assebly.
        assembly,

    X_ENUM_END

    ////////// ////////// ////////// ////////// /////////

    namespace
    {
        template<bool _is_object = true> struct __unions_init_t
        {
            // Initialize buffer with specified arguments.
            template<typename _obj_t, typename ... _args_t>
            static void init(void * buffer, object_t * & out_obj, _args_t && ... args)
            {
                out_obj = new (buffer) _obj_t(std::forward<_args_t>(args) ...);
            }
        };

        template<> struct __unions_init_t<false>
        {
            // Initialize buffer with specified arguments.
            template<typename _obj_t, typename ... _args_t>
            static void init(void * buffer, object_t * & out_obj, _args_t && ... args)
            {
                static_assert(
                    std::is_trivially_destructible<_obj_t>::value,
                    "not an object class, it's destructor will not be executed"
                );

                new (buffer) _obj_t(std::forward<_args_t>(args) ...);
            }
        };
    }

    // Unions
    template<typename ... _objs_t> class unions_t
    {
    public:
        static const size_t size = al::max(sizeof(_objs_t) ...);

        // Initialize.
        template<typename _obj_t, typename ... _args_t>
        _obj_t * init(_args_t && ... args)
        {
            __destroy_obj();

            typedef __unions_init_t<
                std::is_base_of<object_t, _obj_t>::value
            > init_t;

            init_t::template init<_obj_t>((void *)__buffer, obj, std::forward<_args_t>(args) ...);
            return get<_obj_t>();
        }

        // Gets object of specified type.
        template<typename _obj_t> _obj_t * get() const
        {
            return (_obj_t *)obj;
        }

        // Destructor.
        ~unions_t()
        {
            __destroy_obj();
        }

    private:
        byte_t __buffer[size];
        object_t * obj = nullptr;

        // Destory the object.
        void __destroy_obj()
        {
            if (obj != nullptr)
            {
                obj->~object_t();
                obj = nullptr;
            }
        }
    };
    
    ////////// ////////// ////////// ////////// /////////

    // April options.
    class april_options_t : public object_t
    {
    public:

        // Constructor.
        april_options_t();

        // Parses commands. Returns whether the command is to be executed; when it is not (the help was asked, or the command line is wrong)
        // exit_code is what april ends with.
        bool parse(int argc, char ** argv);

        int exit_code = exit_ok;

        // Shows help.
        void show_help(april_command_t command, const string_t & action = string_t());

        // Shows help.
        void show_help();

        april_command_t command;

        //-------- ---------- ---------- ---------- ----------

        // Compiling options.
        struct compile_options_t : object_t
        {
            std::vector<string_t>   files;
            string_t                output_path;
            int                     optimize;

            // The assembly to build or to run, when there is more than one executable.
            string_t                execute_assembly;

            // `april build --native`: builds a native executable, the output is its path.
            bool                    native = false;

            // `april build --jit`: builds a program that is started with the JIT of april; it has the name of the program. The output is its path.
            bool                    jit = false;
            bool                    trim = false;       // --trim: the code that the program does not reach is not made (default: all of it is made)
            bool                    whole = false;      // --jit: the program carries its assemblies, and takes them out at its first start

            // Tells why a program is not run native, and the commands of the build.
            bool                    verbose = false;

            // Tells the steps of a long build (`april build --native|--jit` on the command line). A program that is started with the JIT
            // (a double click) never does.
            bool                    progress = false;

            // The diagnostics: text or json; the colors of the text: auto, always, never.
            string_t                diagnostics = _T("text");
            string_t                color = _T("auto");
            bool                    all_errors = false;

            // The analysis of the null states of the references is enabled for all the files,
            // as #nullable enable at the beginning of them.
            bool                    nullable = false;
            string_t                configuration;                      // The configuration (-c): empty is the default one of the solution, then Debug.
            string_t                debug_mode;                         // The debug information (--debug): none, embed or file; empty: the one of the configuration.
            bool                    optimize_given = false;             // -O was on the command line (it replaces the one of the configuration).
            string_t                doc_mode;                           // The documents: none, embed or xml (--doc).
            string_t                doc_lang;                           // The language that they are read in (--doc-lang).

            // The symbols that are defined for all the files (-D DEBUG,TRACE): [Conditional("DEBUG")] calls are kept.
            std::vector<string_t>   defines;
            bool                    native_no_pie = false;
            int                     native_optimize = 2;    // The -O of clang: -O2, or --optimize.
            string_t                native_clang;       // The clang++ driver, default: $CLANG, clang++.
            string_t                native_libs;        // The directory of the static libraries.
        };

        //-------- ---------- ---------- ---------- ----------

        // Running options: the program is built native, in the cache, and run.
        struct run_options_t : compile_options_t
        {
            run_mode_t  mode = run_mode_t::automatic;

            // What follows `--`: the arguments of the program.
            std::vector<string_t>   program_args;
        };

        //-------- ---------- ---------- ---------- ----------

        // Dump options: what to show (ir, xil), and for xil the text of the names of the methods.
        struct dump_options_t : compile_options_t
        {
            string_t kind;
            string_t filter;
        };

        //-------- ---------- ---------- ---------- ----------

        // Lang options: the action (list, info, document), the language, and what the document is asked for.
        struct lang_options_t : compile_options_t
        {
            string_t action;
            string_t name;
            string_t culture;               // document: the language of the document (en, zh); empty: the one of the system.
            string_t section;               // document: only this section.
            string_t format = _T("md");     // md or json.
            bool     list = false;          // document: the languages and the sections of the document, not its text.

            // translate, eval, tokens: the code of the block (read from the file of --file, or from the standard input when it is -), and whether it is a statement.
            string_t code;
            bool     statement = false;
            string_t prelude;               // translate, eval: C# statements that come before the block (the variables that it uses).

            // new: the directory where the project is made, the name of the language (empty: the one of the class), and whether files that are there are written again.
            string_t directory;
            string_t word;
            string_t kind;                  // new: dialect (the default) or csharp.
            bool     force = false;

            // document: show the page in the browser, write the HTML (to the standard output, or to the file of output).
            bool     open = false;
            bool     html = false;
            string_t output;
        };

        //-------- ---------- ---------- ---------- ----------

        // Cache options: list, path or clean; clean can keep the builds that are newer than some days.
        struct cache_options_t : object_t
        {
            string_t action;
            int      older_than_days = -1;
            string_t assemblies;     // clean: only the builds that have one of these assemblies (separated by , or ;)
        };

        //-------- ---------- ---------- ---------- ----------

        // Crashes options: list, path or clean.
        struct crashes_options_t : object_t
        {
            std::string action = "list";
        };

        //-------- ---------- ---------- ---------- ----------

        // Precompile options: whether the steps are told, and whether the unit is made again when it is there.
        struct precompile_options_t : object_t
        {
            bool     progress = true;
            bool     force = false;
            std::vector<std::string> libraries;     // The libraries (files) that the unit has besides System.
        };

        //-------- ---------- ---------- ---------- ----------

        // Help options.
        struct help_options_t : object_t
        {
            string_t sub_command;
            string_t sub_action;            // The action of the command that the help is about (empty: the whole command).
        };

        //-------- ---------- ---------- ---------- ----------

        // Initialize options.
        template<typename _options_t> _options_t & init_options()
        {
            return *__unions.init<_options_t>();
        }

        // Gets options.
        template<typename _options_t> _options_t & get() const
        {
            return *__unions.get<_options_t>();
        }

        X_TO_STRING_IMPL(_T("april_options_t"))

    private:
        unions_t<compile_options_t, run_options_t, dump_options_t, cache_options_t, lang_options_t, precompile_options_t, crashes_options_t> __unions;

        // Parses running options.
        bool __parse_run(__cmdline_parser_t & parser, int argc, char ** argv);

        // Parses building options.
        bool __parse_build(__cmdline_parser_t & parser, int argc, char ** argv);

        // Parses checking, dumping, env and cache options.
        bool __parse_check(__cmdline_parser_t & parser, int argc, char ** argv);
        bool __parse_dump(__cmdline_parser_t & parser, int argc, char ** argv);
        bool __parse_env(__cmdline_parser_t & parser, int argc, char ** argv);
        bool __parse_lang(__cmdline_parser_t & parser, int argc, char ** argv);
        bool __parse_cache(__cmdline_parser_t & parser, int argc, char ** argv);

        // Parses crashes command.
        bool __parse_crashes(__cmdline_parser_t & parser, int argc, char ** argv);

        // Parses precompile command.
        bool __parse_precompile(__cmdline_parser_t & parser, int argc, char ** argv);

        // Takes the options -X name[=value] out of the arguments, and sets what they say. Returns false for a mistake.
        bool __apply_x_options(std::vector<std::string> & args);

        // The arguments of the program, that follow `--`.
        std::vector<std::string> __program_args;

        // Parses the arguments with the parser. Returns whether to go on; when not, the help was shown (exit_code 0) or the arguments are wrong (exit_usage).
        bool __check_parse(__cmdline_parser_t & parser, int argc, char ** argv);

        // Parses helping options.
        bool __parse_help(__cmdline_parser_t & parser, int argc, char ** argv);

        // Parses version options.
        bool __parse_version(__cmdline_parser_t & parser, int argc, char ** argv);

        // Adds the options that the command takes.
        void __add_options(__cmdline_parser_t & parser);

        // Reads compile options.
        bool __read_compile_options(__cmdline_parser_t & parser, compile_options_t & options, size_t skip_words = 0, bool no_files_is_ok = false);

        // Parses command.
        bool __parse(april_command_t commad, __cmdline_parser_t & parser, int argc, char ** argv);

        // copies string.
        void __copy_strings(const std::vector<std::string> & src, std::vector<string_t> & dst);
    };

    ////////// ////////// ////////// ////////// /////////

    // The main april executing class.
    class april_t : public object_t
    {
    public:

        // Constructor.
        april_t(april_options_t & options);

        // Executes, returns whether it succeeded.
        bool execute();

        X_TO_STRING_IMPL(_T("april_t"))

    private:
        april_options_t & __options;

        typedef april_options_t __t;

        // Executes building command.
        bool __execute_build(const __t::compile_options_t & options);

        // Executes running command.
        bool __execute_run(const __t::run_options_t & options);

        // Sets how the diagnostics are shown.
        void __apply_diagnostics(const __t::compile_options_t & options);

        // Executes checking, dumping, env and cache commands.
        bool __execute_check(const __t::compile_options_t & options);
        bool __execute_dump(const __t::dump_options_t & options);
        bool __execute_env();
        bool __execute_lang(const __t::lang_options_t & options);
        bool __execute_cache(const __t::cache_options_t & options);

        // Executes crashes command.
        bool __execute_crashes(const __t::crashes_options_t & options);

        // Executes precompile command.
        bool __execute_precompile(const __t::precompile_options_t & options);

        // Executes helping command.
        bool __execute_help(const __t::help_options_t & options);
    };

    ////////// ////////// ////////// ////////// /////////

    // The analysis in this process (the editors call it: april_session_run, april.cpp). The texts that the editors hold, by the key of their paths (the
    // slashes are /, lower case), and the place where the symbol query goes (null: the file of APRIL_SYMBOLS).
    std::map<std::string, std::string> * & session_overlay();
    std::string * & session_symbols();
    std::string & session_symbol_files();

}   // X_ROOT_NS::modules::april


#include <modules/april/__parser.h>
#include <modules/april/__compiler.h>

#endif  // __APRIL_H__

