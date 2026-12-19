#ifndef __VERIFY_H__
#define __VERIFY_H__

#include <common.h>
#include <algorithm.h>
#include <core.h>
#include <functional>
#include <map>
#include <os_platform.h>

namespace X_ROOT_NS::modules::verify {

    #ifdef APRIL_VERIFY_BUILD
        #define X_VERIFY_API    X_OS_DLL_EXPORT
    #else
        #define X_VERIFY_API    X_OS_DLL_IMPORT
    #endif

    ////////// ////////// ////////// ////////// //////////
    // The verifier of method bodies (the library april_verify: it knows the xils only, not the runtime).
    //
    // It checks the body of a method (the xils, the variables, the switch tables and the protected blocks) before the interpreter
    // makes commands of it, so that a body of a wrong format is refused with a message and does not crash the runtime:
    //
    //   - the structure: every xil is complete, the commands are known, a jump, a switch row and a block go to a xil of the method;
    //   - the evaluation stack: no xil takes a value that is not there, the paths that meet have the same depth (where it is known);
    //   - the variables: a local variable is assigned on every path before it is read (a pointer is not asked, it is unsafe code).
    //
    // APRIL_VERIFY = none | full  (the default is full).

    enum class verify_level_t { none, full };

    // The level of the verification (the environment APRIL_VERIFY).
    X_VERIFY_API verify_level_t verify_level();

    // The effect of a call (or of the copy of an object) on the stack, from the signature of the method that it calls: it takes `pops` values (the object, the arguments) and puts
    // `pushes`. false when it is not simple (a custom struct or a generic param is the return type, params / extends, a command, a dynamic method).
    // `expect` are the xil types that the values taken must have, from the top (0xFF: not known), `result` the type of the value that is put.
    typedef std::function<bool (const core::xil_base_t *, int & pops, int & pushes, std::vector<uint8_t> & expect, uint8_t & result)> verify_call_effect_t;

    // Looks at the refs that a xil holds (a method, a type, a field): an empty string when they are rows of their tables, else what is wrong.
    typedef std::function<std::string (const core::xil_base_t *)> verify_ref_check_t;

    // What the verifier knows about a body (for the tests and the tools).
    struct verify_stats_t
    {
        size_t xils             = 0;        // The xils of the body.
        size_t known_depth      = 0;        // The xils that the depth of the stack is known at.
        size_t locals           = 0;        // The local variables.
        std::map<std::string, size_t> unknown;      // The xils that make the depth unknown, by their kind (for the tools).
    };

    // The same for a body that was made already (the pieces of it).
    struct verify_body_t
    {
        std::vector<const core::xil_base_t *>       xils;
        std::vector<core::method_xil_block_t>       blocks;
        std::vector<std::vector<std::pair<int32_t, int32_t>>> tables;      // The rows of each switch table (value, step).
        std::vector<int32_t>                        table_defaults;         // The step of the default of each table.
        std::vector<core::local_variable_defination_t> variables;
        uint8_t                                     return_type = 0xFF;     // What `ret` must find at the top (0xFF: not known).
        verify_ref_check_t                          ref_check;              // May be empty.
        verify_call_effect_t                        call_effect;            // May be empty: a call makes the depth unknown then.
    };

    X_VERIFY_API std::string verify_method(const verify_body_t & body, verify_stats_t * stats = nullptr);

}

#endif
