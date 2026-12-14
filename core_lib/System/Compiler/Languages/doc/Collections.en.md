<!-- test: import System; using System; using System.Collections; using language collections; using language csharp -->
# The language collections {#summary}

`collections` (the alias is `col`) adds two forms to C#: the collection expression, `[1, 2, ..a]`, and the new forms of the initializer of an object, `new T { ["k"] = 1, Inner = { X = 2 } }`. A collection expression has no type of its own: the compiler makes the collection that the place wants (an array, a `List<T>`, a `HashSet<T>`, a `Dictionary<K, V>`...); where no place wants a type (`[1, 2].Length`, `var a = [1, 2]`, `foreach (var x in [1, 2])`) it is an array of its items.

Names: `collections` (the name), `col` (the alias), `System.Compiler.Languages.Collections` (the full name). Read this document with `april lang document collections`, one part of it with `april lang document collections --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Write `using language collections;` (after `using language csharp;`) and put `[ ... ]` where a typed place wants a collection.

```csharp
List<Int32> list = [1, 2, 3];
Int32[] array = [4, 5];
Console.WriteLine(list.Count + " " + array.Length + " " + array[1]);
```
```output
3 2 5
```

## Syntax {#syntax}

```text
[ item, item, ... ]            item = expression | ..collection | key : value
Name = { item, ... }           the items of the member Name (in new T { ... })
[key] = value                  the indexer is set (in new T { ... })
```

A collection expression: `[]` is empty; `1` is a value; `..a` adds all the items of `a` (any `IEnumerable<T>`); `k: v` is a pair for a dictionary. A last comma is allowed.

### The type that is wanted {#target}

The type comes from the context: a declared variable, a field, a parameter, a return, or an item of another collection expression. An array is made through a list. A `HashSet<T>` (any class that is an `ICollection<T>` or `ISet<T>` with a constructor without params), an `IEnumerable<T>` or `IList<T>` (made as a `List<T>`), a `Span<T>`, and `Dictionary<K, V>` / `IDictionary<K, V>` are the other ones.

```csharp
HashSet<Int32> set = [1, 2, 2, 3];
IEnumerable<Int32> seq = [7, 8, 9];
List<List<Int32>> rows = [[1, 2], [3]];
Int32 n = 0;
foreach (Int32 x in seq) n += x;
Console.WriteLine(set.Count + " " + n + " " + rows.Count + " " + rows[0].Count);
```
```output
3 24 2 2
```

### Spread {#spread}

`..a` puts the items of `a` where it stands; the order of the items is the written order.

```csharp
Int32[] a = [3, 4];
List<Int32> all = [1, 2, ..a, 5, ..a];
String s = "";
foreach (Int32 x in all) s += x + " ";
Console.WriteLine(s);
```
```output
1 2 3 4 5 3 4
```

### Dictionaries {#dictionary}

`key: value` makes a pair; `..d` adds the pairs of another dictionary. A key that is written twice keeps the last value.

```csharp
Dictionary<String, Int32> d1 = ["a": 1, "b": 2];
Dictionary<String, Int32> d2 = ["z": 0, ..d1, "a": 10];
Console.WriteLine(d2.Count + " " + d2["a"] + " " + d2["b"] + " " + d2["z"]);
```
```output
3 10 2 0
```

### Arguments and returns {#arguments}

A parameter, a return and a field give the type too.

```csharp
Console.WriteLine(Sum([1, 2, 3]) + " " + Make().Count);
```
```output
6 2
```

```members
static Int32 Sum(Int32[] xs)
{
    Int32 s = 0;
    foreach (Int32 x in xs) s += x;
    return s;
}

static List<String> Make()
{
    return ["x", "y"];
}
```

### Initializers of an object {#initializers}

In `new T { ... }` (the form of C#) two items are new. `[k] = v` sets the indexer (`[a, b] = v` for an indexer of two keys). `Name = { items }` is about the object that `Name` already has (it is not made again): `Name = { X = 2 }` is `target.Name.X = 2`, `Name = { 4, 5 }` is `target.Name.Add(4)`, `target.Name.Add(5)`. The items are the same forms, so they nest.

```csharp
var d = new Dictionary<String, Int32> { ["a"] = 1, ["b"] = 2, { "c", 3 } };
var q = new Q { Inner = { X = 2, Y = 3 }, L = { 4, 5, 6 }, D = { ["k"] = 7 } };
Console.WriteLine(d.Count + " " + d["c"]);
Console.WriteLine(q.Inner.X + " " + q.Inner.Y + " " + q.L.Count + " " + q.D["k"]);
```
```output
3 3
2 3 3 7
```

```members
public class P { public Int32 X; public Int32 Y; }

public class Q
{
    public P Inner = new P();
    public List<Int32> L = new List<Int32>();
    public Dictionary<String, Int32> D = new Dictionary<String, Int32>();
}
```

## The host {#host}

The two languages are used together: `using language csharp; using language collections;`. It does not have a code block of its own: it adds to public rules of `modules/compile/common.src`. `$col_list` is an alternative of `$operand` (so `[ ... ]` is an expression where C# wants an operand), and `$col_index_init` and `$col_nested_init` are added to `$new_init_item`, the items of `new T { ... }`, which C# fills with its own forms (`A = 1`, `{ k, v }`, a value). Words: `..` and `:` are used only inside `[ ]`; there are no contextual words. The result is the nodes of C#, so the types, the conversions and the errors are those of C#. The package `modern` has this language, so `using language modern;` has it too.

```csharp
Dictionary<String, List<Int32>> g = ["a": [1, 2], "b": []];
Console.WriteLine(g["a"].Count + " " + g["b"].Count);
```
```output
2 0
```

## Examples {#examples}

Joining lists with a spread, and a table made in one expression:

```csharp
List<Int32> head = [1, 2];
List<Int32> tail = [8, 9];
List<Int32> all = [0, ..head, ..tail, 10];
Int32 sum = 0;
foreach (Int32 x in all) sum += x;
Console.WriteLine(all.Count + " " + sum);

Dictionary<String, Int32> days = ["mon": 1, "tue": 2];
Grid grid = new Grid { [1, 0] = 5, [0, 1] = 6 };
Console.WriteLine(days["tue"] + " " + grid[1, 0] + " " + grid[0, 1] + " " + grid[0, 0]);
```
```output
6 30
2 5 6 0
```

```members
public class Grid
{
    Int32[] __cells = new Int32[4];

    public Int32 this[Int32 row, Int32 col]
    {
        get { return __cells[row * 2 + col]; }
        set { __cells[row * 2 + col] = value; }
    }
}
```

Where no type is wanted, a collection expression is an array of its items: a member can be taken from it, `var` takes its type, and `foreach` reads it.

```csharp
Console.WriteLine([1, 2, 3].Length);
var a = [4, 5];
Console.WriteLine(a[1]);
foreach (var s in ["x", "y"])
    Console.WriteLine(s);
```
```output
3
5
x
y
```

## Errors {#errors}

The errors are told with the line and the column in the file:

```text
error AP3204: cannot determine the type of local variable "a"                      var a = [];
error AP3225: a collection expression cannot be made for the type "System.Int32":
              it is not a collection                                               Int32 b = [1];
error AP3225: ... "System.Collections.Queue<System.Int32>": it is not an
              ICollection<E>, nor an ISet<E>                                       Queue<Int32> q = [1];
error AP3208: no overload of method "WithRange" ... matches the call               List<Int64> k = [..intList];
```

## Limits {#limits}

- A collection expression has no type of its own. Where no type is wanted (`[1, 2].Length`, `var x = [1];`, `foreach (var x in [1, 2])`) it is an array of its items, so the items need a common type, and `[]` (no items), a dictionary expression (`[k: v]`) and a spread of something that is not an array or a collection of one type argument are errors there.
- An array is made through a `List<T>` (two allocations).
- A type that has only an `Add` method, not an `ICollection<T>`, `ISet<T>` or `IDictionary<K, V>`, is not made (`Queue`, `Stack`, `LinkedList`).
- Two overloads that can both be made from a collection expression are an ambiguity (there is no "better conversion" rule).
- The items of a spread are `IEnumerable<E>` (not a `Span`), and an item is not converted more than by an implicit conversion (`[..intList]` for a `List<Int64>` is not made).
