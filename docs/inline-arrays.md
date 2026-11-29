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

## Passing it to a function

The type of an inline array has no name that can be written in a parameter (`Int32 a[4]` is not a parameter), so a function that takes
the items takes a **`Span<T>`** or a **`ReadOnlySpan<T>`**, and the variable is passed as it is:

```csharp
static Int32 Sum(Span<Int32> s) { ... }
static Void Fill(Span<Int32> s, Int32 v) { ... }

Int32 buf[4] = { 1, 2, 3, 4 };
Sum(buf);                      // the same as Sum(buf.AsSpan())
Fill(h.Values, 2);             // a field of an object; hd.Tag of a struct; grid[1] a row of Int32 grid[2][3]
Span<Int32> sp = buf;          // a variable of the type Span<Int32>, too
```

* The conversion takes the array **by ref**: the span is on the items of the variable, so `Fill` changes `buf` (a copy of it would not).
  The span does not keep the variable alive (see the limits below): do not keep it after the method (or the object) is gone.
* A row of an array of more dimensions (`grid[1]`) is an inline array, it converts as well; `AsFlatSpan()` is the span of all the items.
* The member of a value that a call returns (`Sum(Make().Data)`) is held in a temporary of the method, it lives while the method runs.
* An overload of the exact type is the one that is called (`Over(Span<Int32>)` and `Over(Int32[])`: an inline array is not an array).
* To pass the items **by value as a named type** (a copy of them, `ref`, `in`, a returned value, a generic argument `List<..>`), wrap them
  in a struct: `struct Vec4 { public Int32 V[4]; }` is a type that has a name, it is copied, passed and returned as any struct.

## Size and name

`UInt8 buf[4]` is 4 bytes: nothing is added to it, and a field of it is aligned as its item, not by its size (`struct { UInt8 A[5]; Int32 N; }`
is 9 bytes). A type that has references is as large as a multiple of 8 (see below).

`buf.GetType()` is the type that the compiler made, and its name is that of the items and the length: `Int32[4]` (`Name`,
`FullName`, `Console.WriteLine(type)`); in a generic type it has the arguments, `Bag<Double>.Slots` is `Double[3]`.

## More than one dimension: `Int32 m[4][8]`

`Int32 m[4][8]` is 4 rows of 8 items, as in C: `m[i][j]` is the item `j` of the row `i`, and the memory is one block (`4 * 8 * 4`
bytes, no more), row after row. It can be a field or a local variable, and any number of dimensions is possible
(`Int32 b[2][3][4]`).

The compiler makes one struct for each dimension: the one of the last has the items, the one of the dimension before it has
that struct as its item, and so on. So the layout, the three back ends, the generic types and the checks of the index are those
of a single dimension, and `m[i]` is a `ref` to the row (`ref Int32 r = ref m[3][7];` and `m[1].AsSpan()` change the memory of
`m`, not a copy). The members of a single dimension (`Length`, `AsSpan()`, `Fill`, `Clear`, `CopyTo`, `foreach`) are those of
the rows. The array has some more:

| Member | |
|---|---|
| `Rank`, `TotalLength`, `GetLength(d)` | the number of dimensions, of all the items, the length of the dimension `d` |
| `AsFlatSpan()` / `ToFlatArray()` | all the items, one after the other (row after row) |
| `ToArray()` | an array of arrays, `Int32[][]` (the rows are copies) |

An initializer has the braces of each dimension but the last; what is not given is zero, a row may be left empty:

```
Int32 n[2][3] = { {1, 2, 3}, {4} };    // 1 2 3 / 4 0 0
Int32 p[3][2] = { {1}, {}, {5, 6} };   // 1 0 / 0 0 / 5 6
```

An array of arrays (`Int32[][]`, the rows) and an array of the items (`Int32[]`, one after the other: it is the memory of the
array) are converted to it as well: `Int32 r[2][2] = rows;`. The initializer is made flat by the compiler (the items in the order
of the memory, the missing ones between the others are `default(T)`), so a flat list of the items (`{ 1, 2, 3, 4 }`) or more
items than a dimension holds is the error AP5330.

The name of the type has the lengths in the order of the declaration: `Int32[4][8]`; its row is `Int32[8]`. The limit of 1048576
is that of the items in all of the dimensions.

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
| AP5328 | the length is not a constant integer from 1 to 1048576 (all the dimensions together) |
| AP5330 | the initializer of a multi-dimensional array has not its shape |
