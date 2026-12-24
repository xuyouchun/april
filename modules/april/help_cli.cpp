#include <april.h>
#include "help_cli.h"

#include <algorithm>
#include <cstring>
#include <set>
#include <sstream>

namespace X_ROOT_NS::modules::april {

    namespace
    {
        ////////// ////////// ////////// ////////// //////////
        // The options. The same name can have more than one entry: the one of the command (`owner`) comes first, the one that has no owner is for the others.

        const help_option_t __options[] = {
            // name            short kind value        default   owner    text
            { "help",           'h', 'f', nullptr,     nullptr,  nullptr, "print this message" },

            // The compiler.
            { "optimize",       'O', 'i', "<0-3>",     "0",      nullptr, "optimize level; the native code is optimized by default" },
            { "execute",        'e', 's', "<name>",    "",       nullptr, "the assembly whose entry point is run (default: the one that has the only entry point)" },
            { "output",         'o', 's', "<path>",    "",       "build", "the directory of the assemblies, or the executable with --native and --jit" },
            { "output",         'o', 's', "<file>",    "",       "dump",  "the file to write (default: the standard output)" },
            { "output",         'o', 's', "<file>",    "",       "lang",  "document: write the HTML to this file (the document is HTML then)" },
            { "native",         'n', 'f', nullptr,     nullptr,  "build", "build a native executable (links with the bundled linker, or clang when there is none)" },
            { "native",         'n', 'f', nullptr,     nullptr,  "run",   "build a native executable and run it; no other way when it cannot" },
            { "interpret",      'i', 'f', nullptr,     nullptr,  nullptr, "run with the interpreter" },
            { "jit",            'j', 'f', nullptr,     nullptr,  "run",   "run with the JIT, in this process; no other way when it cannot" },
            { "jit",            'j', 'f', nullptr,     nullptr,  "build", "build a small program with the name of the program that starts the assemblies with the JIT (not april.exe)" },
            { "trim",           0,   'f', nullptr,     nullptr,  nullptr, "make only the code that the program reaches (default: all the functions and classes of its assemblies are made, so what is found by name with reflection is there; with --jit the assemblies of the precompiled unit are not made again). Tells when the program finds members by name" },
            { "whole",          0,   'f', nullptr,     nullptr,  "build", "with --jit: the program carries its assemblies in itself (not those of the libraries of april), and takes them out when it is started the first time" },
            { "configuration",  'c', 's', "<name>",    "",       nullptr, "the configuration (Debug and Release, and the ones of the solution): its optimize, debug and symbols; default: the one of the solution, then Debug" },
            { "debug",          0,   's', "<none|embed|file>", "", nullptr, "the debug information (source places and local variables): not made, a resource of the assembly, or a file .apdb next to it; replaces the one of the configuration" },
            { "doc",            0,   's', "<none|embed|xml>", "", "build", "the documents (the comments /// <summary>): not made (none, the default; the <doc> of the project file can say another), a resource of the assembly (embed), or a file .xml next to it (xml). Made for System with embed" },
            { "doc-lang",       0,   's', "<tag>",     "",       nullptr, "the language that the documents are read in (zh-CN: that, zh, then the default language); the default is the environment APRIL_DOC_LANG" },
            { "diagnostics",    0,   's', "<text|json>", "text", nullptr, "how the errors are shown: text, or json (an object a line)" },
            { "all-errors",     0,   'f', nullptr,     nullptr,  nullptr, "tell the errors that another error caused too" },
            { "color",          0,   's', "<when>",    "auto",   nullptr, "colors of the errors: auto, always or never" },
            { "clang",          0,   's', "<path>",    "",       nullptr, "the clang++ driver of the native builds (optional: the bundled linker is used when it is there)" },
            { "libs",           0,   's', "<dir>",     "",       nullptr, "the directory of the static libraries of april" },
            { "no-pie",         0,   'f', nullptr,     nullptr,  nullptr, "link the native executables with -no-pie" },
            { "nullable",       0,   'f', nullptr,     nullptr,  nullptr, "analyze the null states of the references, as #nullable enable" },
            { "define",         'D', 's', "<symbols>", "",       nullptr, "the symbols that the files define, separated by , or ; (the calls of [Conditional(\"DEBUG\")] methods are kept)" },
            { "quiet",          'q', 'f', nullptr,     nullptr,  "build", "do not tell the steps of a long build (--native, --jit)" },
            { "quiet",          'q', 'f', nullptr,     nullptr,  "precompile", "do not tell the steps" },
            { "debug-port",     0,   'i', "<port>",    "0",      "run",   "run with the interpreter and the debugger, that listens on this port of the local machine until a client (the IDE) comes (see docs/debugging.md)" },
            { "verbose",        'v', 'f', nullptr,     nullptr,  nullptr, "tell why a program is not run native, show the commands of the build" },

            // dump.
            { "method",         'm', 's', "<text>",    "",       nullptr, "only the methods (meta: the types and members) that have this text in their names" },
            { "filter",         0,   's', "<text>",    "",       nullptr, "the same as --method" },

            // cache.
            { "older-than",     0,   'i', "<days>",    "-1",     nullptr, "remove only the builds that are older than this number of days" },
            { "asm",            0,   's', "<names>",   "",       "cache", "remove only the builds that have one of these assemblies (the names of the projects, separated by , or ;)" },

            // lang.
            { "lang",           0,   's', "<culture>", "",       nullptr, "the language of the documents: en, zh, zh-CN (default: the one of the system: APRIL_LANG, LANG)" },
            { "section",        0,   's', "<id>",      "",       nullptr, "only this section: its id or its title (--list tells them)" },
            { "format",         0,   's', "<md|json>", "md",     nullptr, "md (the text) or json" },
            { "list",           0,   'f', nullptr,     nullptr,  nullptr, "the languages and the sections of the document, not its text" },
            { "open",           0,   'f', nullptr,     nullptr,  nullptr, "show the document as a page in the default browser (the HTML is a file in the temporary directory, or the one of --output)" },
            { "html",           0,   'f', nullptr,     nullptr,  nullptr, "write the document as HTML (to the standard output, or to --output)" },
            { "file",           0,   's', "<file>",    "",       nullptr, "the code is in this file (- is the standard input)" },
            { "statement",      0,   'f', nullptr,     nullptr,  nullptr, "the block is a statement (<%name code %>;), not an expression" },
            { "with",           0,   's', "<code>",    "",       nullptr, "C# statements before the block (the variables that it uses), e.g. \"Double x = 2;\"" },
            { "dir",            0,   's', "<dir>",     "",       nullptr, "the directory where the files are made (default: the current one)" },
            { "name",           0,   's', "<word>",    "",       nullptr, "the name of the language, 1-16 lowercase letters (default: the class in lowercase)" },
            { "kind",           0,   's', "<kind>",    "",       nullptr, "dialect (default; a .dialect file) or csharp (a class of Language written in April)" },
            { "force",          0,   'f', nullptr,     nullptr,  "precompile", "make the unit again, when it is there" },
            { "force",          0,   'f', nullptr,     nullptr,  nullptr, "write the files that are there again" },
        };

        ////////// ////////// ////////// ////////// //////////
        // The commands and their actions.

        struct __action_t
        {
            const char * name;
            const char * usage;         // What follows the name of the action.
            const char * summary;       // One line.
            const char * options;       // The names, separated by spaces.
            const char * details;       // The text of the page of the action.
            const char * examples;      // The lines, separated by \n.
        };

        struct __command_t
        {
            const char * name;
            const char * usage;         // What follows `april name [options]` when the command has no actions.
            const char * summary;
            const char * options;       // When the command has no actions.
            const char * details;
            const char * examples;
            std::vector<__action_t> actions;
        };

        // The options of the commands that build or load files: how the errors are told, and what the files define.
        #define __DIAG      "diagnostics all-errors color"
        #define __SOURCES   "define nullable configuration debug " __DIAG

        const std::vector<__command_t> & __commands()
        {
            static const std::vector<__command_t> commands = {
                {
                    "build", "<files ...>", "compile sources, projects and solutions to assemblies; --native: make an executable",
                    "optimize execute output native jit whole trim clang libs no-pie quiet verbose doc doc-lang " __SOURCES,
                    "Compiles the files (sources, .project, .solution) and writes the assemblies (.apl) to the directory of --output (default: the current one). With --native the\n"
                    "program is built to an executable: --output is the path of that file. The libraries of april that the program uses are found next to System.apl.\n"
                    "With --jit the program is a small executable that has the name of the program (the process is not april.exe), with its assemblies next to it: it starts them with the\n"
                    "JIT of april (the one that built it, else the one in PATH; APRIL_LAUNCHER=<directory of april> says another one). A machine whose System is older than the one that\n"
                    "the assemblies were built over tells it. With --whole the assemblies (not those of the libraries of april) are in the executable, and are taken out to\n"
                    "%LOCALAPPDATA%\\april\\whole when it is started the first time: it is one file.\n"
                    "\n"
                    "Exit code: 0 done, 1 the program has errors, 2 the command line is wrong.",
                    "april build main.cs -o out\n"
                    "april build app.solution -o bin\n"
                    "april build main.cs --native -o main.exe\n"
                    "april build app.solution --jit -o bin/app.exe\n"
                    "april build app.solution --jit --whole -o app.exe\n"
                    "april build main.cs -D DEBUG --diagnostics=json",
                    {}
                },
                {
                    "run", "<files ...> [-- arguments of the program]", "build the program (cached) and run it; --jit, --native, --interpret",
                    "optimize execute interpret jit native trim clang libs no-pie verbose debug-port " __SOURCES,
                    "Builds the files (the build is kept in the cache: april env tells where; it is made again only when something changed) and runs the program. What follows -- is\n"
                    "for the program (Main(String[] args)). The program is run by the best way that there is; --interpret, --jit and --native choose one (the last two do not fall back).\n"
                    "\n"
                    "Exit code: the one of the program (Environment.ExitCode, or the result of Main); 70 when an exception was not caught; 1 errors in the program; 2 the command line.\n"
                    "april file.cs [-- arguments] is the same as april run file.cs [-- arguments].",
                    "april run main.cs\n"
                    "april run main.cs -- one two\n"
                    "april run --jit app.project\n"
                    "april main.vb",
                    {}
                },
                {
                    "check", "<files ...>", "compile the files and tell the errors, nothing is written",
                    "doc-lang " __SOURCES,
                    "Compiles the files in a temporary directory, tells the errors and keeps nothing. It is the quick way to see whether a program is right, and it is what an editor\n"
                    "or a build step can ask for: with --diagnostics=json every error is an object a line (level, code, message, file, line, column).\n"
                    "\n"
                    "Exit code: 0 no errors, 1 errors, 2 the command line is wrong.",
                    "april check main.cs\n"
                    "april check app.solution --all-errors\n"
                    "april check main.vb --diagnostics=json",
                    {}
                },
                {
                    "dump", "", "show the LLVM IR, the xils or the metadata of a program",
                    "",
                    "Shows what the compiler made of a program (the sources are compiled as check does), or what an assembly (.apl) has in it.",
                    "april dump ir main.cs -o main.ll\n"
                    "april dump xil main.cs -m Main\n"
                    "april dump meta out/main.apl",
                    {
                        { "ir", "<files ...>", "the LLVM IR of the program", "optimize output " __SOURCES,
                          "Writes the LLVM IR that the native build would link: to the standard output, or to the file of --output.",
                          "april dump ir main.cs\n"
                          "april dump ir main.cs -O 2 -o main.ll" },
                        { "xil", "<files ...>", "the xils (the code of the interpreter) of the methods", "optimize output method filter " __SOURCES,
                          "Shows the xils of the methods of the program, or of an assembly (.apl: they are read from it; System.apl too). --method keeps the methods that have its text\n"
                          "in their names. The xils of sources are written to the error stream, those of an assembly to the standard output.",
                          "april dump xil main.cs\n"
                          "april dump xil main.cs -m Fib\n"
                          "april dump xil out/main.apl --method Main" },
                        { "meta", "<files ...>", "the metadata of an assembly: types, members, attributes", "output method filter " __SOURCES,
                          "Shows the types and the members of a program or of an assembly (.apl), with their attributes: the types, the fields, the methods with their signatures, the\n"
                          "interfaces that they implement. --filter keeps the types and members that have its text in their names.",
                          "april dump meta out/main.apl\n"
                          "april dump meta main.cs --filter Shape\n"
                          "april dump meta bin/lib/System.apl --filter Thread_Sleep" },
                        { "verify", "<files ...>", "check the bodies of the methods of an assembly (see APRIL_VERIFY)", "output method filter " __SOURCES,
                          "Checks the body of every method of an assembly (.apl): the xils are complete, the jumps and the blocks are inside the method, the stack has what the xils\n"
                          "take, the local variables have a value before they are read. Tells each method that is not valid, and the count; the exit code is 1 when there is one.\n"
                          "--method keeps the methods that have its text in their names.",
                          "april dump verify out/main.apl\n"
                          "april dump verify bin/lib/System.apl --method Console" },
                        { "debug", "<files ...>", "the debug information of an assembly: the places of the statements, the locals", "output method filter " __SOURCES,
                          "Shows the debug information that was built with --debug embed or --debug file (the configuration Debug has it): for each method the source file, the\n"
                          "places of the statements (the xil index, the lines and the columns), and the local variables with their slots. --method keeps the methods that have\n"
                          "its text in their ids.",
                          "april dump debug bin/Debug/main.apl\n"
                          "april dump debug bin/Debug/main.apl --method Main" },
                    }
                },
                {
                    "env", "", "show what april finds in the system: libraries, JIT, clang, cache",
                    "",
                    "Tells the version of april, where System.apl and the libraries next to it are, whether the JIT and the linker of the native builds (bundled, or clang) are there, and the directory of the cache.\n"
                    "The environment variables that tune april (APRIL_CACHE, APRIL_SYSTEM, ...) change what it tells; so do the options -X of the other commands.",
                    "april env",
                    {}
                },
                {
                    "cache", "", "list or clean the builds of the programs that were run",
                    "",
                    "april run keeps its builds in a cache directory, one directory for each program (a name of 32 hexadecimal digits). The command shows or cleans them; nothing else in\n"
                    "that directory is touched. The directory is APRIL_CACHE, or the default one (april env, april cache path).",
                    "april cache\n"
                    "april cache clean --older-than 30",
                    {
                        { "list", "", "the builds that are kept: path, size, age", "",
                          "The default action. One line for each build: the directory, its size and the days since it was made (the time of its manifest; a run does not refresh it).",
                          "april cache\n"
                          "april cache list" },
                        { "path", "", "the directory of the cache", "",
                          "Writes the path of the cache directory, and nothing else (for scripts).",
                          "april cache path" },
                        { "clean", "", "remove the builds", "older-than asm",
                          "Removes the builds (only the directories that are named by 32 hexadecimal digits). --older-than keeps the builds that are younger than that number of days; --asm removes only the builds that have one of the assemblies (a project is rebuilt from nothing).",
                          "april cache clean\n"
                          "april cache clean --older-than 30\n"
                          "april cache clean --asm MyApp,MyLib" },
                    }
                },
                {
                    "crashes", "", "the dumps of the crashes of april and of the programs that it makes: list, path, clean",
                    "",
                    "When a process of april crashes (an access violation, a stack overflow, an abort) it writes a dump (.dmp) and a text (.txt: the exception, the address, the\n"
                    "modules, the command line) in the directory of the crashes, and keeps the newest 20. The directory is APRIL_CRASH_DIR, or crashes next to the cache of april.\n"
                    "APRIL_CRASH_DUMP=full writes all the memory (large), off writes nothing. The dump can be opened with a debugger (WinDbg, cdb, Visual Studio).\n"
                    "\n"
                    "The action: list (the default) the dumps and why, path the directory, clean removes the dumps.",
                    "april crashes\n"
                    "april crashes path\n"
                    "april crashes clean",
                    {}
                },
                {
                    "precompile", "[<library.apl> ...]", "make the precompiled code of System (and of libraries) for this machine (the programs start and build faster)",
                    "quiet force",
                    "Compiles the whole library System once, with the processor of this machine, and keeps it in the cache (april cache path). The programs that are built or run\n"
                    "afterwards (--jit, --native) only compile their own code and link the library, so their first start is quick. It takes about half a minute and about 40 MB.\n"
                    "It is made again for a new version of april, of System.apl, or another level of optimization; the programs that are built before it work as they did, and are\n"
                    "built again after it. Nothing needs it: without it a program compiles what it uses of the library itself.\n"
                    "\n"
                    "The libraries of april that a program is given (System.Drawing.apl, System.Forms.apl: the ones that are next to System.apl) have a unit too: a chain of\n"
                    "libraries, System first and the others by name, each one made over the ones before it (a program uses the chain as far as its last library). Give the same\n"
                    "files to precompile to make them (april precompile System.Drawing.apl System.Forms.apl). The programs and the libraries of other places are made with the program.\n"
                    "\n"
                    "Exit code: 0 done, 1 the unit could not be made (there is no JIT, or the build failed).",
                    "april precompile\n"
                    "april precompile --force --quiet\n"
                    "april precompile bin/lib/System.Drawing.apl bin/lib/System.Forms.apl",
                    {}
                },
                {
                    "lang", "", "the languages that can be embedded (<%name ... %>): list, info, document, translate, eval, tokens, new",
                    "",
                    "A block <%name ... %> in the code holds a program of another language; april lang tells what languages there are, shows their details and their documents, and\n"
                    "asks them what they do with a code. It does not compile a program: it loads the libraries that it is given (or the ones that are next to System.apl), and asks\n"
                    "their languages the way the compiler does. A language is told by its name (science), its alias (sci) or its full name (System.ScientificComputing.Scientific).\n"
                    "\n"
                    "The files after an action are libraries (.apl), or sources and projects (they are built as april run does, and the languages of their libraries are found).",
                    "april lang\n"
                    "april lang document linq\n"
                    "april lang eval sci \"1 + 2 * 3\"\n"
                    "april lang new Acme.Calc",
                    {
                        { "list", "[files ...]", "the languages: name, aliases, full name, source, summary", "lang format " __SOURCES,
                          "The default action. One line for each language: its name, its aliases (the short forms, and the usual extensions of the files), its full name, the source (built-in,\n"
                          "or the assembly that has it) and a short summary. The summary is in the language of --lang when the language has documents in it.\n"
                          "With --format json each language also has `support` (LanguageAttribute.Support: the class that tells the IDE of the language) and `path` (the file of its assembly).",
                          "april lang\n"
                          "april lang list --format json\n"
                          "april lang list --lang zh\n"
                          "april lang list MyLanguages.apl" },
                        { "check", "[files ...]", "are the documents of the languages there, and readable?", "format " __SOURCES,
                          "Looks at the documents that each language says that it has (the resource is there, it is read, it is not empty, a culture is told once, it has a summary) and tells\n"
                          "what is wrong: an error for a document that cannot be read, a warning for a language that has none. One line for each language: name, ok|warning|ERROR, cultures.\n"
                          "\n"
                          "Exit code: 1 when there is an error (so it can be a step of a build); warnings do not change it.",
                          "april lang check\n"
                          "april lang check MyLanguages.apl --format json" },
                        { "rules", "", "the public rules that a language can use ($expression, $type_name, ...)", "format",
                          "The rules of modules/compile/common.src that every language can name as $name and extend with $+name: ... ;. A language writes its own rules with its prefix\n"
                          "(cs_, lq_, rec_ ...); these are the common ones. One rule for each entry: its name and what it matches.",
                          "april lang rules\n"
                          "april lang rules --format json" },
                        { "info", "<language> [files ...]", "the details of one language (not its document)", "format " __SOURCES,
                          "The full name, the aliases, the source, the author, the copyright, the url, the version, the description, the usage and the other keys that the language gives, and\n"
                          "the cultures of its documents. The text of the document is `document`.",
                          "april lang info sci\n"
                          "april lang info visualbasic --format json" },
                        { "document", "<language> [files ...]", "the document of a language", "lang section format list open html output " __SOURCES,
                          "Writes the document of the language (Markdown), in the language of --lang, else of the system (APRIL_LANG, LC_ALL, LANG; on Windows the one of the user): the\n"
                          "same culture, then its language (zh-CN takes zh), then another culture of it; else the document that has no culture, then en. --section shows one part (its id,\n"
                          "or its title, with the parts under it); --list tells the cultures and the sections.\n"
                          "\n"
                          "--open makes the Markdown a web page and shows it in the default browser; --html writes that page to the standard output; --output writes it to a file (and\n"
                          "--open then shows that file; without --output the page is a file in the temporary directory, april-doc, that the next --open replaces).",
                          "april lang document linq\n"
                          "april lang document linq --lang zh --section quickstart\n"
                          "april lang document linq --list\n"
                          "april lang document visualbasic --open\n"
                          "april lang document sci --html -o sci.html" },
                        { "translate", "<language> <code> [files ...]", "the C# text that the language makes of a block", "file statement with " __SOURCES,
                          "<code> is what is between <%name and %> in a program; --file reads it from a file (- is the standard input), for code of many lines. The text that the\n"
                          "language gives to the compiler is written. --statement: the block is a statement (<%name code %>;), not an expression; --with: C# statements that come before,\n"
                          "for the variables that the code uses.",
                          "april lang translate sci \"1 + 2 * 3\"\n"
                          "april lang translate sci \"a * b\" --with \"Double a = 2, b = 3;\"\n"
                          "april lang translate lq --file query.txt" },
                        { "eval", "<language> <code> [files ...]", "the value of a block (it is run)", "file statement with " __SOURCES,
                          "Translates the block as translate does, runs it and writes its value. The same --file, --statement and --with.",
                          "april lang eval sci \"1 + 2 * 3\"\n"
                          "april lang eval sci \"x * 2\" --with \"Double x = 4;\"" },
                        { "tokens", "<language> <code> [files ...]", "the tokens that the language reads from the code", "file " __SOURCES,
                          "Shows the tokens that the lexer of the language reads from the code: the kind and the text of each. (A language that is written in C++, as vb, has no tokens to\n"
                          "show: they are read in the compiler.)",
                          "april lang tokens sci \"1 + 2\"\n"
                          "april lang tokens sci --file code.txt" },
                        { "new", "<Namespace.Class>", "make the files of a new language", "dir name kind force",
                          "Writes a project for a new language: a dialect (a .dialect file, the default) or a class of Language written in April (--kind csharp), with a test and a short\n"
                          "document. The word of the language is its name, 1-16 lowercase letters (--name; default: the class in lowercase). Files that are there are not replaced unless\n"
                          "--force is given.",
                          "april lang new Acme.Calc\n"
                          "april lang new Acme.Calc --kind csharp --dir langs\n"
                          "april lang new Acme.Calc --name calc --force" },
                    }
                },
                {
                    "help", "[command [action]]", "print the help of a command or of one action of it",
                    "",
                    "Without a command: the list of the commands. With a command: the page of it, as april <command> -h gives it. With an action too, the details of that action.",
                    "april help\n"
                    "april help lang\n"
                    "april help lang document",
                    {}
                },
                {
                    "version", "", "print April version", "",
                    "Writes the version of april (the same as april -V).",
                    "april version",
                    {}
                },
            };

            return commands;
        }

        // The command or null.
        const __command_t * __find_command(const std::string & name)
        {
            for (const __command_t & command : __commands())
            {
                if (name == command.name)
                    return &command;
            }

            return nullptr;
        }

        // The action or null.
        const __action_t * __find_action(const __command_t & command, const std::string & name)
        {
            for (const __action_t & action : command.actions)
            {
                if (name == action.name)
                    return &action;
            }

            return nullptr;
        }

        // The words of a text separated by spaces.
        std::vector<std::string> __words(const char * text)
        {
            std::vector<std::string> words;
            std::istringstream in(text == nullptr? "" : text);
            std::string word;

            while (in >> word)
                words.push_back(word);

            return words;
        }

        // The options that the action takes (the action null: the command that has no actions).
        std::vector<std::string> __options_of(const __command_t & command, const __action_t * action)
        {
            return __words(action != nullptr? action->options : command.options);
        }

        // How an option is written: -O, --optimize <0-3>
        std::string __option_label(const help_option_t & option)
        {
            std::string text;

            if (option.short_name != 0)
                text = std::string("-") + option.short_name + ", ";
            else
                text = "    ";

            text += std::string("--") + option.name;

            if (option.value != nullptr)
                text += std::string(" ") + option.value;

            return text;
        }

        // The lines of a text, each one indented.
        void __write_lines(std::ostream & out, const char * text, const char * indent)
        {
            std::istringstream in(text);
            std::string line;

            while (std::getline(in, line))
            {
                if (line.empty())
                    out << "\n";
                else
                    out << indent << line << "\n";
            }
        }

        // The section of the options: each one once, with its text.
        void __write_options(std::ostream & out, const std::string & command, const std::vector<std::string> & names)
        {
            std::vector<const help_option_t *> options;
            size_t width = 0;

            for (const std::string & name : names)
            {
                const help_option_t * option = april_help_option(name, command);
                if (option == nullptr)
                    continue;

                options.push_back(option);
                width = std::max<size_t>(width, __option_label(*option).size());
            }

            if (options.empty())
                return;

            out << "\noptions:\n\n";

            for (const help_option_t * option : options)
            {
                std::string label = __option_label(*option);
                out << "  " << label << std::string(width - label.size() + 2, ' ') << option->text;

                if (option->def != nullptr && option->def[0] != '\0' && std::strcmp(option->def, "0") != 0 && std::strcmp(option->def, "-1") != 0)
                    out << " (default: " << option->def << ")";

                out << "\n";
            }
        }

        // The union of the names, in the order that they are first told.
        void __add_names(std::vector<std::string> & names, const std::vector<std::string> & more)
        {
            for (const std::string & name : more)
            {
                if (std::find(names.begin(), names.end(), name) == names.end())
                    names.push_back(name);
            }
        }

        // The options that are shown with the others in the page of a command: -h is the last.
        std::vector<std::string> __with_help(std::vector<std::string> names)
        {
            names.push_back("help");
            return names;
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // The option `name` as the command `command` has it.
    const help_option_t * april_help_option(const std::string & name, const std::string & command)
    {
        const help_option_t * general = nullptr;

        for (const help_option_t & option : __options)
        {
            if (name != option.name)
                continue;

            if (option.owner != nullptr && command == option.owner)
                return &option;

            if (option.owner == nullptr)
                general = &option;
        }

        return general;
    }

    // Whether the table has the command.
    bool april_help_has_command(const std::string & command)
    {
        return __find_command(command) != nullptr;
    }

    // The options that the command has in any of its actions.
    std::vector<std::string> april_help_command_options(const std::string & command)
    {
        std::vector<std::string> names;
        const __command_t * found = __find_command(command);

        if (found == nullptr)
            return names;

        if (found->actions.empty())
            __add_names(names, __options_of(*found, nullptr));

        for (const __action_t & action : found->actions)
            __add_names(names, __options_of(*found, &action));

        return names;
    }

    // Whether the command has the action.
    bool april_help_has_action(const std::string & command, const std::string & action)
    {
        const __command_t * found = __find_command(command);
        return found != nullptr && __find_action(*found, action) != nullptr;
    }

    // The names of the actions of the command.
    std::vector<std::string> april_help_actions(const std::string & command)
    {
        std::vector<std::string> names;
        const __command_t * found = __find_command(command);

        if (found != nullptr)
        {
            for (const __action_t & action : found->actions)
                names.push_back(action.name);
        }

        return names;
    }

    // Whether the option is taken by the action.
    bool april_help_takes(const std::string & command, const std::string & action, const std::string & option)
    {
        const __command_t * found = __find_command(command);
        if (found == nullptr)
            return false;

        if (option == "help")
            return true;

        const __action_t * item = action.empty()? nullptr : __find_action(*found, action);

        // An action that the table does not know (the `dump` of the tests of the languages): any option of the command.
        if (item == nullptr && !found->actions.empty())
        {
            std::vector<std::string> all = april_help_command_options(command);
            return std::find(all.begin(), all.end(), option) != all.end();
        }

        std::vector<std::string> names = __options_of(*found, item);
        return std::find(names.begin(), names.end(), option) != names.end();
    }

    // The mistake of an option that the action does not take.
    std::string april_help_option_error(const std::string & command, const std::string & action, const std::string & option)
    {
        if (april_help_takes(command, action, option))
            return std::string();

        const __command_t * found = __find_command(command);
        std::vector<std::string> owners;

        if (found != nullptr)
        {
            for (const __action_t & item : found->actions)
            {
                std::vector<std::string> names = __options_of(*found, &item);
                if (std::find(names.begin(), names.end(), option) != names.end())
                    owners.push_back(item.name);
            }
        }

        std::string text = "--" + option;
        if (owners.empty())
            return text + " is not an option of april " + command + (action.empty()? "" : " " + action);

        text += " is for ";
        for (size_t k = 0; k < owners.size(); k++)
        {
            if (k > 0)
                text += k + 1 == owners.size()? " and " : ", ";

            text += owners[k];
        }

        return text;
    }

    // Writes the page of the command, or of one of its actions.
    void april_help_show(std::ostream & out, const std::string & command, const std::string & action)
    {
        const __command_t * found = __find_command(command);
        if (found == nullptr)
            return;

        const __action_t * item = action.empty()? nullptr : __find_action(*found, action);
        bool actions = !found->actions.empty();

        // The page of an action, and the page of a command that has none.
        if (item != nullptr || !actions)
        {
            std::string usage = "usage: april " + command;

            if (item != nullptr)
            {
                usage += std::string(" ") + item->name + " [options]";
                if (item->usage[0] != '\0')
                    usage += std::string(" ") + item->usage;
            }
            else
            {
                usage += " [options]";
                if (found->usage[0] != '\0')
                    usage += std::string(" ") + found->usage;
            }

            out << usage << "\n\n" << (item != nullptr? item->summary : found->summary) << "\n\n";
            __write_lines(out, item != nullptr? item->details : found->details, "");
            __write_options(out, command, __with_help(__options_of(*found, item)));
            out << "\nexamples:\n\n";
            __write_lines(out, item != nullptr? item->examples : found->examples, "  ");
            return;
        }

        // The page of a command that has actions: what each one is, the names of its options, then the options once.
        out << "usage: april " << command << " <action> [options] [arguments]\n\n" << found->summary << "\n\n";
        __write_lines(out, found->details, "");
        out << "\nactions:\n\n";

        size_t width = 0;
        for (const __action_t & each : found->actions)
            width = std::max<size_t>(width, std::strlen(each.name) + (each.usage[0] != '\0'? 1 + std::strlen(each.usage) : 0));

        for (const __action_t & each : found->actions)
        {
            std::string label = each.name;
            if (each.usage[0] != '\0')
                label += std::string(" ") + each.usage;

            out << "  " << label << std::string(width - label.size() + 2, ' ') << each.summary << "\n";

            std::vector<std::string> names = __options_of(*found, &each);
            if (!names.empty())
            {
                out << "      options:";

                for (const std::string & name : names)
                    out << " --" << name;

                out << "\n";
            }
        }

        __write_options(out, command, __with_help(april_help_command_options(command)));
        out << "\nexamples:\n\n";
        __write_lines(out, found->examples, "  ");
        out << "\nUse \"april " << command << " <action> -h\" for the details of an action: its text, its options and examples.\n";
    }

}   // namespace X_ROOT_NS::modules::april
