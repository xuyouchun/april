<!-- test: import System; using System; using System.Collections; using System.Linq; using System.Threading; using System.Threading.Loom; using System.Threading.Tasks; -->
# The language loom {#summary}

`loom` (the alias is `lm`) is the language of parallel computing: a block `<%lm ... %>` in C# code holds a pipeline over a collection (`par xs | map (...) | sum`), a parallel loop (`for i in 0 .. n par { ... }`), parallel branches (`par { a; b }`) or a task (`spawn f(x)`), and the compiler turns it into calls of `System.Threading.Loom.Par`, that run on the threads of the machine. The variables of the C# method are the variables of the block.

Names: `loom` (the name), `lm` (the alias, and the extension of its files), `System.Compiler.Languages.Loom` (the full name). Read this document with `april lang document loom`, one part of it with `april lang document loom --section for`; `--lang zh` is the Chinese one. The design is in `docs/loom-design.md`.

## Quick start {#quickstart}

The code needs `using System.Threading.Loom;`: the result of a block is a call of `Par`, and the stages `sum`, `avg` and `group by` are extension methods of that namespace.

```csharp
List<Int32> xs = new List<Int32>();
for (Int32 i = 1; i <= 10; i++)
    xs.Add(i);

Console.WriteLine(<%lm par xs | map (x => x * x) | filter (x => x % 2 == 1) | sum %>);

Int32[] top = <%lm par xs | sort by (x => x) desc | take (3) | collect %>;
Console.WriteLine(top[0] + " " + top[1] + " " + top[2]);
```
```output
165
10 9 8
```

## Syntax {#syntax}

A block is one construct, and its value is an expression (a construct that has a value gives it; the others are calls of `void`, followed by `;` as statements). The second form, ``` ``lm ```, ends where the construct ends.

| Construct | Is |
|---|---|
| `par source \| stage \| stage ...` | a data-parallel query |
| `for i in a .. b [step s] par { ... }`, `for x in items par { ... }`, `for (i, j) in a .. b by c .. d par { ... }` | a parallel loop |
| `par { a; b; ... }` | parallel branches (2 to 4) |
| `spawn expression`, `spawn { statements }`, `join task` | a task, and waiting for it |

### Queries {#queries}

`par xs` is the source (a name, a member, a call or an index), and the stages follow, joined by `|`. The expressions of a stage are in brackets: a `|` in the brackets is the bitwise or of the host.

| Stage | Is |
|---|---|
| `map (f)` `filter (p)` `flat (f)` | `.Map(f)` `.Filter(p)` `.Flat(f)` |
| `take (n)` `skip (n)` | `.Take(n)` `.Skip(n)` |
| `sort` `sort by (k)` `sort by (k) desc` | `.SortBy(x => x)` `.SortBy(k)` `.SortByDescending(k)` |
| `group by (k)` `distinct` | `.GroupBy(k)` `.Distinct()` |
| `scan (op, id)` `reduce (op, id)` | `.Scan(op, id)` `.Reduce(op, id)` |
| `sum` `min` `max` `avg` `count` | `.Sum()` `.Min()` `.Max()` `.Average()` `.Count` |
| `any (p)` `all (p)` `foreach (f)` `collect` | `.Any(p)` `.All(p)` `.ForEach(f)` `.Collect()` |

`par xs` itself is `Par.From(xs)`. A stage that makes a value (`sum`, `reduce`, `count`, `any`...) ends the query; `collect` makes an array.

```csharp
List<Int32> xs = new List<Int32>();
for (Int32 i = 1; i <= 10; i++)
    xs.Add(i);

Int32[] middle = <%lm par xs | skip (2) | take (3) | collect %>;
Console.WriteLine(middle[0] + " " + middle[1] + " " + middle[2]);
Console.WriteLine(<%lm par xs | reduce ((a, b) => a + b, 0) %>);
Console.WriteLine(<%lm par xs | any (x => x > 9) %> + " " + <%lm par xs | all (x => x > 1) %>);
Console.WriteLine(<%lm par xs | group by (x => x % 3) | count %>);
```
```output
3 4 5
55
True False
3
```

### The parallel for {#for}

```
for i in 0 .. n par { ... }                 [0, n)
for i in 0 .. n step 4 par { ... }
for x in items par { ... }
for (i, j) in 0 .. rows by 0 .. cols par { ... }       two ranges (no step)
```

They are `Par.For(a, b, i => {...})`, `Par.For(a, b, step, i => {...})`, `Par.ForEach(xs, x => {...})` and `Par.For2D(a, b, c, d, (i, j) => {...})`. The body runs on many threads at once: it must not write the same place from two iterations (use an array that has an item for each `i`, or `Interlocked`).

```csharp
Int32[] marks = new Int32[10];
Int32 total = 0;

<%lm for i in 0 .. 10 step 3 par { marks[i] = 1; } %>;
<%lm for i in 0 .. 10 par { Interlocked.Add(ref total, i); } %>;

Console.WriteLine(marks[0] + " " + marks[3] + " " + marks[6] + " " + marks[9] + " " + marks[1]);
Console.WriteLine(total);
```
```output
1 1 1 1 0
45
```

### Branches and tasks {#tasks}

`par { ... }` runs each statement of its body as a branch (a block `{ }` is one branch): 2 to 4 branches, that end together (`Par.Do`).

`spawn expression` starts a task that has a value (`Task<T>`) and `join task` waits for it and gives the value. `spawn { statements }` is a task that has none (`Task`); wait for it with `Par.Wait(task)`. (The library calls the versions that have no value `Start` and `Wait`, not `Spawn` and `Join`: the overloads of C# would take them for the other ones.)

```csharp
Int32 a = 0, b = 0, c = 0;
<%lm par { a = 1; b = 2; c = 3; } %>;
Console.WriteLine(a + b + c);

Task<Int32> value = <%lm spawn 6 * 7 %>;
Console.WriteLine(<%lm join value %>);
```
```output
6
42
```

## The host {#host}

A block is a part of the C# method that has it: its variables are the variables of the block, and the lambdas and the bodies of the loops can read and write them, with the usual care for threads. The names of the library are those of `System.Threading.Loom`: write the `using`. The languages can be nested: `lq` in `lm`, `lm` in `lq`, `lm` in `lm`.

```csharp
List<Int32> three = new List<Int32>();
three.Add(1); three.Add(2); three.Add(3);

Int32[] doubled = <%lm par three | map (x => x * 2) | collect %>;
Console.WriteLine((<%lq from x in doubled select x + 1 %>).Sum());
```
```output
15
```

## Examples {#examples}

The sum of the squares in parallel, a table filled by a parallel loop:

```csharp
Int32 n = 1000;
List<Int32> xs = new List<Int32>();
for (Int32 i = 1; i <= n; i++)
    xs.Add(i);

Console.WriteLine(<%lm par xs | map (x => x * x) | reduce ((a, b) => a + b, 0) %>);

Int32[] squares = new Int32[8];
<%lm for i in 0 .. 8 par { squares[i] = i * i; } %>;
Console.WriteLine(squares[7]);
```
```output
333833500
49
```

## Errors {#errors}

The errors of the code are told as the ones of C# are. An exception of an iteration of a parallel loop is thrown again where the loop ends, in an `AggregateException`. The limits of the translation (the number of the branches of `par { }`, a step in a loop of two ranges) are exceptions that have a message, not diagnostics that have a place.

## Limits {#limits}

Not done yet, from the design: `with { ... }` options, `acc`, `atomic`, `stop`, `pipeline`, `kernel`, `team`, the check of data races, `join all/any`, the block `loom { }` and `yield`.
