
#include <os_process.h>

#include <filesystem>

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>

namespace X_ROOT_NS::os {

    namespace fs = std::filesystem;

    ////////// ////////// ////////// ////////// //////////
    // The executables.

    // The extension of a native executable.
    std::string executable_extension()
    {
        return ".exe";
    }

    namespace
    {
        // A function of this library: the module that has it is found by its address.
        void __anchor() { }
    }

    // The path of the running executable. When april is a library of another program (the editors run the compiler in their own process), it is the april.exe that is
    // next to the libraries of april: the compiler finds System.apl and the language packages from it.
    // The path as the file system has it (the letters of the names in the case they were made with): the paths are hashed in the keys of the builds, and the same
    // file is named in many ways (april.exe typed in small letters, the path that a launcher got from the loader).
    static std::string __real_path(const std::string & path)
    {
        char buffer[4096];
        DWORD n = GetLongPathNameA(path.c_str(), buffer, (DWORD)sizeof(buffer));
        return n > 0 && n < sizeof(buffer)? std::string(buffer, (size_t)n) : path;
    }

    std::string executable_path_raw();

    std::string executable_path()
    {
        return __real_path(executable_path_raw());
    }

    std::string executable_path_raw()
    {
        std::string path;
        char buffer[4096];

        HMODULE module = nullptr;
        if (GetModuleHandleExA(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, (LPCSTR)&__anchor, &module) && module != nullptr)
        {
            DWORD m = GetModuleFileNameA(module, buffer, (DWORD)sizeof(buffer));
            if (m > 0 && m < sizeof(buffer))
            {
                std::string library(buffer, (size_t)m);
                size_t slash = library.find_last_of("\\/");
                std::string name = slash == std::string::npos? library : library.substr(slash + 1);
                if (slash != std::string::npos && name.compare(0, 6, "april_") == 0)
                {
                    DWORD n = GetModuleFileNameA(nullptr, buffer, (DWORD)sizeof(buffer));
                    std::string program = n > 0 && n < sizeof(buffer)? std::string(buffer, (size_t)n) : std::string();
                    std::string april = library.substr(0, slash + 1) + "april.exe";

                    DWORD attributes = GetFileAttributesA(april.c_str());
                    if (program != april && attributes != INVALID_FILE_ATTRIBUTES && (attributes & FILE_ATTRIBUTE_DIRECTORY) == 0)
                        return april;
                }
            }
        }

        DWORD n = GetModuleFileNameA(nullptr, buffer, (DWORD)sizeof(buffer));
        if (n > 0 && n < sizeof(buffer))
            path.assign(buffer, (size_t)n);

        return path;
    }

    // The launcher is a copy of the template that is next to april.exe (os/windows/program_launcher.cpp); it reads launch.txt.
    bool make_launcher(const std::string & path, bool windowed, const std::vector<std::string> & run_arguments, std::string & error)
    {
        (void)run_arguments;

        std::string april = executable_path();
        size_t slash = april.find_last_of("\\/");
        std::string source = (slash == std::string::npos? std::string() : april.substr(0, slash + 1)) + (windowed? "april_launcher_w.exe" : "april_launcher.exe");

        if (!CopyFileA(source.c_str(), path.c_str(), FALSE))
        {
            error = "cannot copy '" + source + "' to '" + path + "' (error " + std::to_string((unsigned long)GetLastError()) + ")";
            return false;
        }

        return true;
    }

    // The path to run an executable of a file name.
    std::string explicit_executable_path(const std::string & path)
    {
        if (path.find_first_of("/\\:") == std::string::npos)
            return ".\\" + path;

        return path;
    }

    ////////// ////////// ////////// ////////// //////////
    // The toolchain.

    // The libraries of the system that a native executable is linked with.
    std::vector<std::string> native_system_libraries()
    {
        // MSYS2 clang64: april is built with libc++ and the static boost libraries.
        return {
            "-stdlib=libc++", "-Wl,-Bstatic",
            "-lboost_log-mt", "-lboost_thread-mt", "-lboost_date_time-mt",
            "-lboost_container-mt", "-lboost_chrono-mt", "-lboost_filesystem-mt",
            "-lboost_atomic-mt", "-Wl,-Bdynamic",
            "-lole32", "-loleaut32", "-lpsapi", "-lsecur32", "-lws2_32", "-lmswsock",
            "-ladvapi32", "-lsynchronization", "-lbcrypt", "-lpthread",
        };
    }

    // The toolchain that is bundled with april: ld.lld (in the directory deps next to april), and a small sysroot
    // (<april dir>/native/lib) with the C++ runtime, MinGW and the libraries of april. With it,
    // no compiler is needed to make an executable from an object file.
    bool bundled_toolchain(const std::string & april_executable, std::string & linker,
                           std::string & sysroot)
    {
        if (april_executable.empty())
            return false;

        std::error_code ec;
        fs::path dir = fs::path(april_executable).parent_path();

        // ld.lld is with the libraries that it uses (libc++, LLVM ...): a program finds its DLLs next to itself, in the directory deps.
        fs::path ld = dir / "deps" / "ld.lld.exe";
        if (!fs::is_regular_file(ld, ec))
            ld = dir / "ld.lld.exe";
        fs::path root = dir / "native" / "lib";

        if (!fs::is_regular_file(ld, ec) || !fs::is_regular_file(root / "crt2.o", ec))
            return false;

        linker = ld.string();
        sysroot = root.string();
        return true;
    }

    // The program has windows and no console.
    std::vector<std::string> windowed_link_arguments(bool through_compiler)
    {
        if (through_compiler)
            return { "-mwindows" };

        return { "--subsystem", "windows" };
    }

    // The command line of linking with the bundled ld.lld (the object file is that of the JIT
    // library).
    std::vector<std::string> bundled_link_command(const std::string & linker,
                const std::string & sysroot, const std::vector<std::string> & object_paths,
                const std::string & output_path)
    {
        auto lib = [&](const std::string & name) {
            return (fs::path(sysroot) / name).string();
        };

        std::vector<std::string> argv = {
            linker, "-m", "i386pep", "-Bdynamic", "-o", output_path,
            lib("crt2.o"), lib("crtbegin.o"), "-L" + sysroot,
        };

        argv.insert(argv.end(), object_paths.begin(), object_paths.end());
        argv.push_back("--start-group");

        for (const char * name : { "native", "rtlib", "rt", "core", "common", "algorithm",
                                   "lib", "mm", "os", "arch", "global" })
        {
            argv.push_back(lib(std::string("lib") + name + ".a"));
        }

        // libffi (the calls of DllImport), when it is in the sysroot.
        std::error_code ec;
        if (fs::is_regular_file(fs::path(sysroot) / "libffi.a", ec))
            argv.push_back(lib("libffi.a"));

        argv.push_back("--end-group");

        const std::vector<std::string> runtime = {
            lib("libc++.a"), lib("libmingw32.a"), lib("libclang_rt.builtins-x86_64.a"),
            lib("libunwind.a"), lib("libmoldname.a"), lib("libmingwex.a"), lib("libmsvcrt.a"),
            "-ladvapi32", "-lshell32", "-luser32", "-lkernel32", "-lmingw32",
            lib("libclang_rt.builtins-x86_64.a"), lib("libunwind.a"), lib("libmoldname.a"),
            lib("libmingwex.a"), lib("libmsvcrt.a"), "-lkernel32", lib("crtend.o"),
            "-Bstatic",
            "-lboost_log-mt", "-lboost_thread-mt", "-lboost_date_time-mt",
            "-lboost_container-mt", "-lboost_chrono-mt", "-lboost_filesystem-mt",
            "-lboost_atomic-mt",
            "-Bdynamic",
            "-lole32", "-loleaut32", "-lpsapi", "-lsecur32", "-lws2_32", "-lmswsock",
            "-ladvapi32", "-lsynchronization", "-lbcrypt", "-lpthread",
        };

        argv.insert(argv.end(), runtime.begin(), runtime.end());
        return argv;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os
