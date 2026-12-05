<!-- test: import System; using System; using System.Collections; using System.Linq; -->
# 语言 linq {#summary}

`linq`（别名 `lq`）是查询语言：C# 代码里的块 `<%lq ... %>` 放一个查询表达式，写法和 C# 一样，例如 `from x in xs where x > 1 select x * 2`，编译器把它变成对 `System.Linq` 的调用（`Where`、`Select`、`OrderBy`、`GroupBy`、`Join` 等）。C# 方法里的变量就是查询里的变量，块的值是查询得到的序列。

名字：`linq`（名字）、`lq`（别名，也是它的文件扩展名）、`System.Compiler.Languages.Linq`（全名）。用 `april lang document linq` 阅读本文，用 `april lang document linq --section clauses` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

查询读取一个序列（数组、列表，任何 `IEnumerable<T>`），留下需要的项，得到一个新序列。代码里需要 `using System.Linq;`。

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

第二种写法 ``` ``lq ``` 没有结束标记：查询在查询表达式结束的地方结束（遇到不属于它的 `)`、`;` 或 `,`）。

```csharp
Int32[] xs = new Int32[] { 5, 1, 4, 2, 3 };
Console.WriteLine((``lq from x in xs orderby x descending select x).First());
```
```output
5
```

## 语法 {#syntax}

查询就是 C# 的查询表达式：以 `from` 开头，中间有任意多个子句，以 `select` 或 `group ... by` 结束；`into` 让查询用结果继续写下去。

```
from [类型] x in 源
    { from | let | where | join | orderby }
    ( select 表达式 | group 表达式 by 键 ) [ into y  ... ]
```

表达式都是 C# 的。子句的词（`from`、`in`、`where`、`select`、`let`、`join`、`on`、`equals`、`orderby`、`ascending`、`descending`、`group`、`by`、`into`）是上下文关键字：在可以开始或连接子句的地方是关键字，在需要表达式的地方是名字（变量可以叫 `by` 或 `select`）。`<%lq ... %>` 在 `%>` 处结束；``` ``lq ``` 在查询结束处结束。

### from {#from}

`from x in xs` 取 `xs` 的每一项；可以写类型，`from Int32 x in xs`，用来声明变量。多个 `from` 得到几个序列的积（`SelectMany`）。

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

### let 和 where {#let}

`let 名字 = 表达式` 把一个值和查询的变量放在一起；`where 条件` 留下条件为真的项。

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

`orderby 键` 按键排序；`descending` 倒序；多个键用逗号分开（第一个是主键）。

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

`join y in ys on x.Key equals y.Key` 把键相同的项配成对；加上 `into g`，一项对应的所有配对是组 `g`（分组连接）。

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

`group x by 键` 得到分组（`IGrouping<K, T>`）：每组有 `Key` 和它的项。查询到此结束；用 `into` 可以接着写。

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

`select ... into y`（或 `group ... into y`）用结果开始一个新的查询：后面的子句使用 `y`。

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

## 与宿主的关系 {#host}

查询是它所在的 C# 方法的一部分：方法的变量（`xs`、`shift`）就是查询的变量，块的值是一个 C# 表达式，类型是 `IEnumerable<T>`（惰性的：读取时才产生各项），所以它可以做参数、做 `foreach` 的源，或者调用 `.First()`、`.Count()`、`.ToArray()`。查询里可以有查询（`where x < (<%lq from y in ys select y %>).Max()`），语言 `c` 的代码里也可以有 `<%lq ... %>`。用到的库是 `System.Linq`：写 `using System.Linq;`。

```csharp
Int32[] xs = new Int32[] { 3, 1, 2 };
Int32 shift = 100;

Int32[] ys = (<%lq from x in xs orderby x select x + shift %>).ToArray();
Console.WriteLine(ys.Length + " " + ys[0] + " " + ys[2]);
```
```output
3 101 103
```

## 示例 {#examples}

奇数的平方和，按首字母统计单词个数：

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

## 错误 {#errors}

查询的错误和 C# 的错误一样，带有文件中的行和列：

```text
error AP0003: expected "in"                       from x xs select x
error AP0003: expected "select"                   from x in xs where x > 1
error AP3200: variable "y" is not defined         from x in xs select y
```

查询必须以 `select` 或 `group` 结束；缺了的话在查询的末尾报错。

## 限制 {#limits}

- 查询被翻译成对 `System.Linq` 的调用：没有 `Where` 或 `Select`（类型自己的方法或扩展方法）的源不能查询。`from` 子句里的类型用来声明变量，不会转换各项（对 `Object[]` 写 `from Int32 i in objects` 是错误）。
