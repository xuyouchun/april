#ifndef __EXEC_VERIFIER_H__
#define __EXEC_VERIFIER_H__

#include <exec.h>
#include <verify.h>

namespace X_ROOT_NS::modules::exec {

    ////////// ////////// ////////// ////////// //////////
    // The part of the verifier that knows the runtime: the effect of a call from the signature of the method, the checks of the refs of a xil.
    // The verifier itself (modules/verify, include/modules/verify.h) does not.

    using namespace verify;

    // The same for the body of a generic method, or of a method of a generic type (the types are not resolved: the counts are read from the metadata).
    X_EXEC_API verify_call_effect_t make_generic_call_effect(analyzer_env_t & env, assembly_analyzer_t & analyzer);

    // The same for a generic method, or a method of a generic type (read from the metadata: not known for a generic param).
    X_EXEC_API uint8_t verify_generic_return_type(analyzer_env_t & env, assembly_analyzer_t & analyzer, rt_method_base_t * method);

    X_EXEC_API verify_ref_check_t make_ref_check(assembly_analyzer_t & analyzer);

    // Verifies the instances of the generic types of an assembly against the constraints of their templates (the count of the arguments is checked by
    // the loader): class / struct, base types and interfaces. Returns what is wrong, one text for each.
    X_EXEC_API std::vector<std::string> verify_generic_instances(analyzer_env_t & env, rt_assembly_t * assembly);

    // The xil type that a method returns (0xFF: not known, a struct, a generic param, nothing).
    X_EXEC_API uint8_t verify_return_type(analyzer_env_t & env, rt_method_base_t * method);

    // The effect of the calls, as the analyzer of a method sees the methods that it calls.
    X_EXEC_API verify_call_effect_t make_call_effect(analyzer_env_t & env, assembly_analyzer_t & analyzer);

    // Verifies a body that is bytes. Returns an empty string when it is right, else what is wrong (with the index of the xil).
    X_EXEC_API std::string verify_method_body(const byte_t * bytes, size_t length, memory_t * memory, verify_stats_t * stats = nullptr,
                                               const verify_call_effect_t & call_effect = nullptr, uint8_t return_type = 0xFF,
                                               const verify_ref_check_t & ref_check = nullptr);

}

#endif
