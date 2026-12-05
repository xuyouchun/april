<!-- test: import System; using System; using System.Collections; using System.Linq; -->
# The language linq {#summary}

`linq` (the alias is `lq`) is the language of queries: a block `<%lq ... %>` in C# code holds a query expression, `from x in xs where x > 1 select x * 2`, the way C# writes it, and the compiler turns it into calls of `System.Linq` (`Where`, `Select`, `OrderBy`, `GroupBy`, `Join`...). The variables of the C# method are the variables of the query, and the value of the block is the sequence that the query makes.

Names: `linq` (the name), `lq` (the alias, and the extension of its files), `System.Compiler.Languages.Linq` (the full name). Read this document with `april lang document linq`, one part of it with `april lang document linq --section clauses`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

A query reads a sequence (an array, a list, anything that is `IEnumerable<T>`), keeps what is wanted, and gives a new one. The code needs `using System.Linq;`.

```csharp
Int32[] xs = new Int32[] { 5, 1, 4, 2, 3 };

foreach (Int32 x in <%lq from x in xs where x > 2 orderby x select x * 10 %>)
    Console.WriteLine(x);

Console.WriteLine((<%lq from x in xs where x % 2 == 0 select x %>).Count());
```
```output
30
40
50
2
```

The second form, ``` ``lq ```, has no end flag: the query ends where the query expression ends (at a `)`, a `;` or a `,` that is not part of it).

```csharp
Int32[] xs = new Int32[] { 5, 1, 4, 2, 3 };
Console.WriteLine((``lq from x in xs orderby x descending select x).First());
```
```output
5
```

## Syntax {#syntax}

A query is the query expression of C#: it starts with `from`, has any number of clauses, and ends with `select` or `group ... by`; `into` makes it go on with the result.

```
from [Type] x in source
    { from | let | where | join | orderby }
    ( select expression | group expression by key ) [ into y  ... ]
```

The expressions are those of C#. The words of the clauses (`from`, `in`, `where`, `select`, `let`, `join`, `on`, `equals`, `orderby`, `ascending`, `descending`, `group`, `by`, `into`) are contextual: they start or join a clause where one can, and are names where an expression is (a variable can be named `by` or `select`). `<%lq ... %>` ends at `%>`; ``` ``lq ``` ends where the query does.

### from {#from}

`from x in xs` takes each item of `xs`; a type can be told, `from Int32 x in xs`, to declare the variable. More than one `from` makes the product of the sequences (`SelectMany`).

```csharp
Int32[] xs = new Int32[] { 1, 2, 3 };
Int32[] ys = new Int32[] { 10, 20 };

foreach (Int32 v in <%lq from x in xs from y in ys where x < 3 select x * y %>)
    Console.WriteLine(v);
```
```output
10
20
20
40
```

### let and where {#let}

`let name = expression` keeps a value with the variable of the query; `where condition` keeps the items for which it is true.

```csharp
Int32[] xs = new Int32[] { 5, 1, 4, 2, 3 };

foreach (Int32 v in <%lq from x in xs let sq = x * x where sq > 4 orderby sq select sq + x %>)
    Console.WriteLine(v);
```
```output
12
20
30
```

### orderby {#orderby}

`orderby key` sorts by the key; `descending` reverses it; many keys are separated by commas (the first is the main one).

```csharp
String[] names = new String[] { "bob", "ann", "cy", "di" };

foreach (String n in <%lq from n in names orderby n.Length descending, n select n %>)
    Console.WriteLine(n);
```
```output
ann
bob
cy
di
```

### join {#join}

`join y in ys on x.Key equals y.Key` pairs the items that have the same key; with `into g` the pairs of an item are the group `g` (a group join).

```csharp
Int32[] ids = new Int32[] { 1, 2, 3 };
String[] names = new String[] { "ann", "bob", "cy" };
Int32[] owners = new Int32[] { 1, 1, 3 };

foreach (String t in <%lq from id in ids join o in owners on id equals o select id + ":" + names[id - 1] %>)
    Console.WriteLine(t);
```
```output
1:ann
1:ann
3:cy
```

### group {#group}

`group x by key` makes the groups (`IGrouping<K, T>`): each has a `Key` and its items. Then the query ends; `into` goes on with the groups.

```csharp
Int32[] xs = new Int32[] { 1, 2, 3, 4, 5, 6 };

foreach (var g in <%lq from x in xs group x by x % 3 %>)
    Console.WriteLine(g.Key + ": " + g.Count());
```
```output
1: 2
2: 2
0: 2
```

### into {#into}

`select ... into y` (or `group ... into y`) starts a new query over the result: the clauses that follow use `y`.

```csharp
Int32[] xs = new Int32[] { 1, 2, 3, 4, 5, 6 };

foreach (Int32 v in <%lq from x in xs select x * 2 into d where d > 6 select d + 1 %>)
    Console.WriteLine(v);
```
```output
9
11
13
```

## The host {#host}

The query is a part of the C# method that has it: its variables (`xs`, `shift`) are the variables of the query, and the value of the block is an expression of C#, an `IEnumerable<T>` (it is lazy: the items are made when they are read), so it can be an argument, the source of a `foreach`, or have `.First()`, `.Count()`, `.ToArray()` called. A query can be in a query (`where x < (<%lq from y in ys select y %>).Max()`), and a `<%lq ... %>` can be in the code of the language `c`. The names of the library are those of `System.Linq`: write `using System.Linq;`.

```csharp
Int32[] xs = new Int32[] { 3, 1, 2 };
Int32 shift = 100;

Int32[] ys = (<%lq from x in xs orderby x select x + shift %>).ToArray();
Console.WriteLine(ys.Length + " " + ys[0] + " " + ys[2]);
```
```output
3 101 103
```

## Examples {#examples}

The sum of the squares of the odd numbers, the longest names, the number of words by their first letter:

```csharp
Int32[] xs = new Int32[] { 1, 2, 3, 4, 5 };
Console.WriteLine((<%lq from x in xs where x % 2 == 1 select x * x %>).Sum());

String[] words = new String[] { "apple", "avocado", "banana", "blueberry", "cherry" };
foreach (var g in <%lq from w in words group w by w[0] %>)
    Console.WriteLine(g.Key + " " + g.Count());
```
```output
35
a 2
b 2
c 1
```

## Errors {#errors}

The errors of the query are told as the ones of C# are, with the line and the column in the file:

```text
error AP0003: expected "in"                       from x xs select x
error AP0003: expected "select"                   from x in xs where x > 1
error AP3200: variable "y" is not defined         from x in xs select y
```

A query must end with `select` or `group`; a missing one is told at the end of the query.

## Limits {#limits}

- The query is translated into calls of `System.Linq`: a source that has no `Where` or `Select` (a method of the type itself, or an extension) cannot be queried. A type in the clause `from` declares the variable; it does not cast the items (`from Int32 i in objects` over an `Object[]` is an error).
