#ifndef __LANG_LAYOUT_H__
#define __LANG_LAYOUT_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

// The language `layout` (lay): the structs and the unions of C, with bit fields, written as a member of a file (`using language layout;`):
//
//      union Value { Int32 i; Single f; Int64 l; }                     [StructLayout(LayoutKind.Explicit)] and [FieldOffset(0)]
//      struct Flags { UInt32 mode : 3; UInt32 : 4; UInt32 on : 1; }    [StructLayout(LayoutKind.Sequential)], the bits are properties that have [BitField]
//      packed struct Header { Byte kind; Int32 size; }                 Pack = 1 (`align(n)`: Pack = n)
//      struct Packet { Int32 kind; union { Int32 i; Single f; } v; }   a nested type; without a name its names are those of the struct
//
// The language makes the ast nodes of the struct (modules/lang_layout/layout_ast.cpp): it does not write C# text. The types, the attributes and the modifiers are
// the nodes that the public rules give. It is a package: the library april_lang_layout.

namespace X_ROOT_NS::modules::lang_layout {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class layout_lang_service_t;

    class layout_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        layout_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("layout_lang_t"))
    };

    // The full name of the language (the member of the package `modern`).
    extern const char_t * const layout_full_name;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_layout

#endif  // __LANG_LAYOUT_H__
