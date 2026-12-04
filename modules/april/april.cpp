
#include <april.h>
#include <lib.h>

namespace X_ROOT_NS::modules::april {

    typedef april_error_code_t __e_t;

    ////////// ////////// ////////// ////////// /////////

    // April commands.
    X_ENUM_INFO(april_command_t)

        // Build command.
        X_C(build,          _T("build"))

        // Run command.
        X_C(run,            _T("run"))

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
        X_D(duplicated_executable_assembly_,    _T("duplicated assemblies '%1%'"))

        // Duplicated executable assembly.
        X_D(duplicated_executable_assembly,     _T("duplicated assemblies"))

        // No executable assembly.
        X_D(no_executable_assembly, _T("no executable assembly"))

        // Optimize argument error.
        X_D(optimize_argument_error,
            _T("--optimize argument error, should in range 0-3, but '%1%' specified"))

        // System.apl is given.
        X_D(system_assembly_specified,
            _T("assembly '%1%' cannot be specified: System.apl is used by every program"))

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

    // Reads string.
    static string_t __read_string(__cmdline_parser_t & parser, const char * name)
    {
        return string_convert<char, char_t>(parser.get<std::string>(name));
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
        _T("        version     print April version\n")
        _T("        help        print the help of a command\n")
        _T("\n")
        _T("The options:\n")
        _T("\n")
        _T("        -h, --help      print this message (after a command: the options of it)\n")
        _T("        -V, --version   print April version\n")
        _T("\n")
        _T("Use \"april help <command>\" for more information about a command.\n");

    // Converts to april command.
    static april_command_t __to_april_command(const char_t * cmd)
    {
        if (al::equals(cmd, _T("build")))
            return april_command_t::build;

        if (al::equals(cmd, _T("run")))
            return april_command_t::run;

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

    // Parses arguments.
    bool april_options_t::parse(int argc, char ** argv)
    {
        exit_code = exit_ok;
        __program_args.clear();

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
                std::cerr << "ERROR: command missing" << std::endl;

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
    void april_options_t::show_help(april_command_t command)
    {
        this->command = command;

        __cmdline_parser_t parser;
        if (__parse(command, parser, 0, nullptr))
        {
            std::cout << parser.usage().c_str() << std::endl;
        }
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
        if (!parser.parse(argc, argv))
        {
            std::cerr << "ERROR: " << parser.error() << std::endl << std::endl << parser.usage();
            exit_code = exit_usage;
            return false;
        }

        if (parser.exist("help"))
        {
            std::cout << parser.usage();
            exit_code = exit_ok;
            return false;
        }

        return true;
    }

    // Parses running command.
    bool april_options_t::__parse_run(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __init_compile_parser(parser);
        parser.add("interpret", 'i', "run with the interpreter");
        parser.add("jit", 'j', "run with the JIT, in this process; no other way when it cannot");
        parser.add("native", 'n', "build a native executable (clang) and run it; no other way when it cannot");
        parser.footer("files ... [-- arguments of the program]");

        if (argc == 0)
            return true;

        if (!__check_parse(parser, argc, argv))
            return false;

        run_options_t & options = init_options<run_options_t>();

        int modes = (int)parser.exist("interpret") + (int)parser.exist("jit") + (int)parser.exist("native");
        if (modes > 1)
        {
            __report_usage_error(_T("--interpret, --jit and --native cannot be used together"));
            exit_code = exit_usage;
            return false;
        }

        if (parser.exist("interpret"))
            options.mode = run_mode_t::interpret;
        else if (parser.exist("jit"))
            options.mode = run_mode_t::jit;
        else if (parser.exist("native"))
            options.mode = run_mode_t::native;

        __copy_strings(__program_args, options.program_args);

        return __read_compile_options(parser, options);
    }

    // Parses building command.
    bool april_options_t::__parse_build(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        __init_compile_parser(parser);

        if (argc == 0)
            return true;

        if (!__check_parse(parser, argc, argv))
            return false;

        compile_options_t & options = init_options<compile_options_t>();
        return __read_compile_options(parser, options);
    }

    // Parses helping command.
    bool april_options_t::__parse_help(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        parser.add("help", 'h', "print this message");
        parser.footer(string_convert<char_t, char>(
            _F(_T("<command: %1%>"), __all_commands())
        ));

        if (argc == 0)
            return true;

        if (!__check_parse(parser, argc, argv))
            return false;

        // `april help`: the commands.
        if (parser.rest().empty())
        {
            show_help();
            return false;
        }

        if (parser.rest().size() > 1)
        {
            __report_usage_error(_T("only one command can be asked about"));
            exit_code = exit_usage;
            return false;
        }

        help_options_t & options = init_options<help_options_t>();
        options.sub_command = string_convert<char, char_t>(parser.rest()[0]);

        return true;
    }

    // Parses version command.
    bool april_options_t::__parse_version(__cmdline_parser_t & parser, int argc, char ** argv)
    {
        return true;
    }

    // Initialize compile parser.
    void april_options_t::__init_compile_parser(__cmdline_parser_t & parser)
    {
        parser.add("help", 'h', "print this message");
        parser.footer("files ...");
        parser.add<int>("optimize", 'O', "optimize level, <0|1|2|3>", false, 0);
        parser.add<std::string>("execute", 'e', "execute assembly name", false, "");

        // The compiler makes the assemblies in a directory, and the native executable.
        if (this->command == april_command_t::build)
        {
            parser.add<std::string>("output", 'o',
                        "output directory, or the executable with --native", false, "");

            parser.add("native", 'n', "build a native executable");
        }

        parser.add<std::string>("clang", 0, "clang++ driver for native builds", false, "");
        parser.add<std::string>("libs", 0, "directory of april static libraries", false, "");
        parser.add("no-pie", 0, "link native executables with -no-pie");
        parser.add("nullable", 0, "analyze the null states of the references, as #nullable enable");
        parser.add("verbose", 'v', "tell why a program is not run native, show the commands of the build");
    }

    // Reads compile options.
    bool april_options_t::__read_compile_options(__cmdline_parser_t & parser,
                                                compile_options_t & options)
    {
        __copy_strings(parser.rest(), options.files);
        options.optimize    = parser.get<int>("optimize");

        // The native code is optimized by default.
        if (parser.exist("optimize"))
            options.native_optimize = options.optimize;

        options.execute_assembly = __read_string(parser, "execute");
        options.native_no_pie    = parser.exist("no-pie");
        options.verbose          = parser.exist("verbose");
        options.nullable         = parser.exist("nullable");
        options.native_clang     = __read_string(parser, "clang");
        options.native_libs      = __read_string(parser, "libs");

        if (this->command == april_command_t::build)
        {
            options.output_path = __read_string(parser, "output");
            options.native      = parser.exist("native");
        }

        if (!(options.optimize >= 0 && options.optimize <= 3))
        {
            __report_usage_error(_F(_T("--optimize argument error, should in range 0-3, but '%1%' specified"),
                                    options.optimize));
            exit_code = exit_usage;
            return false;
        }

        if (options.files.empty())
        {
            __report_usage_error(_T("source files missing"));
            exit_code = exit_usage;
            return false;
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

    // Executes build command.
    bool april_t::__execute_build(const __t::compile_options_t & options)
    {
        if (options.native)
            return april_xcompiler_t(options).compile_native();

        return april_xcompiler_t(options).compile();
    }

    // Executes run command.
    bool april_t::__execute_run(const __t::run_options_t & options)
    {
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

        __options.show_help(command);
        return true;
    }

    ////////// ////////// ////////// ////////// /////////

    // Main method.
    int __main(int argc, char ** argv)
    {
        try
        {
            april_options_t options;
            if (options.parse(argc, argv))
            {
                if (april_t(options).execute())
                    return exit_ok;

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

}  // X_ROOT_NS::modules::april


////////// ////////// ////////// ////////// /////////

namespace __april = __root_ns::modules::april;

#ifdef _WIN32

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <shellapi.h>

#include <codecvt>
#include <locale>

// Main function. The arguments are in UTF-8, as the rest of april expects (those of main are in
// the code page of the system, that the paths with other characters would not survive).
int main(int argc, char ** argv)
{
    // The narrow strings of the paths are UTF-8, not the code page of the system.
    ::boost::filesystem::path::imbue(april::utf8_locale());

    // The wide streams write UTF-8 (they stop at the first character that is not ASCII, else).
    std::locale utf8 = april::utf8_locale();
    std::wcout.imbue(utf8);
    std::wcerr.imbue(utf8);

    int wargc = 0;
    LPWSTR * wargv = CommandLineToArgvW(GetCommandLineW(), &wargc);

    if (wargv == nullptr || wargc != argc)
        return __april::__main(argc, argv);

    std::vector<std::string> args;
    for (int k = 0; k < wargc; k++)
    {
        int n = WideCharToMultiByte(CP_UTF8, 0, wargv[k], -1, nullptr, 0, nullptr, nullptr);
        std::string arg(n > 0? n - 1 : 0, '\0');

        if (n > 1)
            WideCharToMultiByte(CP_UTF8, 0, wargv[k], -1, &arg[0], n, nullptr, nullptr);

        args.push_back(std::move(arg));
    }

    LocalFree(wargv);

    std::vector<char *> pointers;
    for (std::string & arg : args)
        pointers.push_back(&arg[0]);

    pointers.push_back(nullptr);
    return __april::__main(argc, pointers.data());
}

#else

// Main function
int main(int argc, char ** argv)
{
    return __april::__main(argc, argv);
}

#endif

