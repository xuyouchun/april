#ifndef __NATIVE_JIT_API_H__
#define __NATIVE_JIT_API_H__

// The C interface between april and its JIT back end: a shared library (april_jit.dll,
// libapril_jit.so) that is linked with LLVM, and that april loads when it is there. The
// program that is run is the LLVM IR of the native back end: it is compiled to an object
// file (kept in the directory of the builds), the object is run in the process of april by
// the JIT of LLVM, the symbols of the runtime of the native programs are those of april.
//
// Only C types cross the boundary: the library and april do not share a C++ runtime.

#include <stddef.h>

// The export of a symbol of the library: the macro of the platform (os/<APRIL_OS>).
#include <os_platform.h>

#define APRIL_JIT_EXPORT    X_OS_DLL_EXPORT

#define APRIL_JIT_API_VERSION   7

#ifdef __cplusplus
extern "C" {
#endif

    // A symbol of april that the programs use.
    typedef struct april_jit_symbol_t
    {
        const char *    name;
        void *          address;
    } april_jit_symbol_t;

    // Tells the progress of compiling: `done` of `total` steps are finished (called from the threads of the
    // library, not at the same time).
    typedef void (*april_jit_progress_t)(int done, int total);

    // The version of this interface.
    APRIL_JIT_EXPORT int april_jit_version(void);

    // The version of LLVM, e.g. "23.1.4".
    APRIL_JIT_EXPORT const char * april_jit_llvm_version(void);

    // Compiles modules of IR (texts, `lengths` bytes each) to object files of the host, optimized at level 0 ~ 3. With one
    // module the object is `object_path`. With more, the object of each is `cache_dir/<hash of the text and the options>.o`:
    // it is made (by the threads of the library) only if the file is not there, so that a module that is the same as the one
    // of an earlier build is not compiled again. The paths of the objects are written to the file `object_path.list`, one in
    // a line. `cache_dir` may be null: the directory of `object_path`. The modules call each other by the names of their
    // symbols. Returns 0 if it succeeded; else the message is written to `error`.
    APRIL_JIT_EXPORT int april_jit_compile(const char * const * irs, const size_t * lengths, int count, int optimize,
                    const char * object_path, const char * cache_dir, april_jit_progress_t progress,
                    char * error, size_t error_size);

    // A path in the list that ends with the extension of a shared library is a unit that was linked once (see docs/unit-library.md): the library is
    // loaded, and the file `<path>.map` has its symbols: "APRUNIT2", the count (u32), 0 (u32), the address that the library asks to be loaded at (u64: the
    // units after it have its symbols as absolute addresses, so it is not used when the system puts it elsewhere), then the rows sorted by the first
    // field: the FNV-1a 64 hash of the name (u64), the offset of the symbol from where the library is loaded (u32), 0 (u32). The units are listed in the
    // order of their chain (each is made over the ones before it).
    //
    // Runs the `main` of the object files (`object_path` lists their paths, one in a line), with the symbols of april. Returns 0 if it was
    // run, and then *exit_code is the value that `main` returned; else the message is
    // written to `error`.
    APRIL_JIT_EXPORT int april_jit_run(const char * object_path,
                    const april_jit_symbol_t * symbols, size_t symbol_count,
                    int argc, char ** argv, int * exit_code, char * error, size_t error_size);

    // While a program runs (april_jit_run has not returned), more code can be added to it: objects (or units, as in the list of april_jit_run) that
    // are linked with what the program has (the names that they need are looked for in the program, the units and the symbols of april), the way the
    // objects of the program were. `object_list` is the paths, one in a line. Returns 0 if it was added; else the message is written to `error`.
    APRIL_JIT_EXPORT int april_jit_add_objects(const char * object_list, char * error, size_t error_size);

    // Looks a symbol up in the program that runs (what was added to it too), and links what it needs. Returns 0 and the address, else the message.
    APRIL_JIT_EXPORT int april_jit_lookup(const char * name, void ** address, char * error, size_t error_size);

#ifdef __cplusplus
}
#endif

#endif  // __NATIVE_JIT_API_H__
