#ifndef __NATIVE_JIT_HOST_H__
#define __NATIVE_JIT_HOST_H__

// The JIT back end, as april sees it: the shared library april_jit (see jit_api.h), that is
// loaded when it is there, with LLVM; if it is not, the programs are built with clang, or
// run with the interpreter. Standard library and the system only (no april headers).

#include <string>
#include <vector>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::modules::native {

    ////////// ////////// ////////// ////////// //////////

    // Returns the path of the JIT library: $APRIL_JIT, or next to the april executable
    // (april_jit.dll, libapril_jit.so), or <april dir>/../lib. Empty if there is none.
    std::string jit_library_path();

    // The JIT back end.
    class jit_backend_t
    {
    public:

        // Loads the library, once. Returns null if there is none, or it cannot be loaded; the
        // reason is told.
        static jit_backend_t * load(std::string & reason);

        // The version of LLVM of the library.
        const std::string & llvm_version() const { return __llvm_version; }

        // Compiles the IR to an object file. Returns false, with the message, if it failed.
        // Compiles the modules of the IR to object files, in parallel; with more than one module, the object of each is a file
        // of `cache_dir` named by its content, it is made only when it is not there (with one module the object is base_path).
        // The paths are returned in `objects`.
        bool compile(const std::vector<std::string> & irs, int optimize, const std::string & base_path,
                                        const std::string & cache_dir,
                                        std::vector<std::string> & objects, std::string & error,
                                        void (*progress)(int done, int total) = nullptr);

        // Runs the program of the object file in this process, with the runtime of the native
        // programs of april. Returns false, with the message, if it could not be run, else the
        // exit code is that of the program.
        bool run(const std::vector<std::string> & objects, int & exit_code, std::string & error,
                 const std::vector<std::string> & args = { });

        // While a program runs (see `run`): adds object files to it (units too), and looks a symbol up (links what it needs). False, with the message,
        // when it could not be done.
        bool add_objects(const std::vector<std::string> & objects, std::string & error);
        bool lookup(const std::string & name, void ** address, std::string & error);

    private:
        jit_backend_t() = default;

        std::string __llvm_version;

        typedef int (*__compile_t)(const char * const *, const size_t *, int, int, const char *, const char *, void (*)(int, int), char *, size_t);
        typedef int (*__run_t)(const char *, const void *, size_t, int, char **, int *,
                                                                    char *, size_t);

        typedef int (*__add_objects_t)(const char *, char *, size_t);
        typedef int (*__lookup_t)(const char *, void **, char *, size_t);

        __compile_t __compile = nullptr;
        __run_t     __run = nullptr;
        __add_objects_t __add_objects = nullptr;
        __lookup_t  __lookup = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::native

#endif  // __NATIVE_JIT_HOST_H__
