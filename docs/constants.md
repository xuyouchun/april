# Constant expressions

An expression of constants is folded when the program is compiled (`expression_t::execute`, `modules/core/expression_executor.cpp`). It is a
constant where one is needed: `const` fields and locals, `case` labels, default values of params, lengths of arrays and of inline arrays, values of
enum items.

## What is folded

| | |
|---|---|
| Arithmetic | `+ - * / %` of numbers, the unary `+ - ~ !` |
| Bits | `& | ^` of integers and of booleans (not short circuit), `<< >> >>>` of every integer type |
| Compare | `< <= > >= == !=` of numbers, of chars (`'a' < 'b'`), `== !=` of strings and of booleans |
| Logic | `&& || !`, `? :` |
| Strings | `+` of strings with strings, chars, booleans, numbers and null; a number is written as `ToString` writes it (`"a" + 1.5` is `a1.5`, `"a" + 1e-5` is `a1E-05`, `"a" + true` is `aTrue`) |
| Casts | between numbers, chars and enums; `checked(...)`, `unchecked(...)`; `(Int32)5000000000L` wraps when unchecked |
| Names | `const` fields and locals, enum items, `Math.PI`, `NativeMemory.SizeOf<T>()` of the numbers |
| Limits | `MinValue`, `MaxValue` of every integer, `Single` and `Double` type, and `Epsilon` of `Single` and `Double` (they are properties of the library: the interfaces of the generic math ask for them, the compiler knows their values) |
| `NInt`, `NUInt` | see [arch-integers.md](arch-integers.md) |

The count of a shift is masked with the bits of the left operand (31 for `Int32` and `UInt32`, 63 for `Int64` and `UInt64`), as the instructions do:
`1 << 33` is 2. The type of the result is the type of the left operand, at least `Int32`.

## What is not

- A division or a remainder of integers by zero, and the minimum of `Int32` or `Int64` divided by -1: they raise an exception when the program runs
  (`const Int32 X = 10 / 0;` is the error "must be a constant").
- `NaN` and the infinities of `Single` and `Double`.
- Calls of methods other than `SizeOf<T>()`, properties other than the limits above, `.Length` of a string.
