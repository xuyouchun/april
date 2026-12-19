
#include <os_library.h>

#include <dlfcn.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The names.

    // The extension of a file of a library.
    std::string shared_library_extension()
    {
    #ifdef __APPLE__
        return ".dylib";
    #else
        return ".so";
    #endif
    }

    // The prefix of the file of a library.
    std::string shared_library_prefix()
    {
        return "lib";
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
        return "linux-arm64";
#else
        return "linux-x64";
#endif
    }

    ////////// ////////// ////////// ////////// //////////
    // Load.

    namespace
    {
        // The names that a library can have: the one that is written, with the extension of the system, with the prefix "lib".
        std::vector<std::string> __library_names(const std::string & name)
        {
            std::string extension = shared_library_extension();
            std::vector<std::string> names { name };

            auto slash = name.find_last_of("/\\");
            std::string file = slash == std::string::npos? name : name.substr(slash + 1);
            bool has_extension = file.find('.') != std::string::npos;

            if (!has_extension)
            {
                names.push_back(name + extension);

                if (file.compare(0, 3, "lib") != 0)
                {
                    std::string prefixed = (slash == std::string::npos? std::string() : name.substr(0, slash + 1)) + "lib" + file;
                    names.push_back(prefixed + extension);
                }
            }

            return names;
        }
    }

    // Loads a library as the loader of the system does.
    library_t library_open(const std::string & path, std::string * error)
    {
        void * handle = dlopen(path.c_str(), RTLD_NOW | RTLD_LOCAL);
        if (handle == nullptr && error != nullptr)
        {
            const char * message = dlerror();
            *error = message? message : "?";
        }

        return handle;
    }

    // The address of a symbol of a library.
    void * library_symbol(library_t library, const std::string & name)
    {
        return library? dlsym(library, name.c_str()) : nullptr;
    }

    // Finds a library that a program of C asks for.
    library_t library_find(const std::string & name, const std::vector<std::string> & directories)
    {
        void * handle = nullptr;
        std::vector<std::string> names = __library_names(name);

        for (const std::string & dir : directories)
        {
            for (const std::string & n : names)
            {
                if ((handle = library_open(dir + "/" + n)) != nullptr)
                    break;
            }

            if (handle != nullptr)
                break;
        }

        for (size_t k = 0; handle == nullptr && k < names.size(); k++)
            handle = library_open(names[k]);

        return handle;
    }

    ////////// ////////// ////////// ////////// //////////
    // The symbols of the programs.

    // The symbols of the platform that the programs need: none.
    std::vector<host_symbol_t> program_symbols()
    {
        return { };
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os
