#ifndef __OS_LIBRARY_H__
#define __OS_LIBRARY_H__

// The dynamic libraries (DLL, .so, .dylib). Implemented by os/<APRIL_OS>/library.cpp.
// See docs/os-layer.md.

#include <string>
#include <vector>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::os {

    // The handle of a loaded library (null: none).
    typedef void * library_t;

    // The extension of a file of a library with the dot: ".dll", ".so", ".dylib".
    std::string shared_library_extension();

    // The prefix of the file of a library: "" on Windows, "lib" on the others.
    std::string shared_library_prefix();

    // The name of the file of a library of a name: "april_jit" -> "april_jit.dll", "libapril_jit.so".
    std::string shared_library_file_name(const std::string & name);

    // The identifier of the platform that runs the program, in the names of the native parts that an assembly carries: "windows-x64",
    // "windows-arm64", "linux-x64", "linux-arm64", "macos-x64", "macos-arm64".
    std::string runtime_id();

    // Loads a library as the loader of the system does, with the search of the system. On failure the
    // result is null, and `error` (if it is not null) has the message of the system.
    library_t library_open(const std::string & path, std::string * error = nullptr);

    // The address of a symbol of a library, null when there is none (or the library is null).
    void * library_symbol(library_t library, const std::string & name);

    // Finds a library that a program of C asks for (DllImport): the name as written, or with the
    // extension of the system, or with the prefix "lib" too. `directories` are looked in first (they
    // are the ones that the user gave), then the ones of the system; the current directory is not one
    // of them on Windows. The library is never unloaded. Null when it cannot be found.
    library_t library_find(const std::string & name, const std::vector<std::string> & directories);

    // A function that the programs that april makes call, and the library that runs them has to
    // give: the platforms need some (the constructors that the startup code of MinGW calls).
    struct host_symbol_t
    {
        const char *    name;
        void *          address;
    };

    // The symbols of the platform that the programs need, besides those of the runtime of april.
    std::vector<host_symbol_t> program_symbols();

}   // namespace X_ROOT_NS::os

#endif // __OS_LIBRARY_H__
