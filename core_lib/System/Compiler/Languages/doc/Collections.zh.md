<!-- test: import System; using System; using System.Collections; using language collections; using language csharp -->
# 语言 collections {#summary}

`collections`（别名 `col`）给 C# 增加两种写法：集合表达式 `[1, 2, ..a]`，以及对象初始化器的新形式 `new T { ["k"] = 1, Inner = { X = 2 } }`。集合表达式本身没有类型：编译器按所在位置需要的类型来生成集合（数组、`List<T>`、`HashSet<T>`、`Dictionary<K, V>` 等）；没有任何位置要求类型时（`[1, 2].Length`、`var a = [1, 2]`、`foreach (var x in [1, 2])`）它就是由各项组成的数组。

名字：`collections`（名字）、`col`（别名）、`System.Compiler.Languages.Collections`（全名）。用 `april lang document collections` 阅读本文，用 `april lang document collections --section syntax` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

写上 `using language collections;`（与 `using language csharp;` 一起使用），在有明确类型的位置用 `[ ... ]` 表示集合。

```csharp
List<Int32> list = [1, 2, 3];
Int32[] array = [4, 5];
Console.WriteLine(list.Count + " " + array.Length + " " + array[1]);
```
```output
3 2 5
```

## 语法 {#syntax}

```text
[ item, item, ... ]            item = expression | ..collection | key : value
Name = { item, ... }           the items of the member Name (in new T { ... })
[key] = value                  the indexer is set (in new T { ... })
```

集合表达式：`[]` 是空集合；`1` 是一个值；`..a` 把 `a`（任何 `IEnumerable<T>`）的所有项加进来；`k: v` 是字典的一个键值对。末尾允许多一个逗号。

### 需要的类型 {#target}

类型来自上下文：声明的变量、字段、参数、返回值，或另一个集合表达式的项。数组是经过列表生成的。其他可以生成的类型有：`HashSet<T>`（任何是 `ICollection<T>` 或 `ISet<T>` 且有无参构造函数的类）、`IEnumerable<T>` 和 `IList<T>`（按 `List<T>` 生成）、`Span<T>`，以及 `Dictionary<K, V>` / `IDictionary<K, V>`。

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

### 展开 {#spread}

`..a` 把 `a` 的各项放在它所在的位置；项的顺序就是书写的顺序。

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

### 字典 {#dictionary}

`key: value` 生成一个键值对；`..d` 加入另一个字典的所有键值对。同一个键写两次，保留最后一个值。

```csharp
Dictionary<String, Int32> d1 = ["a": 1, "b": 2];
Dictionary<String, Int32> d2 = ["z": 0, ..d1, "a": 10];
Console.WriteLine(d2.Count + " " + d2["a"] + " " + d2["b"] + " " + d2["z"]);
```
```output
3 10 2 0
```

### 参数与返回值 {#arguments}

参数、返回值和字段同样能给出类型。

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

### 对象初始化器 {#initializers}

在 `new T { ... }`（C# 的写法）里有两种新的项。`[k] = v` 设置索引器（两个键的索引器写 `[a, b] = v`）。`Name = { items }` 针对 `Name` 已经有的对象（不会重新创建）：`Name = { X = 2 }` 就是 `target.Name.X = 2`，`Name = { 4, 5 }` 就是 `target.Name.Add(4)`、`target.Name.Add(5)`。里面的项是同样的形式，所以可以嵌套。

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

## 与宿主的关系 {#host}

这两种语言一起使用：`using language csharp; using language collections;`。它没有自己的代码块：它向 `modules/compile/common.src` 的公共规则中添加内容。`$col_list` 是 `$operand` 的一个备选（所以 C# 需要操作数的地方都可以写 `[ ... ]`），`$col_index_init` 和 `$col_nested_init` 加到 `$new_init_item`（`new T { ... }` 里的项）上，C# 用自己的形式（`A = 1`、`{ k, v }`、一个值）填充这条规则。词：`..` 和 `:` 只在 `[ ]` 里使用；没有上下文关键字。结果是 C# 的节点，所以类型、转换和错误都与 C# 一样。包 `modern` 包含这个语言，所以 `using language modern;` 也能用。

```csharp
Dictionary<String, List<Int32>> g = ["a": [1, 2], "b": []];
Console.WriteLine(g["a"].Count + " " + g["b"].Count);
```
```output
2 0
```

## 示例 {#examples}

用展开连接列表，以及在一个表达式里生成表：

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

没有位置要求类型时，集合表达式就是由各项组成的数组：可以对它取成员，`var` 取它的类型，`foreach` 也可以遍历它。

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

## 错误 {#errors}

错误带有文件中的行号和列号：

```text
error AP3204: cannot determine the type of local variable "a"                      var a = [];
error AP3225: a collection expression cannot be made for the type "System.Int32":
              it is not a collection                                               Int32 b = [1];
error AP3225: ... "System.Collections.Queue<System.Int32>": it is not an
              ICollection<E>, nor an ISet<E>                                       Queue<Int32> q = [1];
error AP3208: no overload of method "WithRange" ... matches the call               List<Int64> k = [..intList];
```

## 限制 {#limits}

- 集合表达式本身没有类型。没有位置要求类型时（`[1, 2].Length`、`var x = [1];`、`foreach (var x in [1, 2])`）它是由各项组成的数组，所以各项需要有共同类型；`[]`（没有项）、字典表达式（`[k: v]`）和展开的不是数组或单个类型参数的集合，在这些位置是错误。
- 数组是经过 `List<T>` 生成的（两次分配）。
- 只有 `Add` 方法、而不是 `ICollection<T>`、`ISet<T>` 或 `IDictionary<K, V>` 的类型不能生成（`Queue`、`Stack`、`LinkedList`）。
- 两个重载都能由集合表达式生成时是歧义（没有“更好的转换”规则）。
- 展开的项是 `IEnumerable<E>`（不是 `Span`），项只做隐式转换（`[..intList]` 给 `List<Int64>` 不能生成）。
