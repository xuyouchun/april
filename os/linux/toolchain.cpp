
#include <os_process.h>

#include <unistd.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The executables.

    // The extension of a native executable.
    std::string executable_extension()
    {
        return ".native";
    }

    // The path of the running executable.
    std::string executable_path()
    {
        std::string path;
        char buffer[4096];

        ssize_t n = readlink("/proc/self/exe", buffer, sizeof(buffer) - 1);
        if (n > 0)
            path.assign(buffer, (size_t)n);

        return path;
    }

    // The path to run an executable of a file name.
    std::string explicit_executable_path(const std::string & path)
    {
        if (path.find('/') == std::string::npos)
            return "./" + path;

        return path;
    }

    ////////// ////////// ////////// ////////// //////////
    // The toolchain.

    // The libraries of the system that a native executable is linked with.
    std::vector<std::string> native_system_libraries()
    {
        return {
            "-lboost_log", "-lboost_system", "-lboost_filesystem", "-lpthread",
        };
    }

    // There is no toolchain that comes with april: the programs are linked with the compiler.
    bool bundled_toolchain(const std::string & april_executable, std::string & linker,
                           std::string & sysroot)
    {
        (void)april_executable;
        (void)linker;
        (void)sysroot;

        return false;
    }

    // No windows on the console of the platform: nothing to tell the linker.
    std::vector<std::string> windowed_link_arguments(bool through_compiler)
    {
        (void)through_compiler;
        return {};
    }

    // No bundled toolchain: no command.
    std::vector<std::string> bundled_link_command(const std::string & linker,
                const std::string & sysroot, const std::string & object_path,
                const std::string & output_path)
    {
        (void)linker;
        (void)sysroot;
        (void)object_path;
        (void)output_path;

        return { };
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os
