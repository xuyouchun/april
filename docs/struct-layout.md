# Struct layout: `[StructLayout]` and `[FieldOffset]`

A struct without an attribute has the layout that the runtime gives it: the fields are arranged by their sizes (not in the order of the declaration),
each one is aligned to its size. That layout is right for the programs of April, but it is not the layout of a C struct. A struct that is read
by `Ptr<T>`, passed to a library of C, or written by the C++ code of the compiler (the trees of the languages that are written in April) needs the
layout that a compiler of C gives it.

```csharp
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]                   // A at 0, B at 4, size 8
struct Pair { public Int8 A; public Int32 B; }

[StructLayout(LayoutKind.Sequential, Pack = 1)]         // A at 0, B at 1, size 5
struct Packed { public Int8 A; public Int32 B; }

[StructLayout(LayoutKind.Explicit, Size = 16)]          // a union
struct Union
{
    [FieldOffset(0)] public Int64 L;
    [FieldOffset(0)] public Int32 I;
    [FieldOffset(8)] public Int8 Tag;
}
```

## Rules

| | |
|---|---|
| `LayoutKind.Auto` (the default) | the runtime arranges the fields |
| `LayoutKind.Sequential` | the order of the declaration; each field is aligned as its type is, at most `Pack` bytes; the size is a multiple of the greatest alignment |
| `LayoutKind.Explicit` | every field has `[FieldOffset(n)]` (n >= 0); the fields may overlap; the size is the end of the last field, or `Size` when it is greater, rounded up to the greatest alignment |
| `Pack` | 0 (the default, 8), 1, 2, 4, 8 or 16: the greatest alignment of a field |
| `Size` | the least size of the struct (>= 0) |

The alignment of a field: a number is aligned as its size (at most 8), an inline array (`Int16 buf[3]`) as its item, a struct that has a layout
as the greatest alignment of its fields, another struct (that has no layout) as the greatest alignment of its own fields too (`struct { Int32 A; Int32 B; }`
is aligned to 4, not to its size 8, so `struct { Int8 T; In I; }` is 12 bytes). The size of a struct that the runtime arranges is rounded up to its
alignment (`struct { UInt8 A[5]; Int16 N; }` is 8 bytes, not 7), so the items of an array of it are all aligned.

## Limits

* The fields have no references: numbers, `Boolean`, `Char`, enums, `Ptr`, `Ptr<T>`, inline arrays and structs of them. A `String`, a class, or a struct that
  holds one is an error (the memory of the struct is read as it is, the collector does not scan it).
* A generic struct has no layout.
* The checks are made when the type is loaded by the runtime (`modules/rt/struct_layout.cpp`), not by the compiler: the error is an assembly
  error with the name of the type.
* The offsets are the same in the interpreter, the JIT and the native programs: they are computed by the runtime
  (`rt_general_type_t::on_caculate_layout`), the three back ends read them.

## Code

* Library: `core_lib/System/Runtime/InteropServices/StructLayout.cs`.
* Runtime: `modules/rt/struct_layout.cpp` (`rt_arrange_struct_layout`, called by `rt_general_type_t::on_caculate_layout`).
* Compiler: `attribute_ast_node_t::on_commit` makes a named argument of `Pack = 1` after an argument that is `A.B` (it was read as an assignment, and its
  node walked the name `Pack` as a variable).
* Tests: `test/unittest/struct_layout/` (offsets are read with `Marshal` from the memory that `Ptr<T>.Value` wrote).

## Bit fields: `[BitField]` and the language `layout`

`[BitField(storage, shift, width)]` on an automatic property (`{ get; set; }`) makes it `width` bits of the field `storage` (a field of the same struct, any integer type), from the bit `shift`. The compiler writes the accessors (`property_ast_node_t::__generate_bit_field`, ast.cpp; error AP2117 for a wrong use): the value is `(T)((((Int64)((UInt64)field >> shift) & mask) ^ sign) - sign)` (`sign` only for a signed type), and the field is `(S)(field & ~(mask << shift) | ((UInt64)value & mask) << shift)`. A bit field is a property: no `ref`, no address. The program (or the language) says where the bits are; the declaration order of the fields is kept, so a struct that has bit fields has the layout of C.

The language `layout` (`modules/lang_layout`, the package `april_lang_layout.dll` in bin/languages; documents `core_lib/System/Compiler/Languages/doc/Layout.en.md` and `.zh.md`; tests `test/unittest/layout`, `test_layout.py`) writes `union`, `struct`, `packed`, `align(n)`, `T name : bits;`, nested and anonymous unions. It makes the ast nodes of the struct (`layout_ast.cpp`: the attribute [StructLayout], the fields, the units `__bitsN`, the properties that have [BitField]; the grammar is `text.src`). The bits are packed as MSVC does (fields of the same size go on in one unit; another size, no room, or `: 0` begin a unit). Its words `union`, `packed` and `align` are contextual; a file says `using language csharp; using language layout;`.

## Checks of the compiler (AP2118 - AP2122)

The mistakes that the runtime tells when a struct is loaded are told when the code is compiled too (`type_ast_node_t::__check_struct_layout`, ast.cpp): a field that has references (a class, an interface, a string, an array: AP2118), a field of a struct that has the layout Explicit without `[FieldOffset]` (AP2119), `[FieldOffset]` on a static field or in a struct that is not Explicit (AP2120), a `Pack` that is not 0, 1, 2, 4, 8 or 16, a negative `Size` or offset, a kind that is not Auto, Sequential or Explicit (AP2121), and a generic type that has `[StructLayout]` (AP2122). A struct that has a field of another struct that has references is still told by the runtime. Tests: `test/unittest/errors/layout_*.cs`.

The layout is checked against a compiler of C: `test/unittest/ffi/ffi_layout.cs` gives structs of the language `layout` (bit fields, a union, an anonymous union, an array) to the functions of `ffi_helper.c`, which are compiled with clang, by `Ptr<T>`: the sizes are the ones of `sizeof`, and each side reads what the other wrote. (Structs by value are not given to C yet, see ffi.md.) The rules of the bits are those of MSVC by default. `using language layout(abi: gcc);` gives the rules of GCC for a struct: the bits of a run of bit fields follow each other whatever the types are, a field does not cross a boundary of its own type, `: 0` goes to the next boundary of its type, and the storage is units of the biggest type of the run (`test/unittest/layout/gcc_bits.cs`; the sizes were compared with clang `-mno-ms-bitfields`). A run is taken as if it began at a boundary of its unit, so a bit field after a smaller ordinary field is not exact. A union is the same in both.

`pad n;` and `next Type;` are words for `Type : n;` without a name and for `Type : 0;` (contextual words in a member, test `layout/pad_next.cs`). The IDE paints the words of the language (`union`, `packed`, `pad`, ...) as keywords from the answer of the compiler (`kind: keywords` of APRIL_SYMBOLS), only where the grammar takes them. A block `<%layout ... %>` and a type declared in a method body are not possible: the grammar of cs has no local types.
