# Integers of any width: `UInt<Size>` and `Int<Size>`

They are in the namespace `System.Numerics` (`using System.Numerics;`), with `BigInteger`.

`UInt<Size>` is an unsigned integer and `Int<Size>` a signed one (the two's complement) of `Size` bits, for any `Size` from 1 to 65536. It is not
needed to be a power of 2 or a multiple of 8: `Int<24>`, `UInt<7>`, `UInt<100>`, `Int<512>`. The width is a generic param that is a constant (see
[const-generics.md](const-generics.md)): `struct UInt<Int32 Size> where Size >= 1 and Size <= 65536`, so a width out of the range is AP5336 and a generic
code that has a width of its own needs the same `where` (AP5337).

```cs
UInt<24> a = (UInt<24>)16777215;          // the highest value
UInt<24> b = a + (UInt<24>)1;             // 0: the arithmetic wraps, as it does for Int32
Int<10> c = (Int<10>)(-3);
Console.WriteLine(c >> 1);                // -2: the shift keeps the sign
Console.WriteLine(UInt<256>.MaxValue);    // 115792089237316195423570985008687907853269984665640564039457584007913129639935
Int<12> d = ((Int<24>)(-1000)).Resize<12>();   // a number of another width: sign extended, or the upper bits are lost
```

## The values

* `UInt<Size>` wraps modulo 2^Size. `Int<Size>` goes from -2^(Size-1) to 2^(Size-1) - 1, and wraps (the lowest value divided by -1 is the
  lowest value). `AddWithOverflow`, `SubtractWithOverflow` and `MultiplyWithOverflow` (static, `out Boolean overflow`) tell when the result is not
  the mathematical one.
* The operators are those of `Int128`: `+ - * / % ++ -- & | ^ ~ << >>`, the comparison, the unary minus; `/` and `%` of a signed number cut towards 0;
  `DivRem`. A shift that is as large as the width gives 0 (or -1 for the shift to the right of a number that is negative); a negative shift
  is a shift to the other side.
* `MinValue`, `MaxValue`, `Zero`, `One` (`NegativeOne` for `Int`), `Bits` (the width), `IsZero`, `IsNegative`, `Sign`, `Magnitude`.
* Bits: `LeadingZeroCount`, `TrailingZeroCount`, `PopCount`, `IsPowerOfTwo`, `GetBitLength`, `GetBit(k)`, `WithBit(k, value)`,
  `RotateLeft/RotateRight` (round the width). `Int<Size>.FromBits(UInt<Size>)` and `ToBits()` go between the two.
* Generic math: they implement the same interfaces as `Int128` (the operators, `IComparable`, `IEquatable`, `IMinMaxValue`), so
  `Add3<UInt<24>>(a, b, c)` works for `where T : IAdditionOperators<T, T, T>`.

## Conversions

The integers of the other types (Int8 to Int64, UInt8 to UInt64, and UInt128 for `UInt<Size>`) are converted **implicitly, when they fit the width**:

```cs
Int<360> a = 10, b = 20;      // a literal is assigned directly
UInt<8> u = 200;
Int<24> x = a24 + 3;          // 3 is converted: the operators take it
UInt<8> bad = 300;            // OverflowException: an implicit conversion loses nothing
```

A value that does not fit the width (a negative one for `UInt`, 128 for `Int<8>`) is an OverflowException, because the conversion has to be exact: it is made
when the code runs (the compiler does not calculate the constants). `UInt<8>.Truncate(300)` (44) and `Int<8>.Truncate(200)` (-56) give the number that has the lowest bits
(it wraps; a negative number is sign extended), and take an Int64 or a UInt64.

The other conversions are explicit: `(Int64)x`, `(Double)x`, `(UInt128)x` (the lowest bits, they lose the upper ones), `(UInt<24>)1.5e3` (from a `Double`: the fraction is cut, a number
that does not fit is OverflowException). `Resize<M>()` goes to another width.

## Text

`ToString()` is decimal, `ToString("X")` and `ToString("x")` hexadecimal and `ToString("B")` binary (the bits of the width: a negative `Int` is its
two's complement). `Parse(text)`, `TryParse(text, out value)` read decimal digits (spaces around, a sign for `Int`); `Parse(text, 16)` reads hexadecimal
digits (`0x` can start them). The number must fit the width.

## A result of another width: `WideMul`, `WideAdd`, `Concat`

Some operations give a number that is wider than their operands. They are extension methods that have a param of their own, and the width of the result is an
expression of it (see [const-generics.md](const-generics.md)):

```cs
UInt<48> p = a24.WideMul(b24);        // the full product of two UInt<24>: it does not wrap (Int<S> has it too)
UInt<25> s = a24.WideAdd(b24);        // the full sum, one bit more
UInt<32> c = high8.Concat(low24);     // the bits of the first are the upper ones: UInt<(A + B)>
```

`WideMul` is for the widths up to 32768, `WideAdd` up to 65535, and `Concat` for A + B up to 65536: the condition is on the method (`where S >= 1 and S <= 32768`), so
the result is always a width that exists, and a width that is too large is AP5336 where it is called. (A method of a type cannot have a condition on the
param of the type, that is why they are not members.)

## How it is made

`UInt<Size>` has one field, `UInt64 __limbs[(Size + 63) / 64]` (an inline array whose length is an expression of the param, see
[inline-arrays.md](inline-arrays.md)): `Int<8>` takes 8 bytes. The bits of the last limb that are over the width are always 0.
The algorithms (the sum, the product, Knuth's division, the shifts, the text) are in the class `BitIntHelper` that is not generic: one copy of the code
serves every width, and they work on `Span<UInt64>`. `Int<Size>` has a `UInt<Size>` and uses it for the arithmetic, the bit operations and the equality;
the comparison, the division, the shift to the right, the text and the conversions use the sign.

Tests: `test/unittest/core_lib/System/uint_bits.cs` and `int_bits.cs` compare the results of every operation with `BigInteger` for 12 to 14 widths
(1, 7, 8, 24, 63, 64, 65, 100, 128, 255, 256, 1000), `int_bits_more.cs` has the other functions.
