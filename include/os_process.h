#ifndef __OS_PROCESS_H__
#define __OS_PROCESS_H__

// The processes: to run a command and take its output (the compiler driver), the processes that run
// along a program (System.Diagnostics.Process), and what the platform makes of the executables.
// Implemented by os/<APRIL_OS>/process.cpp and toolchain.cpp. See docs/os-layer.md.

#include <memory>
#include <string>
#include <vector>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // Run and wait.

    // Runs a program (the first of the arguments, searched in the path) and waits for it. The
    // standard output goes to `output` when it is not null, else it is the one of the caller. Returns
    // true when the program was run, and `code` is its exit code; else `error` is the message that
    // tells why not (it begins with the action: "cannot run 'x': ...").
    bool run_process(const std::vector<std::string> & argv, std::string * output, int & code,
                     std::string & error);

    // Starts a program (the first of the arguments, searched in the path) that goes on after this process ends: no window, no console, nothing
    // on the standard streams, and a low priority. Does not wait. Returns whether it was started.
    bool start_detached(const std::vector<std::string> & argv);

    // Runs a command line with the shell, and takes its output (the standard output). Returns false
    // when the shell could not be started, else `code` is the exit code.
    bool shell_capture(const std::string & command, std::string & output, int & code);

    ////////// ////////// ////////// ////////// //////////
    // A process that runs along the program.

    // A process that was started by a command of the shell (cmd /c, sh -c), and has the pipes that
    // were asked for. The functions that wait (read, write, wait) block the thread: the caller gives
    // the lock of the runtime back before. A process stays good while there is a reference of it.
    class child_process_t
    {
    public:
        // The flags of start: the pipes that the process has, else it has those of the program.
        enum
        {
            input   = 1,        // the standard input
            output  = 2,        // the standard output
            error   = 4,        // the standard error
            no_window = 8,      // no console window is opened for the process (a program that has windows starts it)
        };

        // Starts a process; null when it could not be started. The directory can be empty.
        static std::shared_ptr<child_process_t> start(const std::wstring & command,
                                                      const std::wstring & directory, int flags);

        ~child_process_t();

        // Reads from the output (which = 1) or the error (2): the bytes that were read; 0 at the end,
        // -1 when there is no pipe or it failed. Waits for the first bytes.
        int read(int which, void * buffer, int count);

        // Writes to the standard input: the bytes that were written, or -1.
        int write(const void * buffer, int count);

        // Closes the standard input (the process reads its end).
        void close_input();

        // Waits until the process ends, or the time (milliseconds, -1 for ever) is over; true when
        // the process has ended.
        bool wait(int timeout);

        // The exit code of a process that has ended, -1 when it has not (or it cannot be told).
        int exit_code();

        // Ends the process and what it started.
        void kill();

        // The number of the process.
        int id() const;

    private:
        struct __impl_t;

        child_process_t();
        child_process_t(const child_process_t &) = delete;
        child_process_t & operator = (const child_process_t &) = delete;

        std::unique_ptr<__impl_t>   __impl;
    };

    ////////// ////////// ////////// ////////// //////////
    // The executables that april makes.

    // The extension of a native executable with the dot: ".exe", ".native".
    std::string executable_extension();

    // The path of the running executable, empty when it cannot be told.
    std::string executable_path();

    // The path to run an executable of a file name: one without a directory would be searched in the
    // path, so the current directory is put before it ("x" -> "./x", ".\x").
    std::string explicit_executable_path(const std::string & path);

    // The libraries of the system that a native executable is linked with (the arguments of the
    // linker), besides those of april.
    std::vector<std::string> native_system_libraries();

    // The toolchain that comes with april: the linker next to the april executable, and a small
    // sysroot with the runtime. When there is one, returns true, and an executable can be linked from
    // an object file with no compiler. Platforms that have none return false.
    bool bundled_toolchain(const std::string & april_executable, std::string & linker,
                           std::string & sysroot);

    // The command line of linking an object file with the bundled toolchain.
    std::vector<std::string> bundled_link_command(const std::string & linker,
                const std::string & sysroot, const std::vector<std::string> & object_paths,
                const std::string & output_path);

    // A unit that is a shared library (see docs/unit-library.md): the objects of the unit are linked once, with the linker of april, and the JIT loads the
    // library. Platforms that cannot do it return false from `unit_object_symbols`, and the unit stays a list of objects.
    //
    // The external symbols of an object file: the ones that it defines, and the ones that it needs from others.
    bool unit_object_symbols(const std::string & object_path, std::vector<std::string> & defined, std::vector<std::string> & undefined);

    // The LLVM IR of a module that has nothing but assembly: what a unit library needs of itself. `calls` are the functions of the runtime that the unit calls (each
    // is a jump through a slot of the table `april_unit_slots`, whose names are in `april_unit_names`, both exported); `functions` and `data` are what the programs
    // would define for the unit (`april.exc_slot` returns the address of the first of the data; each datum is a pointer that is null at first).
    std::string unit_stub_ir(const std::vector<std::string> & calls, const std::vector<std::string> & data);

    // The command line of linking the objects and the stub to the shared library `output_path` (no symbol is exported but the two tables). The library
    // is made to be loaded at `image_base` (below 4 GB, so that the units that follow can refer to its symbols as absolute ones: see `unit_absolute_object`).
    std::vector<std::string> unit_link_command(const std::string & linker, const std::string & sysroot, const std::vector<std::string> & object_paths,
                const std::string & stub_path, const std::string & output_path, uint64_t image_base);

    // An object file that defines symbols at fixed addresses (below 4 GB): the symbols of the units before a unit, which it links against.
    bool unit_absolute_object(const std::string & object_path, const std::vector<std::string> & names, const std::vector<uint32_t> & addresses);

    // The offsets (from where the library is loaded) of the symbols of `names` in the linked library; false when one is not found.
    bool unit_library_offsets(const std::string & library_path, const std::vector<std::string> & names, std::vector<unsigned int> & offsets);

    // The arguments that make the linker build a program that has windows and no console (project type forms). `through_compiler`: they are for the compiler driver (clang),
    // else for the linker. Platforms that have no such thing give none.
    std::vector<std::string> windowed_link_arguments(bool through_compiler);

    // A file that a launcher carries: the name that it has when it is taken out, and where it is now.
    struct launcher_file_t
    {
        std::string name;
        std::string path;
    };

    // The program that starts a program of april that was built with `april build --jit`: `path` is made (it has the name of the program, so does the process). What it
    // runs is in the program itself: `launch_text` (the lines april=<the directory of april>, arg=<an argument of run>, file=<an assembly: @name is next to the program, or
    // in the directory where the `files` are taken out; else a path>). `files` are carried by the program (--whole), compressed, and taken out when it is started for the first
    // time. `windowed`: the program has windows and no console. `run_arguments` are the words that follow `april run` (the platforms whose launcher is a script have them in it).
    // Returns false, and tells why in `error`.
    bool make_launcher(const std::string & path, bool windowed, const std::string & launch_text, const std::vector<launcher_file_t> & files,
                       const std::vector<std::string> & run_arguments, std::string & error);

}   // namespace X_ROOT_NS::os

#endif // __OS_PROCESS_H__
