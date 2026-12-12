# NInt, NUInt: the integers of the width of the machine

`System.NInt` and `System.NUInt` are an integer with a sign and one without, of the width of the pointer of the machine that runs the program: 32 bits
on a machine of 32 bits, 64 bits on one of 64 bits. A program is made once and runs as x86 or as x64, so the width is not known when the program is
compiled: it is known when it runs.

```csharp
NInt  a = 5;                 // an Int32 that fits converts by itself
NUInt u = (NUInt)7;
NInt  b = a * 3 - 1;
Int64 wide = b;              // NInt -> Int64 is implicit, Int64 -> NInt needs a cast
Console.WriteLine(NInt.Size);    // 4 or 8
```

They are declared like the other basic types, in `core_lib/System/+types.cs` (`[Internal] public partial struct NInt`); the compiler has no code for
their names. In the language `c` the words `nint` and `nuint` are their names (see `lang-c.md`).

## Conversions

As C# has them:

| From | To NInt | To NUInt |
|---|---|---|
| `Int8`, `Int16`, `Int32` | implicit | explicit |
| `UInt8`, `UInt16` | implicit | implicit |
| `UInt32` | explicit | implicit |
| `Int64`, `UInt64`, `Single`, `Double`, `Char` | explicit | explicit |
| `Ptr`, `Ptr<T>` | explicit | explicit |

`NInt` converts implicitly to `Int64`, `Single`, `Double`; `NUInt` to `UInt64`, `Single`, `Double`; the others are explicit (an explicit conversion of an
`Int64` to a `NInt` keeps the low bits on a machine of 32 bits, `checked` raises `OverflowException`).

### Checked

In `checked(...)` / `checked { }` the conversions to and from `NInt`, `NUInt` and the `+ - *` and the unary `-` raise `OverflowException` when the value does
not fit, with the width of the machine that runs the program: `checked((NInt)5000000000L)` raises on a machine of 32 bits and not on one of 64 bits,
`checked((NUInt)(-1))` and `checked((Int64)NUInt.MaxValue)` on 64 bits. The interpreter and the JIT do the same (the JIT checks the sign of the conversions
between `Int64`, `UInt64` and `NUInt` too). A constant that does not fit even the widest machine is an error when the program is made
(`checked((NUInt)(-1))`: the conversion overflows at compile time); a constant that fits the widest one and not the machine of 32 bits is checked when the
program runs.

### Constants

The width is not known when the program is made, so a value of the type is a constant only when it is the same on a machine of 32 bits and on one of 64 bits:
a `NInt` in the range of `Int32`, a `NUInt` in the range of `UInt32` (such a constant is an `Int32` or an `UInt32` of the compiler, converted to the type
where it is used). The expressions of them are calculated with the exact numbers, and the result is a constant when it is in that range:

```csharp
const NInt  A = 5;
const NInt  B = A * 2 + 1;              // 11
const NUInt C = (NUInt)A << 3;          // 40, the shifts with a count under 32
const NInt  D = ~A;                     // -6 (~ of a NUInt is not a constant: it has the bits of the width)
// `case A + 4:`, default values (`NInt x = 3 * 4`) and const locals are constants the same way
NInt big = A * 2000000000;              // not a constant: 10000000000 on 64 bits, a wrapped number on 32 bits, made when the program runs
```

`+ - * / %`, `& | ^`, `<< >> >>>` (the count is under 32, `>>>` of a negative `NInt` is made at run time), the unary `- + ~` and the casts are folded; `const NInt X =
5000000000;` is an error (it is not a constant of the type). `NInt.MaxValue` and `NInt.MinValue` are properties, not constants.

A constant is converted at once when it fits 32 bits (`NInt n = 5;`, `n == 39`).

### switch

The table of a `switch` holds `Int32` values, so a `switch` on a `NInt`, `NUInt`, `Int64` or `UInt64` is made as the `switch` of strings is: the value is
compared with each label (all the bits of it), and the index of the label that matched is the `switch` of the table. The labels can be wider than `Int32`
(`case 5000000000:`), a constant of a width that is not known (`case A + 4:`) is as it is anywhere else, and `goto case` and `goto default` work.

## The operators

`+ - * / %`, the bit operators, the shifts (the count is masked with the bits of the type: 31 or 63), `>>>`, the compares, `++ --`, `checked`, and the
interfaces of the generic math (`IBinaryInteger<NInt>`, `IMinMaxValue<NInt>`, `ISignedNumber<NInt>` ... for `NUInt` `IUnsignedNumber`): the members are
made by `tools/gen_numerics.py` (`arch_members`), from `sizeof` of the type instead of a width that is written in the text.

A `NInt` with an `Int64` is an `Int64`, with a `UInt32` it is an `Int64` (it must hold the value on a machine of 32 bits too); with the other integers
smaller than 32 bits and the `Int32` it is a `NInt`. A `NUInt` with a smaller integer is a `NUInt`, with an `UInt64` it is an `UInt64`. `NInt` and
`NUInt` do not mix (as C# does not mix them).

## sizeof

The size of the type is not a constant of the compiler: `sizeof(nint)`, `NativeMemory.SizeOf<NInt>()` and the size of a `Ptr` are an instruction that
reads the size of the machine. What is known when the program is compiled is a constant:

* in the language `c`, the `sizeof` of a type that a keyword names (`int`, `long`, `byte`, `short`, `char`, `bool`, `float`, `double` ...) is an Int32 that
  can be the value of a `const` and the length of an inline array (`const int n = sizeof(int); int buf[n];`);
* `NativeMemory.SizeOf<T>()` of a number type is folded where the expression is evaluated after the call is resolved (a `const` field, a `static const`).

The `sizeof` of other types (a name, a struct, a pointer, `nint`, `nuint`) is an `Int64` that is read when the program runs.

## In the xil and in the runtime

The xil types (`include/modules/core.h`, `modules/core/__xil.h`) are 4 bits wide where the commands keep them, so the list of them was reduced to fit:
`bool`, `char_` and `string` are gone (a Boolean is an `int8`: 0 or 1; the explicit conversion of a number to Boolean is `!= 0`; a Char is an `uint16`, the compiler tells it
from an `UInt16` by the vtype of the expression; a string is an `object`, the compiler tells it from an Object by the type of the place, `__is_object_target`;
a string constant is a push of the storage type `xil_storage_type_t::string`), and the two new ones are

| xil type | value | is |
|---|---|---|
| `arch_int` | 11 | `NInt` |
| `arch_uint` | 12 | `NUInt`, and `Ptr`, `Ptr<T>` (the address is the unsigned integer of the machine) |
| `object` | 13 | the references |

`vtype_t` has `arch_int_` and `arch_uint_` beside `ptr_`; a `Ptr` keeps its own vtype (the source language sees a pointer, the arithmetic of it is
made by the compiler), but the interpreter, the JIT and the FFI treat the three as the integer of the width of the pointer.

* Interpreter: the commands of `exec/commands.cpp` have `arch_int` and `arch_uint` in all the lists of the types (the locals, the arguments, the
  fields, the array elements, the conversions, the operators); the C++ types are `arch_int_t`, `arch_uint_t` (`include/common.h`).
* JIT (`modules/native/native.cpp`): they are `i64` (`i32` on a machine of 32 bits). A value that is a `ptr` of LLVM is given as the integer where the integer
  is taken (`__fit_to`), and the other way round.
* FFI: `NInt` and `NUInt` are `intptr_t` and `uintptr_t` (`rtlib/native_call.cpp`, `__kind_of`).
* The assemblies: an `.apl` made before this change has other numbers of xil types; make the assemblies again (`april cache clean`).
