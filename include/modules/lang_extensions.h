#ifndef __LANG_EXTENSIONS_H__
#define __LANG_EXTENSIONS_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

// The language `extensions` (ext): the extension blocks of C# 14, written as a member of a static class (`using language extensions;`, or `using language modern;`,
// the package that has the languages for the forms that the newer C# has):
//
//      public static class E {
//          extension(String s) { public Boolean IsEmpty() => s.Length == 0; public Int32 Len => s.Length; }
//          extension<T>(List<T> list) where T : struct { public T First() => list[0]; }
//      }
//
// The language makes the members that the compiler already knows: a method of the block is the static method of the class that has the receiver as its first
// parameter (`this String s`: an extension method), a property that has only a getter is the method get_Name(this ...) that `x.Name` calls when the type of `x`
// has no member Name. The generic parameters of the block are those of each member. The nodes are made by the builder of the language (modules/lang_extensions/
// ext_ast.cpp), not text of C#. It is a package: the library april_lang_extensions.

namespace X_ROOT_NS::modules::lang_extensions {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class extensions_lang_service_t;

    class extensions_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        extensions_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("extensions_lang_t"))
    };

    // The full name of the language (the member of the package `modern`).
    extern const char_t * const extensions_full_name;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_extensions

#endif  // __LANG_EXTENSIONS_H__
