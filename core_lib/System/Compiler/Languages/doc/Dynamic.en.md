<!-- test: import System; using System; using System.Runtime.Dynamic; using language dynamic; using language csharp -->
# The language dynamic {#summary}

`dynamic` (the alias is `dyn`) adds the type `dynamic` of C# to April: a value whose members, calls, operators and indexers are looked up when the program runs, not when it is compiled. The type is the struct `System.Dynamic`; the compiler turns `d.Name`, `d.Add(1, 2)`, `d + 1` and `d[2]` into calls of it, and a dynamic value converts to any type by an assignment, an initial value, a return or a cast.

Names: `dynamic` (the name), `dyn` (the alias), `System.Compiler.Languages.Dynamic` (the full name). Read this document with `april lang document dynamic`, one part of it with `april lang document dynamic --section host`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Put `using language dynamic;` before `using language csharp;` and write `dynamic` where a type goes. An `ExpandoObject` (`System.Runtime.Dynamic`) makes its members when they are written.

```csharp
dynamic e = new ExpandoObject();
e.Name = "abc";
e.Count = 1;
e.Count += 2;
e.Count++;
Console.WriteLine(e.Name + " " + e.Count);
Int32 n = e.Count;
Console.WriteLine(n * 10);
```
```output
abc 4
40
```

## Syntax {#syntax}

The language adds one thing: the word `dynamic`, read where a type is read (a variable, a field, a parameter, a return type, a cast). It is a contextual word: everywhere else it is a name.

```text
dynamic d = ...;
d.Member            d.Member = v        d.Member += v       d.Member++
d.Method(a, b)      d(a, b)             d[i]                d[i, j]
d + e   d < e   -d  !d                  Int32 n = d;        (T)d
foreach (var x in d)                    d is T   d as T     d == null
```

The members of `System.Dynamic` itself (`Value`, `Members`, `Invoke`, `To<T>()`) are not dynamic: `d.Value` is the field that holds the object. A `null` is a dynamic value too.

### Members and calls {#members}

A member is a field or a property of the type of the object (the base types too), or a member of an `IDynamicMembers` object such as `ExpandoObject`. A method is the one whose parameters fit the values best; numbers are widened.

```members
public class Foo
{
    public Int32 X = 5;
    public Int32 Add(Int32 a, Int32 b) { return a + b + X; }
    public String Name { get { return "p" + X; } }
    public Int32 this[Int32 i] { get { return i * 10; } }
}

public class Calc
{
    public static Int32 Sq(Int32 v) { return v * v; }
}

static Int32 Ret(dynamic d) { return d; }
```

```csharp
dynamic f = new Foo();
Console.WriteLine(f.X);
Console.WriteLine(f.Add(1, 7));
Console.WriteLine(f.Name);
Console.WriteLine(f[3]);
Foo g = f;
Console.WriteLine(g.X + 1);
Console.WriteLine(Ret(f.X + 5));
```
```output
5
13
p5
30
6
10
```

### Operators {#operators}

The operators of a dynamic value follow the rules of the numbers of C# on the values it holds: `Int32 + Int32` is an `Int32`, `Int32 + Double` is a `Double`, `String + anything` is a concatenation. Two strings compare as `String.CompareTo` does.

```csharp
dynamic a = 5;
dynamic b = 2.5;
dynamic s = "x";
Console.WriteLine(a + 3);
Console.WriteLine(a * b);
Console.WriteLine(a > b);
Console.WriteLine(s + a);
Console.WriteLine(-a);
```
```output
8
12.5
True
x5
-5
```

### Tests, foreach and switch {#tests}

`d is T`, `d as T` and `switch (d)` look at the object the dynamic value holds, not at the struct. `foreach` over a dynamic value takes an array, a string or an object that has `GetEnumerator()`.

```csharp
dynamic[] items = new dynamic[] { 7, "hi", 2.5 };
foreach (dynamic it in items)
{
    switch (it)
    {
        case Int32 n: Console.WriteLine("int " + n); break;
        case String s: Console.WriteLine("string " + s); break;
        default: Console.WriteLine("other"); break;
    }
}

dynamic arr = new Int32[] { 1, 2, 3 };
Int32 sum = 0;
foreach (Int32 x in arr)
    sum += x;
Console.WriteLine(sum);
Console.WriteLine(arr is Int32[]);
```
```output
int 7
string hi
other
6
True
```

### Functions and late-bound calls {#functions}

A delegate (up to three parameters) converted to a dynamic value is a function of it: call it with `d(1, 2)`, or keep it in a member of an `ExpandoObject`. A call that no overload takes, because one argument is dynamic, is bound when the program runs by the values of the arguments; the result is dynamic. A lambda has no type, so put it in a variable of a delegate type first.

```csharp
Func<Int32, Int32, Int32> addf = (a, b) => a + b;
dynamic add = addf;
Console.WriteLine(add(2, 3));

dynamic e = new ExpandoObject();
Func<Int32, Int32> twicef = (v) => v * 2;
e.twice = twicef;
Console.WriteLine(e.twice(4));

dynamic v = 7;
Console.WriteLine(Calc.Sq(v));
Console.WriteLine(Math.Max(v, 30));
```
```output
5
8
49
30
```

## The host {#host}

The language only makes the name of the type; the compiler of C# does the rest (see `__walk_dynamic_member`, and the conversion fallback of `find_user_conversion`). Rules:

- Order: `using language dynamic;` must come before `using language csharp;`, because cs also reads `dynamic` as a name where a type is read. The language fills the public rules `$type_name` and `$plain_type_name` of `modules/compile/common.src` (`$+type_name: $dyn_type;`), so wherever any language reads a type, it can read `dynamic`.
- `dynamic` is a contextual word: a variable can be named `dynamic` where no type is expected.
- In overload resolution a dynamic argument matches only `Dynamic` and `Object` parameters, so `Console.WriteLine(d)` takes `WriteLine(Object)` and never an ambiguous overload. To pass it to another parameter type, convert it: `Foo.Add((Int32)d)`.
- It works with the other languages: `patterns` keep a dynamic value dynamic (`d is > 3 and < 9`, `d is { X: 5 }`), and the code of `--interpret`, `--jit` and `--native` gives the same output.

## Examples {#examples}

An object tree built when the program runs, and a counter that uses compound operators:

```csharp
dynamic cfg = new ExpandoObject();
cfg.Host = "localhost";
cfg.Port = 80;
cfg.Port += 8000;
cfg.Tries = 0;
for (Int32 i = 0; i < 3; i++)
    cfg.Tries++;
Console.WriteLine(cfg.Host + ":" + cfg.Port + " tries=" + cfg.Tries);
```
```output
localhost:8080 tries=3
```

A `null` and a cast:

```csharp
dynamic nothing = null;
Console.WriteLine(nothing == null);
dynamic x = 41;
Int32 y = (Int32)x + 1;
Console.WriteLine(y);
```
```output
True
42
```

## Errors {#errors}

A member, a method or an operator that is not found is a `RuntimeBinderException` when the program runs, and a conversion that fails is an `InvalidCastException`; they are exceptions, so `try` catches them.

```csharp
dynamic f = new Foo();
try { Console.WriteLine(f.Missing); }
catch (Exception ex) { Console.WriteLine("missing member"); }
try { f.NoMethod(1); }
catch (Exception ex) { Console.WriteLine("missing method"); }
dynamic s = "text";
try { Int32 n = s; }
catch (Exception ex) { Console.WriteLine("bad convert"); }
```
```output
missing member
missing method
bad convert
```

Errors of the compiler:

```text
d.Get<Int32>();    AP3234: ... is not supported on a dynamic value
d?.Name            error of cs: ... which cannot be null
```

## Limits {#limits}

- `d?.Name` is not possible: a dynamic value is a struct, which cannot be null (use `d == null`, or test `d.Value`).
- A call with generic arguments (`d.Get<Int32>()`) is the error AP3234, because the reflection of the runtime does not call generic methods.
- A generic method whose type argument would be `dynamic` is bound when the program runs only for `Math` (`Max`, `Min`, `Clamp`, `Abs`, `Sign`); other generic methods fail at run time.
- A delegate with more than three parameters is not a function of a dynamic value; a lambda must be put in a delegate variable first.
- `new Foo(d) { X = 1 }` (a dynamic constructor argument with an object initializer) is not supported.
- The binder uses reflection and caches what it finds for the life of the program; it is slower than a direct call.
