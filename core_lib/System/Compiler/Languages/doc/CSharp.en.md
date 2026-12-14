<!-- test: import System; using System; using System.Collections; using language patterns; using language ranges; using language csharp; -->
# The language csharp {#summary}

`csharp` is the main language of april: the C# that april reads, with the types written by their names in `System` (`Int32`, `String`, `Boolean`), a method marked `[EntryPoint]` as the start of a program, and a library that is april's own. The code is C# in its shape (classes, structs, interfaces, enums, generics, lambdas, properties, events, `foreach`, `try`, `switch`...) and every other language of april extends it: `c` adds pointers, `linq` queries, and `patterns`, `ranges`, `collections`, `records`, `async`... add the forms of the newer C#.

Names: `csharp` (the name), `cs` (the alias), `System.Compiler.Languages.CSharp` (the full name). Read this document with `april lang document csharp`, one part of it with `april lang document csharp --section host`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

A program is a file that has an `import` for the library, a `using` for the names, and a class with a static method marked `[EntryPoint]`. The examples of this document are the bodies of static methods of one class `Program`; the code that they use is in the blocks `members`.

```text
import System;

using System;
using language csharp;      // not needed in a file .cs: it is the language of the file

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("hello");
    }
}
```

Variables, loops and strings are those of C#. The names of the types are the names of the library (`Int32`, `Int64`, `Double`, `String`, `Boolean`, `Char`...), and the C# keywords (`int`, `string`, `bool`) are read too.

```csharp
Int32 total = 0;
for (Int32 i = 1; i <= 5; i++)
    total += i * i;

String text = "total=" + total;
Console.WriteLine(text + " " + text.Length);
```
```output
total=55 8
```

## Syntax {#syntax}

The grammar is one text, `modules/lang_cs/text.src`, in the format of the patterns of april (`docs/patterns.md`). In short:

```text
file         = import* using* declaration*
declaration  = namespace | type | typedef | [assembly: Attribute(...)]
type         = attributes modifiers (class | struct | interface) Name<T...> : bases where... { member* }
             | attributes modifiers enum Name : Base { A = 1, B, ...; member* }
member       = method | property | indexer | event | field | operator | constructor | nested type | typedef
statement    = block | if | while | do | for | foreach | switch | try | using | lock | return | break | continue
             | throw | goto | label: | yield | local function | variable | deconstruction | expression ;
```

What a reader of C# will find different, in short:

| C# | april |
|---|---|
| `delegate R F(A a);` | there is no `delegate`: the types are `Delegate<R, A>` (return type first), and `Func`, `Action` are names of it |
| `using Name = Type;` for a type | `typedef Name = Type;` (`using Name = ...` is for a namespace) |
| `object.ToString()`, `Equals`, `GetHashCode` | `Object` has no virtual members: implement `IStringable`, `IEquality` (see Types) |
| `$"x={x}"`, `u8"..."`, raw strings | the language `literals` |
| `x is null`, `x is not T`, `switch` expressions | the language `patterns` |
| `a[^1]`, `a[1..3]` | the language `ranges` |
| `[1, 2, ..xs]`, `["k"] = v` | the language `collections` |
| `record`, `await`, extension blocks | the languages `records`, `async`, `extensions` |
| `int*` and `unsafe` | the language `c` |
| `Int32 buf[16]`, `Int32[4]` | inline arrays (also in april only) |

### The program {#program}

The entry point is a static method with the attribute `[EntryPoint]`. A file starts with `import` (the assemblies that the code needs) and `using` (the namespaces); `using static` and `using Alias = Namespace;` are there too.

### Types of the library {#library}

`Int32` and `int` are one type, as `String` and `string` are. The collections are in `System.Collections` (`List<T>`, `Dictionary<K, V>`, `HashSet<T>`...); a program that writes `List<Int32>` without `using System.Collections;` gets AP3201 (see `errors`).

## Types {#typesdecl}

Classes, structs, interfaces and enums are as in C#: fields, methods, properties (`get`, `set`, `init`, `=>`), indexers, events, operators, conversions, constructors, nested types, `abstract`, `virtual`, `override`, `sealed`, `static`, `partial`, `readonly`, `const`, `required`. A type is declared in a namespace (`namespace A.B { ... }` or `namespace A.B;`) or in another type.

The one difference is the base of all objects: `Object` has no `ToString`, `Equals` or `GetHashCode` to override. The functions that any object has (`ToString`, `Equals`, `HashOf`, `Format`, `ReferenceEquals`) are in `System.Utilities.ObjectUtility`, and a type that wants its own implements the interface `IStringable` (`String ToString()`), `IEquality` (`Equals`, `GetHashCode`). `Console.WriteLine(x)` uses `IStringable`.

```members
public interface IShape { Double Area(); String Name { get; } }

public abstract class Shape : IShape, IStringable
{
    public abstract Double Area();
    public virtual String Name => "shape";
    public String ToString() { return Name + ":" + Area(); }
}

public class Circle : Shape
{
    Double r;
    public Circle(Double r) { this.r = r; }
    public override Double Area() => r * r * 3;
    public override String Name => "circle";
}

public struct Point
{
    public Int32 X;
    public Int32 Y;
    public Point(Int32 x, Int32 y) { X = x; Y = y; }
    public static Point operator +(Point a, Point b) => new Point(a.X + b.X, a.Y + b.Y);
}

public enum Color { Red, Green = 5, Blue }
```

```csharp
IShape sh = new Circle(2);
Console.WriteLine(sh);

Point p = new Point(1, 2) + new Point(3, 4);
Point q = p with { X = 0 };
Console.WriteLine(p.X + "," + p.Y + " " + q.X);

Console.WriteLine(Color.Blue + " " + (Int32)Color.Blue);
```
```output
circle:12
4,6 0
Blue 6
```

## Members {#members}

A property has accessors (`get`, `set`, `init`) or an expression body; an event has `add` and `remove` or is a field-like event; an indexer is `this[...]`. A method can have an expression body (`=> expr;`), default values, `params`, `ref`, `out`, `in`, and named arguments (`f(b: 1, a: 2)`); an `out` variable can be declared in the call (`out var v`).

```members
public class Counter
{
    public event Action<Int32> Changed;
    Int32 n;

    public Int32 Count
    {
        get { return n; }
        set { n = value; if (Changed != null) Changed(n); }
    }

    public Int32 this[Int32 i] => n * i;
    public static Int32 Twice(Int32 x) => x * 2;
}

public class Cfg
{
    public required String Name { get; init; }
    public readonly Int32 Id = 7;
    public const Int32 Max = 10;
}

static Int32 Sum(params Int32[] xs) { Int32 s = 0; foreach (Int32 x in xs) s += x; return s; }
static Int32 Opt(Int32 a, Int32 b = 10) => a + b;
static void Split(Int32 v, out Int32 q, out Int32 r) { q = v / 3; r = v % 3; }
```

```csharp
Counter c = new Counter();
c.Changed += (Int32 v) => Console.WriteLine("changed " + v);
c.Count = 4;
Console.WriteLine(c[3] + " " + Counter.Twice(4));

Cfg cfg = new Cfg { Name = "x" };
Console.WriteLine(cfg.Name + cfg.Id + Cfg.Max);

Split(10, out Int32 d, out var r);
Console.WriteLine(Sum(1, 2, 3) + " " + Opt(1) + " " + Opt(b: 1, a: 2) + " " + d + " " + r);
```
```output
changed 4
12 8
x710
6 11 3 3 1
```

## Statements {#statements}

`if`, `while`, `do`, `for`, `foreach` (with deconstruction: `foreach (var (a, b) in pairs)`), `switch` (with `goto case`, `case T x when cond:`), `try`/`catch`/`finally` (with filters `when`), `throw`, `using` (a block, or a declaration that ends with the block, `await using` with `async`), `lock`, `return`, `break`, `continue`, `goto` and labels, `yield return`/`yield break`, `checked`/`unchecked` (a block or an expression), and local functions.

```csharp
Int32 k = 2;
switch (k)
{
    case 1: Console.WriteLine("one"); break;
    case 2: Console.WriteLine("two"); goto case 3;
    case 3: Console.WriteLine("three"); break;
}

try
{
    throw new Exception("boom");
}
catch (Exception ex) when (ex.Message == "boom")
{
    Console.WriteLine("caught");
}
finally
{
    Console.WriteLine("finally");
}

try { Int32 z = checked(Int32.MaxValue + k); }
catch (OverflowException) { Console.WriteLine("overflow"); }

Int32 i = 0;
again: i++;
if (i < 3) goto again;
Console.WriteLine(i);
```
```output
two
three
caught
finally
overflow
3
```

An iterator is a method that returns `IEnumerable<T>` and has `yield return`; a `using` declaration disposes the object at the end of its block.

```members
static IEnumerable<Int32> Evens(Int32 n)
{
    for (Int32 i = 0; i < n; i++)
        if (i % 2 == 0)
            yield return i;
}

public class Res : IDisposable
{
    String name;
    public Res(String name) { this.name = name; Console.WriteLine("open " + name); }
    public void Dispose() { Console.WriteLine("close " + name); }
}
```

```csharp
foreach (Int32 e in Evens(7))
    Console.Write(e + " ");
Console.WriteLine();

using (Res a = new Res("a")) { Console.WriteLine("in a"); }
using Res b = new Res("b");
Console.WriteLine("end");
```
```output
0 2 4 6 
open a
in a
close a
open b
end
close b
```

## Expressions {#expressions}

All the operators of C# are there, with `>>>` too: arithmetic, comparison, logic, `??`, `??=`, `?.`, `?[ ]`, `?:`, `as`, `is T`, `is T name`, `typeof`, `default` and `default(T)`, `checked`, `with`, casts, `throw` as an expression, and a tuple. A cast needs no `new`: `(Int32)o`. A lambda is `(Int32 a, Int32 b) => a + b`, or with no types when the delegate it is converted to has them: `(a, b) => a + b`, `x => x + 1`; it can be called at once: `((Int32 x) => x + 1)(2)`.

```csharp
Int32? n = null;
String s = null;
Console.WriteLine((n ?? 4) + " " + (s?.Length ?? -1));

Object o = 5;
if (o is Int32 v && v > 3)
    Console.WriteLine("big " + v);

Func<Int32, Int32, Int32> add = (a, b) => a + b;
Action<String> say = t => Console.WriteLine(t);
say("add=" + add(1, 2) + " " + ((Int32 x) => x + 1)(2));

Console.WriteLine((10 >>> 1) + " " + default(Int32) + " " + typeof(Int32).Name);
```
```output
4 -1
big 5
add=3 3
5 0 Int32
```

### Tuples {#tuples}

`(1, "x")` is a tuple; the items can have names, in the literal and in the type: `(Int32 Min, Int32 Max)`. A tuple is deconstructed into new variables (`var (a, b) = t;`, `(Int32 a, String b) = t;`) or into existing ones (`(a, b) = (b, a);`).

```members
static (Int32 Min, Int32 Max) MinMax(Int32[] a) { return (a[0], a[a.Length - 1]); }
```

```csharp
Int32[] arr = new Int32[] { 1, 2, 3 };
var mm = MinMax(arr);
var (lo, hi) = MinMax(arr);
(Int32 A, String B) t = (1, "x");
Int32 a = 3, b = 4;
(a, b) = (b, a);
Console.WriteLine(mm.Min + " " + mm.Max + " " + lo + " " + hi + " " + t.A + t.B + " " + a + " " + b);
```
```output
1 3 1 3 1x 4 3
```

## Generics {#generics}

Types and methods have type parameters with constraints (`where T : IComparable<T>, class, struct, new()`), `in` and `out` variance on interfaces, and the type arguments of a call are inferred (`Max2(3, 9)`). A parameter can be a constant: `struct Vec<Int32 N> where N >= 0 && N <= 8` (see `docs/const-generics.md`).

```members
public class Box<T> where T : IComparable<T>
{
    public T Value;
    public Box(T v) { Value = v; }
    public Boolean Bigger(T o) => Value.CompareTo(o) > 0;
}

static T Max2<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b;

public struct Vec<Int32 N> where N >= 0 && N <= 8
{
    public Int32[N] Items;
    public Int32 Size => N;
}
```

```csharp
Box<Int32> box = new Box<Int32>(5);
Vec<4> v;
Console.WriteLine(box.Bigger(3) + " " + Max2(3, 9) + " " + Max2("a", "b") + " " + v.Size);
```
```output
True 9 b 4
```

### Typedef {#typedef}

`typedef Name = Type;` gives another name to a type: the name is the type, not a new one. It can have parameters, and it can be a member of a namespace, of a type or of a method.

```csharp
typedef Ints = Int32[];
typedef Pair<A, B> = Tuple<A, B>;

Ints a = new Int32[3];
Pair<Int32, String> p = new Pair<Int32, String>(1, "one");
Console.WriteLine(a.Length + " " + p.Item2);
```
```output
3 one
```

### Local functions {#localfunctions}

A function that is written in a method has a return type, a name and a body, as a method has. It can use the variables of the method, and it can have type parameters.

```csharp
Int32 factor = 3;
Int32 Scale(Int32 x) => x * factor;
T Id<T>(T v) => v;
Console.WriteLine(Scale(5) + " " + Id<String>("id"));
```
```output
15 id
```

## References and inline arrays {#refs}

`ref` locals and `ref` returns are as in C# (`ref Int32 r = ref a[0];`, `static ref Int32 At(...) => ref a[i];`). An inline array is a fixed number of items that lives in the object, not in the heap: `Int32 buf[4];` declares one, `Int32[4]` is its type.

```members
static ref Int32 At(Int32[] a, Int32 i) => ref a[i];
static void Swap<T>(ref T a, ref T b) { T t = a; a = b; b = t; }
```

```csharp
Int32[] arr = new Int32[] { 1, 2, 3 };
At(arr, 1) = 20;
ref Int32 r = ref arr[0];
r = 9;

Int32 x = 1, y = 2;
Swap(ref x, ref y);

Int32 buf[4];
buf[2] = 8;
Console.WriteLine(arr[0] + " " + arr[1] + " " + x + y + " " + buf[2]);
```
```output
9 20 21 8
```

## Attributes {#attributes}

`[Name]`, `[Name(args, Prop = value)]` and a list `[A, B]` before a declaration; `[assembly: Name(...)]` at the root. An attribute is a class that ends with `Attribute`; generic attributes are read too.

```members
[AttributeUsage(AttributeTargets.Method)]
public class MarkAttribute : Attribute { }

static String Where([System.Runtime.CompilerServices.CallerMemberName] String member = "") { return "called from " + member; }

[Mark]
static String Caller() { return Where(); }
```

```csharp
Console.WriteLine(Caller());
```
```output
called from Caller
```

## The host {#host}

`csharp` is the language the others live in. A file says its languages with `using language X;` at its head, and the order is the priority: when two languages read the same code, the first wins. A file `.cs` has `csharp` last when it does not say it; a file `.ap` has no language until it says `using language csharp;`. A language that has to change what `csharp` reads (a keyword, a form of an expression) is written before it.

```text
import System;

using System;
using language patterns;
using language ranges;
using language csharp;
```

The languages are extensions of csharp by its **public rules** (`modules/compile/common.src`): `$expression`, `$primary`, `$operand`, `$statement`, `$member`, `$declaration`, `$type_name`, `$is_pattern`, `$case_label`, `$accessor`, `$new_init_item`, `$await_modifier`... A public rule has no alternatives of its own; `csharp` gives its forms (`$+primary: ... ;`) and another language adds its own with `$+primary: ... ;` and makes the same node, so that the compiler does not know which language wrote it. A language refers only to these rules and never to a private rule of `csharp` (they begin with `cs_`).

The languages that extend csharp:

| Language | Adds to csharp |
|---|---|
| `patterns` (`pat`) | `is null`, `is not T`, `is > 5`, `and`, `or`, property, positional and list patterns, `switch` expressions |
| `ranges` (`rng`) | `a[^1]`, `a[1..3]` |
| `collections` (`col`) | `[1, 2, ..xs]`, `["k"] = v`, nested initializers |
| `records` (`rec`) | `record Point(Int32 X, Int32 Y);` |
| `literals` | `$"..."`, `u8"..."`, here-documents, `json`/`xml` literals |
| `async` | `await`, `await foreach`, `await using`, `async` lambdas |
| `extensions` (`ext`) | the extension blocks of C# 14 |
| `dynamic` (`dyn`) | the type `dynamic` |
| `c` | pointers: `int*`, `&x`, `*p`, `p->x`, `stackalloc` |
| `modern` | the package of `patterns`, `records`, `collections`, `ranges`, `async`... |

A language that has a block, as `linq` and `loom`, reads its code between `<%lq ... %>` or after ``` ``lq ```, and the code of the method that has the block is `csharp`. The block of `c` is a statement: `<%c { int* p = &x; *p += 1; } %>`.

```csharp
Object o = null;
Int32[] arr = new Int32[] { 1, 2, 3, 4, 5 };
Int32 n = 5;
String size = n switch { > 3 => "big", _ => "small" };
Console.WriteLine((o is null) + " " + arr[^1] + " " + arr[1..3].Length + " " + size);

Int32 x = 5;
<%c { int* p = &x; *p += 1; } %>
Console.WriteLine(x);
```
```output
True 5 2 big
6
```

## Examples {#examples}

A list of shapes, an iterator and a generic method together:

```members
static Double TotalArea(List<IShape> shapes)
{
    Double sum = 0;
    foreach (IShape s in shapes)
        sum += s.Area();
    return sum;
}
```

```csharp
List<IShape> shapes = new List<IShape>();
shapes.Add(new Circle(1));
shapes.Add(new Circle(2));
Console.WriteLine(shapes.Count + " " + TotalArea(shapes));

Dictionary<String, Int32> counts = new Dictionary<String, Int32>();
String[] words = new String[] { "a", "b", "a" };
foreach (String w in words)
{
    Int32 c;
    if (!counts.TryGetValue(w, out c)) c = 0;
    counts[w] = c + 1;
}
Console.WriteLine(counts["a"] + " " + counts["b"]);
```
```output
2 15
2 1
```

## Errors {#errors}

The errors are told with a code, a message and the place in the file (`april run --diagnostics text`). The typical ones:

```text
error AP3200: variable "b" is not defined                       Console.WriteLine(b);
error AP5302: cannot implicitly convert type "String" to "Int32"   Int32 a = "x";
error AP5302: cannot implicitly convert type "Int64" to "Int32"    Int32 i = l;
error AP0003: expected ";"                                      Int32 a = 1
error AP3101: a variable named "a" is already defined in this scope
error AP3207: method "Foo" is not defined in type "System.String"  s.Foo();
error AP3206: member "Foo" is not defined in type "System.Int32"   i.Foo = 2;
error AP3201: type "List<System.Int32>" is not defined          (write using System.Collections;)
error AP3204: cannot determine the type of local variable "v"    var v;
error AP3223: the condition must be a Boolean, it is of the type "System.Int32"
error AP5101: "return" cannot be followed by an expression in a void method
error AP2205: "A" does not implement interface member "I.F()"
error AP2110: "Shape.ToString()": no suitable member found to override
error AP0011: this form of string is given by the language literals: write `using language literals;`
```

A file `.ap` without `using language csharp;` is told that the grammar of cs is missing. A run time error ends the program with `Unhandled exception: DivideByZeroException` (also `OutOfRangeException`, `InvalidCastException`).

## Limits {#limits}

- There is no `delegate` declaration and no `unsafe` block (pointers are the language `c`). `delegate Int32 Op(Int32 a);` is an error at the word `delegate` (it is followed by more errors).
- `using Name<T> = Type;` is not read: the aliases of types are `typedef`.
- The forms of the newer C# are languages of their own (`patterns`, `ranges`, `collections`, `records`, `literals`, `async`, `extensions`); without them `x is null`, `switch { }`, `a[^1]`, `$"..."` and `await` are errors.
- `Object` has no `ToString`, `Equals`, `GetHashCode`: use `IStringable` and `IEquality`; `override String ToString()` is an error (AP2110).
- `Object.ReferenceEquals` is `ObjectUtility.ReferenceEquals` (`using System.Utilities;`).
- An abstract class can be created with `new` (it is not an error today).
- A local variable cannot be returned by `ref`.
