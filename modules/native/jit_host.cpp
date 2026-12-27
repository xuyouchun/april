#include "jit_host.h"
#include "jit_api.h"
#include "native_abi.h"
#include "driver.h"

#include <cstdlib>
#include <filesystem>
#include <fstream>
#include <vector>

#include <os_library.h>

namespace X_ROOT_NS::modules::native {

    namespace fs = std::filesystem;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        const std::string __library_name = os::shared_library_file_name("april_jit");

        // The functions that the programs call: the runtime of the native programs.
        std::vector<april_jit_symbol_t> __symbols()
        {
            std::vector<april_jit_symbol_t> symbols = {
                { APRIL_NATIVE_SYM_INIT,            (void *)&april_native_init },
                { APRIL_NATIVE_SYM_SET_STRING_TYPE, (void *)&april_native_set_string_type },
                { APRIL_NATIVE_SYM_DLLIMPORT,       (void *)&april_native_dllimport },
                { APRIL_NATIVE_SYM_EXC_MESSAGE,     (void *)&april_native_set_exception_message },
                { APRIL_NATIVE_SYM_SHUTDOWN,        (void *)&april_native_shutdown },
                { APRIL_NATIVE_SYM_SET_ARGS,        (void *)&april_native_set_args },
                { APRIL_NATIVE_SYM_EXIT_CODE,       (void *)&april_native_exit_code },
                { APRIL_NATIVE_SYM_FIND_LIBFUNC,    (void *)&april_native_find_libfunc },
                { APRIL_NATIVE_SYM_INVOKE,          (void *)&april_native_invoke },
                { APRIL_NATIVE_SYM_INVOKE_FREE,     (void *)&april_native_invoke_free },
                { APRIL_NATIVE_SYM_NEW_OBJECT,      (void *)&april_native_new_object },
                { APRIL_NATIVE_SYM_NEW_FINALIZABLE, (void *)&april_native_new_finalizable },
                { APRIL_NATIVE_SYM_FIND_IFACE,      (void *)&april_native_find_interface_function },
                { APRIL_NATIVE_SYM_IS_INSTANCE,     (void *)&april_native_is_instance },
                { APRIL_NATIVE_SYM_CAST,            (void *)&april_native_cast },
                { APRIL_NATIVE_SYM_UNHANDLED,       (void *)&april_native_unhandled_exception },
                { APRIL_NATIVE_SYM_ADD_ROOT,        (void *)&april_native_add_root },
                { APRIL_NATIVE_SYM_ADD_ASSEMBLY,    (void *)&april_native_add_assembly },
                { APRIL_NATIVE_SYM_NEW_ARRAY,       (void *)&april_native_new_array },
                { APRIL_NATIVE_SYM_ARRAY_ELEMENT,   (void *)&april_native_array_element },
                { APRIL_NATIVE_SYM_ARRAY_TRY,       (void *)&april_native_array_try_element },
                { APRIL_NATIVE_SYM_ARRAY_LINEAR,    (void *)&april_native_array_linear_element },
                { APRIL_NATIVE_SYM_ARRAY_LENGTH,    (void *)&april_native_array_length },
                { APRIL_NATIVE_SYM_ARRAY_RANK,      (void *)&april_native_array_rank },
                { APRIL_NATIVE_SYM_ARRAY_LENGTH_OF, (void *)&april_native_array_length_of_dimension },
            };

            // The functions of the numbers.
            #define __APRIL_MATH_SYMBOL(name) \
                symbols.push_back({ APRIL_NATIVE_MATH_PREFIX #name, (void *)&april_native_math_##name });

            APRIL_NATIVE_MATH_1(__APRIL_MATH_SYMBOL)
            APRIL_NATIVE_MATH_2(__APRIL_MATH_SYMBOL)

            #undef __APRIL_MATH_SYMBOL

            // The ones that the platform needs.
            for (const os::host_symbol_t & symbol : os::program_symbols())
                symbols.push_back({ symbol.name, symbol.address });

            return symbols;
        }

    }

    ////////// ////////// ////////// ////////// //////////

    // The path of the JIT library.
    std::string jit_library_path()
    {
        std::error_code ec;

        if (const char * env = std::getenv("APRIL_JIT"))
        {
            if (*env != 0)
                return fs::is_regular_file(env, ec)? std::string(env) : std::string();
        }

        std::string exe = executable_path();
        if (exe.empty())
            return std::string();

        fs::path dir = fs::path(exe).parent_path();
        for (const fs::path & c : { dir / __library_name, dir / ".." / "lib" / __library_name })
        {
            if (fs::is_regular_file(c, ec))
                return c.lexically_normal().string();
        }

        return std::string();
    }

    ////////// ////////// ////////// ////////// //////////

    // Loads the library.
    jit_backend_t * jit_backend_t::load(std::string & reason)
    {
        static jit_backend_t * backend = nullptr;
        static std::string failure;
        static bool tried = false;

        if (!tried)
        {
            tried = true;

            std::string path = jit_library_path();
            if (path.empty())
            {
                failure = std::string(__library_name) + " not found";
            }
            else
            {
                std::string error;
                os::library_t handle = os::library_open(path, &error);
                if (handle == nullptr)
                {
                    failure = "cannot load '" + path + "': " + error
                              + " (is the library of LLVM where the system looks for libraries?)";
                }

                auto symbol = [&](const char * name) -> void * {
                    return os::library_symbol(handle, name);
                };

                if (handle != nullptr)
                {
                    typedef int (*version_t)();
                    typedef const char * (*llvm_version_t)();

                    version_t version = (version_t)symbol("april_jit_version");
                    llvm_version_t llvm_version = (llvm_version_t)symbol("april_jit_llvm_version");

                    jit_backend_t * b = new jit_backend_t();
                    b->__compile = (__compile_t)symbol("april_jit_compile");
                    b->__run = (__run_t)symbol("april_jit_run");
                    b->__add_objects = (__add_objects_t)symbol("april_jit_add_objects");
                    b->__lookup = (__lookup_t)symbol("april_jit_lookup");

                    if (version == nullptr || version() != APRIL_JIT_API_VERSION
                            || b->__compile == nullptr || b->__run == nullptr || b->__add_objects == nullptr || b->__lookup == nullptr)
                    {
                        failure = "'" + path + "' is not the JIT library of this april";
                        delete b;
                    }
                    else
                    {
                        if (llvm_version != nullptr)
                            b->__llvm_version = llvm_version();

                        backend = b;
                    }
                }
            }
        }

        if (backend == nullptr)
            reason = failure;

        return backend;
    }

    // Compiles the IR to object files.
    bool jit_backend_t::compile(const std::vector<std::string> & irs, int optimize, const std::string & base_path,
                                const std::string & cache_dir, std::vector<std::string> & objects,
                                std::string & error, void (*progress)(int, int))
    {
        char message[4096] = "";

        std::vector<const char *> texts;
        std::vector<size_t> lengths;

        for (const std::string & ir : irs)
        {
            texts.push_back(ir.data());
            lengths.push_back(ir.size());
        }

        if (__compile(texts.data(), lengths.data(), (int)irs.size(), optimize, base_path.c_str(),
                      cache_dir.empty()? nullptr : cache_dir.c_str(), progress, message, sizeof(message)) != 0)
        {
            error = message;
            return false;
        }

        objects.clear();

        if (irs.size() == 1)
        {
            objects.push_back(base_path);
            return true;
        }

        std::string list = base_path + ".list";

        {
            std::ifstream in(list, std::ios::binary);
            std::string line;

            while (std::getline(in, line))
            {
                if (!line.empty() && line.back() == '\r')
                    line.pop_back();

                if (!line.empty())
                    objects.push_back(line);
            }
        }

        std::error_code ec;
        std::filesystem::remove(list, ec);

        if (objects.empty())
        {
            error = "the JIT library did not tell the objects";
            return false;
        }

        return true;
    }

    // Adds objects to the program that runs.
    bool jit_backend_t::add_objects(const std::vector<std::string> & objects, std::string & error)
    {
        std::string list;
        for (const std::string & o : objects)
            list += o + "\n";

        char message[4096] = "";
        if (__add_objects(list.c_str(), message, sizeof(message)) != 0)
        {
            error = message;
            return false;
        }

        return true;
    }

    // Looks a symbol up in the program that runs.
    bool jit_backend_t::lookup(const std::string & name, void ** address, std::string & error)
    {
        char message[4096] = "";
        if (__lookup(name.c_str(), address, message, sizeof(message)) != 0)
        {
            error = message;
            return false;
        }

        return true;
    }

    // Runs the program of the object files.
    bool jit_backend_t::run(const std::vector<std::string> & objects, int & exit_code,
                            std::string & error, const std::vector<std::string> & args)
    {
        std::string object_path;
        for (const std::string & o : objects)
            object_path += o + "\n";

        std::vector<april_jit_symbol_t> symbols = __symbols();

        std::string program = "program";
        std::vector<std::string> words = { program };
        words.insert(words.end(), args.begin(), args.end());

        std::vector<char *> argv;
        for (std::string & word : words)
            argv.push_back(&word[0]);

        argv.push_back(nullptr);
        char message[4096] = "";

        if (__run(object_path.c_str(), symbols.data(), symbols.size(), (int)words.size(), argv.data(), &exit_code,
                  message, sizeof(message)) != 0)
        {
            error = message;
            return false;
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::native
