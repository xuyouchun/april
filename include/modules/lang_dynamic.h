#ifndef __LANG_DYNAMIC_H__
#define __LANG_DYNAMIC_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

// The language `dynamic` (dyn): the type `dynamic` of C# (`using language dynamic;`, or `using language modern;`, the package that has the languages for the forms
// that the newer C# has):
//
//      dynamic d = new ExpandoObject();
//      d.Name = "x";                       // d.Members["Name"] = "x"
//      Int32 n = d.Count;                  // n = d.Count converted to Int32 at run time
//      d.Add(1, 2);                        // d.Invoke("Add", 1, 2)
//
// `dynamic` is the type System.Dynamic, a struct that holds an object. The language makes the name of that type; the members, the calls, the operators and the
// conversions are those of the struct (core_lib/System/Dynamic.cs, core_lib/System/Runtime/Dynamic) and of the compiler (compile/ast_utils.cpp: a member that a value of Dynamic has not is read as
// GetMember("Name"), written as Members["Name"], called as Invoke("Name", ...); core/core.cpp: Dynamic is converted to any type). It is a package: the library
// april_lang_dynamic.

namespace X_ROOT_NS::modules::lang_dynamic {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class dynamic_lang_service_t;

    class dynamic_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        dynamic_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("dynamic_lang_t"))
    };

    // The full name of the language (the member of the package `modern`).
    extern const char_t * const dynamic_full_name;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dynamic

#endif  // __LANG_DYNAMIC_H__
