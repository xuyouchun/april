<!-- test: import System; using System; using System.Collections; using System.Linq; using System.Threading; using System.Threading.Loom; using System.Threading.Tasks; -->
# 语言 loom {#summary}

`loom`（别名 `lm`）是并行计算语言：C# 代码里的块 `<%lm ... %>` 放一个对集合的流水线（`par xs | map (...) | sum`）、一个并行循环（`for i in 0 .. n par { ... }`）、并行的分支（`par { a; b }`）或一个任务（`spawn f(x)`），编译器把它变成对 `System.Threading.Loom.Par` 的调用，在机器的多个线程上运行。C# 方法里的变量就是块里的变量。

名字：`loom`（名字）、`lm`（别名，也是它的文件扩展名）、`System.Compiler.Languages.Loom`（全名）。用 `april lang document loom` 阅读本文，用 `april lang document loom --section for` 只看一节；`--lang en` 是英文版。设计见 `docs/loom-design.md`。

## 快速开始 {#quickstart}

代码里需要 `using System.Threading.Loom;`：块翻译出来的是 `Par` 的调用，阶段 `sum`、`avg`、`group by` 是这个命名空间里的扩展方法。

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

## 语法 {#syntax}

一个块是一个构造，它的值是一个表达式（有值的构造给出值；其余的是 `void` 调用，后面加 `;` 当语句用）。第二种写法 ``` ``lm ``` 在构造结束处结束。

| 构造 | 含义 |
|---|---|
| `par 源 \| 阶段 \| 阶段 ...` | 数据并行查询 |
| `for i in a .. b [step s] par { ... }`、`for x in items par { ... }`、`for (i, j) in a .. b by c .. d par { ... }` | 并行循环 |
| `par { a; b; ... }` | 并行分支（2 到 4 个） |
| `spawn 表达式`、`spawn { 语句 }`、`join 任务` | 任务，以及等待它 |

### 查询 {#queries}

`par xs` 是源（名字、成员、调用或下标），后面是用 `|` 连接的阶段。阶段里的表达式写在括号里：括号里的 `|` 是宿主的按位或。

| 阶段 | 含义 |
|---|---|
| `map (f)` `filter (p)` `flat (f)` | `.Map(f)` `.Filter(p)` `.Flat(f)` |
| `take (n)` `skip (n)` | `.Take(n)` `.Skip(n)` |
| `sort` `sort by (k)` `sort by (k) desc` | `.SortBy(x => x)` `.SortBy(k)` `.SortByDescending(k)` |
| `group by (k)` `distinct` | `.GroupBy(k)` `.Distinct()` |
| `scan (op, id)` `reduce (op, id)` | `.Scan(op, id)` `.Reduce(op, id)` |
| `sum` `min` `max` `avg` `count` | `.Sum()` `.Min()` `.Max()` `.Average()` `.Count` |
| `any (p)` `all (p)` `foreach (f)` `collect` | `.Any(p)` `.All(p)` `.ForEach(f)` `.Collect()` |

`par xs` 本身是 `Par.From(xs)`。产生一个值的阶段（`sum`、`reduce`、`count`、`any` 等）结束查询；`collect` 得到数组。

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

### 并行 for {#for}

```
for i in 0 .. n par { ... }                 [0, n)
for i in 0 .. n step 4 par { ... }
for x in items par { ... }
for (i, j) in 0 .. rows by 0 .. cols par { ... }       两个范围（不带 step）
```

分别是 `Par.For(a, b, i => {...})`、`Par.For(a, b, step, i => {...})`、`Par.ForEach(xs, x => {...})` 和 `Par.For2D(a, b, c, d, (i, j) => {...})`。循环体同时在多个线程上运行：不同的迭代不能写同一个位置（用每个 `i` 有一项的数组，或者 `Interlocked`）。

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

### 分支和任务 {#tasks}

`par { ... }` 把体里的每条语句当作一个分支运行（一个块 `{ }` 是一个分支）：2 到 4 个分支，一起结束（`Par.Do`）。

`spawn 表达式` 启动一个有值的任务（`Task<T>`），`join 任务` 等待它并给出值。`spawn { 语句 }` 是没有值的任务（`Task`），用 `Par.Wait(task)` 等待。（库里把无值的版本叫 `Start`、`Wait`，不叫 `Spawn`、`Join`：C# 的重载选择会把它们当成另一个。）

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

## 与宿主的关系 {#host}

块是它所在的 C# 方法的一部分：方法的变量就是块的变量，lambda 和循环体可以读写它们，在线程方面要像平时一样小心。用到的库是 `System.Threading.Loom`：要写 `using`。语言可以嵌套：`lm` 里写 `lq`，`lq` 里写 `lm`，`lm` 里写 `lm`。

```csharp
List<Int32> three = new List<Int32>();
three.Add(1); three.Add(2); three.Add(3);

Int32[] doubled = <%lm par three | map (x => x * 2) | collect %>;
Console.WriteLine((<%lq from x in doubled select x + 1 %>).Sum());
```
```output
15
```

## 示例 {#examples}

并行求平方和，用并行循环填一张表：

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

## 错误 {#errors}

代码的错误和 C# 的错误一样。并行循环的某次迭代抛出的异常，会在循环结束处以 `AggregateException` 再抛出。翻译阶段的限制（`par { }` 的分支数、两个范围的循环带 `step`）现在是带消息的异常，不是带位置的诊断。

## 限制 {#limits}

设计稿里这些还没做：`with { ... }` 选项、`acc`、`atomic`、`stop`、`pipeline`、`kernel`、`team`、数据竞争检查、`join all/any`、`loom { }` 块和 `yield`。
