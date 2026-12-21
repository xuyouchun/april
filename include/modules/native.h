
#ifndef __NATIVE_H__
#define __NATIVE_H__

#include <core.h>
#include <rt.h>

// The clang driver (build / run the executable); standard library only.
#include "../../modules/native/driver.h"

// The JIT back end (LLVM, a shared library that april loads when it is there).
#include "../../modules/native/jit_host.h"

// The native back end: generates LLVM IR (textual .ll) from the XIL of a program, which
// clang / llc turn into a native executable, linked with the native runtime support
// (modules/native/native_rt.cpp) and the runtime libraries.
//
// Milestone M1 supports a small subset (see docs/aot-llvm-feasibility.md): static
// methods, primitive and string values, locals and arguments, static calls and calls
// of the runtime library functions (Console, Math ...). Everything else is rejected
// with a clear error that names what is not supported yet.

namespace X_ROOT_NS::modules::native {

    namespace
    {
        using namespace core;
        using namespace rt;
    }

    ////////// ////////// ////////// ////////// //////////

    // Native back end error codes.
    X_ENUM(native_error_code_t)

        // The xil is not supported yet.
        unsupported_xil,

        // The type is not supported yet.
        unsupported_type,

        // The method is not supported yet.
        unsupported_method,

        // The program has no entry point.
        no_entry_point,

        // The runtime library function is not available to native programs.
        unsupported_libfunc,

        // Internal error: the evaluation stack is inconsistent.
        bad_stack,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    // Generates the LLVM IR of the program: the main assembly of the context
    // and everything reachable from its entry point.
    // Throws logic_error_t<native_error_code_t> for what is not supported yet.
    std::string generate_ir(rt_context_t & ctx);

    // The same, in one module, or in `buckets` modules when the text would be longer than `split_size` bytes: a definition is in the
    // module that the hash of its name tells (the same one in every build, with the same text when the definition is the same),
    // what a module uses from the others is declared in it.
    std::vector<std::string> generate_ir_parts(rt_context_t & ctx, size_t split_size, unsigned buckets);
    //
    // A unit is what the programs share: the definitions of some assemblies (System), made once and compiled in advance. Making one (`make`)
    // is generating every function and type of the assemblies and nothing of the main assembly: the result is what the unit defines, and
    // `defined` tells the names. A program that has one (`defined` is given) has no definition of these names: the modules declare them, and
    // the program calls the function that starts the unit (april.unit.init: the libfunc pointers, the static data and the static
    // constructors of the assemblies).
    struct unit_options_t
    {
        bool                            make = false;
        std::vector<std::string>        assemblies;     // make: the names of the assemblies of the unit
        std::vector<std::string>        defined;        // make: the output; use: the names that the unit defines
    };

    std::vector<std::string> generate_ir_parts(rt_context_t & ctx, size_t split_size, unsigned buckets, unit_options_t * unit);

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::native

#endif  // __NATIVE_H__
