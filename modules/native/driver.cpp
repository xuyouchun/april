
#include "driver.h"

#include <algorithm>
#include <cctype>
#include <cerrno>
#include <cstdlib>
#include <cstring>
#include <filesystem>

#include <os_process.h>

namespace X_ROOT_NS::modules::native {

    namespace fs = std::filesystem;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The minimum LLVM version: the generated IR uses opaque pointers.
        const int __min_llvm_version = 15;

        // Returns the path of the running executable.
        std::string __executable_path()
        {
            return os::executable_path();
        }

        // Returns the directory of the running april executable.
        std::string __april_dir(const build_options_t & options)
        {
            std::string path = options.april_path;

            if (path.empty())
                path = __executable_path();

            if (path.empty())
                return std::string();

            return fs::path(path).parent_path().string();
        }

        bool __has_libnative(const fs::path & dir)
        {
            std::error_code ec;
            return fs::is_regular_file(dir / "libnative.a", ec);
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // Quotes an argument for a shell command line.
    std::string shell_quote(const std::string & s)
    {
        if (!s.empty() && s.find_first_not_of(
                "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-+=.,:/@%")
                == std::string::npos)
        {
            return s;
        }

        std::string r = "'";
        for (char c : s)
        {
            if (c == '\'')
                r += "'\\''";
            else
                r += c;
        }

        return r + "'";
    }

    // Joins a command line for display.
    std::string command_line_of(const std::vector<std::string> & argv)
    {
        std::string r;
        for (size_t k = 0; k < argv.size(); k++)
            r += (k > 0? " " : "") + shell_quote(argv[k]);

        return r;
    }

    // Parses the major version of `clang --version`.
    int parse_clang_major_version(const std::string & version_output)
    {
        const std::string key = "clang version ";

        auto pos = version_output.find(key);
        if (pos == std::string::npos)
            return -1;

        pos += key.size();

        int major = 0;
        size_t digits = 0;
        for (; pos < version_output.size() && std::isdigit((unsigned char)version_output[pos]);
                                                                            pos++, digits++)
        {
            major = major * 10 + (version_output[pos] - '0');
        }

        return digits > 0? major : -1;
    }

    // Returns the path of the running executable.
    std::string executable_path()
    {
        return __executable_path();
    }

    // "dir/name.ll" -> "dir/name.native".
    std::string default_output_path(const std::string & ir_path)
    {
        fs::path p(ir_path);
        p.replace_extension(os::executable_extension());
        return p.string();
    }

    // Finds the directory of the static libraries.
    std::string find_libs_dir(const build_options_t & options)
    {
        std::vector<fs::path> candidates;

        if (!options.libs_dir.empty())
        {
            // Explicit: no guessing.
            if (!__has_libnative(options.libs_dir))
            {
                throw driver_error_t("libnative.a not found in '" + options.libs_dir
                                     + "': build april first");
            }

            return options.libs_dir;
        }

        if (const char * env = std::getenv("APRIL_LIBS"))
        {
            if (*env != 0)
                candidates.push_back(env);
        }

        std::string dir = __april_dir(options);
        if (!dir.empty())
        {
            candidates.push_back(fs::path(dir) / ".." / "libs");
            candidates.push_back(fs::path(dir) / ".." / "build");
        }

    #ifdef APRIL_BUILD_LIBS_DIR
        // The directory where april was built.
        candidates.push_back(APRIL_BUILD_LIBS_DIR);
    #endif

        candidates.push_back("libs");
        candidates.push_back("build");

        std::string tried;
        for (const fs::path & c : candidates)
        {
            if (__has_libnative(c))
                return c.lexically_normal().string();

            tried += "\n    " + c.lexically_normal().string();
        }

        throw driver_error_t("libnative.a not found; build april first, or set APRIL_LIBS "
                             "/ pass --libs. Searched:" + tried);
    }

    // Lists the static libraries of the directory, sorted by name.
    std::vector<std::string> list_static_libs(const std::string & libs_dir)
    {
        std::vector<std::string> libs;

        std::error_code ec;
        for (fs::directory_iterator it(libs_dir, ec), end; !ec && it != end; it.increment(ec))
        {
            std::string name = it->path().filename().string();

            // The import libraries of shared libraries (libx.dll.a) are not static libraries.
            bool import_library = name.size() > 6
                                    && name.compare(name.size() - 6, 6, ".dll.a") == 0;

            if (name.size() > 5 && name.compare(0, 3, "lib") == 0
                    && name.compare(name.size() - 2, 2, ".a") == 0 && !import_library
                    && it->is_regular_file(ec))
            {
                libs.push_back(it->path().string());
            }
        }

        std::sort(libs.begin(), libs.end());
        return libs;
    }

    // The command line of compiling the IR to an object file.
    std::vector<std::string> compile_command(const std::string & clang,
                const std::string & ir_path, const std::string & object_path, int optimize)
    {
        return {
            clang, "-c", "-x", "ir", ir_path,
            "-Wno-override-module",     // The triple of the IR is that of the host.
            "-O" + std::to_string(std::min(3, std::max(0, optimize))),
            "-o", object_path,
        };
    }

    // The command line of linking.
    std::vector<std::string> link_command(const std::string & clang,
                const std::vector<std::string> & object_paths, const std::string & output_path,
                const std::vector<std::string> & libs, bool no_pie)
    {
        std::vector<std::string> argv = { clang };
        argv.insert(argv.end(), object_paths.begin(), object_paths.end());
        argv.push_back("-o");
        argv.push_back(output_path);

        if (no_pie)
            argv.push_back("-no-pie");

        // The libraries reference each other: link them as a group.
        argv.push_back("-Wl,--start-group");
        argv.insert(argv.end(), libs.begin(), libs.end());
        argv.push_back("-Wl,--end-group");

        for (const std::string & lib : os::native_system_libraries())
            argv.push_back(lib);

        return argv;
    }

    ////////// ////////// ////////// ////////// //////////

    // Runs a process and waits for it.
    int run_process(const std::vector<std::string> & argv)
    {
        int code = 0;
        std::string error;

        if (!os::run_process(argv, nullptr, code, error))
            throw driver_error_t(error);

        return code;
    }

    // Runs a process and captures its standard output.
    int run_process_capture(const std::vector<std::string> & argv, std::string & output)
    {
        int code = 0;
        std::string error;

        if (!os::run_process(argv, &output, code, error))
            throw driver_error_t(error);

        return code;
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the executable from the IR.
    std::string build_executable(const build_options_t & options)
    {
        auto log = [&](const std::vector<std::string> & argv) {
            if (options.log)
                options.log(command_line_of(argv));
        };

        std::error_code ec;
        if (!fs::is_regular_file(options.ir_path, ec))
            throw driver_error_t("IR file '" + options.ir_path + "' not found");

        std::string output_path = options.output_path.empty()?
                            default_output_path(options.ir_path) : options.output_path;

        // The object file is given, and the toolchain is there (the platforms that have one): no compiler is needed.
        {
            std::string linker, sysroot;
            std::string exe = options.april_path.empty()? executable_path() : options.april_path;

            if (!options.object_paths.empty() && os::bundled_toolchain(exe, linker, sysroot))
            {
                std::vector<std::string> argv = os::bundled_link_command(
                    linker, sysroot, options.object_paths, output_path
                );

                if (options.windows_application)
                {
                    std::vector<std::string> extra = os::windowed_link_arguments(false);
                    argv.insert(argv.begin() + 1, extra.begin(), extra.end());
                }

                log(argv);
                int code = run_process(argv);

                if (code != 0)
                {
                    throw driver_error_t("linking '" + output_path + "' failed (exit code "
                                         + std::to_string(code) + ")");
                }

                return output_path;
            }
        }

        // The clang driver.
        std::string clang = options.clang;
        if (clang.empty())
        {
            const char * env = std::getenv("CLANG");
            clang = (env != nullptr && *env != 0)? env : "clang++";
        }

        std::string version_output;
        int code = run_process_capture({ clang, "--version" }, version_output);

        int major = parse_clang_major_version(version_output);
        if (code != 0 || major < 0)
        {
            throw driver_error_t("'" + clang + "' does not look like clang (its --version "
                                 "failed or has no 'clang version'); set CLANG to a clang++");
        }

        if (major < __min_llvm_version)
        {
            throw driver_error_t("clang " + std::to_string(major) + " is too old: LLVM "
                                 + std::to_string(__min_llvm_version)
                                 + "+ is required (the IR uses opaque pointers)");
        }

        // The libraries.
        std::string libs_dir = find_libs_dir(options);
        std::vector<std::string> libs = list_static_libs(libs_dir);

        fs::path object_path = fs::path(output_path);
        object_path += ".o";
        std::vector<std::string> objects = { object_path.string() };

        // Compile (unless the object files are given).
        if (!options.object_paths.empty())
        {
            objects = options.object_paths;
        }
        else
        {
            std::vector<std::string> argv = compile_command(
                clang, options.ir_path, object_path.string(), options.optimize
            );

            log(argv);
            code = run_process(argv);

            if (code != 0)
            {
                throw driver_error_t("compiling '" + options.ir_path + "' failed (exit code "
                                     + std::to_string(code) + "); the diagnostics of clang "
                                     "above point to lines of the IR");
            }
        }

        // Link.
        {
            std::vector<std::string> argv = link_command(
                clang, objects, output_path, libs, options.no_pie
            );

            if (options.windows_application)
            {
                std::vector<std::string> extra = os::windowed_link_arguments(true);
                argv.insert(argv.begin() + 1, extra.begin(), extra.end());
            }

            log(argv);
            code = run_process(argv);

            if (code != 0)
            {
                throw driver_error_t("linking '" + output_path + "' failed (exit code "
                                     + std::to_string(code) + "); if the errors mention "
                                     "relocations, try --no-pie");
            }
        }

        if (!options.keep_object && options.object_paths.empty())
            fs::remove(object_path, ec);

        return output_path;
    }

    // Runs an executable with the arguments.
    int run_executable(const std::string & path, const std::vector<std::string> & args)
    {
        // A path without a slash would be searched in PATH: make it explicit.
        std::string exe = os::explicit_executable_path(path);

        std::vector<std::string> argv = { exe };
        argv.insert(argv.end(), args.begin(), args.end());

        return run_process(argv);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::native
