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
