
#include <april.h>
#include <compile_docs.h>
#include <lib.h>
#include <phase_times.h>
#include "lang_new.h"
#include "help_cli.h"
#include <thread_manager.h>

#include <filesystem>

#include <os_system.h>
#include <os_memory.h>
#include <os_crash.h>

#include <thread>
#include <mutex>
#include <condition_variable>
#include <sstream>
#include <fstream>
#include <ctime>
#include <iostream>
#include <chrono>
#include <cstdlib>
#include <cstring>

namespace X_ROOT_NS::modules::april {

    typedef april_error_code_t __e_t;

    ////////// ////////// ////////// ////////// /////////

    // April commands.
    X_ENUM_INFO(april_command_t)

        // Build command.
        X_C(build,          _T("build"))

        // Run command.
        X_C(run,            _T("run"))

        // Check command.
        X_C(check,          _T("check"))

        // Dump command.
        X_C(dump,           _T("dump"))

        // Env command.
        X_C(env,            _T("env"))

        // Cache command.
        X_C(cache,          _T("cache"))

        // Precompile command.
        X_C(precompile,     _T("precompile"))
        X_C(crashes,        _T("crashes"))

        // Lang command.
        X_C(lang,           _T("lang"))

        // Help command.
        X_C(help,           _T("help"))

        // Version command.
        X_C(version,        _T("version"))

    X_ENUM_INFO_END

    // Returns all commands.
    static string_t __all_commands()
    {
        std::vector<string_t> commands;
        each(april_command_t(), [&](auto & it) {
            if (it.value != april_command_t::__default__ && it.value != april_command_t::__unknown__)
                commands.push_back(it.title);
        });

        al::sort(commands);
        return al::join_str(commands.begin(), commands.end(), _T(" | "));
    }

    ////////// ////////// ////////// ////////// /////////

    // Aprils error codes.
    X_ENUM_INFO(april_error_code_t)

        // No files.
        X_D(no_files,               _T("no file specified"))

        // Projects not committed.
        X_D(project_not_committed,  _T("project '%1%' not committed"))

        // No project need committed.
        X_D(no_project_need_commit, _T("no project need commit"))

        // No current project.
        X_D(no_current_project,     _T("no current project"))

        // File not exists.
        X_D(file_not_exists,        _T("file '%1%' not exists"))

        // No projects.
        X_D(no_projects,            _T("no project specified"))

        // Mixture file types.
        X_D(mixture_file_types,     _T("muxture file types: %1%"))

        // Opens file failed.
        X_D(open_file_failed,       _T("cannot open file %2%"))

        // Unknown file type.
        X_D(unknown_file_type,      _T("unknown file type: %1%"))

        // Configuration format error.
        X_D(config_format_error,    _T("config file format error: %1%"))

        // Project no files.
        X_D(project_no_files,       _T("project '%1%' has no files"))

        // Assembly not found.
        X_D(assembly_not_found,     _T("assembly '%1%' not found"))

        // Assembly cannot executable.
        X_D(assembly_cannot_executable,         _T("assembly '%1%' cannot executable"))

        // Duplicated executable assembly.
        X_D(duplicated_executable_assembly_,    _T("more than one assembly '%1%' can be run, choose one with --execute <name>"))

        // Duplicated executable assembly.
        X_D(duplicated_executable_assembly,     _T("more than one project of the solution can be run (%1%), choose one with --execute <name>, for example: april run <solution> --execute %2%"))

        // No executable assembly.
        X_D(no_executable_assembly, _T("no executable assembly"))

        // Optimize argument error.
        X_D(optimize_argument_error,
            _T("--optimize argument error, should in range 0-3, but '%1%' specified"))

        // System.apl is given.
        X_D(system_assembly_specified,
            _T("assembly '%1%' cannot be specified: System.apl is used by every program"))

        // Two projects of a solution have the same name (they are two assemblies of one name).
        X_D(duplicate_project_name,
            _T("the solution has two projects named '%1%': %2%"))

        // System.apl is not found.
        X_D(system_assembly_not_found,
            _T("System.apl not found, set APRIL_SYSTEM to the path of it; it is searched in:%1%"))

        // The directory of the builds cannot be made.
        X_D(cache_directory_failed, _T("cannot make the directory of the builds '%1%'"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// /////////

    // Compile file types.
    X_ENUM_INFO(compile_file_type_t)

        X_C(none,       _T("none"))

        // Source.
        X_C(source,     _T("source"))

        // Project.
        X_C(project,    _T("project"))

        // Solution.
        X_C(solution,   _T("solution"))

        // Assembly.
        X_C(assembly,   _T("assembly"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// /////////

    // The options that a command does not have are not in its parser: they are not set, and read as the empty text, or the default.
    static bool __exists(const __cmdline_parser_t & parser, const char * name)
    {
        try { return parser.exist(name); } catch (const std::exception &) { return false; }
    }

    static std::string __get_str(const __cmdline_parser_t & parser, const char * name)
    {
        try { return parser.get<std::string>(name); } catch (const std::exception &) { return std::string(); }
    }

    static int __get_int(const __cmdline_parser_t & parser, const char * name, int def)
    {
        try { return parser.get<int>(name); } catch (const std::exception &) { return def; }
    }

    // Reads string.
    static string_t __read_string(__cmdline_parser_t & parser, const char * name)
    {
        return string_convert<char, char_t>(__get_str(parser, name));
    }

    // The name of a command, as it is written in the command line.
    static std::string __command_name(april_command_t command)
    {
        return string_convert<char_t, char>(_F(_T("%1%"), command));
    }

    ////////// ////////// ////////// ////////// /////////

    // Constructor.
    april_options_t::april_options_t()
    {
        // Empty.
    }

    const string_t __help_message =
        _T("April is a tool for managing April source code.\n")
        _T("\n")
        _T("Usage:\n")
        _T("\n")
        _T("        april <command> [options] [arguments]\n")
        _T("\n")
        _T("The commands are:\n")
        _T("\n")
        _T("        build       compile sources, projects and solutions to assemblies; --native: make an\n")
        _T("                    executable\n")
        _T("        run         build the program (cached) and run it; --jit, --native, --interpret\n")
        _T("        check       compile the files and tell the errors, nothing is written\n")
        _T("        dump        show the LLVM IR, the xils or the metadata of a program\n")
        _T("        env         show what april finds in the system: libraries, JIT, clang, cache\n")
        _T("        cache       list or clean the builds of the programs that were run\n")
        _T("        crashes     list the dumps of the crashes (april crashes path, april crashes clean)\n")
        _T("        precompile  make the precompiled code of System for this machine (programs start and build faster)\n")
        _T("        lang        the languages that can be embedded (<%name ... %>): list, info, document, translate, eval, tokens, new\n")
        _T("        version     print April version\n")
        _T("        help        print the help of a command\n")
        _T("\n")
        _T("The options:\n")
        _T("\n")
        _T("        -h, --help      print this message (after a command: the options of it)\n")
        _T("        -V, --version   print April version\n")
        _T("        -X name[=value] tune the compiler and the runtime (before the files); the names:\n")
        _T("                        gc=0|1, gc-threshold=<size>, gc-stress, gc-poison, gc-spans, xil-opt, no-xil-opt,\n")
        _T("                        verify-xil, xil-stats[=1|2], dump-ir=<file>, cache=<dir>, system=<file>\n")
        _T("\n")
        _T("april file.cs [-- arguments] is april run file.cs [-- arguments].\n")
        _T("\n")
        _T("Use \"april help <command>\" (or \"april <command> -h\") for more information about a command; for a command that has actions,\n")
        _T("\"april <command> <action> -h\" gives the details of one action.\n");

    // Converts to april command.
    static april_command_t __to_april_command(const char_t * cmd)
    {
        if (al::equals(cmd, _T("build")))
            return april_command_t::build;

        if (al::equals(cmd, _T("run")))
            return april_command_t::run;

        if (al::equals(cmd, _T("check")))
            return april_command_t::check;

        if (al::equals(cmd, _T("dump")))
            return april_command_t::dump;

        if (al::equals(cmd, _T("env")))
            return april_command_t::env;

        if (al::equals(cmd, _T("cache")))
            return april_command_t::cache;

        if (al::equals(cmd, _T("precompile")))
            return april_command_t::precompile;

        if (al::equals(cmd, _T("crashes")))
            return april_command_t::crashes;

        if (al::equals(cmd, _T("lang")))
            return april_command_t::lang;

        if (al::equals(cmd, _T("version")))
            return april_command_t::version;

        if (al::equals(cmd, _T("help")))
            return april_command_t::help;

        return april_command_t::__unknown__;
    }

    // Converts to april command.
    static april_command_t __to_april_command(const char * cmd)
    {
        return __to_april_command(string_convert<char, char_t>(cmd).c_str());
    }

    // Returns whether it's a valid char of command name.
    static bool __is_command_char(char c)
    {
        return (c >= 'a' && c <= 'z')
            || (c >= 'A' && c <= 'Z')
            || (c >= '0' && c <= '9')
            || c == '-' || c == '_'
        ;
    }

    // Returns whether it maybe a command name.
    static bool __maybe_command(char * command)
    {
        char * s = command;
        for (; *s != '\0'; s++)
        {
            if (!__is_command_char(*s))
                return false;
        }

        if (s - command > 16)
            return false;

        return true;
    }

    // Reports a mistake of the command line: to the standard error stream.
    static void __report_usage_error(const string_t & message)
    {
        std::wcerr << _T("ERROR: ") << message << std::endl;
    }

    // Sets a variable of the environment.
    static void __set_environment(const std::string & name, const std::string & value)
    {
        os::set_env(name, value.c_str());
    }

    // The -X options: the name, the variable of the environment that it sets, the value when there is none (null: a value is needed,
    // "" : the value is optional and 1 is the default).
    namespace
    {
        struct __x_option_t
        {
            const char *    name;
            const char *    variable;
            const char *    default_value;      // nullptr: the value is required.
        };

        const __x_option_t __x_options[] = {
            { "gc",             "APRIL_GC",             nullptr },
            { "gc-threshold",   "APRIL_GC_THRESHOLD",   nullptr },
            { "gc-stress",      "APRIL_GC_STRESS",      "1" },
            { "gc-poison",      "APRIL_GC_POISON",      "1" },
            { "gc-spans",       "APRIL_GC_SPANS",       "1" },
            { "xil-opt",        "APRIL_XIL_OPT",        "1" },
            { "no-xil-opt",     "APRIL_NO_XIL_OPT",     "1" },
            { "verify-xil",     "APRIL_VERIFY_XIL",     "1" },
            { "xil-stats",      "APRIL_XIL_STATS",      "1" },
            { "dump-ir",        "APRIL_DUMP_IR",        nullptr },
            { "cache",          "APRIL_CACHE",          nullptr },
            { "system",         "APRIL_SYSTEM",         nullptr },
        };
    }

    // Takes the options -X name[=value] and -Xname[=value] out of the arguments (up to a bare `--`), and sets them.
    bool april_options_t::__apply_x_options(std::vector<std::string> & args)
    {
        std::vector<std::string> rest;

        for (size_t k = 0; k < args.size(); k++)
        {
            const std::string & arg = args[k];

            if (arg == "--")
            {
                rest.insert(rest.end(), args.begin() + k, args.end());
                break;
            }

            if (arg.compare(0, 2, "-X") != 0)
            {
                rest.push_back(arg);
                continue;
            }

            std::string text = arg.substr(2);
            if (text.empty() && k + 1 < args.size())
                text = args[++k];

            // (strchr: the npos of find is a 32-bit number in some builds of the library.)
            const char * eq = std::strchr(text.c_str(), '=');
            std::string name = eq == nullptr? text : std::string(text.c_str(), eq);
            bool has_value = eq != nullptr;
            std::string value = has_value? std::string(eq + 1) : std::string();

            const __x_option_t * found = nullptr;
            for (const __x_option_t & option : __x_options)
            {
                if (name == option.name)
                    found = &option;
            }

            if (found == nullptr)
            {
                std::string names;
                for (const __x_option_t & option : __x_options)
                    names += (names.empty()? "" : ", ") + std::string(option.name);

                __report_usage_error(_F(_T("unknown option -X %1%; the options: %2%"), string_convert<char, char_t>(name),
                                        string_convert<char, char_t>(names)));
                exit_code = exit_usage;
                return false;
            }

            if (!has_value)
            {
                if (found->default_value == nullptr)
                {
                    __report_usage_error(_F(_T("-X %1% needs a value: -X %1%=<value>"), string_convert<char, char_t>(name)));
                    exit_code = exit_usage;
                    return false;
                }

                value = found->default_value;
            }

            __set_environment(found->variable, value);
        }

        args = rest;
        return true;
    }

    // Returns whether the text is the path of a file that april takes: a source, a project, a solution or an assembly.
    static bool __is_source_path(const char * text)
    {
        std::error_code ec;
        std::filesystem::path path(text);

        if (!std::filesystem::is_regular_file(path, ec))
            return false;

        std::string extension = path.extension().string();
        return extension == ".cs" || extension == ".vb" || extension == ".ap" || extension == ".lq" || extension == ".dialect" || extension == ".project" || extension == ".solution"
            || extension == std::string(".") + string_convert<char_t, char>(april_file_ext);
    }

    // Parses arguments.
    bool april_options_t::parse(int argc, char ** argv)
    {
        exit_code = exit_ok;
        __program_args.clear();

        // -O1 is --optimize=1: the parser of the options takes the value of a short option from the next word only (-O 1).
        {
            std::vector<std::string> words(argv, argv + argc);
            bool changed = false;

            for (size_t k = 1; k < words.size() && words[k] != "--"; k++)
            {
                const std::string & word = words[k];

                // (std::string::find returns a 32-bit npos in this build: the digits are tested one by one.)
                bool digits = word.size() > 2 && word.compare(0, 2, "-O") == 0;
                for (size_t i = 2; digits && i < word.size(); i++)
                    digits = word[i] >= '0' && word[i] <= '9';

                if (digits)
                {
                    words[k] = "--optimize=" + word.substr(2);
                    changed = true;
                }
            }

            if (changed)
            {
                std::vector<char *> pointers;
                for (std::string & word : words)
                    pointers.push_back(&word[0]);

                pointers.push_back(nullptr);
                return parse((int)words.size(), pointers.data());
            }
        }

        // The options -X, wherever they are.
        {
            std::vector<std::string> args(argv + (argc > 0? 1 : 0), argv + argc);

            bool has_x = false;
            for (const std::string & arg : args)
            {
                if (arg == "--")
                    break;

                if (arg.compare(0, 2, "-X") == 0)
                    has_x = true;
            }

            if (has_x)
            {
                if (!__apply_x_options(args))
                    return false;

                std::vector<std::string> words = { argc > 0? std::string(argv[0]) : std::string("april") };
                words.insert(words.end(), args.begin(), args.end());

                std::vector<char *> pointers;
                for (std::string & word : words)
                    pointers.push_back(&word[0]);

                pointers.push_back(nullptr);
                return parse((int)words.size(), pointers.data());
            }
        }

        // april debug file.cs --debug-port N: the same as april run --interpret file.cs --debug-port N.
        if (argc >= 2 && std::strcmp(argv[1], "debug") == 0)
        {
            std::vector<std::string> words = { std::string(argv[0]), "run", "--interpret" };
            for (int k = 2; k < argc; k++)
                words.push_back(argv[k]);

            std::vector<char *> pointers;
            for (std::string & word : words)
                pointers.push_back(&word[0]);

            pointers.push_back(nullptr);
            return parse((int)words.size(), pointers.data());
        }

        // april file.cs: the same as april run file.cs.
        if (argc >= 2 && __to_april_command(argv[1]) == april_command_t::__unknown__ && __is_source_path(argv[1]))
        {
            std::vector<std::string> words = { std::string(argv[0]), "run" };
            for (int k = 1; k < argc; k++)
                words.push_back(argv[k]);

            std::vector<char *> pointers;
            for (std::string & word : words)
                pointers.push_back(&word[0]);

            pointers.push_back(nullptr);
            return parse((int)words.size(), pointers.data());
        }

        if (argc == 1)
        {
            show_help();
            return false;
        }

        _A(argc >= 2);

        char * commandStr = argv[1];

        if (std::strcmp(commandStr, "-h") == 0 || std::strcmp(commandStr, "--help") == 0)
        {
            show_help();
            return false;
        }

        if (std::strcmp(commandStr, "-V") == 0 || std::strcmp(commandStr, "--version") == 0)
        {
            this->command = april_command_t::version;
            return true;
        }

        this->command = __to_april_command(commandStr);

        if (this->command == april_command_t::__unknown__)
        {
            char * s_cmd = argv[1];

            if (std::strcmp(s_cmd, "compile") == 0)
                std::cerr << "ERROR: the command compile was renamed to build" << std::endl;
            else if (__maybe_command(s_cmd))
                std::cerr << "ERROR: unknown command " << s_cmd << std::endl;
            else
                std::cerr << "ERROR: unknown command, and no file with the name " << s_cmd << std::endl;

            std::wcerr << std::endl << __help_message << std::endl;
            exit_code = exit_usage;
            return false;
        }

        argc -= 1;
        argv += 1;

        // What follows `--` is for the program: the parser does not see it.
        bool separated = false;
        for (int k = 1; k < argc; k++)
        {
            if (std::strcmp(argv[k], "--") == 0)
            {
                separated = true;

                for (int j = k + 1; j < argc; j++)
                    __program_args.push_back(argv[j]);

                argc = k;
                break;
            }
        }

        if (separated && this->command != april_command_t::run)
        {
            __report_usage_error(_T("the arguments of a program follow \"--\" in \"april run\" only"));
            exit_code = exit_usage;
            return false;
        }

        __cmdline_parser_t parser;
        return __parse(this->command, parser, argc, argv);
    }

    // Shows help.
    void april_options_t::show_help(april_command_t command, const string_t & action)
    {
        this->command = command;
        april_help_show(std::cout, __command_name(command), string_convert<char_t, char>(action));
    }

    // Shows help.
    void april_options_t::show_help()
    {
        std::wcout << __help_message << std::endl;
    }

    // Parses options.
    bool april_options_t::__parse(april_command_t command, __cmdline_parser_t & parser,
                                                            int argc, char ** argv)
    {
        // argc is 0 when only the options are wanted (the help of the command).
        _A(argc >= 0);

        string_t program_name = _F(_T("april %1%"), command);
        parser.set_program_name(string_convert<char_t, char>(program_name));

        switch (command)
        {
            case april_command_t::run:
                return __parse_run(parser, argc, argv);

            case april_command_t::build:
                return __parse_build(parser, argc, argv);

            case april_command_t::check:
                return __parse_check(parser, argc, argv);

            case april_command_t::dump:
                return __parse_dump(parser, argc, argv);

            case april_command_t::env:
                return __parse_env(parser, argc, argv);

            case april_command_t::cache:
                return __parse_cache(parser, argc, argv);

            case april_command_t::precompile:
                return __parse_precompile(parser, argc, argv);

            case april_command_t::crashes:
                return __parse_crashes(parser, argc, argv);

            case april_command_t::lang:
                return __parse_lang(parser, argc, argv);

            case april_command_t::help:
                return __parse_help(parser, argc, argv);

            case april_command_t::version:
                return __parse_version(parser, argc, argv);

            default:
                X_UNEXPECTED_F("unknown command %1%", command);
        }
    }

    // Parses the arguments with the parser.
    bool april_options_t::__check_parse(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        std::string command = __command_name(this->command);

        if (!parser.parse(argc, argv))
        {
            std::cerr << "ERROR: " << parser.error() << std::endl << std::endl
                      << "Use \"april " << command << (april_help_actions(command).empty()? "" : " <action>") << " -h\" for the options." << std::endl;
            exit_code = exit_usage;
            return false;
        }

        // The action is the first word, when the command has actions and it is one of them.
        const std::vector<std::string> & words = parser.rest();
        bool known = !words.empty() && april_help_has_action(command, words[0]);

        if (__exists(parser, "help"))
        {
            april_help_show(std::cout, command, known? words[0] : std::string());
            exit_code = exit_ok;
            return false;
        }

        // The options that the action does not take. (An action of a command that has actions is told by the first word, `list` when it is not told;
        // a word that is not an action is a mistake that the command tells.)
        std::string action;
        if (!april_help_actions(command).empty())
        {
            if (known)
                action = words[0];
            else if (words.empty() && (command == "lang" || command == "cache"))
                action = "list";
            else if (!words.empty() && command == "dump" && april_help_has_action(command, words[0]) == false)
                action = words[0];
            else
                return true;
        }

        for (const std::string & name : april_help_command_options(command))
        {
            if (!__exists(parser, name.c_str()))
                continue;

            std::string error = april_help_option_error(command, action, name);
            if (!error.empty())
            {
                __report_usage_error(string_convert<char, char_t>(error));
                exit_code = exit_usage;
                return false;
            }
        }

        return true;
    }

    // Parses running command.
    bool april_options_t::__parse_run(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        run_options_t & options = init_options<run_options_t>();

        int modes = (int)__exists(parser, "interpret") + (int)__exists(parser, "jit") + (int)__exists(parser, "native");
        if (modes > 1)
        {
            __report_usage_error(_T("--interpret, --jit and --native cannot be used together"));
            exit_code = exit_usage;
            return false;
        }

        // The debugger: the interpreter runs the program, and waits for a client at the port (modules/exec/debug.h).
        int debug_port = __get_int(parser, "debug-port", 0);
        if (debug_port > 0)
        {
            if (__exists(parser, "jit") || __exists(parser, "native"))
            {
                __report_usage_error(_T("--debug-port needs the interpreter: it cannot be used with --jit or --native"));
                exit_code = exit_usage;
                return false;
            }

            os::set_env("APRIL_DEBUG_PORT", std::to_string(debug_port).c_str());
        }

        if (__exists(parser, "interpret") || debug_port > 0)
            options.mode = run_mode_t::interpret;
        else if (__exists(parser, "jit"))
            options.mode = run_mode_t::jit;
        else if (__exists(parser, "native"))
            options.mode = run_mode_t::native;

        __copy_strings(__program_args, options.program_args);

        return __read_compile_options(parser, options);
    }

    // Parses building command.
    bool april_options_t::__parse_build(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        compile_options_t & options = init_options<compile_options_t>();
        if (!__read_compile_options(parser, options))
            return false;

        // The steps of a long build are told on the command line, unless --quiet.
        options.progress = !__exists(parser, "quiet");
        return true;
    }

    // Parses checking command.
    bool april_options_t::__parse_check(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        compile_options_t & options = init_options<compile_options_t>();
        return __read_compile_options(parser, options);
    }

    // Parses dumping command.
    bool april_options_t::__parse_dump(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        if (parser.rest().empty())
        {
            __report_usage_error(_T("what to dump is missing: ir, xil, meta, verify or debug"));
            exit_code = exit_usage;
            return false;
        }

        std::string kind = parser.rest()[0];
        // lang-tree-sample and languages are for the tests of the languages that are written in April: they are not told in the help.
        if (kind != "ir" && kind != "xil" && kind != "meta" && kind != "verify" && kind != "debug" && kind != "lang-tree-sample" && kind != "languages" && kind != "lexicon")
        {
            __report_usage_error(_F(_T("cannot dump '%1%': ir, xil, meta, verify or debug"), string_convert<char, char_t>(kind)));
            exit_code = exit_usage;
            return false;
        }

        dump_options_t & options = init_options<dump_options_t>();
        options.kind    = string_convert<char, char_t>(kind);
        options.filter  = __read_string(parser, "filter");
        if (options.filter.empty())
            options.filter = __read_string(parser, "method");

        return __read_compile_options(parser, options, 1);
    }

    // Parses env command.
    bool april_options_t::__parse_env(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        if (!parser.rest().empty())
        {
            __report_usage_error(_T("env has no arguments"));
            exit_code = exit_usage;
            return false;
        }

        return true;
    }

    // Parses cache command.
    bool april_options_t::__parse_cache(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        std::string action = parser.rest().empty()? std::string("list") : parser.rest()[0];

        if (parser.rest().size() > 1 || (action != "list" && action != "path" && action != "clean"))
        {
            __report_usage_error(_T("the action of cache is list, path or clean"));
            exit_code = exit_usage;
            return false;
        }

        cache_options_t & options = init_options<cache_options_t>();
        options.action = string_convert<char, char_t>(action);
        options.older_than_days = __get_int(parser, "older-than", -1);
        options.assemblies = __read_string(parser, "asm");

        return true;
    }

    // Parses crashes command.
    bool april_options_t::__parse_crashes(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        std::string action = parser.rest().empty()? std::string("list") : parser.rest()[0];
        if ((action != "list" && action != "path" && action != "clean") || parser.rest().size() > 1)
        {
            __report_usage_error(_T("the action of crashes is list, path or clean"));
            exit_code = exit_usage;
            return false;
        }

        init_options<crashes_options_t>().action = action;
        return true;
    }

    // Parses precompile command.
    bool april_options_t::__parse_precompile(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        for (const std::string & word : parser.rest())
        {
            if (word.size() < 5 || word.compare(word.size() - 4, 4, ".apl") != 0)
            {
                __report_usage_error(_T("precompile takes the files of libraries (.apl)"));
                exit_code = exit_usage;
                return false;
            }
        }

        precompile_options_t & options = init_options<precompile_options_t>();
        options.progress = !__exists(parser, "quiet");
        options.force    = __exists(parser, "force");
        options.libraries = parser.rest();

        return true;
    }

    // Parses lang command.
    bool april_options_t::__parse_lang(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        std::string action = parser.rest().empty()? std::string("list") : parser.rest()[0];
        if (action != "list" && action != "check" && action != "rules" && action != "info" && action != "document" && action != "translate" && action != "eval" && action != "tokens" && action != "new")
        {
            __report_usage_error(_T("the action of lang is list, check, rules, info, document, translate, eval, tokens or new"));
            exit_code = exit_usage;
            return false;
        }

        size_t skip = 1;
        std::string name;

        if (action != "list" && action != "check" && action != "rules")
        {
            if (parser.rest().size() < 2)
            {
                __report_usage_error(_F(_T("the language is missing: april lang %1% <language>"), string_convert<char, char_t>(action)));
                exit_code = exit_usage;
                return false;
            }

            name = parser.rest()[1];
            skip = 2;
        }

        // The code of a block: the next word, or a file.
        bool is_code = action == "translate" || action == "eval" || action == "tokens";
        std::string code;

        if (is_code)
        {
            std::string file = __get_str(parser, "file");

            if (!file.empty())
            {
                std::ifstream in;
                std::istream * source = &std::cin;

                if (file != "-")
                {
                    in.open(std::filesystem::path(file), std::ios::binary);
                    if (!in)
                    {
                        __report_usage_error(_F(_T("cannot read the file '%1%'"), string_convert<char, char_t>(file)));
                        exit_code = exit_usage;
                        return false;
                    }

                    source = &in;
                }

                code.assign(std::istreambuf_iterator<char>(*source), std::istreambuf_iterator<char>());
            }
            else
            {
                if (parser.rest().size() < 3)
                {
                    __report_usage_error(_F(_T("the code is missing: april lang %1% <language> <code>, or --file <file>"), string_convert<char, char_t>(action)));
                    exit_code = exit_usage;
                    return false;
                }

                code = parser.rest()[2];
                skip = 3;
            }
        }


        if (action == "new")
        {
            if (parser.rest().size() > 2)
            {
                __report_usage_error(_T("lang new makes one language: april lang new <Namespace.Class>"));
                exit_code = exit_usage;
                return false;
            }
        }

        std::string format = __get_str(parser, "format");
        if (format != "md" && format != "json")
        {
            __report_usage_error(_T("--format is md or json"));
            exit_code = exit_usage;
            return false;
        }

        if (__exists(parser, "list") && __exists(parser, "section"))
        {
            __report_usage_error(_T("--list and --section cannot be used together"));
            exit_code = exit_usage;
            return false;
        }

        // The page: --open, --html and --output are the HTML of the document, not the JSON of it, and not the list of the sections.
        bool page = __exists(parser, "open") || __exists(parser, "html") || !__get_str(parser, "output").empty();
        if (page && (format != "md" || __exists(parser, "list")))
        {
            __report_usage_error(_T("--open, --html and --output give the document as HTML: not with --format json or --list"));
            exit_code = exit_usage;
            return false;
        }

        lang_options_t & options = init_options<lang_options_t>();
        options.action  = string_convert<char, char_t>(action);
        options.name    = string_convert<char, char_t>(name);
        options.culture = string_convert<char, char_t>(__get_str(parser, "lang"));
        options.section = string_convert<char, char_t>(__get_str(parser, "section"));
        options.format  = string_convert<char, char_t>(format);
        options.list    = __exists(parser, "list");
        options.code    = string_convert<char, char_t>(code);
        options.statement = __exists(parser, "statement");
        options.prelude = string_convert<char, char_t>(__get_str(parser, "with"));
        options.directory = string_convert<char, char_t>(__get_str(parser, "dir"));
        options.word    = string_convert<char, char_t>(__get_str(parser, "name"));
        options.kind    = string_convert<char, char_t>(__get_str(parser, "kind"));
        options.force   = __exists(parser, "force");
        options.open    = __exists(parser, "open");
        options.html    = __exists(parser, "html");
        options.output  = string_convert<char, char_t>(__get_str(parser, "output"));

        // No file: the libraries that are next to System.apl.
        return __read_compile_options(parser, options, skip, true);
    }

    // Parses helping command.
    bool april_options_t::__parse_help(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __add_options(parser);

        if (!__check_parse(parser, argc, argv))
            return false;

        // `april help`: the commands.
        if (parser.rest().empty())
        {
            show_help();
            return false;
        }

        if (parser.rest().size() > 2)
        {
            __report_usage_error(_T("only one command, and one of its actions, can be asked about"));
            exit_code = exit_usage;
            return false;
        }

        help_options_t & options = init_options<help_options_t>();
        options.sub_command = string_convert<char, char_t>(parser.rest()[0]);
        if (parser.rest().size() > 1)
            options.sub_action = string_convert<char, char_t>(parser.rest()[1]);

        return true;
    }

    // Parses version command.
    bool april_options_t::__parse_version(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        return true;
    }

    // Adds the options that the command takes (the table of help_cli.cpp: the same that tells the help).
    void april_options_t::__add_options(__cmdline_parser_t & parser)
    {
        std::string command = __command_name(this->command);
        parser.add("help", 'h', "print this message");

        for (const std::string & name : april_help_command_options(command))
        {
            const help_option_t * option = april_help_option(name, command);
            if (option == nullptr || name == "help")
                continue;

            switch (option->kind)
            {
                case 'f':
                    parser.add(name, option->short_name, option->text);
                    break;

                case 'i':
                    parser.add<int>(name, option->short_name, option->text, false, std::atoi(option->def));
                    break;

                default:
                    parser.add<std::string>(name, option->short_name, option->text, false, option->def);
                    break;
            }
        }
    }

    // Reads compile options.
    bool april_options_t::__read_compile_options(__cmdline_parser_t & parser,
                                                compile_options_t & options, size_t skip_words, bool no_files_is_ok)
    {
        {
            std::vector<std::string> words = parser.rest();
            words.erase(words.begin(), words.begin() + (skip_words < words.size()? skip_words : words.size()));

            __copy_strings(words, options.files);
        }
        options.optimize    = __get_int(parser, "optimize", 0);
        options.optimize_given = __exists(parser, "optimize");
        options.configuration = __read_string(parser, "configuration");
        options.debug_mode    = __read_string(parser, "debug");
        if (!options.debug_mode.empty() && options.debug_mode != _T("none") && options.debug_mode != _T("embed") && options.debug_mode != _T("file"))
        {
            __report_usage_error(_T("--debug is none, embed or file"));
            exit_code = exit_usage;
            return false;
        }

        // The native code is optimized by default.
        if (__exists(parser, "optimize"))
            options.native_optimize = options.optimize;

        options.diagnostics      = __read_string(parser, "diagnostics");
        options.color            = __read_string(parser, "color");
        options.all_errors       = __exists(parser, "all-errors");
        options.execute_assembly = __read_string(parser, "execute");
        options.native_no_pie    = __exists(parser, "no-pie");
        options.verbose          = __exists(parser, "verbose");
        options.nullable         = __exists(parser, "nullable");

        // The documents: what is written (--doc), and the language that they are read in (--doc-lang).
        options.doc_mode = __read_string(parser, "doc");
        options.doc_lang = __read_string(parser, "doc-lang");
        if (!options.doc_mode.empty() && options.doc_mode != _T("none") && options.doc_mode != _T("embed") && options.doc_mode != _T("xml"))
        {
            __report_usage_error(_T("--doc is none, embed or xml"));
            exit_code = exit_usage;
            return false;
        }

        // (Without the option the file of the project says, and then none.)
        if (!options.doc_mode.empty())
            compile::doc_set_mode(options.doc_mode == _T("embed")? compile::doc_mode_t::embed : options.doc_mode == _T("xml")? compile::doc_mode_t::xml : compile::doc_mode_t::none);
        if (!options.doc_lang.empty())
            compile::doc_set_language(options.doc_lang);

        {
            string_t defined = __read_string(parser, "define") + _T(",");
            string_t current;

            for (char_t c : defined)
            {
                if (c == _T(',') || c == _T(';'))
                {
                    if (!current.empty())
                        options.defines.push_back(current);

                    current.clear();
                }
                else if (c != _T(' '))
                {
                    current.push_back(c);
                }
            }
        }
        options.native_clang     = __read_string(parser, "clang");
        options.trim             = __exists(parser, "trim");
        options.native_libs      = __read_string(parser, "libs");

        if (this->command == april_command_t::build)
        {
            options.output_path = __read_string(parser, "output");
            options.native      = __exists(parser, "native");
            options.jit         = __exists(parser, "jit");
            options.whole       = __exists(parser, "whole");

            if (options.whole && !options.jit)
            {
                __report_usage_error(options.native? _T("--native makes one file already: --whole is for --jit") : _T("--whole needs --jit"));
                exit_code = exit_usage;
                return false;
            }

            if (options.native && options.jit)
            {
                __report_usage_error(_T("--native and --jit cannot be used together"));
                exit_code = exit_usage;
                return false;
            }
        }
        else if (this->command == april_command_t::dump)
        {
            options.output_path = __read_string(parser, "output");
        }

        if (options.diagnostics != _T("text") && options.diagnostics != _T("json"))
        {
            __report_usage_error(_T("--diagnostics is text or json"));
            exit_code = exit_usage;
            return false;
        }

        if (options.color != _T("auto") && options.color != _T("always") && options.color != _T("never"))
        {
            __report_usage_error(_T("--color is auto, always or never"));
            exit_code = exit_usage;
            return false;
        }

        if (!(options.optimize >= 0 && options.optimize <= 3))
        {
            __report_usage_error(_F(_T("--optimize argument error, should in range 0-3, but '%1%' specified"),
                                    options.optimize));
            exit_code = exit_usage;
            return false;
        }

        // No file: the solution or the project of the current directory.
        if (options.files.empty() && !no_files_is_ok)
        {
            std::vector<std::string> solutions, projects;
            std::error_code ec;

            for (auto & entry : std::filesystem::directory_iterator(std::filesystem::current_path(ec), ec))
            {
                std::string extension = entry.path().extension().string();
                if (!entry.is_regular_file(ec))
                    continue;

                if (extension == std::string(".") + string_convert<char_t, char>(solution_file_ext))
                    solutions.push_back(entry.path().filename().string());
                else if (extension == std::string(".") + string_convert<char_t, char>(project_file_ext))
                    projects.push_back(entry.path().filename().string());
            }

            std::vector<std::string> & found = solutions.empty()? projects : solutions;

            if (found.size() == 1)
            {
                options.files.push_back(string_convert<char, char_t>(found[0]));
            }
            else if (found.empty())
            {
                __report_usage_error(_T("source files missing, and there is no .solution or .project in the current directory"));
                exit_code = exit_usage;
                return false;
            }
            else
            {
                std::string names;
                for (const std::string & name : found)
                    names += (names.empty()? "" : ", ") + name;

                __report_usage_error(_F(_T("source files missing, and the current directory has more than one %1%: %2%"),
                                        string_convert<char, char_t>(std::string(&solutions == &found? "solution" : "project")),
                                        string_convert<char, char_t>(names)));
                exit_code = exit_usage;
                return false;
            }
        }

        return true;
    }

    // Copies strings.
    void april_options_t::__copy_strings(const std::vector<std::string> & src,
                                         std::vector<string_t> & dst)
    {
        al::transform(src, std::back_inserter(dst), [](const std::string & s) {
            return string_convert<char, char_t>(s);
        });
    }

    ////////// ////////// ////////// ////////// /////////

    // Constructor.
    april_t::april_t(april_options_t & options) : __options(options)
    {
        // Empty.
    }

    // Executes.
    bool april_t::execute()
    {
        switch (__options.command)
        {
            case april_command_t::build:
                return __execute_build(__options.get<__t::compile_options_t>());

            case april_command_t::run:
                return __execute_run(__options.get<__t::run_options_t>());

            case april_command_t::check:
                return __execute_check(__options.get<__t::compile_options_t>());

            case april_command_t::dump:
                return __execute_dump(__options.get<__t::dump_options_t>());

            case april_command_t::env:
                return __execute_env();

            case april_command_t::cache:
                return __execute_cache(__options.get<__t::cache_options_t>());

            case april_command_t::crashes:
                return __execute_crashes(__options.get<__t::crashes_options_t>());

            case april_command_t::precompile:
                return __execute_precompile(__options.get<__t::precompile_options_t>());

            case april_command_t::lang:
                return __execute_lang(__options.get<__t::lang_options_t>());

            case april_command_t::help:
                return __execute_help(__options.get<__t::help_options_t>());

            case april_command_t::version:
                std::wcout << _T("April version: ") << JC_VERSION << std::endl;
                break;

            default:
                X_UNEXPECTED();
        }

        return true;
    }

    // Sets how the diagnostics are shown: on the standard error stream, with colors when it is a terminal.
    void april_t::__apply_diagnostics(const __t::compile_options_t & options)
    {
        diagnostics_settings_t & settings = diagnostics_settings();
        settings.to_stderr = true;
        ast_all_errors() = options.all_errors;
        ast_poison_clear();
        settings.format = options.diagnostics == _T("json")? diagnostics_format_t::json : diagnostics_format_t::text;

        if (options.color == _T("always"))
        {
            settings.color = true;
        }
        else if (options.color == _T("never"))
        {
            settings.color = false;
        }
        else
        {
            // auto: a terminal, and NO_COLOR is not set (https://no-color.org).
            const char * no_color = std::getenv("NO_COLOR");

            bool terminal = os::is_terminal(stderr);

            settings.color = terminal && (no_color == nullptr || *no_color == 0);
        }
    }

    // Executes build command.
    bool april_t::__execute_build(const __t::compile_options_t & options)
    {
        __apply_diagnostics(options);

        if (options.native)
            return april_xcompiler_t(options).compile_native();

        if (options.jit)
            return april_xcompiler_t(options).compile_jit();

        return april_xcompiler_t(options).compile();
    }

    // Executes check command.
    bool april_t::__execute_check(const __t::compile_options_t & options)
    {
        __apply_diagnostics(options);

        return april_xcompiler_t(options).check();
    }

    // Executes dump command.
    bool april_t::__execute_dump(const __t::dump_options_t & options)
    {
        __apply_diagnostics(options);

        // The sample tree that the tests of the languages that are written in April read (lang_tree.h): written to the output file.
        if (options.kind == _T("lang-tree-sample"))
            return april_write_lang_tree_sample(options.output_path);

        // lexicon: the tokens that a lexicon reads from a code (a test of lang_lexicon.h): the files are the lexicon and the code, the filter
        // has the literals of the pattern.
        if (options.kind == _T("lexicon"))
            return april_dump_lexicon(options.files, options.filter);

        return april_xcompiler_t(options).dump(string_convert<char_t, char>(options.kind),
                                               string_convert<char_t, char>(options.filter));
    }

    // Executes lang command.
    bool april_t::__execute_lang(const __t::lang_options_t & options)
    {
        __apply_diagnostics(options);

        // new: the files of a language are made, nothing is loaded.
        if (options.action == _T("new"))
        {
            lang_new_request_t request;
            request.full_name = string_convert<char_t, char>(options.name);
            request.word = string_convert<char_t, char>(options.word);
            request.directory = string_convert<char_t, char>(options.directory);
            request.force = options.force;
            request.kind = string_convert<char_t, char>(options.kind);

            return april_lang_new(request);
        }

        return april_xcompiler_t(options).lang(string_convert<char_t, char>(options.action), string_convert<char_t, char>(options.name),
                                               string_convert<char_t, char>(options.culture), string_convert<char_t, char>(options.section),
                                               string_convert<char_t, char>(options.format), options.list, string_convert<char_t, char>(options.code),
                                               options.statement, string_convert<char_t, char>(options.prelude),
                                               options.html, options.open, string_convert<char_t, char>(options.output));
    }

    // Executes env command.
    bool april_t::__execute_env()
    {
        return april_show_environment();
    }

    // Executes cache command.
    bool april_t::__execute_cache(const __t::cache_options_t & options)
    {
        return april_manage_cache(string_convert<char_t, char>(options.action), options.older_than_days, string_convert<char_t, char>(options.assemblies));
    }

    // Executes crashes command.
    bool april_t::__execute_crashes(const __t::crashes_options_t & options)
    {
        namespace os = __root_ns::os;

        if (options.action == "path")
        {
            std::cout << os::crash_directory() << std::endl;
            return true;
        }

        std::vector<os::crash_entry_t> all = os::list_crashes();

        if (options.action == "clean")
        {
            for (const os::crash_entry_t & e : all)
            {
                std::error_code ec;
                std::filesystem::remove(std::filesystem::u8path(e.dump), ec);
                std::filesystem::remove(std::filesystem::u8path(e.text), ec);
            }

            std::cout << "removed " << all.size() << " dump(s)" << std::endl;
            return true;
        }

        if (all.empty())
        {
            std::cout << "no crash dumps in " << os::crash_directory() << std::endl;
            return true;
        }

        for (const os::crash_entry_t & e : all)
        {
            char when[32] = "";
            std::time_t t = (std::time_t)e.time;
            std::tm * local = std::localtime(&t);
            if (local != nullptr)
                std::strftime(when, sizeof(when), "%Y-%m-%d %H:%M:%S", local);

            std::cout << when << "  " << (e.size / 1024) << " KB  " << e.dump << std::endl;

            // The first lines of the text that tell why: the exception and the address.
            std::ifstream in(std::filesystem::u8path(e.text));
            std::string line;
            while (std::getline(in, line))
            {
                if (line.compare(0, 6, "reason") == 0 || line.compare(0, 9, "exception") == 0 || line.compare(0, 7, "address") == 0 || line.compare(0, 6, "access") == 0)
                    std::cout << "    " << line << std::endl;
            }
        }

        return true;
    }

    // Executes precompile command.
    bool april_t::__execute_precompile(const __t::precompile_options_t & options)
    {
        return april_precompile(options.progress, options.force, options.libraries);
    }

    // Executes run command.
    bool april_t::__execute_run(const __t::run_options_t & options)
    {
        __apply_diagnostics(options);

        std::vector<std::string> args;
        for (const string_t & arg : options.program_args)
            args.push_back(string_convert<char_t, char>(arg));

        return april_xcompiler_t(options).run(options.mode, args);
    }

    // Executes help command.
    bool april_t::__execute_help(const __t::help_options_t & options)
    {
        april_command_t command = __to_april_command(options.sub_command.c_str());
        if (command == april_command_t::__unknown__)
        {
            __report_usage_error(_F(_T("unknown command %1%"), options.sub_command));
            std::wcerr << std::endl << __help_message << std::endl;

            __options.exit_code = exit_usage;
            return false;
        }

        if (!options.sub_action.empty() && !april_help_has_action(__command_name(command), string_convert<char_t, char>(options.sub_action)))
        {
            std::string actions;
            for (const std::string & name : april_help_actions(__command_name(command)))
                actions += (actions.empty()? "" : ", ") + name;

            __report_usage_error(_F(_T("the command %1% has no action %2%%3%"), options.sub_command, options.sub_action,
                string_convert<char, char_t>(actions.empty()? std::string(" (it has no actions)") : " (the actions: " + actions + ")")));
            __options.exit_code = exit_usage;
            return false;
        }

        __options.show_help(command, options.sub_action);
        return true;
    }

    ////////// ////////// ////////// ////////// /////////

    ////////// ////////// ////////// ////////// /////////
    // Memory guard: a runaway compile (polymorphic recursion of generics, say) took 140 GB and blue-screened the
    // machine. APRIL_MEM_LIMIT = bytes with an optional K/M/G suffix; 0 or off = no guard; default = half of the
    // physical memory. Over the limit the process prints a message and exits; a hard limit (+25%) backs it up.

    // Parses a size such as 8G, 512M; false when it is not a size.
    static bool __parse_size(const char * text, uint64_t * out)
    {
        char * end = nullptr;
        double v = std::strtod(text, &end);
        if (end == text || v < 0)
            return false;

        switch (*end)
        {
            case 'k': case 'K': v *= 1024.0; ++end; break;
            case 'm': case 'M': v *= 1024.0 * 1024; ++end; break;
            case 'g': case 'G': v *= 1024.0 * 1024 * 1024; ++end; break;
            case 't': case 'T': v *= 1024.0 * 1024 * 1024 * 1024; ++end; break;
            default: break;
        }

        if (*end == 'b' || *end == 'B') ++end;
        if (*end != '\0')
            return false;

        *out = (uint64_t)v;
        return true;
    }

    // Starts the guard.
    static void __start_memory_guard()
    {
        uint64_t limit = __root_ns::os::physical_memory_bytes() / 2;

        if (const char * text = std::getenv("APRIL_MEM_LIMIT"))
        {
            if (!std::strcmp(text, "off"))
                return;

            uint64_t v;
            if (__parse_size(text, &v))
                limit = v;
        }

        if (limit == 0)
            return;

        __root_ns::os::limit_process_memory(limit + limit / 4);

        std::thread([limit]() {
            for (;;)
            {
                std::this_thread::sleep_for(std::chrono::milliseconds(100));

                uint64_t used = __root_ns::os::process_memory_bytes();
                if (used > limit)
                {
                    std::fprintf(stderr, "april: memory guard: the process uses %.1f GB, over the limit of %.1f GB "
                        "(APRIL_MEM_LIMIT, 'off' disables). Exiting.\n", used / 1073741824.0, limit / 1073741824.0);
                    std::fflush(stderr);
                    std::_Exit(137);
                }
            }
        }).detach();
    }

    ////////// ////////// ////////// ////////// /////////

    // Main method.
    int __main(int argc, char ** argv)
    {
        phase_mark("main");
        static std::once_flag guard_started;
        std::call_once(guard_started, []() { __start_memory_guard(); });
        phase_mark("memory guard");

        try
        {
            april_options_t options;
            bool parsed = options.parse(argc, argv);
            phase_mark("options parsed");
            if (parsed)
            {
                if (april_t(options).execute())
                {
                    phase_mark("done (the destruction of the objects is after it)");
                    return exit_ok;
                }

                return options.exit_code != exit_ok? options.exit_code : exit_failed;
            }

            return options.exit_code;
        }
        catch (const error_t & err)
        {
            // The build or the program failed.
            std::wcerr << _str(err) << std::endl;
            return exit_failed;
        }
        catch (const std::exception & e)
        {
            std::cerr << "error: " << e.what() << std::endl;
            return exit_internal;
        }
    }

    ////////// ////////// ////////// ////////// /////////

    // Runs april in this process for an editor (april_session_run): the request is text, the fields separated by \x01:
    //   symbol files (the paths separated by ;), the count n of the texts, n times (path, text of the editor), then the arguments of the command line (without
    //   the name of the program). The answer: the exit code, a line feed, the diagnostics, \x01, what the symbol query tells. The state of a compile is not
    //   shared, so one analysis runs at a time.
    static std::string __session_run(const std::string & request);

    // The analyses are all made by one thread of their own: the interpreters of the languages and the garbage collector that a compile makes are bound to the thread that makes
    // them, so a call from another thread each time would not do. The caller waits for the answer.
    std::string session_run(const std::string & request)
    {
        struct job_t
        {
            std::mutex              lock;
            std::condition_variable changed;
            std::string             request;
            std::string             answer;
            bool                    done = false;
        };

        // A thread with its queue; they are never destroyed (the thread goes on when the program ends, or when it is stuck).
        struct worker_t
        {
            std::mutex                              lock;
            std::condition_variable                 changed;
            std::vector<std::shared_ptr<job_t>>     queue;
        };

        static std::mutex & workers_lock = *new std::mutex;
        static worker_t * current = nullptr;

        std::shared_ptr<job_t> job = std::make_shared<job_t>();
        job->request = request;

        worker_t * worker;
        {
            std::lock_guard<std::mutex> guard(workers_lock);
            if (current == nullptr)
            {
                worker = current = new worker_t;
                std::thread([worker]() {
                    for (;;)
                    {
                        std::shared_ptr<job_t> next;
                        {
                            std::unique_lock<std::mutex> guard(worker->lock);
                            worker->changed.wait(guard, [&]() { return !worker->queue.empty(); });
                            next = worker->queue.front();
                            worker->queue.erase(worker->queue.begin());
                        }

                        std::string answer = __session_run(next->request);

                        // A compile now and then fails with std::bad_alloc, and the same one a moment later does not (not understood yet): it is made again once.
                        if (answer.compare(0, 2, "3\n") == 0 && answer.find("bad_alloc") != std::string::npos)
                            answer = __session_run(next->request);

                        // Whatever made this thread a managed one (the interpreter of a language, a function of the runtime) holds the global lock of the threads:
                        // the program of this process (the editor) must not wait for it while the thread waits for the next job.
                        rtlib::thread_manager_t::instance().detach_current();

                        {
                            std::lock_guard<std::mutex> guard(next->lock);
                            next->answer = std::move(answer);
                            next->done = true;
                        }

                        next->changed.notify_all();
                    }
                }).detach();
            }
            else
            {
                worker = current;
            }
        }

        {
            std::lock_guard<std::mutex> guard(worker->lock);
            worker->queue.push_back(job);
        }

        worker->changed.notify_one();

        // The analysis of the code of an editor that does not end (a bug of the compiler) must not stop the editor for good: the thread is given up, and the next
        // analysis has a thread of its own (the state of the compiler is not safe then, but the editor goes on).
        std::unique_lock<std::mutex> guard(job->lock);
        if (!job->changed.wait_for(guard, std::chrono::seconds(30), [&]() { return job->done; }))
        {
            std::lock_guard<std::mutex> other(workers_lock);
            if (current == worker)
                current = nullptr;

            return "3\nthe analysis did not end in 30 seconds\x01";
        }

        return job->answer;
    }

    static std::string __session_run(const std::string & request)
    {
        static std::mutex lock;
        std::lock_guard<std::mutex> guard(lock);

        std::vector<std::string> fields;
        for (size_t at = 0;;)
        {
            size_t end = request.find('\x01', at);
            if (end >= request.size())
            {
                fields.push_back(request.substr(at));
                break;
            }

            fields.push_back(request.substr(at, end - at));
            at = end + 1;
        }

        if (fields.size() < 2)
            return "2\nbad request\x01";

        size_t count = (size_t)std::atoi(fields[1].c_str());
        if (fields.size() < 2 + count * 2)
            return "2\nbad request\x01";

        std::map<std::string, std::string> overlay;
        for (size_t k = 0; k < count; k++)
        {
            std::string key = fields[2 + k * 2];
            for (char & c : key)
                c = c == '\\' ? '/' : (char)std::tolower((unsigned char)c);

            overlay[key] = fields[3 + k * 2];
        }

        std::vector<std::string> args;
        args.push_back("april");
        for (size_t k = 2 + count * 2; k < fields.size(); k++)
            args.push_back(fields[k]);

        std::vector<char *> pointers;
        for (std::string & arg : args)
            pointers.push_back(&arg[0]);

        pointers.push_back(nullptr);

        std::string symbols;
        session_overlay() = &overlay;
        session_symbols() = &symbols;
        session_symbol_files() = fields[0];

        // The output of the diagnostics is kept.
        std::wostringstream wout, werr;
        std::ostringstream out, err;
        std::wstreambuf * wcout_buffer = std::wcout.rdbuf(wout.rdbuf());
        std::wstreambuf * wcerr_buffer = std::wcerr.rdbuf(werr.rdbuf());
        std::streambuf * cout_buffer = std::cout.rdbuf(out.rdbuf());
        std::streambuf * cerr_buffer = std::cerr.rdbuf(err.rdbuf());

        int code;
        try
        {
            code = __main((int)args.size(), pointers.data());
        }
        catch (const std::exception & e)
        {
            err << "error: " << e.what() << std::endl;
            code = exit_internal;
        }
        catch (...)
        {
            err << "error: unknown" << std::endl;
            code = exit_internal;
        }

        std::wcout.rdbuf(wcout_buffer);
        std::wcerr.rdbuf(wcerr_buffer);
        std::cout.rdbuf(cout_buffer);
        std::cerr.rdbuf(cerr_buffer);

        session_overlay() = nullptr;
        session_symbols() = nullptr;
        session_symbol_files().clear();

        std::string answer = std::to_string(code) + "\n" + string_convert<char_t, char>(string_t(wout.str()));
        answer += string_convert<char_t, char>(string_t(werr.str()));
        answer += out.str();
        answer += err.str();
        answer += '\x01';
        answer += symbols;
        return answer;
    }

    ////////// ////////// ////////// ////////// /////////

}  // X_ROOT_NS::modules::april


////////// ////////// ////////// ////////// /////////

namespace __april = __root_ns::modules::april;

// Main function. The arguments are in UTF-8, as the rest of april expects (those of main are in the code page of
// the system on Windows, that the paths with other characters would not survive).
#ifdef APRIL_CLI_LIBRARY
// The program is a library that the launcher of april loads (os/windows/launcher.cpp): the libraries that april uses and does not make are in the directory deps.
extern "C" __declspec(dllexport) int april_cli_main(int argc, char ** argv)
#else
int main(int argc, char ** argv)
#endif
{
    if (__root_ns::os::narrow_text_is_ansi())
    {
        // The narrow strings of the paths are UTF-8, not the code page of the system.
        ::boost::filesystem::path::imbue(__root_ns::utf8_locale());

        // The wide streams write UTF-8 (they stop at the first character that is not ASCII, else).
        std::locale utf8 = __root_ns::utf8_locale();
        std::wcout.imbue(utf8);
        std::wcerr.imbue(utf8);
    }

    std::vector<std::string> args = __root_ns::os::command_line_arguments(argc, argv);

    // A crash leaves a dump (see os_crash.h): the name of the program that was started names it.
    {
        std::string program = args.empty() ? "april" : args[0];
        size_t slash = program.find_last_of("/\\");
        if (slash != std::string::npos)
            program = program.substr(slash + 1);

        if (program.size() > 4 && program.compare(program.size() - 4, 4, ".exe") == 0)
            program.resize(program.size() - 4);

        std::wstring version = JC_VERSION;
        __root_ns::os::install_crash_handler(program.empty() ? "april" : program, "April " + std::string(version.begin(), version.end()));
    }

    std::vector<char *> pointers;
    for (std::string & arg : args)
        pointers.push_back(&arg[0]);

    pointers.push_back(nullptr);
    return __april::__main(argc, pointers.data());
}


#ifdef APRIL_CLI_LIBRARY
// The editors call it from their own process (it is a DllImport in devtools): the answer is kept until the next call of the same thread. See session_run.
extern "C" __declspec(dllexport) const char * april_session_run(const char * request)
{
    // (Of the thread: the editors call it from many threads, and the answer of one must not be changed by the next call of another before it is read.)
    static thread_local std::string answer;
    answer = __april::session_run(request == nullptr? "" : request);
    return answer.c_str();
}
#endif
