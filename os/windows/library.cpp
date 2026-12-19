
#include <os_library.h>

#include <cstdlib>
#include <sstream>

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The names.

    // The extension of a file of a library.
    std::string shared_library_extension()
    {
        return ".dll";
    }

    // The prefix of the file of a library.
    std::string shared_library_prefix()
    {
        return std::string();
    }

    // The name of the file of a library.
    std::string shared_library_file_name(const std::string & name)
    {
        return shared_library_prefix() + name + shared_library_extension();
    }

    // The identifier of the platform.
    std::string runtime_id()
    {
#if defined(__aarch64__) || defined(_M_ARM64)
        return "windows-arm64";
#else
        return "windows-x64";
#endif
    }

    ////////// ////////// ////////// ////////// //////////
    // Load.

    namespace
    {
        // The message of the last error of the system.
        std::string __last_error()
        {
            DWORD code = GetLastError();
            char buffer[512];

            DWORD n = FormatMessageA(FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS,
                nullptr, code, 0, buffer, (DWORD)sizeof(buffer), nullptr);

            std::string message(buffer, n);
            while (!message.empty() && (message.back() == '\n' || message.back() == '\r'
                                                               || message.back() == ' '))
            {
                message.pop_back();
            }

            return message + " (" + std::to_string((unsigned long)code) + ")";
        }

        // The names that a library can have: the one that is written, with the extension of the system.
        std::vector<std::string> __library_names(const std::string & name)
        {
            std::vector<std::string> names { name };

            auto slash = name.find_last_of("/\\");
            std::string file = slash == std::string::npos? name : name.substr(slash + 1);
            bool has_extension = file.find('.') != std::string::npos;

            if (!has_extension)
                names.push_back(name + shared_library_extension());

            return names;
        }

        bool __has_directory(const std::string & name)
        {
            return name.find_first_of("/\\") != std::string::npos || name.find(':') != std::string::npos;
        }

        bool __file_exists(const std::string & file)
        {
            DWORD attributes = GetFileAttributesA(file.c_str());
            return attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) == 0;
        }

        // `main` of the programs of MinGW calls __main, that runs the constructors of the C++
        // objects of the program; they have none.
        void __no_constructors() { }
    }

    // Loads a library as the loader of the system does.
    library_t library_open(const std::string & path, std::string * error)
    {
        HMODULE handle = LoadLibraryA(path.c_str());
        if (handle == nullptr && error != nullptr)
            *error = __last_error();

        return (library_t)handle;
    }

    // The address of a symbol of a library.
    void * library_symbol(library_t library, const std::string & name)
    {
        return library? (void *)GetProcAddress((HMODULE)library, name.c_str()) : nullptr;
    }

    // Finds a library that a program of C asks for.
    library_t library_find(const std::string & name, const std::vector<std::string> & directories)
    {
        // The file is looked for here, and only a file that is there is loaded (the loader of the system does not search the
        // current directory, and does not stop on a name that is not there): the directories that are given, the directory of
        // the program, the one of the system, the PATH.
        std::vector<std::string> dirs = directories;
        std::vector<std::string> names = __library_names(name);

        char buffer[MAX_PATH * 2];
        DWORD length = GetModuleFileNameA(nullptr, buffer, (DWORD)sizeof(buffer));
        if (length > 0 && length < sizeof(buffer))
        {
            std::string program(buffer, length);
            auto slash = program.find_last_of("\\/");
            if (slash != std::string::npos)
                dirs.push_back(program.substr(0, slash));
        }

        length = GetSystemDirectoryA(buffer, (UINT)sizeof(buffer));
        if (length > 0 && length < sizeof(buffer))
            dirs.push_back(std::string(buffer, length));

        if (const char * path_env = std::getenv("PATH"))
        {
            std::istringstream stream{ std::string(path_env) };
            std::string part;

            while (std::getline(stream, part, ';'))
            {
                if (!part.empty())
                    dirs.push_back(part);
            }
        }

        HMODULE handle = nullptr;

        for (const std::string & n : names)
        {
            if (__has_directory(n))
            {
                if (__file_exists(n))
                    handle = LoadLibraryExA(n.c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH);
            }
            else
            {
                for (const std::string & dir : dirs)
                {
                    std::string file = dir + "\\" + n;
                    if (__file_exists(file) && (handle = LoadLibraryExA(file.c_str(), nullptr, LOAD_WITH_ALTERED_SEARCH_PATH)) != nullptr)
                        break;
                }
            }

            if (handle != nullptr)
                break;
        }

        return (library_t)handle;
    }

    ////////// ////////// ////////// ////////// //////////
    // The symbols of the programs.

    // The symbols of the platform that the programs need.
    std::vector<host_symbol_t> program_symbols()
    {
        return {
            { "__main", (void *)&__no_constructors },
        };
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os
