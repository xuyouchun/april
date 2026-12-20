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

#include <llvm/Bitcode/BitcodeWriter.h>
#include <llvm/IR/Module.h>
#include <llvm/Support/raw_ostream.h>
#include <llvm/Transforms/Utils/SplitModule.h>
#include <llvm-c/BitReader.h>

#include <algorithm>
#include <atomic>
#include <thread>
#include <cstdint>
#include <cstdio>
#include <cstring>
#include <mutex>
#include <string>
#include <vector>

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

    // Compiles a part (bitcode) to an object file, in the context of its own. Returns the message of the failure, or
    // an empty string.
    std::string __compile_part(const std::string & bits, int optimize, const std::string & object_path)
    {
        __compiling_t c;
        char * message = nullptr;
        std::string error;

        c.context = LLVMContextCreate();

        LLVMMemoryBufferRef buffer = LLVMCreateMemoryBufferWithMemoryRangeCopy(bits.data(), bits.size(), "part");
        if (LLVMParseBitcodeInContext2(c.context, buffer, &c.module))
        {
            LLVMDisposeMemoryBuffer(buffer);
            return "cannot read a part of the program";
        }

        LLVMDisposeMemoryBuffer(buffer);

        c.triple = LLVMGetDefaultTargetTriple();

        LLVMTargetRef target = nullptr;
        if (LLVMGetTargetFromTriple(c.triple, &target, &message))
            return "no target for '" + std::string(c.triple) + "': " + __take(message);

        c.cpu = LLVMGetHostCPUName();
        c.features = LLVMGetHostCPUFeatures();
        c.machine = __make_machine(target, c, optimize);

        if (c.machine == nullptr)
            return "cannot make the target machine";

        if (!__optimize_and_emit(c.machine, c.module, optimize, object_path, error))
            return error;

        return "";
    }
}

extern "C" {

    APRIL_JIT_EXPORT int april_jit_version(void)
    {
        return APRIL_JIT_API_VERSION;
    }

    APRIL_JIT_EXPORT const char * april_jit_llvm_version(void)
    {
        return LLVM_VERSION_STRING;
    }

    APRIL_JIT_EXPORT int april_jit_compile(const char * ir, size_t length, int optimize, int parts,
                    const char * object_path, april_jit_progress_t progress,
                    char * error, size_t error_size)
    {
        __init_llvm();

        if (optimize < 0) optimize = 0;
        if (optimize > 3) optimize = 3;
        if (parts < 1) parts = 1;

        __compiling_t c;
        char * message = nullptr;

        c.context = LLVMContextCreate();

        // The buffer is consumed by the parser.
        LLVMMemoryBufferRef buffer = LLVMCreateMemoryBufferWithMemoryRangeCopy(ir, length, "april");
        if (LLVMParseIRInContext(c.context, buffer, &c.module, &message))
        {
            __set_error(error, error_size, "the IR is not valid: " + __take(message));
            return 1;
        }

        // The host.
        c.triple = LLVMGetDefaultTargetTriple();

        LLVMTargetRef target = nullptr;
        if (LLVMGetTargetFromTriple(c.triple, &target, &message))
        {
            __set_error(error, error_size, "no target for '" + std::string(c.triple) + "': "
                                            + __take(message));
            return 1;
        }

        c.cpu = LLVMGetHostCPUName();
        c.features = LLVMGetHostCPUFeatures();

        c.machine = __make_machine(target, c, optimize);
        if (c.machine == nullptr)
        {
            __set_error(error, error_size, "cannot make the target machine");
            return 1;
        }

        LLVMSetTarget(c.module, c.triple);
        c.layout = LLVMCreateTargetDataLayout(c.machine);
        LLVMSetModuleDataLayout(c.module, c.layout);

        if (LLVMVerifyModule(c.module, LLVMReturnStatusAction, &message))
        {
            __set_error(error, error_size, "the IR is not valid: " + __take(message));
            return 1;
        }

        if (progress) progress(0, parts);

        // One object: optimizes and emits in this thread.
        if (parts == 1)
        {
            std::string e;
            if (!__optimize_and_emit(c.machine, c.module, optimize, object_path, e))
            {
                __set_error(error, error_size, e);
                return 1;
            }

            return 0;
        }

        // Parts: the module is split (the local symbols that are shared by the parts become hidden globals), every
        // part goes to a bitcode buffer; the buffers are compiled by the threads, each with its own context.
        std::vector<std::string> buffers;

        llvm::SplitModule(*llvm::unwrap(c.module), (unsigned)parts,
            [&](std::unique_ptr<llvm::Module> part) {
                std::string bits;
                llvm::raw_string_ostream os(bits);
                llvm::WriteBitcodeToFile(*part, os);
                os.flush();
                buffers.push_back(std::move(bits));
            });

        // The memory of the whole module is not needed any more.
        LLVMDisposeTargetData(c.layout);    c.layout = nullptr;
        LLVMDisposeModule(c.module);        c.module = nullptr;

        std::vector<std::string> errors(buffers.size());
        std::vector<std::thread> threads;
        std::string base = object_path;

        // Do not start more threads than the machine has cores.
        unsigned cores = std::thread::hardware_concurrency();
        if (cores == 0) cores = 4;

        std::atomic<size_t> next(0);
        std::mutex progress_mutex;
        int finished = 0;
        unsigned workers = std::min<size_t>(cores, buffers.size());

        for (unsigned w = 0; w < workers; w++)
        {
            threads.emplace_back([&] {
                for (;;)
                {
                    size_t k = next.fetch_add(1);
                    if (k >= buffers.size())
                        break;

                    errors[k] = __compile_part(buffers[k], optimize, base + "." + std::to_string(k));
                    std::string().swap(buffers[k]);

                    if (progress)
                    {
                        std::lock_guard<std::mutex> lock(progress_mutex);
                        progress(++finished, (int)errors.size());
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

        // The number of the objects that were made is told by the name list: base.0 ... base.(n-1).
        std::string list = base + ".list";
        FILE * f = std::fopen(list.c_str(), "wb");
        if (f == nullptr)
        {
            __set_error(error, error_size, "cannot write '" + list + "'");
            return 1;
        }

        std::fprintf(f, "%d\n", (int)buffers.size());
        std::fclose(f);

        return 0;
    }

    APRIL_JIT_EXPORT int april_jit_run(const char * object_path,
                    const april_jit_symbol_t * symbols, size_t symbol_count,
                    int argc, char ** argv, int * exit_code, char * error, size_t error_size)
    {
        __init_llvm();

        LLVMOrcLLJITBuilderRef builder = LLVMOrcCreateLLJITBuilder();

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

        for (const std::string & path : paths)
        {
            char * message = nullptr;
            LLVMMemoryBufferRef object = nullptr;

            if (LLVMCreateMemoryBufferWithContentsOfFile(path.c_str(), &object, &message))
            {
                __set_error(error, error_size, "cannot read '" + path + "': " + __take(message));
                LLVMOrcDisposeLLJIT(jit);
                return 1;
            }

            if (LLVMErrorRef e = LLVMOrcLLJITAddObjectFile(jit, dylib, object))
            {
                __set_error(error, error_size, "cannot load the program: " + __message_of(e));
                LLVMOrcDisposeLLJIT(jit);
                return 1;
            }
        }

        LLVMOrcExecutorAddress address = 0;
        if (LLVMErrorRef e = LLVMOrcLLJITLookup(jit, &address, "main"))
        {
            __set_error(error, error_size, "cannot link the program: " + __message_of(e));
            LLVMOrcDisposeLLJIT(jit);
            return 1;
        }

        typedef int (*main_t)(int, char **);
        *exit_code = ((main_t)(uintptr_t)address)(argc, argv);

        // The code of the program is not freed: the threads of the pool that the program made may still run it (the tasks that
        // are not waited for, the loops of the idle workers) while the process ends; freeing it made them fault. The caller
        // ends the process.
        return 0;
    }

}
