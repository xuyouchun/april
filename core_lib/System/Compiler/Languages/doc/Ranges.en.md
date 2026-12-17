<!-- test: import System; using System; using System.Collections; using language ranges; using language csharp; -->
# The language ranges {#summary}

`ranges` (the alias is `rng`) adds to C# the index counted from the end, `^1`, and the range of the items, `1..3`. `^1` is an operand of an expression, and a range is written as the argument of an index or in brackets, so they are values (`Index`, `Range`) and the arguments of an index (a bare `1..3` is not a range: the dots `..` are also read by `lm` and `collections`): `a[^1]` is the last item, `a[1..3]` is a slice of an array, a string or a list.

Names: `ranges` (the name), `rng` (the alias), `System.Compiler.Languages.Ranges` (the full name). Read this document with `april lang document ranges`, one part of it with `april lang document ranges --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Write `using language ranges;` before `using language csharp;`. Then `^k` is the k-th item from the end and `a..b` is the items from `a` up to (not including) `b`.

```csharp
Int32[] a = new Int32[] { 10, 20, 30, 40, 50 };
Console.WriteLine(a[^1] + " " + a[^2]);

Int32[] part = a[1..4];
Console.WriteLine(part.Length + " " + part[0] + " " + part[2]);

String s = "hello";
Console.WriteLine(s[^1] + " " + s[1..4]);
```
```output
50 40
3 20 40
o ell
```

## Syntax {#syntax}

```text
^k                       an Index counted from the end (^1 is the last item)
a..b   a..   ..b   ..    a Range; an end can be ^k: ^3..^1, 1..^1
```

An end of a range is a simple expression: a number, a name, a call, a member, or an expression in brackets. As in C#, the range binds before `*` and `+`, so `(1..n - 1)` is `((1..n) - 1)`: write `(1..(n - 1))`. What `a[x]` means depends on the type of `x`:

| `x` | the object | the result |
|-----|------------|------------|
| `Index` | an array, a string, a list, a type with `Length` (or `Count`) and an indexer of `Int32` | the item; it is a variable too (`a[^1] = v`, `a[^2] += 1`, `a[^1]++`) |
| `Index` | a type with an indexer `this[Index]` | the indexer |
| `Range` | an array, a string, a list | a copy of the part (a new object) |
| `Range` | a type with `Slice(Int32 start, Int32 length)` and `Length` (or `Count`), or an indexer `this[Range]` (`Span`) | the call of them (a `Span` is not copied) |

An open end is the start or the end: `..3` is `0..3`, `2..` is `2..^0`, `..` is all.

```csharp
Index last = ^1;
Range middle = (1..3);
Console.WriteLine(last + " " + middle + " " + Index.End + " " + Range.All);
Console.WriteLine((2..) + " " + (..3) + " " + (^2..^1) + " " + (1..^1));
```
```output
^1 1..3 ^0 0..^0
2..^0 0..3 ^2..^1 1..^1
```

## The host {#host}

`ranges` is a C++ language that adds its patterns to the public rule `$+operand` of `modules/compile/common.src` (`^k` and the ranges are operands), and the code is then compiled by `csharp`: the types, the conversions and the errors are those of C#. The order of the file is `using language ranges;` before `using language csharp;`. `ranges` is a part of the package `modern`. Without `using language ranges;`, `a[^1]` is not read; C# itself has the calls `a[Index.FromEnd(1)]` and `a[new Range(1, 3)]`.

With the language `collections`, `[..a]` is a spread of `a`, not the range `..a`.

```csharp
Int32[] a = new Int32[] { 1, 2, 3, 4, 5 };
Console.WriteLine(a[Index.FromEnd(2)] + " " + a[new Range(1, 3)].Length);
```
```output
4 2
```

## Examples {#examples}

A type of the program can take the position itself, with the indexers of `Index` and `Range`, or with `Count`, an indexer and `Slice`:

```members
public class Bag
{
    private Int32[] __items;

    public Bag(Int32[] items) { __items = items; }

    public Int32 Count => __items.Length;

    public Int32 this[Int32 index]
    {
        get { return __items[index]; }
        set { __items[index] = value; }
    }

    public Bag Slice(Int32 start, Int32 length)
    {
        Int32[] part = new Int32[length];
        for (Int32 k = 0; k < length; k++)
            part[k] = __items[start + k];

        return new Bag(part);
    }
}

static Int32 Sum(Int32[] items)
{
    Int32 sum = 0;
    for (Int32 k = 0; k < items.Length; k++)
        sum += items[k];

    return sum;
}
```

A Bag takes `^1` and `1..3` because it has `Count`, an indexer of `Int32`, and `Slice`:

```csharp
Bag bag = new Bag(new Int32[] { 10, 20, 30, 40 });
Console.WriteLine(bag[^1] + " " + bag[^2]);

Bag part = bag[1..3];
Console.WriteLine(part.Count + " " + part[0] + " " + part[^1]);
```
```output
40 30
2 20 30
```

An index from the end is an ordinary variable: it can be assigned and changed.

```csharp
Int32[] a = new Int32[] { 1, 2, 3, 4, 5 };
a[^1] = 90;
a[^2] += 10;
a[^3]++;
Console.WriteLine(a[0] + " " + a[1] + " " + a[2] + " " + a[3] + " " + a[4]);

List<Int32> list = new List<Int32> { 10, 20, 30 };
list[^1] = 77;
Console.WriteLine(list[0] + " " + list[1] + " " + list[2]);
```
```output
1 2 4 14 90
10 20 77
```

A slice is a copy; changing it does not change the source. A slice of a list is a list.

```csharp
Int32[] a = new Int32[] { 1, 2, 3, 4, 5 };
Int32[] part = a[1..4];
part[0] = 99;
Console.WriteLine(a[1] + " " + part[0]);

List<Int32> list = new List<Int32> { 10, 20, 30, 40 };
List<Int32> tail = list[^2..];
Console.WriteLine(tail.Count + " " + tail[0]);
```
```output
2 99
2 30
```

The ends can be expressions, and a range can be in a `foreach`, an argument, or a second slice.

```csharp
Int32 n = 5;
Int32[] b = new Int32[] { 1, 2, 3, 4, 5 };
Console.WriteLine(b[^(n - 3)] + " " + b[1..(n - 2)].Length);

Int32[] source = new Int32[] { 10, 20, 30, 40, 50 };
foreach (Int32 item in source[1..^1])
    Console.WriteLine(item);

Console.WriteLine(Sum(source[..2]) + " " + source[1..4][..2].Length);
```
```output
4 2
20
30
40
30 2
```

A `Span` is sliced without a copy:

```csharp
Span<Int32> span = new Int32[] { 1, 2, 3, 4, 5 };
Span<Int32> mid = span[1..3];
mid[0] = 77;
Console.WriteLine(span[1] + " " + mid.Length + " " + span[^1]);
```
```output
77 2 5
```

## Errors {#errors}

```text
error AP3229: a range cannot be assigned: it is a value that is read
error AP3227: the type "Shelf" cannot be taken by an index from the end: it has no indexer of an Index, and no Length or Count
error AP3228: an index from the end of an expression that does something is evaluated twice: assign the expression to a variable first
```

For example, `a[1..2] = new Int32[] { 5 };` is AP3229; `Make()[^1]` where `Make()` returns a type of the program that has `Count` and an indexer is AP3228; `shelf[^1]` where `Shelf` has only an indexer of `Int32` is AP3227.

## Limits {#limits}

- The slice of an array, a string and a list is a copy, as in C#; a `Span` is not copied.
- `a[1..3]` of a struct that has `Slice` but no indexer of a `Range` is an error.
- The object of an index from the end (or of a range that is not written as `1..3`) is evaluated twice by the forms of `Count` and `Slice`: it must do nothing (a name, a member, an index).
- Not done: `Index` in the initializer of an object (`new T { [^1] = v }`), ranges for arrays of more dimensions, `^` in a pattern.
