
#include <common.h>
#include <os_system.h>

#include <cstdio>
#include <cstdlib>
#include <execinfo.h>
#include <fstream>
#include <sstream>
#include <sys/wait.h>
#include <unistd.h>

namespace X_ROOT_NS::os {

    namespace fs = std::filesystem;

    ////////// ////////// ////////// ////////// //////////
    // The process and the environment.

    // The number of the running process.
    int process_id()
    {
        return (int)getpid();
    }

    // Sets a variable of the environment (a null value removes it).
    bool set_env(const std::string & name, const char * value)
    {
        if (value == nullptr)
            return unsetenv(name.c_str()) == 0;

        return setenv(name.c_str(), value, 1) == 0;
    }

    // Whether the stream is a terminal.
    bool is_terminal(FILE * file)
    {
        return isatty(fileno(file)) != 0;
    }

    // The arguments of the command line: they are UTF-8 already.
    std::vector<std::string> command_line_arguments(int argc, char ** argv)
    {
        std::vector<std::string> args;

        for (int k = 0; k < argc; k++)
            args.push_back(argv[k]);

        return args;
    }

    // The name of the locale of the user: the system does not tell (the variables of the environment do).
    std::string user_locale_name()
    {
        return std::string();
    }

    // The directory where the caches of the user are kept.
    std::filesystem::path user_cache_directory()
    {
        if (const char * env = std::getenv("XDG_CACHE_HOME"))
        {
            if (*env != 0)
                return fs::path(env) / "april";
        }

        if (const char * env = std::getenv("HOME"))
        {
            if (*env != 0)
                return fs::path(env) / ".cache" / "april";
        }

        return fs::path();
    }

    // The id of the time zone of the system: the name of the IANA database.
    std::wstring time_zone_id()
    {
        std::wstring name;

        if (const char * tz = std::getenv("TZ"))
        {
            std::string text(tz);
            if (!text.empty() && text[0] == ':')
                text.erase(0, 1);

            name = fs::path(text).wstring();
        }

        std::error_code error;
        if (name.empty())
        {
            fs::path link = fs::read_symlink("/etc/localtime", error);
            std::string text = link.generic_string();
            auto at = text.find("zoneinfo/");

            if (!error && at != std::string::npos)
                name = fs::path(text.substr(at + 9)).wstring();
        }

        if (name.empty())
        {
            std::ifstream file("/etc/timezone");
            std::string line;
            if (file && std::getline(file, line))
                name = fs::path(line).wstring();
        }

        return name;
    }

    ////////// ////////// ////////// ////////// //////////
    // Text and paths.

    // The narrow strings are UTF-8.
    bool narrow_text_is_ansi()
    {
        return false;
    }

    // The console writes UTF-8 already.
    void set_console_utf8()
    {
    }

    // Whether a character separates the parts of a path.
    bool is_path_separator(int c)
    {
        return c == '/';
    }

    // The character that separates the paths of a list.
    char path_list_separator()
    {
        return ':';
    }

    // The path of a text.
    std::filesystem::path path_of_text(const std::wstring & text)
    {
        return std::filesystem::path(string_convert<char_t, char>(text));
    }

    // Opens a file with the program of the system (xdg-open; open on macOS).
    bool open_with_default_app(const std::filesystem::path & path)
    {
        std::string text = path.string();
        pid_t child = fork();

        if (child < 0)
            return false;

        if (child == 0)
        {
        #ifdef __APPLE__
            execlp("open", "open", text.c_str(), (char *)nullptr);
        #else
            execlp("xdg-open", "xdg-open", text.c_str(), (char *)nullptr);
        #endif
            _exit(127);
        }

        int status = 0;
        waitpid(child, &status, 0);
        return WIFEXITED(status) && WEXITSTATUS(status) == 0;
    }

    ////////// ////////// ////////// ////////// //////////
    // Random, certificates, calls.

    // Fills a buffer with random bytes.
    void random_bytes(void * buffer, uint64_t count)
    {
        FILE * urandom = fopen("/dev/urandom", "rb");
        if (urandom != nullptr)
        {
            size_t done = fread(buffer, 1, count, urandom);
            (void)done;
            fclose(urandom);
        }
    }

    // The certificates of the trusted roots of the system: the programs do not read a store (the
    // libraries of TLS find the files themselves).
    const std::vector<std::vector<uint8_t>> & root_certificates()
    {
        static const std::vector<std::vector<uint8_t>> certificates;
        return certificates;
    }

    // The stack of the calls.
    __attribute__((noinline)) std::string call_stack_text(int trim)
    {
        void * buffer[1024];
        int nptrs = backtrace(buffer, sizeof(buffer));

        if (nptrs <= trim)
            return std::string();

        char ** strings = backtrace_symbols(buffer + trim, nptrs - trim);
        if (strings == nullptr)
            return std::string();

        std::ostringstream ss;

        for (int k = 0; k < nptrs - trim; k++)
        {
            if (k > 0)
                ss << std::endl;

            ss << strings[k];
        }

        free(strings);
        return ss.str();
    }

    // Prints the stack of the calls.
    __attribute__((noinline)) void print_call_stack(int trim)
    {
        void * buffer[1024];
        int nptrs = backtrace(buffer, sizeof(buffer));

        backtrace_symbols_fd(buffer + trim, nptrs - trim, STDOUT_FILENO);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os
