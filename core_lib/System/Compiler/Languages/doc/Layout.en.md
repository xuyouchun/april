# The language layout {#summary}

`layout` declares the structs and the unions of C, with bit fields, where a type is declared: `union Value { Int32 i; Single f; }`, `struct Flags { UInt32 mode : 3; }`. It is the way to write the memory of a C structure (a header of a file, a record of a dynamic library) in April.

Names: `layout` (the name), `lay` (the alias), `System.Compiler.Languages.Layout` (the full name). The language is built in: a file says `using language csharp; using language layout;` at its head (the language of the file comes first), and needs nothing else. Read this document with `april lang document layout`.

## Quick start {#quickstart}

```text
import System;

using System;
using language csharp; using language layout;

union Value { Int32 i; Single f; Int64 l; }

struct Flags { UInt32 ready : 1; UInt32 mode : 3; UInt32 : 4; UInt32 count : 8; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Flags f = new Flags();
        f.mode = 5;
        Console.WriteLine(f.mode);              // 5
    }
}
```

## The declarations {#declarations}

```text
[attributes] [public | internal | ...] [packed | align(n)] struct Name { members }
[attributes] [public | internal | ...] [packed | align(n)] union  Name { members }
```

- A **struct** has its fields in the order of the declaration, each one aligned as a compiler of C does (`[StructLayout(LayoutKind.Sequential)]`). `packed` is `Pack = 1`, `align(n)` is `Pack = n` (1, 2, 4, 8 or 16).
- A **union** has all its fields at the offset 0 (`[StructLayout(LayoutKind.Explicit)]`, `[FieldOffset(0)]`); its size is the one of the greatest field.
- A declaration is an item of a file, of a namespace, or a member of a class. The result is a struct of April, the same as one that is written with the attributes of `System.Runtime.InteropServices` (`docs/struct-layout.md`): it can be given to a function of C, or read with `Ptr<T>`.
- The fields have numbers, enums, `Ptr`, inline arrays and the structs of this kind: a struct that has a layout has no references (AP2118).
- The types of the fields are the type names of C# (`Int32`, `System.UInt8`, `Ptr<Int32>`, `Int32[4]`).

## The members {#members}

| member | meaning |
|---|---|
| `Int32 a;` | a field |
| `Byte tag[4];` | a field that is an array of 4 items (an inline array) |
| `UInt32 mode : 3;` | a bit field of 3 bits |
| `UInt32 : 4;` | a padding of 4 bits (it has no name) |
| `Int32 : 0;` | the end of the unit of bits: the next bit field begins a new one |
| `pad 4;` | the same as `UInt32 : 4;`: 4 bits that are not used (the type is the one of the bit field before it) |
| `next Int32;` | the same as `Int32 : 0;`: the end of the unit of bits, written with a word |
| `union { ... } name;` `struct { ... } name;` | a nested type, and a field of it |
| `union { ... };` `struct { ... };` | an anonymous one: its names are the names of the struct that has it (they are properties that go to a field `__anonymousN`; an array is reached through that field) |

## The bit fields {#bits}

The bits of the fields of the same size follow each other, the lowest bits first, in a *unit* (`UInt8`, `UInt16`, `UInt32` or `UInt64`): as a compiler of C for Windows does. A field that has another size, a field that does not fit, and `: 0` begin a new unit. A field of a union is at the bit 0 of a unit of its own. The type of a bit field is an integer (or `Boolean`); a signed type reads its bits with their sign (`Int32 a : 3` is from -4 to 3), and a value that is wider than the bits is cut. With `using language layout(abi: gcc);` the rules of GCC are used for a struct instead: the bits of consecutive bit fields follow each other whatever their types are, a field does not cross a boundary of its own type, `: 0` goes to the next boundary of its type, and the storage is made of units of the biggest type of the run (a run is taken as if it began at a boundary of its unit).

A bit field is a property that the compiler makes (`[BitField("unit", shift, width)]`, see `System.Runtime.InteropServices.BitFieldAttribute`): it can be assigned and used with `+=` or `++`, but it cannot be passed as `ref` or `out`, and it has no address.

## The mistakes {#errors}

A bit field of a type that is not an integer, or that has more bits than its type, is AP2117, told at the property.
