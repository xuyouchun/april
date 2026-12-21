# The layer of the operating system (os/)

The code that depends on the operating system is in `os/<APRIL_OS>/`, behind one interface. The rest of
april has no `#ifdef _WIN32` (nor `__linux__`, `__APPLE__`): it calls the functions of `os::` and the
platform directory gives them. 2026-12-08.

`APRIL_OS` (CMake) is the name of the directory: `windows` when the build is for Windows, else `linux`
(the default; it also serves the other POSIX systems). `april_add_module(os "os/${APRIL_OS}")` compiles all
the `*.cpp` files of that directory, and `os/${APRIL_OS}` is in the include path, so a header that is in
both directories (`os_platform.h`, `os_socket_sys.h`) is the one of the platform.

## The interface

The headers are in `include/`, and are free of other headers of april (they only define `X_ROOT_NS` when it is
not defined), so the compiler driver and the garbage collector use them too.

| Header | What | Files in `os/<platform>/` |
|---|---|---|
| `os.h` | malloc, exit, the colors of the console | `os.cpp` |
| `os_memory.h` | address space (reserve, commit, decommit, release), the bound of the stack | `memory.cpp` |
| `os_library.h` | dynamic libraries: load, symbol, the search of DllImport, the names of the files | `library.cpp` |
| `os_process.h` | run a program, the shell, `child_process_t` (System.Diagnostics.Process), the toolchain of the native executables | `process.cpp`, `toolchain.cpp` |
| `os_crash.h` | the dump that a crashed process writes (`install_crash_handler`, `crash_directory`, `list_crashes`); `april crashes` shows them | `crash.cpp` (Linux: not made) |
| `os_socket.h` | the calls of the sockets that differ (start, close, poll, errors) | `socket.cpp`, `os_socket_sys.h` |
| `os_system.h` | environment, process id, terminal, the arguments in UTF-8, files (fopen, tell, seek, truncate), paths, random bytes, root certificates, the stack of the calls | `system.cpp`, `file.cpp` |
| `os_platform.h` (in `os/<platform>/`) | the macros `X_OS_DLL_EXPORT`, `X_OS_DLL_IMPORT` | itself |

## What the users do

- `gc_space.cpp` reserves, commits and decommits with `os_memory.h`; the stack bound is `os::stack_high()`.
- `rtlib/native_call.cpp` (DllImport) loads with `os::library_find`, `jit_host.cpp` with `os::library_open`;
  the names of the files of the libraries are `os::shared_library_file_name`.
- `rtlib/system.cpp` (Process_*) uses `os::child_process_t`; `rtlib/file.cpp` the files and the environment;
  `rtlib/socket.cpp` the sockets. The functions that wait are still wrapped by the caller
  (`thread_manager_t::blocking`): the layer of the system does not know the runtime.
- `native/driver.cpp` runs programs with `os::run_process`, and asks the toolchain of the platform
  (`native_system_libraries`, `bundled_toolchain`, `bundled_link_command`, `executable_extension`).
- `X_EXEC_API` (exec.h) and `APRIL_JIT_EXPORT` (jit_api.h) are made from `X_OS_DLL_EXPORT` and `X_OS_DLL_IMPORT`.
  `april_jit` has `os/<APRIL_OS>` in its include path for that.
- What is different in the text: `os::narrow_text_is_ansi()` (the narrow strings are in the code page: Windows) tells
  `main` and `lib/file.cpp` to set UTF-8 for the paths and the wide streams; `os::path_of_text`,
  `os::is_path_separator`, `os::path_list_separator`.

## Adding a platform

Make `os/<name>/`, copy the files of `os/linux/` (the POSIX one is the smaller change) and write the
functions of the headers above. Nothing else in april changes. A function that a platform cannot do
returns the empty answer that the header says (the stack of the calls is empty on Windows, the root
certificates are none on Linux).

## Not tested here

The Linux implementations are the `#else` branches that were in the code before, moved as they were;
they are compiled only on Linux. The Windows ones are built and tested by the regression of this
repository.
