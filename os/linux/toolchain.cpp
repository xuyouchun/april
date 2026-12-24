
#include <os_process.h>

#include <unistd.h>
#include <sys/stat.h>
#include <fstream>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The executables.

    // The extension of a native executable.
    std::string executable_extension()
    {
        return ".native";
    }

    // The path of the running executable.
    // The launcher is a script that runs april (the platform has no windows apart from the console: `windowed` changes nothing).
    bool make_launcher(const std::string & path, bool windowed, const std::string & launch_text, const std::vector<launcher_file_t> & files,
                       const std::vector<std::string> & run_arguments, std::string & error)
    {
        (void)windowed;
        (void)launch_text;

        if (!files.empty())
        {
            error = "--whole is not supported on this system yet";
            return false;
        }

        auto quote = [](const std::string & text) {
            std::string result = "'";
            for (char c : text)
                result += c == '\'' ? std::string("'\\''") : std::string(1, c);
            return result + "'";
        };

        std::ofstream out(path, std::ios::binary | std::ios::trunc);
        if (!out)
        {
            error = "cannot write '" + path + "'";
            return false;
        }

        out << "#!/bin/sh\nexec " << quote(executable_path()) << " run";
        for (const std::string & argument : run_arguments)
            out << " " << quote(argument);

        out << " -- \"$@\"\n";
        out.close();

        chmod(path.c_str(), 0755);
        return true;
    }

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
                const std::string & sysroot, const std::vector<std::string> & object_paths,
                const std::string & output_path)
    {
        (void)linker;
        (void)sysroot;
        (void)object_paths;
        (void)output_path;

        return { };
    }

    ////////// ////////// ////////// ////////// //////////

    // The unit as a shared library is not made on this platform yet: the unit stays a list of objects.
    bool unit_object_symbols(const std::string &, std::vector<std::string> &, std::vector<std::string> &) { return false; }

    std::string unit_stub_ir(const std::vector<std::string> &, const std::vector<std::string> &) { return std::string(); }

    bool unit_absolute_object(const std::string &, const std::vector<std::string> &, const std::vector<uint32_t> &) { return false; }

    std::vector<std::string> unit_link_command(const std::string &, const std::string &, const std::vector<std::string> &, const std::string &, const std::string &, uint64_t)
    {
        return std::vector<std::string>();
    }

    bool unit_library_offsets(const std::string &, const std::vector<std::string> &, std::vector<unsigned int> &) { return false; }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os
