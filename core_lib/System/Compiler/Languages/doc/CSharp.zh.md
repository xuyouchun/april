<!-- test: import System; using System; using System.Collections; using language patterns; using language ranges; using language csharp; -->
# 语言 csharp {#summary}

`csharp` 是 april 的主语言：april 读取的 C#，类型用 `System` 里的名字书写（`Int32`、`String`、`Boolean`），程序的入口是标有 `[EntryPoint]` 的方法，配套的是 april 自己的库。代码的形态就是 C#（类、结构、接口、枚举、泛型、lambda、属性、事件、`foreach`、`try`、`switch` 等），april 的其他语言都在它的基础上扩展：`c` 增加指针，`linq` 增加查询，`patterns`、`ranges`、`collections`、`records`、`async` 等增加较新 C# 的写法。

名称：`csharp`（名称）、`cs`（别名）、`System.Compiler.Languages.CSharp`（全名）。用 `april lang document csharp` 阅读本文档，用 `april lang document csharp --section host` 阅读其中一节；`--lang zh` 是中文版。

## 快速开始 {#quickstart}

一个程序是一个文件：有用于库的 `import`、用于名字的 `using`，以及一个带有标记 `[EntryPoint]` 的静态方法的类。本文的示例是同一个类 `Program` 的静态方法的方法体；它们用到的代码在 `members` 块里。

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

变量、循环和字符串与 C# 相同。类型名是库里的名字（`Int32`、`Int64`、`Double`、`String`、`Boolean`、`Char` 等），C# 的关键字（`int`、`string`、`bool`）同样可以读。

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

## 语法 {#syntax}

文法是一个文本 `modules/lang_cs/text.src`，采用 april 的 pattern 格式（`docs/patterns.md`）。概括如下：

```text
file         = import* using* declaration*
declaration  = namespace | type | typedef | [assembly: Attribute(...)]
type         = attributes modifiers (class | struct | interface) Name<T...> : bases where... { member* }
             | attributes modifiers enum Name : Base { A = 1, B, ...; member* }
member       = method | property | indexer | event | field | operator | constructor | nested type | typedef
statement    = block | if | while | do | for | foreach | switch | try | using | lock | return | break | continue
             | throw | goto | label: | yield | local function | variable | deconstruction | expression ;
```

熟悉 C# 的读者会发现这些不同：

| C# | april |
|---|---|
| `delegate R F(A a);` | 没有 `delegate`：类型是 `Delegate<R, A>`（返回类型在前），`Func`、`Action` 是它的名字 |
| `using Name = Type;`（类型别名） | `typedef Name = Type;`（`using Name = ...` 用于命名空间） |
| `object.ToString()`、`Equals`、`GetHashCode` | `Object` 没有虚成员：实现 `IStringable`、`IEquality`（见“类型”一节） |
| `$"x={x}"`、`u8"..."`、原始字符串 | 语言 `literals` |
| `x is null`、`x is not T`、`switch` 表达式 | 语言 `patterns` |
| `a[^1]`、`a[1..3]` | 语言 `ranges` |
| `[1, 2, ..xs]`、`["k"] = v` | 语言 `collections` |
| `record`、`await`、扩展块 | 语言 `records`、`async`、`extensions` |
| `int*` 与 `unsafe` | 语言 `c` |
| `Int32 buf[16]`、`Int32[4]` | 内联数组（april 特有） |

### 程序 {#program}

入口是带有属性 `[EntryPoint]` 的静态方法。文件以 `import`（代码需要的程序集）和 `using`（命名空间）开头；`using static` 和 `using Alias = Namespace;` 也可以用。

### 库的类型 {#library}

`Int32` 与 `int` 是同一个类型，`String` 与 `string` 也是。集合在 `System.Collections` 里（`List<T>`、`Dictionary<K, V>`、`HashSet<T>` 等）；写了 `List<Int32>` 却没有 `using System.Collections;` 的程序会得到 AP3201（见“错误”一节）。

## 类型 {#typesdecl}

类、结构、接口和枚举与 C# 相同：字段、方法、属性（`get`、`set`、`init`、`=>`）、索引器、事件、运算符、转换、构造函数、嵌套类型，以及 `abstract`、`virtual`、`override`、`sealed`、`static`、`partial`、`readonly`、`const`、`required`。类型声明在命名空间里（`namespace A.B { ... }` 或 `namespace A.B;`）或另一个类型里。嵌套类型默认是私有的：作为接口、基类或签名里的类型使用时要写 `public`。

一个不同之处是所有对象的基：`Object` 没有可以重写的 `ToString`、`Equals`、`GetHashCode`。任何对象都有的函数（`ToString`、`Equals`、`HashOf`、`Format`、`ReferenceEquals`）在 `System.Utilities.ObjectUtility` 里；想要自己实现的类型实现接口 `IStringable`（`String ToString()`）、`IEquality`（`Equals`、`GetHashCode`）。`Console.WriteLine(x)` 使用 `IStringable`。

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

## 成员 {#members}

属性有访问器（`get`、`set`、`init`）或表达式体；事件有 `add` 和 `remove`，或是类似字段的事件；索引器是 `this[...]`。方法可以有表达式体（`=> expr;`）、默认值、`params`、`ref`、`out`、`in` 和命名实参（`f(b: 1, a: 2)`）；`out` 变量可以在调用处声明（`out var v`）。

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

## 语句 {#statements}

`if`、`while`、`do`、`for`、`foreach`（可解构：`foreach (var (a, b) in pairs)`）、`switch`（有 `goto case`、`case T x when cond:`）、`try`/`catch`/`finally`（有过滤器 `when`）、`throw`、`using`（块，或到块结束的声明；配合 `async` 有 `await using`）、`lock`、`return`、`break`、`continue`、`goto` 与标签、`yield return`/`yield break`、`checked`/`unchecked`（块或表达式），以及局部函数。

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

迭代器是返回 `IEnumerable<T>` 并含有 `yield return` 的方法；`using` 声明在其所在块结束时释放对象。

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

## 表达式 {#expressions}

C# 的所有运算符都在，还有 `>>>`：算术、比较、逻辑、`??`、`??=`、`?.`、`?[ ]`、`?:`、`as`、`is T`、`is T name`、`typeof`、`default` 与 `default(T)`、`checked`、`with`、强制转换、作为表达式的 `throw`，以及元组。强制转换不需要 `new`：`(Int32)o`。lambda 写成 `(Int32 a, Int32 b) => a + b`；当它转换成的委托有类型时可以省略类型：`(a, b) => a + b`、`x => x + 1`；也可以立即调用：`((Int32 x) => x + 1)(2)`。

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

### 元组 {#tuples}

`(1, "x")` 是元组；项可以有名字，在字面量里和类型里都可以：`(Int32 Min, Int32 Max)`。元组可以解构到新变量（`var (a, b) = t;`、`(Int32 a, String b) = t;`）或已有变量（`(a, b) = (b, a);`）。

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

## 泛型 {#generics}

类型和方法有类型参数和约束（`where T : IComparable<T>`、`class`、`struct`、`new()`），接口上有 `in`、`out` 变体，调用的类型实参会被推断（`Max2(3, 9)`）。参数也可以是常量：`struct Vec<Int32 N> where N >= 0 && N <= 8`（见 `docs/const-generics.md`）。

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

`typedef Name = Type;` 给类型另起一个名字：这个名字就是该类型，不是新类型。它可以带参数，可以是命名空间、类型或方法的成员。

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

### 局部函数 {#localfunctions}

写在方法里的函数，和方法一样有返回类型、名字和函数体。它可以使用方法的变量，也可以有类型参数。

```csharp
Int32 factor = 3;
Int32 Scale(Int32 x) => x * factor;
T Id<T>(T v) => v;
Console.WriteLine(Scale(5) + " " + Id<String>("id"));
```
```output
15 id
```

## 引用与内联数组 {#refs}

`ref` 局部变量和 `ref` 返回与 C# 相同（`ref Int32 r = ref a[0];`、`static ref Int32 At(...) => ref a[i];`）。内联数组是固定个数的项，存放在对象里而不是堆上：`Int32 buf[4];` 声明一个，`Int32[4]` 是它的类型。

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

## 属性（Attribute） {#attributes}

声明前可写 `[Name]`、`[Name(args, Prop = value)]` 和列表 `[A, B]`；在文件根部写 `[assembly: Name(...)]`。属性是以 `Attribute` 结尾的类；泛型属性也可以读。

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

## 宿主 {#host}

`csharp` 是其他语言所寄居的语言。文件在开头用 `using language X;` 说明它的语言，顺序就是优先级：两个语言读同一段代码时，在前的获胜。`.cs` 文件没有写明时，`csharp` 排在最后；`.ap` 文件在写 `using language csharp;` 之前没有任何语言。需要改变 `csharp` 所读内容的语言（关键字、某种表达式形式）要写在它前面。

```text
import System;

using System;
using language patterns;
using language ranges;
using language csharp;
```

这些语言通过 **公共规则**（`modules/compile/common.src`）扩展 csharp：`$expression`、`$primary`、`$operand`、`$statement`、`$member`、`$declaration`、`$type_name`、`$is_pattern`、`$case_label`、`$accessor`、`$new_init_item`、`$await_modifier` 等。公共规则自己没有分支；`csharp` 给出它的形式（`$+primary: ... ;`），其他语言用 `$+primary: ... ;` 加上自己的形式，并生成相同的节点，所以编译器不知道代码是哪个语言写的。语言只引用这些规则，从不引用 `csharp` 的私有规则（以 `cs_` 开头）。

扩展 csharp 的语言：

| 语言 | 给 csharp 增加 |
|---|---|
| `patterns`（`pat`） | `is null`、`is not T`、`is > 5`、`and`、`or`，属性、位置和列表模式，`switch` 表达式 |
| `ranges`（`rng`） | `a[^1]`、`a[1..3]` |
| `collections`（`col`） | `[1, 2, ..xs]`、`["k"] = v`、嵌套初始化器 |
| `records`（`rec`） | `record Point(Int32 X, Int32 Y);` |
| `literals` | `$"..."`、`u8"..."`、here-document、`json`/`xml` 字面量 |
| `async` | `await`、`await foreach`、`await using`、`async` lambda |
| `extensions`（`ext`） | C# 14 的扩展块 |
| `dynamic`（`dyn`） | 类型 `dynamic` |
| `c` | 指针：`int*`、`&x`、`*p`、`p->x`、`stackalloc` |
| `modern` | 包含 `patterns`、`records`、`collections`、`ranges`、`async` 等的包 |

有代码块的语言，如 `linq` 和 `loom`，它们的代码写在 `<%lq ... %>` 之间或 ``` ``lq ``` 之后，而含有该块的方法的代码是 `csharp`。`c` 的块是一条语句：`<%c { int* p = &x; *p += 1; } %>`。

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

## 示例 {#examples}

形状列表、迭代与泛型方法放在一起：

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

## 错误 {#errors}

错误带有代码、消息和在文件中的位置（`april run --diagnostics text`）。典型的有：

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

没有 `using language csharp;` 的 `.ap` 文件会被告知缺少 cs 的文法。运行时错误会让程序以 `Unhandled exception: DivideByZeroException` 结束（还有 `OutOfRangeException`、`InvalidCastException`）。

## 限制 {#limits}

- 没有 `delegate` 声明，也没有 `unsafe` 块（指针是语言 `c`）。`delegate Int32 Op(Int32 a);` 会在 `delegate` 这个词处报错（后面还会跟着更多错误）。
- 不读 `using Name<T> = Type;`：类型别名是 `typedef`。
- 较新 C# 的写法是各自独立的语言（`patterns`、`ranges`、`collections`、`records`、`literals`、`async`、`extensions`）；没有它们时，`x is null`、`switch { }`、`a[^1]`、`$"..."` 和 `await` 都是错误。
- `Object` 没有 `ToString`、`Equals`、`GetHashCode`：用 `IStringable` 和 `IEquality`；`override String ToString()` 是错误（AP2110）。
- `Object.ReferenceEquals` 是 `ObjectUtility.ReferenceEquals`（`using System.Utilities;`）。
- 抽象类可以用 `new` 创建（目前不报错）。
- 局部变量不能按 `ref` 返回。
