# Inline arrays: `Int32 buf[16]`

A field or a local variable can be declared with a length: `Type name[N]`. It has `N` items of the type **in the place of the
variable** (in the object that has the field, in the struct, in the frame of the method): there is no array object, no
allocation, and the items are copied with the struct that has them.

```csharp
struct Header
{
    public Int32 Id;
    public UInt8 Tag[16];          // 16 bytes in the struct
}

class Holder { public Int64 Values[4]; public String Names[2] = { "a", "b" }; }

Int32 buf[8];                      // a local variable: 8 Int32, zero when the statement runs
for (Int32 i = 0; i < buf.Length; i++)
    buf[i] = i * i;

Header h = new Header();
h.Tag[3] = 7;
Header g = h;                      // g has its own 16 bytes
g.Tag[3]++;                        // h.Tag[3] is 7 still
```

* The length is a constant integer (a literal, a `const`) from 1 to 1048576.
* The items can be of any type: numbers, structs (`pairs[1].X = 3`), references (`String`, classes: the collector finds them),
  structs that have references. Items of other inline arrays are not possible (the type has no name to write).
* `buf[i]` is a `ref` to the item (see ref-returns.md): it is read, assigned, changed (`buf[i] += 1`, `buf[i]++`), passed as a `ref`
  argument, kept in a `ref` local variable (`ref P r = ref pairs[1];`). An index that is not in `0 .. Length - 1` is an
  `OutOfRangeException`.
* The initial value is `= { 1, 2, 3 }`: the items that are not given are zero; more values than the length is an
  `OutOfRangeException` (when the variable is made). A local variable without one is zero too (the other local variables are not).
  The initial values of the fields of a struct are set by `new S()` (not by `default(S)`, nor by a field or an array item of the type that has no value).
* It is a struct that the compiler makes (nested in the type that has the variable, named `__ap_inline_<name>_<hash>`; in a generic type or a
  generic method it is a type of its own that has the params of the type and of the method: `T Slots[4]` is fine), so the value
  can be copied, passed and returned like any struct: `Box Make()` of a struct that has an inline array copies it. The members of
  it are:

| Member | |
|---|---|
| `this[Int32]` | the `ref` of the item |
| `Length` | the length (a constant) |
| `AsSpan()` | a `Span<T>` on the items (see span.md): the span does not keep anything alive |
| `GetEnumerator()` | `foreach (Int32 v in buf)`: the items, in order |
| `ToArray()`, `CopyTo(Span<T>)`, `Fill(T)`, `Clear()` | the same as those of the span |

## Size and name

`UInt8 buf[4]` is 4 bytes: nothing is added to it, and a field of it is aligned as its item, not by its size (`struct { UInt8 A[5]; Int32 N; }`
is 9 bytes). A type that has references is as large as a multiple of 8 (see below).

`buf.GetType()` is the type that the compiler made, and its name is that of the items and the length: `Int32[4]` (`Name`,
`FullName`, `Console.WriteLine(type)`); in a generic type it has the arguments, `Bag<Double>.Slots` is `Double[3]`.

## Layout

The struct has one field (the item) that is repeated `N` times: `mt_type_t.inline_length` in the assembly, and
`type_layout_t::set_inline_length` in the runtime make its size `N * size of the item`, aligned as the item. A type that has
references is as large as a multiple of 8 bytes (the references of the items of an array of it are all aligned: the collector
reads the memory as words). The three back ends (interpreter, JIT, native) use the layout of the runtime, so they need nothing
more.

## Limits

* The length must be known when the declaration is walked: a `const` that is declared later in another type may not be.
* `buf[i]` is made inline by the compiler (a check of the index, and `address + i * size`, no call): in the interpreter it takes about
  twice the time of an array item (an array item is one fused instruction); the JIT is as fast as an array.
* A `Span<T>` over an inline array of a local variable lives as long as the method; over a field, as long as the object (the span
  does not keep it alive).

## Errors

| Code | |
|---|---|
| AP5328 | the length is not a constant integer from 1 to 1048576 |
