# Inline arrays: `Int32 buf[16]`, `Int32[16]`

A field, a local variable or a param can be declared with a length: `Type name[N]`, or `Type[N] name` (the same). It has `N` items of the type **in the place of the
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

* The length is a constant integer (a literal, a `const`) from 0 to 1048576: `Int32 a[0]` has no size (a field of it is not in the object, an array of
  them has no memory, `Length` is 0, every index is an `OutOfRangeException`). `InlineArray<T, Int32 N>` is `where N >= 0 and N <= 1048576`.
* The items can be of any type: numbers, structs (`pairs[1].X = 3`), references (`String`, classes: the collector finds them),
  structs that have references, other inline arrays (`Int32[4][8]`, see below).
* `buf[i]` is a `ref` to the item (see ref-returns.md): it is read, assigned, changed (`buf[i] += 1`, `buf[i]++`), passed as a `ref`
  argument, kept in a `ref` local variable (`ref P r = ref pairs[1];`). An index that is not in `0 .. Length - 1` is an
  `OutOfRangeException`.
* The length can be left out of a local variable that has an initializer: `Int32 buf[] = { 1, 2, 3 };` is `Int32 buf[3]` (the count of the items; without an
  initializer it is the error "length of array is missing"). Fields need the length.
* A value of `Int32[4]` is an `IEnumerable<Int32>`, so `from x in buf where ... select x` and `buf.Where(...)` work. The operations that are done at once
  (`Count`, `Any`, `All`, `Sum`, `Average`, `Min`, `Max` of the numbers, `First`, `FirstOrDefault`, `Last`, `Contains`, `Aggregate`, `ToList`; core_lib/System/Linq/Enumerable.InlineArray.cs)
  are methods of `this ref InlineArray<T, N>`: they read the items where they are, nothing is copied or allocated. The operations that are done later
  (`Where`, `Select`, `OrderBy`...) read a boxed copy of the items: the array is in the frame of the method, a query that is kept would point to a place that is gone.
* An extension method can take a struct by reference: `static Int32 Twice(this ref P p)`; `p.Twice()` of a variable passes it by `ref` (the methods that take a
  reference are tried before the ones that take a copy).
* The initial value is `= { 1, 2, 3 }`: the items that are not given are zero; more values than the length is an
  `OutOfRangeException` (when the variable is made). A local variable without one is zero too (the other local variables are not).
  The initial values of the fields of a struct are set by `new S()` (not by `default(S)`, nor by a field or an array item of the type that has no value).
* It is a struct that the compiler makes (see "The type" below), so the value can be copied, passed and returned like any struct:
  `Box Make()` of a struct that has an inline array copies it. The members of it are:

| Member | |
|---|---|
| `this[Int32]` | the `ref` of the item |
| `Length` | the length (a constant) |
| `AsSpan()` | a `Span<T>` on the items (see span.md): the span does not keep anything alive |
| `GetEnumerator()` | `foreach (Int32 v in buf)`: the items, in order |
| `ToArray()`, `CopyTo(Span<T>)`, `Fill(T)`, `Clear()` | the same as those of the span |

## The type: `Int32[4]`

`Int32[4]` is a type that has a name, it can be written wherever a type can: a variable, a field, a param, a result, a generic argument
(`List<Int32[4]>`), `typeof(Int32[4])`, `default(Int32[4])`, a cast, a `typedef`. A variable is declared by the type or by its name, they
are the same:

```csharp
Int32[4] a;                    // = Int32 a[4];
Int32 b[4] = { 1, 2, 3, 4 };
a = b;                         // the same type: it is copied
static Int32[3] Make(Int32 x)  // a result
static Int32 Sum(Int32[4] v)   // a param: the items are copied; Int32 v[4] is the same
typedef Vec4 = Int32[4];       // a typedef is as it is for any type
List<Int32[4]> list;
Int32[4] two[2];               // = Int32[2][4] (the brackets of the name are the outermost ones, as in C)
```

* **The type is the same wherever it is written**, and two lengths are two types: `Int32[4]` and `Int32[6]` have no conversion between them
  (`Int32[4] a = b6;` is an error). `Int32[4]` is not `Int32[]`: the array of the heap is `new Int32[4]` (and `default(Int32[4])` is the inline array).
  A conversion from `Int32[]` (the items given one after the other) is there, and to `Span<Int32>` / `ReadOnlySpan<Int32>` (see below).
* The inline arrays derive from **`System.InlineArray`** (that is a `Struct`, so a `ValueType`): `o is InlineArray`, a `Object` that has one in it.
  (`struct_value is InlineArray` of a variable of the struct type crashes the compiler's code like `struct_value is AnyBaseClass`: box it first, `Object o = v;`.)
* Brackets that follow each other are one type, written as in C: `Int32[4][8]` is 4 rows of 8 items, the same type as `Int32 m[4][8]`. A type
  that has them is an item: `typedef Row = Int32[8]; Row[4]` is `Int32[4][8]` too. The brackets of an array (`Int32[]`) are another kind of
  brackets: `Int32[4][]` is an array that has `Int32[4]` as its items (`typedef V4 = Int32[4]; Int32[4][] rows = new V4[2];`).
* A param can be declared as `Int32 v[4]` or `Int32[4] v`; the value is passed **by value** (a copy: 16 bytes), as any struct. `ref Int32[4] v`
  and `in` work as for any struct.
* The length is a constant that is known when the type is written (see Limits); the item type can be a generic param: `T[3]` of
  `class Bag<T>` is `Int32[3]` when T is `Int32`, the same type as the one that is written in the program.

### How the compiler makes it

`Int32[4]` is `System.InlineArray<Int32, 4>` (the struct `InlineArray<T, Int32 N>` is written once in core_lib/System/InlineArray.cs, see
const-generics.md): the 4 is the argument of a param that is a constant, a type of its own (`const_value_type_t`, one for each value), so the identity
of the type is that of a generic type, its template and its arguments, as it is for `Tuple<Int32, Int32>`: the same type in all the assemblies, made
by the runtime when the program runs, no struct is made by the compiler. `Int32[4][8]` is `InlineArray<InlineArray<Int32, 8>, 4>`, and you can write
`InlineArray<Int32, 4>` as well.

* The mapping of the generic params of an instance (`generic_param_manager_t`) gives the constant for the name `N`, as it gives the types for the
  other params. The code of the struct reads it as `N` (one instruction, `push type_value`): the interpreter makes it a constant of the instance, the
  JIT and the native back end an immediate. `Ptr.RankOf<T>()`, `Ptr.TotalOf<T>()` and `Ptr.DimensionOf<T>(k)` are the same for the dimensions of a
  type; they are made for the code of the library, not to be called.
* The runtime repeats the only field `N` times (the template says which param: `general_type_t::inline_length` is its position).
* The conversions from arrays (`Int32[]`, `E[][]` to `Int32[2][3]`) are made by the compiler where the type is known: a zero value, and the items are
  copied by `ApAssign<E>` / `ApAssignRows<E>` of the struct.
* The members of more than one dimension that need the type of the items of the last dimension take it as an argument: `m.AsFlatSpan<Int32>()`,
  `m.ToFlatArray<Int32>()`; `m.ToArray()` is an array of the rows (`Int32[3][]`), not an array of arrays.

## Passing it to a function

An inline array is passed **by value** as any struct (see above). A function that works on the items of a variable of the caller, or of any length,
takes a **`Span<T>`** or a **`ReadOnlySpan<T>`**, and the variable is passed as it is:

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
* A row of an array of more dimensions (`grid[1]`) is an inline array, it converts as well; `AsFlatSpan<Int32>()` is the span of all the items.
* The member of a value that a call returns (`Sum(Make().Data)`) is held in a temporary of the method, it lives while the method runs.
* An overload of the exact type is the one that is called (`Over(Span<Int32>)` and `Over(Int32[])`: an inline array is not an array).
* To pass the items by value, as a named type (a copy of them, a returned value, a generic argument `List<..>`), use the type: `Int32[4]`.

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
| `AsFlatSpan<E>()` / `ToFlatArray<E>()` | all the items, one after the other (row after row); E is the type of the items of the last dimension |
| `ToArray()` | an array of the rows, `Int32[3][]` for `Int32[2][3]` (the rows are copies) |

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
* The struct of a list of lengths is made by the assembly that writes it first (the same name in two assemblies is two types): an assembly
  that has `Int32[4]` in its public API gives the others a type that is not the `Int32[4]` that they write themselves. Take a `Span<Int32>` there.
* `buf[i]` is made inline by the compiler (a check of the index, and `address + i * size`, no call): in the interpreter it takes about
  twice the time of an array item (an array item is one fused instruction); the JIT is as fast as an array.
* A `Span<T>` over an inline array of a local variable lives as long as the method; over a field, as long as the object (the span
  does not keep it alive).

## Errors

| Code | |
|---|---|
| AP5328 | the length is not a constant integer from 0 to 1048576 (all the dimensions together) |
| AP5330 | the initializer of a multi-dimensional array has not its shape |
