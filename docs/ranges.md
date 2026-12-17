# The language `ranges` (`rng`)

`using language ranges;` (or `rng`, `System.Compiler.Languages.Ranges`, or the package `modern`) adds the index counted from the end and the range
of the items to cs. It is a C++ language (`modules/lang_ranges`, the package `april_lang_ranges`), in the order of the file before `csharp`:

```
using language ranges;
using language csharp;
```

## The syntax

| form | what it is |
|------|------------|
| `^1`, `^k`, `^(n - 1)` | an `Index` counted from the end: `RangeHelper.FromEnd(1)` |
| `1..3`, `1..`, `..3`, `..`, `^3..^1`, `1..^1` | a `Range`: `RangeHelper.Of(start, startFromEnd, end, endFromEnd)` |

`^1` is an operand, so it is a value too: `Index last = ^1;`. The dots are an argument of an index or of a call (`a[1..3]`, `a(1..3)` in vb), or a value in brackets:
`Range middle = (1..3);`. A bare `1..3` is not a range: the dots are one token of the languages ranges, lm and collections (the common `..`), and the place
tells which language they are for (`For i In 0 .. n Par` is lm's). The ends of a range are simple expressions (a name, a number, a call, a
member, an expression in brackets): as in C# the range is before `*` and `+`, so `(1..n - 1)` is `((1..n) - 1)`: write `(1..(n - 1))`.
`1..^1` is read as the range (the grammar can read it as `(1..) ^ 1`, the operator of the bits, and the expression takes the second reading back:
`expression_ast_node_t::__join_range_ends`).

## What the compiler does with them

The syntax makes values. What `a[x]` means is told by the type of the argument, in `__walk_index` (`modules/compile/ast_utils.cpp`, `__walk_position_index`):

| `x` | the object | the code |
|-----|------------|----------|
| an `Index` | has an indexer of an `Index` (`this[Index]`) | the indexer |
| an `Index` | an array, or a type that has `Length` (or `Count`) and an indexer of `Int32` | `a[RangeHelper.Offset(x, a.Length)]`: an ordinary index, so it is a variable too (`a[^1] = v`, `a[^2] += 1`, `a[^1]++`) |
| a `Range` | has an indexer of a `Range` (`this[Range]`: `Span`, `ReadOnlySpan`) | the indexer |
| a `Range` | an array, a `String`, a `List<T>` | `RangeHelper.Slice(a, x)`: a copy (a new array, string, list) |
| a `Range` | a type that has the method `Slice(Int32 start, Int32 length)` and `Length` or `Count` | `a.Slice(RangeHelper.Start(x, a.Length), RangeHelper.Count(x, a.Length))` |

The object (and a range that is not written as `1..3`) is evaluated twice by the second and the last forms, the offset is computed from it: it must not do
anything (a name, a member, an index, a constant). An array, a string, a list and a Span that a call makes, read with an index (`Make()[^1]`), are taken by
`RangeHelper.At` (once), but they are not variables.

`Index` and `Range` (`core_lib/System/Range.cs`): `Index.Start`, `Index.End`, `Index.FromEnd`, `Range.All`, `Range.StartAt`, `Range.EndAt`,
`GetOffset(length)`, `GetOffsetAndLength(length, out offset, out count)`, `==`, `Equals`, `Int32` converts to `Index`.

## With `collections`

`[..a]` is a spread of `a`, not the range `..a` (the builder of the collection expression takes it back). A range that has no start cannot be an item
(`[Range.EndAt(2)]`); `1..3` can.

## Errors

| code | when |
|------|------|
| AP3227 | the type has no way to take an index from the end (no `Length` or `Count`, or no indexer of `Int32`), or a range (no `Slice(start, length)`, no `this[Range]`) |
| AP3228 | the object of an index from the end, or a range, does something (a call) and the type is not an array, a string, a list: it is evaluated twice |
| AP3229 | a range, or an index from the end of a call, is assigned |

## Limits

- The copy of an array, a string and a list is made by `RangeHelper.Slice` (a new object, as in C#; a `Span` slice does not copy).
- `a[1..3]` of a struct type that has `Slice` (not an indexer of a `Range`) is an error: the struct of a call as the object of a member is not made for it.
- The syntax moved out of cs: `a[^1]` needs `using language ranges;` (cs has the types and the calls `a[Index.FromEnd(1)]`, `a[new Range(1, 3)]`).
- Not done: `Index` in the initializer of an object (`new T { [^1] = v }`), `Range` and `Index` as the parameters of `Slice` of an array of more dimensions, `^` in a pattern.

Tests: `test/unittest/class/ranges_language.cs`, `ranges_collections.cs`, `basic/index_range.cs`, `errors/ranges_*.cs`.
