<!-- test: import System; using System; using System.Collections; using language csharp; using language patterns; -->
# 语言 patterns {#summary}

`patterns` 是模式匹配语言：它给 C# 加上跟在 `is` 后面的模式、`switch` 表达式和 `case` 标签。有了它，`x is not null and > 5`、`o is String { Length: > 3 }`、`p is Point(0, var y)`、`list is [1, .., var last]` 和 `v switch { 1 or 2 => "low", _ => "high" }` 都是可以直接写的代码，编译器把它们降级为 C# 本来就有的比较、转换和调用。单独的 C#（语言 `csharp`）只有 `x is T` 和 `x is T name`。

名字：`patterns`（名字）、`pat`（别名）、`System.Compiler.Languages.Patterns`（全名）。用 `april lang document patterns` 阅读本文，用 `april lang document patterns --section syntax` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

在 `using language csharp;` 之后写 `using language patterns;`，然后在 `is` 后面写模式。`not`、`and`、`or` 用来组合模式。

```csharp
Object[] items = new Object[] { null, "hello", 7, 70, 'x' };

foreach (Object o in items)
{
    if (o is null)
        Console.WriteLine("null");
    else if (o is Int32 n and > 10)
        Console.WriteLine("big " + n);
    else if (o is not String and not Int32)
        Console.WriteLine("other");
    else
        Console.WriteLine("plain");
}
```
```output
null
plain
plain
big 70
other
```

## 语法 {#syntax}

模式的写法（`p` 和 `q` 是模式）：

| 写法 | 含义 |
|---|---|
| `null`、`5`、`-5`、`"a"`、`'a'`、`true` | 值等于该常量 |
| `> 5`、`>= 5`、`< 5`、`<= 5` | 比较 |
| `T`、`T name` | 类型测试；`T name` 同时声明变量 |
| `not p` | 取反（`not 5` 就是 `x != 5`） |
| `p and q`、`p or q` | `&&` 和 `||`；`not` 先于 `and` 结合，`and` 先于 `or` |
| `(p)` | 分组 |
| `_` | 弃元：永远为真 |
| `var name` | 用值的类型声明 `name`：永远为真 |
| `{ A: p, B.C: q }`、`T { A: p } name` | 属性模式：值不为 null（并且是 `T`），且每个成员都匹配各自的模式 |
| `(p, q)`、`T(p, q) name` | 位置模式：元组的各项，或 `Deconstruct` 给出的值，依次匹配 `p`、`q` |
| `[p, q]`、`[p, .., q]`、`[p, ..r]` | 列表模式：项数、每一项，以及用切片（`..`）表示任意个数的项 |

模式可以写在这些地方：

- `is` 之后：`x is p`；
- `switch` 表达式的分支：`value switch { p => result, p when condition => result, _ => result }`；被测的值是简单的操作数，所以 `a + b switch { ... }` 就是 `a + (b switch { ... })`；
- `switch` 语句 `case` 的标签：`case > 5:`、`case 1 or 2:`、`case String s when s.Length > 1:`。

`and`、`or`、`not` 只在模式里是关键字，其他地方是普通名字，所以变量仍然可以叫 `or`。`and` 之后的模式针对的是左边的模式留下的值：`o is Int32 and > 5` 比较的是转换后的 `Int32`。

## 宿主 {#host}

`patterns` 没有自己的运行程序：它填写 `modules/compile/common.src` 里的公共规则，C# 的编译器直接接收它产生的节点。

| common.src 的规则 | `patterns` 加入的内容 |
|---|---|
| `$is_pattern` | `$pat_top`：`is` 后面上述的全部写法（`csharp` 自己有的 `T` 和 `T name` 仍留在 `csharp`） |
| `$type_pattern` | `patterns` 用它表示属性模式和位置模式前面的类型（`T { ... }`、`T(...)`） |
| `$case_label` | `$pat_case`：作为 `case` 标签的模式 |
| `$operand` | `$pat_switch`：`switch` 表达式 |
| `$constant` | 用于模式里的常量 |

顺序是 `using language csharp; using language patterns;`：`csharp` 提供基本写法，`patterns` 再加上自己的。读取代码时，模式就被降级为系统的表达式（`==`、`<`、`is`、`&&`、`!` 等），不会再作为模式去编译；被测的值只求值一次。`switch` 表达式是一串条件表达式；没有分支匹配时抛出 `InvalidOperationException`。需要知道值的类型的模式（位置模式和列表模式），在类型已知时才展开。

## 范围与比较 {#ranges}

`and` 和 `or` 可以连接比较和常量。

```csharp
Int32[] values = new Int32[] { -3, 0, 5, 42 };

foreach (Int32 v in values)
{
    String name;
    if (v is < 0)
        name = "neg";
    else if (v is 0)
        name = "zero";
    else if (v is >= 1 and <= 9)
        name = "small";
    else
        name = "huge";
    Console.WriteLine(v + " " + name);
}

Char c = 'e';
Console.WriteLine(c is 'a' or 'e' or 'i');
Console.WriteLine(Int32.MaxValue is not (1 or 2));
```
```output
-3 neg
0 zero
5 small
42 huge
True
True
```

## 示例 {#examples}

带 `when` 和弃元的 `switch` 表达式：

```csharp
Object[] items = new Object[] { null, "abcd", "ab", 3, 99 };

foreach (Object o in items)
{
    String r = o switch
    {
        null => "none",
        String s when s.Length > 3 => "long " + s,
        String w => "short " + w,
        Int32 n and > 50 => "big",
        _ => "other"
    };
    Console.WriteLine(r);
}
```
```output
none
long abcd
short ab
other
big
```
属性模式，可以写成员路径：

```csharp
String text = "hello";
Console.WriteLine(text is { Length: > 3 });
Console.WriteLine(text is { Length: 1 or 2 });
Console.WriteLine(text is String { Length: 5 } t && t.Length == 5);
Item item = new Item("box", 3);
Console.WriteLine(item is { Size: 3, Name.Length: 3 });
Console.WriteLine(item is { Name: not null, Size: > 5 });
```
```output
True
False
True
True
False
```
位置模式，用于元组和有 `Deconstruct` 的类型：

```csharp
var t = (1, "a");
Console.WriteLine(t is (1, "a"));

Point p = new Point(0, 8);
if (p is Point(0, var y))
    Console.WriteLine("on the y axis at " + y);
Console.WriteLine(p is (> 0, _));

for (Int32 a = 1; a <= 7; a += 3)
{
    String r = (a, a * 2) switch
    {
        (1, 2) => "first",
        (> 5, _) => "late",
        _ => "other"
    };
    Console.WriteLine(r);
}
```
```output
True
on the y axis at 8
False
first
other
late
```
数组和 `List<T>` 上的列表模式：

```csharp
Int32[] numbers = new Int32[] { 1, 2, 3, 4, 5 };
Console.WriteLine(numbers is [1, .., 5]);
Console.WriteLine(numbers is [_, _]);

if (numbers is [var first, .., var last])
    Console.WriteLine(first + ".." + last);

List<Int32> list = new List<Int32>();
list.Add(10);
list.Add(20);
Console.WriteLine(list is [10, 20]);
Console.WriteLine(list is []);
```
```output
True
False
1..5
True
False
```
作为 `case` 标签的模式：

```csharp
Int32[] values = new Int32[] { 0, 4, 20 };

foreach (Int32 v in values)
{
    switch (v)
    {
        case 0:
            Console.WriteLine("zero");
            break;
        case > 0 and < 10:
            Console.WriteLine("small");
            break;
        default:
            Console.WriteLine("big");
            break;
    }
}

Object o = new Item("pen", 3);
switch (o)
{
    case Item { Size: 3 } i:
        Console.WriteLine("three " + i.Name);
        break;
    case String s when s.Length > 1:
        Console.WriteLine("string");
        break;
}
```
```output
zero
small
big
three pen
```
`not` 与分组：

```csharp
Object o = "text";
Console.WriteLine(o is not (Int32 or Int64));
Console.WriteLine(o is not null);
Int32 x = 7;
Console.WriteLine(x is not (1 or 2));
```
```output
True
True
True
```
示例用到的成员：

```members
class Item
{
    public String Name;
    public Int32 Size;
    public Item(String name, Int32 size) { Name = name; Size = size; }
}

class Point
{
    public Int32 X;
    public Int32 Y;
    public Point(Int32 x, Int32 y) { X = x; Y = y; }
    public void Deconstruct(out Int32 x, out Int32 y) { x = X; y = Y; }
}
```

## 错误 {#errors}

代码的错误就是 C# 的错误（`AP....`），位置在模式处。`patterns` 里典型的几种：

```text
x is (1, 2)         // x 是 Int32
AP3207: method "Deconstruct" is not defined in type "System.Int32"

t is (1, 2, 3)      // t 是两项的元组
AP5341: a positional pattern has 3 items, and the tuple has 2

o is [1]            // o 是 Object
AP5340: the type "Object" cannot be matched by this pattern: a positional pattern needs a tuple or a type that has Deconstruct, a list pattern a type that has Length or Count

s is { Foo: 1 }     // String 没有成员 Foo
AP3206: member "Foo" is not defined in type "System.String"

x is "a"            // x 是 Int32
AP5304: operator "==" is not defined for System.Int32, System.String

x is >              // 模式不完整
AP0003: expected "false"
```

`switch` 表达式的所有分支都不匹配时不是编译错误：程序运行时抛出异常 `InvalidOperationException`（例如 `5 switch { 1 => "a", 2 => "b" }`）。同一个 `switch` 表达式的两个分支不能声明同名变量（AP3101），第二个分支请换一个名字。

## 限制 {#limits}

- 作为 `case` 标签、不带名字的带类型位置模式，会被 `csharp` 当作方法调用：`case Point(0, 0):` 报错 `AP3207: method "Point" is not defined`（同时有警告 AP0008，说明代码被哪个语言接收）。请写上名字：`case Point(0, 0) p:`。`is` 之后的写法、`switch` 的分支和 `case (1, 2):` 没有这个歧义。
- 列表模式不能带名字（`[1, 2] name` 是语法错误），没有类型的位置模式也不能带名字。
- 列表是数组、`String`，或者有 `Length` 或 `Count` 以及 `Int32` 索引器的类型；`Span` 和只实现了 `IEnumerable<T>` 的类型不能用列表模式。切片 `..r` 是中间各项的一份拷贝。
- 位置模式看不到具名元组类型的项名：各项按 `Item1`、`Item2`... 读取。
- `switch (v) { case var x: }` 不能编译（变量的类型就是值的类型）；请写 `case Int32 x:`。
- 泛型 `where` 子句里的 `is` 不支持。
- 模式被降级为比较：不检查 `switch` 表达式的分支是否完整，也不检查某个分支是否被前面的分支遮住。
