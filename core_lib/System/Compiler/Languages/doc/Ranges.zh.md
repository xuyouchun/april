<!-- test: import System; using System; using System.Collections; using language ranges; using language csharp; -->
# 语言 ranges {#summary}

`ranges`（别名 `rng`）给 C# 加上从末尾数的索引 `^1` 和项的范围 `1..3`。`^1` 是表达式的操作数，范围写成索引的参数或放在括号里，所以既是值（`Index`、`Range`），也是索引的参数（裸的 `1..3` 不是范围：`..` 也被 `lm` 和 `collections` 读取）：`a[^1]` 是最后一项，`a[1..3]` 是数组、字符串或列表的一段切片。

名字：`ranges`（名字）、`rng`（别名）、`System.Compiler.Languages.Ranges`（全名）。用 `april lang document ranges` 阅读本文，用 `april lang document ranges --section syntax` 阅读其中一节；`--lang zh` 是中文版。

## 快速开始 {#quickstart}

在 `using language csharp;` 之前写 `using language ranges;`。之后 `^k` 是倒数第 k 项，`a..b` 是从 `a` 到 `b`（不含 `b`）的各项。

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

## 语法 {#syntax}

```text
^k                       从末尾数的 Index（^1 是最后一项）
a..b   a..   ..b   ..    Range；端点可以是 ^k：^3..^1、1..^1
```

范围的端点是简单表达式：数字、名字、调用、成员，或括号里的表达式。和 C# 一样，范围的优先级高于 `*` 和 `+`，所以 `(1..n - 1)` 是 `((1..n) - 1)`：要写 `(1..(n - 1))`。`a[x]` 的含义取决于 `x` 的类型：

| `x` | 对象 | 结果 |
|-----|------|------|
| `Index` | 数组、字符串、列表，或有 `Length`（或 `Count`）和 `Int32` 索引器的类型 | 该项；它也是变量（`a[^1] = v`、`a[^2] += 1`、`a[^1]++`） |
| `Index` | 有索引器 `this[Index]` 的类型 | 调用该索引器 |
| `Range` | 数组、字符串、列表 | 该段的副本（新对象） |
| `Range` | 有 `Slice(Int32 start, Int32 length)` 和 `Length`（或 `Count`），或有索引器 `this[Range]`（`Span`）的类型 | 调用它们（`Span` 不复制） |

省略的端点表示开头或末尾：`..3` 是 `0..3`，`2..` 是 `2..^0`，`..` 是全部。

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

## 宿主 {#host}

`ranges` 是一个 C++ 语言，它把自己的模式加到 `modules/compile/common.src` 的公共规则 `$+operand` 上（`^k` 和范围都是操作数），代码随后由 `csharp` 编译：类型、转换和错误都是 C# 的。文件里的顺序是 `using language ranges;` 在 `using language csharp;` 之前。`ranges` 属于包 `modern`。没有 `using language ranges;` 时 `a[^1]` 无法读入；C# 本身有调用形式 `a[Index.FromEnd(1)]` 和 `a[new Range(1, 3)]`。

和语言 `collections` 一起用时，`[..a]` 是 `a` 的展开，不是范围 `..a`。

```csharp
Int32[] a = new Int32[] { 1, 2, 3, 4, 5 };
Console.WriteLine(a[Index.FromEnd(2)] + " " + a[new Range(1, 3)].Length);
```
```output
4 2
```

## 示例 {#examples}

程序里的类型可以自己接收位置：写 `Index`、`Range` 的索引器，或写 `Count`、索引器和 `Slice`：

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

Bag 有 `Count`、`Int32` 索引器和 `Slice`，所以能用 `^1` 和 `1..3`：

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

从末尾数的索引是普通变量：可以赋值和修改。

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

切片是副本，修改它不会改变源；列表的切片还是列表。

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

端点可以是表达式，范围可以用在 `foreach`、实参里，也可以再切一次。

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

`Span` 的切片不复制：

```csharp
Span<Int32> span = new Int32[] { 1, 2, 3, 4, 5 };
Span<Int32> mid = span[1..3];
mid[0] = 77;
Console.WriteLine(span[1] + " " + mid.Length + " " + span[^1]);
```
```output
77 2 5
```

## 错误 {#errors}

```text
error AP3229: a range cannot be assigned: it is a value that is read
error AP3227: the type "Shelf" cannot be taken by an index from the end: it has no indexer of an Index, and no Length or Count
error AP3228: an index from the end of an expression that does something is evaluated twice: assign the expression to a variable first
```

例如：`a[1..2] = new Int32[] { 5 };` 是 AP3229；`Make()[^1]` 中 `Make()` 返回程序里有 `Count` 和索引器的类型时是 AP3228；`shelf[^1]` 中 `Shelf` 只有 `Int32` 索引器时是 AP3227。

## 限制 {#limits}

- 数组、字符串和列表的切片是副本，和 C# 一样；`Span` 不复制。
- 对有 `Slice` 但没有 `Range` 索引器的结构体写 `a[1..3]` 是错误。
- `Count` 加 `Slice` 这类形式会对索引的对象（以及不是写成 `1..3` 的范围）求值两次：它必须不做任何事（名字、成员、索引）。
- 未实现：对象初始化器里的 `Index`（`new T { [^1] = v }`）、多维数组的范围、模式里的 `^`。
