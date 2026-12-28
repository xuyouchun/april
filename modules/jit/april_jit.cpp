// The JIT back end of april: the IR of the native back end is compiled with LLVM, to an
// object file, and the object is run in the process with the JIT (ORC) of LLVM.
// See modules/native/jit_api.h.

#include "../native/jit_api.h"

#include <llvm/Config/llvm-config.h>

#include <llvm-c/Analysis.h>
#include <llvm-c/Core.h>
#include <llvm-c/Error.h>
#include <llvm-c/IRReader.h>
#include <llvm-c/LLJIT.h>
#include <llvm-c/Orc.h>
#include <llvm-c/Support.h>
#include <llvm-c/Target.h>
#include <llvm-c/TargetMachine.h>
#include <llvm-c/Transforms/PassBuilder.h>
#include <llvm-c/Types.h>

#include <llvm/ExecutionEngine/Orc/LLJIT.h>


#include <algorithm>
#include <atomic>
#include <chrono>
#include <filesystem>
#include <thread>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <functional>
#include <mutex>
#include <string>
#include <vector>
#include <unordered_map>
#include <fstream>
#ifdef _WIN32
#include <windows.h>
#include <tlhelp32.h>
#else
#include <dlfcn.h>
#endif

namespace
{
    // Writes a message to the buffer of the caller.
    void __set_error(char * error, size_t error_size, const std::string & message)
    {
        if (error == nullptr || error_size == 0)
            return;

        size_t n = message.size() < error_size - 1? message.size() : error_size - 1;
        std::memcpy(error, message.data(), n);
        error[n] = 0;
    }

    // The message of an error of LLVM; the error is consumed.
    std::string __message_of(LLVMErrorRef error)
    {
        char * text = LLVMGetErrorMessage(error);
        std::string message = text? text : "unknown error";
        LLVMDisposeErrorMessage(text);

        return message;
    }

    // Initializes LLVM for the host.
    void __init_llvm()
    {
        static std::once_flag once;

        std::call_once(once, [] {
            LLVMInitializeNativeTarget();
            LLVMInitializeNativeAsmPrinter();
            LLVMInitializeNativeAsmParser();
        });
    }

    // Disposes the message of LLVM, and returns it.
    std::string __take(char * message)
    {
        std::string s = message? message : "";
        if (message != nullptr)
            LLVMDisposeMessage(message);

        return s;
    }

    // What is made by compiling, it is freed at the end.
    struct __compiling_t
    {
        LLVMContextRef              context = nullptr;
        LLVMModuleRef               module = nullptr;
        LLVMTargetMachineRef        machine = nullptr;
        LLVMTargetDataRef           layout = nullptr;
        LLVMPassBuilderOptionsRef   options = nullptr;
        char *                      triple = nullptr;
        char *                      cpu = nullptr;
        char *                      features = nullptr;

        ~__compiling_t()
        {
            if (options)    LLVMDisposePassBuilderOptions(options);
            if (layout)     LLVMDisposeTargetData(layout);
            if (machine)    LLVMDisposeTargetMachine(machine);
            if (module)     LLVMDisposeModule(module);
            if (context)    LLVMContextDispose(context);
            if (triple)     LLVMDisposeMessage(triple);
            if (cpu)        LLVMDisposeMessage(cpu);
            if (features)   LLVMDisposeMessage(features);
        }
    };
    // The levels of the code generator.
    LLVMTargetMachineRef __make_machine(LLVMTargetRef target, const __compiling_t & c, int optimize)
    {
        static const LLVMCodeGenOptLevel levels[] = {
            LLVMCodeGenLevelNone, LLVMCodeGenLevelLess,
            LLVMCodeGenLevelDefault, LLVMCodeGenLevelAggressive
        };

        return LLVMCreateTargetMachine(target, c.triple, c.cpu, c.features,
                                    levels[optimize], LLVMRelocPIC, LLVMCodeModelJITDefault);
    }

    // Optimizes the module and writes the object file.
    bool __optimize_and_emit(LLVMTargetMachineRef machine, LLVMModuleRef module, int optimize,
                             const std::string & object_path, std::string & error)
    {
        char passes[32];
        std::snprintf(passes, sizeof(passes), "default<O%d>", optimize);

        LLVMPassBuilderOptionsRef options = LLVMCreatePassBuilderOptions();
        LLVMErrorRef e = LLVMRunPasses(module, passes, machine, options);
        LLVMDisposePassBuilderOptions(options);

        if (e)
        {
            error = "optimizing failed: " + __message_of(e);
            return false;
        }

        char * message = nullptr;
        if (LLVMTargetMachineEmitToFile(machine, module, (char *)object_path.c_str(), LLVMObjectFile, &message))
        {
            error = "cannot make the object file: " + __take(message);
            return false;
        }

        return true;
    }

    // Compiles a module (text of the IR) to an object file, in the context of its own. Returns the message of the failure,
    // or an empty string.
    std::string __compile_ir(const char * ir, size_t length, int optimize, const std::string & object_path)
    {
        __compiling_t c;
        char * message = nullptr;
        std::string error;

        c.context = LLVMContextCreate();

        // The buffer is consumed by the parser.
        LLVMMemoryBufferRef buffer = LLVMCreateMemoryBufferWithMemoryRangeCopy(ir, length, "april");
        if (LLVMParseIRInContext(c.context, buffer, &c.module, &message))
            return "the IR is not valid: " + __take(message);

        c.triple = LLVMGetDefaultTargetTriple();

        LLVMTargetRef target = nullptr;
        if (LLVMGetTargetFromTriple(c.triple, &target, &message))
            return "no target for '" + std::string(c.triple) + "': " + __take(message);

        c.cpu = LLVMGetHostCPUName();
        c.features = LLVMGetHostCPUFeatures();
        c.machine = __make_machine(target, c, optimize);

        if (c.machine == nullptr)
            return "cannot make the target machine";

        LLVMSetTarget(c.module, c.triple);
        c.layout = LLVMCreateTargetDataLayout(c.machine);
        LLVMSetModuleDataLayout(c.module, c.layout);

        if (LLVMVerifyModule(c.module, LLVMReturnStatusAction, &message))
            return "the IR is not valid: " + __take(message);

        if (!__optimize_and_emit(c.machine, c.module, optimize, object_path, error))
            return error;

        return "";
    }

    // The hash of bytes (FNV-1a, 64 bits), from a seed.
    uint64_t __fnv(const char * data, size_t size, uint64_t seed)
    {
        uint64_t h = seed;
        for (size_t k = 0; k < size; k++)
        {
            h ^= (unsigned char)data[k];
            h *= 1099511628211ULL;
        }

        return h;
    }

    std::string __hex(uint64_t value)
    {
        char text[17];
        std::snprintf(text, sizeof(text), "%016llx", (unsigned long long)value);
        return text;
    }

}

// LLVM puts its own handler of the crashes in place of the one of the program (the first time it writes a file, or compiles), so that a crash of the process ends without the
// dump that the program makes. The one that is in place when a function of this library is called is put back when it returns.
struct __keep_crash_filter_t
{
#ifdef _WIN32
    LPTOP_LEVEL_EXCEPTION_FILTER saved;

    __keep_crash_filter_t()
    {
        saved = SetUnhandledExceptionFilter(nullptr);
        SetUnhandledExceptionFilter(saved);
    }

    ~__keep_crash_filter_t()
    {
        if (saved != nullptr)
            SetUnhandledExceptionFilter(saved);
    }
#endif
};

extern "C" {

    APRIL_JIT_EXPORT int april_jit_version(void)
    {
        return APRIL_JIT_API_VERSION;
    }

    APRIL_JIT_EXPORT const char * april_jit_llvm_version(void)
    {
        return LLVM_VERSION_STRING;
    }

    APRIL_JIT_EXPORT int april_jit_compile(const char * const * irs, const size_t * lengths, int count, int optimize,
                    const char * object_path, const char * cache_dir, april_jit_progress_t progress,
                    char * error, size_t error_size)
    {
        __keep_crash_filter_t keep_crash_filter;
        __init_llvm();

        if (optimize < 0) optimize = 0;
        if (optimize > 3) optimize = 3;
        if (count < 1)
        {
            __set_error(error, error_size, "there is no module to compile");
            return 1;
        }

        // One module: the object is the file, made in this thread.
        if (count == 1)
        {
            if (progress) progress(0, count);

            std::string e = __compile_ir(irs[0], lengths[0], optimize, object_path);
            if (!e.empty())
            {
                __set_error(error, error_size, e);
                return 1;
            }

            return 0;
        }

        // Modules: the object of each is a file of the directory, named by what the module is (and what the objects depend
        // on): a module that is the same as one of an earlier build is not compiled again.
        std::string cache = cache_dir != nullptr? std::string(cache_dir)
                          : std::filesystem::path(object_path).parent_path().string();

        {
            std::error_code ec;
            std::filesystem::create_directories(cache, ec);
        }

        char * triple = LLVMGetDefaultTargetTriple();
        char * cpu = LLVMGetHostCPUName();
        char * features = LLVMGetHostCPUFeatures();

        std::string options = std::string(LLVM_VERSION_STRING) + "|" + std::to_string(optimize) + "|" + triple + "|"
                            + cpu + "|" + features + "|modules1";

        LLVMDisposeMessage(triple);
        LLVMDisposeMessage(cpu);
        LLVMDisposeMessage(features);

        uint64_t options_hash = __fnv(options.data(), options.size(), 14695981039346656037ULL);

        std::vector<std::string> objects((size_t)count);
        std::vector<size_t> todo;

        for (int k = 0; k < count; k++)
        {
            uint64_t h1 = __fnv(irs[k], lengths[k], options_hash);
            uint64_t h2 = __fnv(irs[k], lengths[k], options_hash ^ 0x9e3779b97f4a7c15ULL);
            objects[k] = (std::filesystem::path(cache) / (__hex(h1) + __hex(h2) + ".o")).string();

            std::error_code ec;
            if (!std::filesystem::is_regular_file(objects[k], ec))
                todo.push_back((size_t)k);
        }

        // What must be compiled is known: the modules that an earlier build made are not counted.
        if (progress) progress(0, (int)todo.size());

        std::vector<std::string> errors(todo.size());
        std::vector<std::thread> threads;

        // Do not start more threads than the machine has cores.
        unsigned cores = std::thread::hardware_concurrency();
        if (cores == 0) cores = 4;

        std::atomic<size_t> next(0);
        std::mutex progress_mutex;
        int finished = 0;
        unsigned workers = (unsigned)std::min<size_t>(cores, todo.size());

        for (unsigned w = 0; w < workers; w++)
        {
            threads.emplace_back([&] {
                for (;;)
                {
                    size_t k = next.fetch_add(1);
                    if (k >= todo.size())
                        break;

                    size_t m = todo[k];

                    // Written under another name, then renamed: another build may make the same file.
                    std::string temporary = objects[m] + ".tmp" + __hex((uint64_t)std::hash<std::thread::id>()(std::this_thread::get_id()))
                                          + std::to_string(m);
                    errors[k] = __compile_ir(irs[m], lengths[m], optimize, temporary);

                    if (errors[k].empty())
                    {
                        std::error_code ec;
                        std::filesystem::rename(temporary, objects[m], ec);
                        if (ec)
                        {
                            std::error_code ec2;
                            std::filesystem::remove(temporary, ec2);

                            if (!std::filesystem::is_regular_file(objects[m], ec2))
                                errors[k] = "cannot make '" + objects[m] + "': " + ec.message();
                        }
                    }

                    if (progress)
                    {
                        std::lock_guard<std::mutex> lock(progress_mutex);
                        progress(++finished, (int)todo.size());
                    }
                }
            });
        }

        for (std::thread & t : threads)
            t.join();

        for (std::string & e : errors)
        {
            if (!e.empty())
            {
                __set_error(error, error_size, e);
                return 1;
            }
        }

        // The objects are told by the file `object_path.list`, one path in a line.
        std::string list = std::string(object_path) + ".list";
        FILE * f = std::fopen(list.c_str(), "wb");
        if (f == nullptr)
        {
            __set_error(error, error_size, "cannot write '" + list + "'");
            return 1;
        }

        for (const std::string & object : objects)
            std::fprintf(f, "%s\n", object.c_str());

        std::fclose(f);

        return 0;
    }

    struct UnitRow
    {
        uint64_t    hash;
        uint32_t    offset;
        uint32_t    reserved;
    };

    struct UnitSymbols
    {
        std::vector<UnitRow>    rows;
        uintptr_t               base = 0;
    };

    static uint64_t __unit_hash(const char * name)
    {
        uint64_t h = 14695981039346656037ULL;
        for (const unsigned char * p = (const unsigned char *)name; *p != 0; p++)
        {
            h ^= *p;
            h *= 1099511628211ULL;
        }

        return h;
    }

    // A program asks for symbols that no object defines: the ones of the unit are defined, at their places in the library.
    static LLVMErrorRef __unit_generate(LLVMOrcDefinitionGeneratorRef, void * context, LLVMOrcLookupStateRef *, LLVMOrcLookupKind,
                    LLVMOrcJITDylibRef dylib, LLVMOrcJITDylibLookupFlags, LLVMOrcCLookupSet set, size_t count)
    {
        UnitSymbols * table = (UnitSymbols *)context;
        std::vector<LLVMOrcCSymbolMapPair> pairs;

        for (size_t k = 0; k < count; k++)
        {
            const char * name = LLVMOrcSymbolStringPoolEntryStr(set[k].Name);
            uint64_t hash = __unit_hash(name);

            size_t low = 0, high = table->rows.size();
            while (low < high)
            {
                size_t middle = (low + high) / 2;
                if (table->rows[middle].hash < hash)
                    low = middle + 1;
                else
                    high = middle;
            }

            if (low >= table->rows.size() || table->rows[low].hash != hash)
                continue;

            LLVMOrcRetainSymbolStringPoolEntry(set[k].Name);
            LLVMOrcCSymbolMapPair pair;
            pair.Name = set[k].Name;
            pair.Sym.Address = (LLVMOrcExecutorAddress)(table->base + (uintptr_t)table->rows[low].offset);
            pair.Sym.Flags.GenericFlags = LLVMJITSymbolGenericFlagsExported | LLVMJITSymbolGenericFlagsCallable;
            pair.Sym.Flags.TargetFlags = 0;
            pairs.push_back(pair);
        }

        if (pairs.empty())
            return LLVMErrorSuccess;

        return LLVMOrcJITDylibDefine(dylib, LLVMOrcAbsoluteSymbols(pairs.data(), pairs.size()));
    }

    static void __missing_runtime_function()
    {
        std::fprintf(stderr, "Error: a function of the runtime that the JIT does not have was called\n");
        std::fflush(stderr);
        std::abort();
    }

    // A function that a library of the process exports (the runtime of the native programs is in april's libraries).
    static void * __find_in_process(const char * name)
    {
#ifdef _WIN32
        HANDLE snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32, GetCurrentProcessId());
        if (snapshot == INVALID_HANDLE_VALUE)
            return nullptr;

        void * found = nullptr;
        MODULEENTRY32 entry;
        entry.dwSize = sizeof(entry);
        for (BOOL ok = Module32First(snapshot, &entry); ok && found == nullptr; ok = Module32Next(snapshot, &entry))
            found = (void *)GetProcAddress((HMODULE)entry.hModule, name);

        CloseHandle(snapshot);
        return found;
#else
        return dlsym(RTLD_DEFAULT, name);
#endif
    }

    // Loads the unit that is a shared library: the table of its calls to april is filled, its symbols are defined in the JIT.
    static std::string __add_unit_library(LLVMOrcLLJITRef jit, LLVMOrcJITDylibRef dylib, const std::string & path,
                    const april_jit_symbol_t * symbols, size_t symbol_count)
    {
#ifdef _WIN32
        HMODULE module = LoadLibraryA(path.c_str());
        if (module == nullptr)
            return "cannot load '" + path + "' (" + std::to_string((unsigned)GetLastError()) + ")";

        auto find = [&](const char * name) -> void * { return (void *)GetProcAddress(module, name); };
        uintptr_t base = (uintptr_t)module;
#else
        void * module = dlopen(path.c_str(), RTLD_NOW | RTLD_LOCAL);
        if (module == nullptr)
            return "cannot load '" + path + "': " + dlerror();

        auto find = [&](const char * name) -> void * { return dlsym(module, name); };
        uintptr_t base = (uintptr_t)module;
#endif

        void ** slots = (void **)find("april_unit_slots");
        const char * names = (const char *)find("april_unit_names");
        if (slots == nullptr || names == nullptr)
            return "'" + path + "' is not a unit";

        std::unordered_map<std::string, void *> host;
        for (size_t k = 0; k < symbol_count; k++)
            host[symbols[k].name] = symbols[k].address;

        for (size_t i = 0; *names != 0; i++)
        {
            // A function that april does not have (the unit has every function that a program may call; the ones that the JIT does
            // not support are called only by a program that uses them): the call ends the program.
            auto it = host.find(names);
            void * address = it != host.end()? it->second : __find_in_process(names);
            slots[i] = address != nullptr? address : (void *)&__missing_runtime_function;
            names += std::strlen(names) + 1;
        }

        // The rows of the symbols are read at once; a symbol is defined when a program asks for it.
        UnitSymbols * table = new UnitSymbols();
        {
            std::ifstream in(path + ".map", std::ios::binary);
            char head[24];
            if (!in || !in.read(head, 24) || std::memcmp(head, "APRUNIT2", 8) != 0)
                return "cannot read '" + path + ".map'";

            // The units that follow have the symbols of this one as absolute addresses: it has to be where it was linked to be.
            uint64_t wanted_base;
            std::memcpy(&wanted_base, head + 16, 8);
            if (wanted_base != 0 && wanted_base != (uint64_t)base)
                return "'" + path + "' is loaded at another address than the one it was made for";

            uint32_t count;
            std::memcpy(&count, head + 8, 4);
            table->rows.resize(count);
            if (count > 0 && !in.read((char *)table->rows.data(), (std::streamsize)count * sizeof(UnitRow)))
                return "'" + path + ".map' is cut";
        }

        table->base = base;
        LLVMOrcDefinitionGeneratorRef generator = LLVMOrcCreateCustomCAPIDefinitionGenerator(&__unit_generate, table, nullptr);
        LLVMOrcJITDylibAddGenerator(dylib, generator);
        return "";
    }

    // The program that runs: more code is added to it while it does (april_jit_add_objects).
    static LLVMOrcLLJITRef          __running_jit = nullptr;
    static LLVMOrcJITDylibRef       __running_dylib = nullptr;
    static const april_jit_symbol_t * __running_symbols = nullptr;
    static size_t                   __running_symbol_count = 0;
    static std::mutex               __running_lock;

    // Adds the objects (and the units) of the lines of the list to a JIT.
    static std::string __add_objects(LLVMOrcLLJITRef jit, LLVMOrcJITDylibRef dylib, const std::vector<std::string> & paths,
                    const april_jit_symbol_t * symbols, size_t symbol_count)
    {
        for (const std::string & path : paths)
        {
            // A unit that is a shared library (the objects of it were linked once): it is loaded by the system, and its symbols
            // are told to the JIT by the table `<path>.map` (a name and its offset in a line). It calls the functions of april by the
            // table `april_unit_slots` (the names are in `april_unit_names`).
            if (path.size() > 4 && (path.compare(path.size() - 4, 4, ".dll") == 0 || path.compare(path.size() - 3, 3, ".so") == 0))
            {
                std::string problem = __add_unit_library(jit, dylib, path, symbols, symbol_count);
                if (!problem.empty())
                    return problem;

                continue;
            }

            char * message = nullptr;
            LLVMMemoryBufferRef object = nullptr;

            if (LLVMCreateMemoryBufferWithContentsOfFile(path.c_str(), &object, &message))
                return "cannot read '" + path + "': " + __take(message);

            if (LLVMErrorRef e = LLVMOrcLLJITAddObjectFile(jit, dylib, object))
                return "cannot load the program: " + __message_of(e);
        }

        return std::string();
    }

    APRIL_JIT_EXPORT int april_jit_add_objects(const char * object_list, char * error, size_t error_size)
    {
        __keep_crash_filter_t keep_crash_filter;
        std::lock_guard<std::mutex> guard(__running_lock);

        if (__running_jit == nullptr)
        {
            __set_error(error, error_size, "no program is running");
            return 1;
        }

        std::vector<std::string> paths;
        std::string all = object_list;
        for (size_t from = 0; from < all.size();)
        {
            size_t to = all.find('\n', from);
            if (to == std::string::npos) to = all.size();

            if (to > from)
                paths.push_back(all.substr(from, to - from));

            from = to + 1;
        }

        std::string problem = __add_objects(__running_jit, __running_dylib, paths, __running_symbols, __running_symbol_count);
        if (!problem.empty())
        {
            __set_error(error, error_size, problem);
            return 1;
        }

        return 0;
    }

    APRIL_JIT_EXPORT int april_jit_lookup(const char * name, void ** address, char * error, size_t error_size)
    {
        __keep_crash_filter_t keep_crash_filter;
        LLVMOrcLLJITRef jit;
        {
            std::lock_guard<std::mutex> guard(__running_lock);
            jit = __running_jit;
        }

        if (jit == nullptr)
        {
            __set_error(error, error_size, "no program is running");
            return 1;
        }

        LLVMOrcExecutorAddress found = 0;
        if (LLVMErrorRef e = LLVMOrcLLJITLookup(jit, &found, name))
        {
            __set_error(error, error_size, "cannot link '" + std::string(name) + "': " + __message_of(e));
            return 1;
        }

        *address = (void *)(uintptr_t)found;
        return 0;
    }

    APRIL_JIT_EXPORT int april_jit_run(const char * object_path,
                    const april_jit_symbol_t * symbols, size_t symbol_count,
                    int argc, char ** argv, int * exit_code, char * error, size_t error_size)
    {
        __keep_crash_filter_t keep_crash_filter;
        __init_llvm();

        LLVMOrcLLJITBuilderRef builder = LLVMOrcCreateLLJITBuilder();

        // The objects of the program are linked by the threads of a pool (they are many, and the program needs most of them): the
        // builder of the C interface is the one of the C++ one (APRIL_JIT_THREADS=n sets the number, 0 is no pool).
        {
            unsigned threads = std::thread::hardware_concurrency();
            if (threads == 0) threads = 4;
            if (threads > 6) threads = 6;

            if (const char * env = std::getenv("APRIL_JIT_THREADS"))
                threads = (unsigned)std::atoi(env);

            if (threads > 0)
                reinterpret_cast<llvm::orc::LLJITBuilder *>(builder)->setNumCompileThreads(threads);
        }

        LLVMOrcLLJITRef jit = nullptr;
        if (LLVMErrorRef e = LLVMOrcCreateLLJIT(&jit, builder))
        {
            __set_error(error, error_size, "cannot make the JIT: " + __message_of(e));
            return 1;
        }

        LLVMOrcJITDylibRef dylib = LLVMOrcLLJITGetMainJITDylib(jit);

        // The symbols of april.
        std::vector<LLVMOrcCSymbolMapPair> pairs;
        for (size_t k = 0; k < symbol_count; k++)
        {
            LLVMOrcCSymbolMapPair pair;
            pair.Name = LLVMOrcLLJITMangleAndIntern(jit, symbols[k].name);
            pair.Sym.Address = (LLVMOrcExecutorAddress)(uintptr_t)symbols[k].address;
            pair.Sym.Flags.GenericFlags = LLVMJITSymbolGenericFlagsExported
                                        | LLVMJITSymbolGenericFlagsCallable;
            pair.Sym.Flags.TargetFlags = 0;

            pairs.push_back(pair);
        }

        if (LLVMErrorRef e = LLVMOrcJITDylibDefine(dylib,
                        LLVMOrcAbsoluteSymbols(pairs.data(), pairs.size())))
        {
            __set_error(error, error_size, "cannot define the symbols: " + __message_of(e));
            LLVMOrcDisposeLLJIT(jit);
            return 1;
        }

        // The C library, and what else the process has.
        LLVMOrcDefinitionGeneratorRef generator = nullptr;
        if (LLVMErrorRef e = LLVMOrcCreateDynamicLibrarySearchGeneratorForProcess(
                            &generator, LLVMOrcLLJITGetGlobalPrefix(jit), nullptr, nullptr))
        {
            __set_error(error, error_size, "cannot search the process: " + __message_of(e));
            LLVMOrcDisposeLLJIT(jit);
            return 1;
        }

        LLVMOrcJITDylibAddGenerator(dylib, generator);

        // The program: the objects are listed one in a line.
        std::vector<std::string> paths;
        {
            std::string all = object_path;
            size_t from = 0;

            while (from < all.size())
            {
                size_t to = all.find('\n', from);
                if (to == std::string::npos) to = all.size();

                if (to > from)
                    paths.push_back(all.substr(from, to - from));

                from = to + 1;
            }
        }

        // APRIL_JIT_TIMING=1: the time of adding the objects, of linking what `main` needs, and of the run, on the standard error.
        const bool timing = std::getenv("APRIL_JIT_TIMING") != nullptr;
        auto t0 = std::chrono::steady_clock::now();
        auto lap = [&](const char * what) {
            if (!timing) return;
            auto t1 = std::chrono::steady_clock::now();
            std::fprintf(stderr, "jit: %s %d ms\n", what, (int)std::chrono::duration_cast<std::chrono::milliseconds>(t1 - t0).count());
            t0 = t1;
        };

        {
            std::string problem = __add_objects(jit, dylib, paths, symbols, symbol_count);
            if (!problem.empty())
            {
                __set_error(error, error_size, problem);
                LLVMOrcDisposeLLJIT(jit);
                return 1;
            }
        }

        lap("objects added");

        {
            std::lock_guard<std::mutex> guard(__running_lock);
            __running_jit = jit;
            __running_dylib = dylib;
            __running_symbols = symbols;
            __running_symbol_count = symbol_count;
        }

        LLVMOrcExecutorAddress address = 0;
        if (LLVMErrorRef e = LLVMOrcLLJITLookup(jit, &address, "main"))
        {
            __set_error(error, error_size, "cannot link the program: " + __message_of(e));
            LLVMOrcDisposeLLJIT(jit);
            return 1;
        }

        lap("linked");

        typedef int (*main_t)(int, char **);
        *exit_code = ((main_t)(uintptr_t)address)(argc, argv);
        lap("program run");

        // The code of the program is not freed: the threads of the pool that the program made may still run it (the tasks that
        // are not waited for, the loops of the idle workers) while the process ends; freeing it made them fault. The caller
        // ends the process.
        return 0;
    }

}
