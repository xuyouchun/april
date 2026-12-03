# Loom：并行计算的嵌入式语言（设计稿）

库：命名空间 `System.Threading.Loom`，入口类 `Par`。

状态：库已实现（`System.Threading.Loom`）；语言前端做了第一部分，见 [lang-lm.md](lang-lm.md)。**前端的形式和本文不同**：不是宿主语言里的 `loom { }` 规则，而是和 lq 一样的嵌入语言 `<%lm ... %>`（别名 `loom`），一个嵌入是一个构造。本文的构造里，lang-lm.md 的“还没有的”一节列出的还是提案，其余已实现。库里无值的 `Spawn`、`Join` 改叫 `Start`、`Wait`（编译器的重载选择会取错）。

## 1. 目标和边界

- Loom 不是独立的语言和程序集，它和 lq 一样**嵌入**在宿主语言（C# 前端）的表达式和语句里，由前端翻译成宿主语言的 AST，再走现有的编译、JIT、native 流程。
- Loom 的每一种语法**只翻译成库方法的调用**（加上 lambda 和局部函数），编译器内核不增加新节点、不增加 april 的关键字。Loom 的关键字只在 `loom { ... }` 里有效（上下文关键字），宿主代码里 `par`、`spawn`、`join` 仍然是普通标识符。
- 目标是把常见的并行模式写短、写对：数据并行、归约、扫描、任务并行、流水线、分块 kernel。
- 并行的正确性靠**静态检查**（数据竞争、归约语义）加库的运行时语义，不靠约定。

挂进 C# 前端的方式照 lq：由前端的一条规则识别 `loom`，交给 Loom 的子文法解析，产出的节点是 lambda、局部函数、方法调用。这里没有重新核对 lq 的挂接点，实现前要先看一遍 lq 的 builder。

## 2. 总览

```csharp
Double[] xs = ...;
Double mean = loom {
    // 数据并行流水线 + 归约
    par xs | map (x => x * x) | filter (x => x > 1.0) | sum
} / xs.Length;

loom {
    // 并行 for，带线程局部累加器
    acc hits: Int64 = 0 with +;
    for i in 0 .. n par with { chunk: 4096 } {
        if (Inside(Sample(i))) hits += 1;
    }
    yield hits;                       // loom 块的值
}
```

Loom 块里有三类东西：

1. **宿主语句和宿主表达式**：原样保留（变量、调用、`if`、`while` 等）。
2. **Loom 构造**：`for ... par`、`par { }`、`spawn`、`join`、管道 `|`、`acc`、`atomic`、`pipeline`、`kernel`、`team`。
3. **选项**：`with { ... }`，翻译成 `LoomOptions` 对象。

`loom { ... }` 是表达式时，值由 `yield expr;` 给出（没有 `yield` 则为 void）。

## 3. 语法

记法：`[x]` 可选，`{x}` 重复，`a | b` 选择，`'..'` 终结符，`<host-expr>` 是宿主表达式，`<host-stmt>` 是宿主语句。

```
loom_block   = 'loom' [options] '{' { loom_item } '}'
loom_item    = acc_decl | par_for | par_do | task_stmt | pipeline_decl
             | kernel_decl | team_stmt | atomic_stmt | stop_stmt | yield_stmt
             | par_query ';' | <host-stmt>
options      = 'with' '{' option { ',' option } '}'
option       = name ':' <host-expr>
```

### 3.1 范围

```
range        = <host-expr> '..' <host-expr> [ 'step' <host-expr> ]     // 半开区间 [a, b)
             | <host-expr> '..=' <host-expr> [ 'step' <host-expr> ]    // 闭区间
```

范围只在 Loom 里有意义，翻译时展开成起点、终点、步长三个整数。

### 3.2 并行 for

```
par_for      = 'for' pattern 'in' source 'par' [options] block
pattern      = name | '(' name { ',' name } ')'
source       = range | <host-expr>                    // 数组、集合、IEnumerable
             | source 'by' source                     // 二维、三维范围
block        = '{' { loom_item } '}'
```

```csharp
for i in 0 .. n par { c[i] = a[i] + b[i]; }                 // 一维
for x in items par { Process(x); }                         // 集合
for (i, j) in 0 .. rows by 0 .. cols par { m[i, j] = F(i, j); }   // 二维
```

翻译：

| 写法 | 翻译 |
|---|---|
| `for i in a .. b par {...}` | `Par.For(a, b, i => {...}, opts)` |
| `... step s` | `Par.For(a, b, s, i => {...}, opts)` |
| `for x in xs par {...}` | `Par.ForEach(xs, x => {...}, opts)` |
| `for (i, j) in r1 by r2 par {...}` | `Par.For2D(r1.from, r1.to, r2.from, r2.to, (i, j) => {...}, opts)` |
| 带 `acc` | `Par.For(a, b, init, (i, local) => {...}, merge, opts)`，见 3.3 |

循环体里的 `break` 不允许，用 `stop;`（见 3.8）；`continue` 等于结束本次迭代，翻译成 `return`。

### 3.3 累加器 `acc`

并行循环里修改共享变量是数据竞争。Loom 只允许两种安全的写法：下标是循环变量本身的元素写入（3.9 的规则），或者写入 `acc`。

```
acc_decl     = 'acc' name ':' type [ '=' <host-expr> ] 'with' reducer ';'
reducer      = '+' | '*' | 'min' | 'max' | 'and' | 'or' | 'xor'
             | '(' <host-expr> ',' <host-expr> ')'     // (合并函数, 单位元)，函数要求满足结合律
```

```csharp
acc sum: Double = 0 with +;
acc best: Int32 = Int32.MinValue with max;
for i in 0 .. n par { sum += x[i]; best = i; }       // best 取最大
```

- `acc` 变量在每个工作线程上有一份局部值，初始为单位元，循环结束后按 reducer 合并回外层变量（外层的初值参与合并）。
- 在循环体里只能用 reducer 对应的复合运算写它（`+=` 对应 `with +`，`max` 用赋值，自定义函数用 `name = F(name, v)` 的形式）。读它只能看到本线程的局部部分和，读到的值没有意义，编译器给出警告。
- 翻译成 `Parallel`-风格的“线程局部状态”重载：`Par.For<L>(a, b, () => identity, (i, ref L local) => {...}, local => merge(ref total, local), opts)`；多个 `acc` 打包成一个局部状态结构。

### 3.4 并行查询（数据并行管道）

```
par_query    = 'par' source { '|' stage }
stage        = 'map' '(' lambda ')'
             | 'filter' '(' lambda ')'
             | 'flat' '(' lambda ')'                 // flatMap
             | 'take' '(' <host-expr> ')' | 'skip' '(' <host-expr> ')'
             | 'sort' [ 'by' '(' lambda ')' ] [ 'desc' ]
             | 'group' 'by' '(' lambda ')'
             | 'distinct'
             | 'scan' '(' reducer ')'                // 前缀和
             | terminal
terminal     = 'sum' | 'count' | 'min' | 'max' | 'avg' | 'any' '(' lambda ')' | 'all' '(' lambda ')'
             | 'reduce' '(' reducer ')'
             | 'collect'                             // 得到数组，保持顺序
             | 'collect' 'unordered'
             | 'foreach' '(' lambda ')'
```

```csharp
Int64 total = loom { par xs | map (x => Cost(x)) | filter (c => c > 0) | sum };
Array<String> names = loom { par people | filter (p => p.Age > 18) | sort by (p => p.Name) | map (p => p.Name) | collect };
```

翻译：每一个 `stage` 是 `LoomQuery<T>` 上的一个方法，`par xs` 是 `Par.From(xs, opts)`：

```csharp
Par.From(xs).Map(x => Cost(x)).Filter(c => c > 0).Sum()
```

结果的顺序：`collect`、`sort`、`take`、`skip`、`scan` 保持输入顺序；`collect unordered`、`foreach`、`reduce`（`unordered` 时）可以乱序以提高吞吐。`reduce` 的 reducer 必须满足结合律，库按分块加树形合并计算。

### 3.5 任务并行

```
par_do       = 'par' '{' branch { branch } '}'
branch       = loom_item                              // 每一条语句或每一个块是一个分支
task_stmt    = 'let' name '=' 'spawn' <host-expr> ';'
             | 'let' name '=' 'join' ( name | 'all' '[' name {',' name} ']' | 'any' '[' ... ']' ) ';'
             | 'join' ... ';'
```

```csharp
loom {
    par {
        a = Load("a.dat");
        b = Load("b.dat");
        { c = Parse("c"); d = Check(c); }          // 一个块是一个分支，块内顺序执行
    }
    // 到这里 a、b、d 都已完成（fork-join）

    let t = spawn Heavy(a);                         // 不阻塞，得到 Task<T>
    Other();
    let r = join t;                                // 等待并取值
    join all [t1, t2, t3];
}
```

翻译：

| 写法 | 翻译 |
|---|---|
| `par { s1; s2; s3 }` | `Par.Do(() => s1, () => s2, () => s3)`（分支是局部 lambda；最后一个分支在当前线程跑） |
| `spawn e` | `Par.Spawn(() => e, opts)`，得到 `Task<T>` |
| `join t` | `Par.Join(t)`（等待并重新抛出异常，取消时抛 `OperationCanceledException`） |
| `join all [..]` | `Par.JoinAll(t1, t2, ...)` |
| `join any [..]` | `Par.JoinAny(t1, t2, ...)`，返回先完成的下标 |

`par { }` 的分支只能给**不同的**外层变量赋值，且每个变量最多被一个分支写（3.9）。

### 3.6 管道和通道

```
pipeline_decl = 'pipeline' name '(' params ')' '->' type [options] '{' stage_decl { stage_decl } '}'
stage_decl    = 'stage' name '(' name ')' [ ':' type ] '=>' <host-expr> [ 'par' <host-expr> ] ';'
              | 'stage' name '(' name ')' [ ':' type ] block [ 'par' <host-expr> ]
```

```csharp
loom {
    pipeline Wc(src: Channel<String>) -> Channel<Int32> with { capacity: 64 } {
        stage split(line)  => line.Split(' ')          par 1;
        stage count(words) => words.Length             par 4;      // 4 个工作者
        stage drop(n)      { if (n == 0) skip; yield n; }          // skip 丢弃元素
    }
    Channel<Int32> sums = Wc(lines);
}
```

- 每个 `stage` 是一个函数加一个并行度（默认 1）。相邻 stage 之间用有界通道连接，容量由 `capacity` 选项给出，满了则上游阻塞（背压）。
- 在块形式的 stage 里，`skip;` 丢弃当前元素，`yield v;` 产出一个元素（可以产出多个）。
- 翻译成 `Par.Pipeline.From(src, opts).Stage(f1, 1).Stage(f2, 4).Stage(f3, 1).Output()`，每个 stage 内部是一组读通道、写通道的任务。
- 流水线的关闭：源通道关闭后，各 stage 依次排空并关闭自己的输出通道；任一 stage 抛出异常则取消整条流水线。

### 3.7 kernel

kernel 是一段逐元素执行的函数，由库按分块并行调用，并有机会向量化。

```
kernel_decl  = 'kernel' name '(' kparams ')' 'at' pattern 'in' source block
kparams      = kparam { ',' kparam }
kparam       = [ 'in' | 'out' | 'inout' ] name ':' type
```

```csharp
loom {
    kernel Saxpy(a: Single, in x: Span<Single>, inout y: Span<Single>) at i in 0 .. y.Length {
        y[i] = a * x[i] + y[i];
    }
    Saxpy(2.0f, xs, ys);        // 调用
}
```

- `in` 参数只读，`out`/`inout` 参数是可写的缓冲区，**只能用循环下标**（这里是 `i`）索引写入；这样两个迭代之间没有写冲突，不需要同步。
- 翻译成一个局部函数和一次 `Par.Kernel1D(n, (from, to) => { for (var i = from; i < to; i++) body })`。分块的循环在库里，使得库可以在块内用 `Vector<T>` 处理。
- 第一个版本只做标量块循环；向量化是库的内部优化（先做按下标的逐元素加、乘、乘加），不改变语法。
- 二维、三维：`at (i, j) in 0 .. h by 0 .. w`，翻译成 `Par.Kernel2D`。

### 3.8 协作的块、同步和停止

```
team_stmt    = 'team' <host-expr> [options] '{' phase { phase } '}'
phase        = 'phase' [name] block
atomic_stmt  = 'atomic' <host-lvalue> assign_op <host-expr> ';'
stop_stmt    = 'stop' ';'
yield_stmt   = 'yield' <host-expr> ';'
```

```csharp
loom {
    team 8 {                                  // 8 个工作者，每人有 id 和 count
        phase load  { Load(chunk(id, count)); }
        phase sweep { Sweep(); }              // 前一个 phase 在所有工作者上结束，才开始下一个（栅栏）
    }
}
```

- `team n { phase ... }` 翻译成 `Par.Team(n, ctx => { body1; ctx.Barrier(); body2; ... })`。`id`、`count` 是 `ctx` 的成员，在 `team` 里自动可见。
- `atomic x += v;`、`atomic x = v;` 翻译成 `Interlocked` 调用（`Add`、`Exchange`、`CompareExchange` 的循环）。`x` 必须是字段、数组元素或 `ref`，不能是普通局部变量（会被 lambda 捕获成 cell，但 cell 的字段才可以做原子操作，所以编译器会把它改成对 cell 字段的调用）。
- `stop;` 在 `par for` 里请求提前结束：已开始的迭代跑完，没开始的不再启动；翻译成 `state.Stop()`。在循环外无效。

### 3.9 静态检查（数据竞争）

在 `par for`、`par { }`、`kernel`、`team` 的体里，对**外层变量**的写入按下面处理：

| 写入的目标 | 规则 |
|---|---|
| 体内声明的局部变量 | 允许 |
| `acc` 变量 | 允许，只能用它的 reducer 运算写（3.3） |
| `a[i]`（`i` 是该循环的下标，一维） | 允许（不同迭代写不同元素） |
| `a[i + 1]`、`a[f(i)]`、`a[j]` | 警告 `LM101`：可能越界重叠；用 `with { assume: disjoint }` 可以关闭 |
| 外层的普通局部变量、字段、静态变量 | 错误 `LM100`：数据竞争；改用 `acc`、`atomic` 或 `lock` |
| `par { }` 里两个分支写同一个变量 | 错误 `LM102` |
| `par { }` 的分支读另一个分支写的变量 | 错误 `LM103`（没有顺序保证） |

读写检查针对名字，不做别名分析，所以数组下标检查只处理“循环下标直接索引”这一种；更复杂的写法要用 `assume: disjoint`，由用户负责。

调用的宿主函数是否线程安全，Loom 不检查（做不到）。库的类型上可以用特性 `[ThreadSafe]` 标注，Loom 对没有标注的实例方法调用给出提示（`LM110`），不是错误。

### 3.10 选项

```
with { workers: 8, chunk: 256, schedule: dynamic, ordered: true, cancel: token, deterministic: true, assume: disjoint, nested: inline }
```

| 选项 | 含义 | 默认 |
|---|---|---|
| `workers` | 最大并行度 | 处理器数 |
| `chunk` | 每个任务的迭代数 | 自动 |
| `schedule` | `static`（按块平分）、`dynamic`（取走式）、`guided`（块逐渐变小） | `dynamic` |
| `ordered` | 结果和 `foreach` 的回调按输入顺序 | `false`（查询的 `collect` 总是有序） |
| `cancel` | `CancellationToken`，取消后不再启动新迭代 | 无 |
| `deterministic` | 归约按固定的树形顺序合并，浮点结果可复现 | `false` |
| `assume` | `disjoint` 关闭 `LM101` | 无 |
| `nested` | `inline`（内层并行循环在当前线程顺序执行）、`parallel` | `inline` |

选项翻译成一个 `LoomOptions` 对象（局部构造，不是全局状态）。`loom with {...} { ... }` 把选项作为块里所有构造的默认值。

### 3.11 异常和取消

- 一个并行构造里的任意迭代、分支、stage 抛出异常：取消同一构造里还没开始的工作，等已开始的结束，然后抛出 `AggregateException`，内含所有异常。`join` 一个已经失败的 `Task` 重新抛出它的异常。
- `with { cancel: token }`：取消后抛出 `OperationCanceledException`，不包进 `AggregateException`。
- 不吞异常，也不重试。

## 4. 翻译总表

| Loom | 库调用（提案） |
|---|---|
| `for i in a .. b par {...}` | `Par.For(a, b, i => {...}, opts)` |
| `for x in xs par {...}` | `Par.ForEach(xs, x => {...}, opts)` |
| `for (i,j) in r by r2 par {...}` | `Par.For2D(...)` |
| `acc` + `for ... par` | `Par.For<L>(a, b, init, body, merge, opts)` |
| `par xs \| map f \| filter p \| sum` | `Par.From(xs, opts).Map(f).Filter(p).Sum()` |
| `scan (+)` | `.Scan(op, identity)` |
| `sort by (k)` | `.SortBy(k)` |
| `par { a; b }` | `Par.Do(() => a, () => b)` |
| `spawn e` / `join t` | `Par.Spawn(() => e)` / `Par.Join(t)` |
| `join all [..]` | `Par.JoinAll(...)` |
| `pipeline P(...) {...}` | `Par.Pipeline.From(src).Stage(f, n)...` |
| `kernel K(..) at i in r {..}` | `Par.Kernel1D(n, (from, to) => {...})`（调用 `K` 时） |
| `team n { phase ... }` | `Par.Team(n, ctx => {...; ctx.Barrier(); ...})` |
| `atomic x += v` | `Interlocked.Add(ref x, v)` |
| `stop;` | `state.Stop()` |
| `with {...}` | `new LoomOptions { ... }` |

库放在命名空间 `System.Threading.Loom`，入口静态类叫 `Par`（命名空间已叫 Loom，类不再叫 Loom），其余类型是 `LoomQuery<T>`、`LoomOptions`、`TeamContext`、`Pipeline`。它建立在现有的 `System.Threading.Tasks.Parallel`、任务、线程池和通道（`core_lib/System/Threading`）上，不新增运行时指令。`Par.For`、`ForEach`、`Do` 直接包装 `Parallel`，不另起一套调度。

### 库的核心签名草案

委托写作 `(P...) -> R`，实际用 april 的 `Delegate<R, P...>`。

```csharp
static class Par
{
    void For(Int32 from, Int32 to, (Int32) -> Void body, LoomOptions opts = null);
    void For(Int32 from, Int32 to, Int32 step, (Int32) -> Void body, LoomOptions opts = null);
    void For<L>(Int32 from, Int32 to, () -> L init, (Int32, ref L) -> Void body, (L) -> Void merge, LoomOptions opts = null);
    void ForEach<T>(IEnumerable<T> source, (T) -> Void body, LoomOptions opts = null);
    void For2D(Int32 f1, Int32 t1, Int32 f2, Int32 t2, (Int32, Int32) -> Void body, LoomOptions opts = null);

    LoomQuery<T> From<T>(IEnumerable<T> source, LoomOptions opts = null);

    void Do(params (() -> Void)[] branches);
    Task<T> Spawn<T>(() -> T body, LoomOptions opts = null);
    T Join<T>(Task<T> task);
    void JoinAll(params Task[] tasks);
    Int32 JoinAny(params Task[] tasks);

    T Reduce<T>(IEnumerable<T> source, (T, T) -> T op, T identity, LoomOptions opts = null);
    Array<T> Scan<T>(Array<T> source, (T, T) -> T op, T identity, LoomOptions opts = null);

    void Kernel1D(Int32 n, (Int32, Int32) -> Void block, LoomOptions opts = null);
    void Kernel2D(Int32 rows, Int32 cols, (Int32, Int32, Int32, Int32) -> Void block, LoomOptions opts = null);
    void Team(Int32 workers, (TeamContext) -> Void body, LoomOptions opts = null);
}

class LoomQuery<T>
{
    LoomQuery<U> Map<U>((T) -> U f);
    LoomQuery<T> Filter((T) -> Boolean p);
    LoomQuery<U> Flat<U>((T) -> IEnumerable<U> f);
    LoomQuery<T> Take(Int32 n);  LoomQuery<T> Skip(Int32 n);
    LoomQuery<T> SortBy<K>((T) -> K key, Boolean desc = false);
    LoomQuery<IGrouping<K, T>> GroupBy<K>((T) -> K key);
    LoomQuery<T> Distinct();
    T Sum();  Int32 Count();  T Min();  T Max();  Double Avg();
    T Reduce((T, T) -> T op, T identity);
    Array<T> Collect();   Array<T> CollectUnordered();
    void ForEach((T) -> Void f);
}

class TeamContext { Int32 Id; Int32 Count; void Barrier(); }
```

`LoomOptions` 的成员和 3.10 的选项一一对应。

## 5. 翻译的实现点（给实现用）

- 并行体、分支、stage、kernel 都翻译成 **lambda**。外层变量的捕获交给现有的 lambda 机制（只读变量按值复制，被写的变量用 cell）；Loom 在此之前已经做了 3.9 的检查，所以 cell 只会出现在 `acc` 和 `atomic` 上。
- `loom { ... }` 里的 `kernel` 和 `pipeline` 声明翻译成**局部函数**（现在已支持，可以提前调用、可以带 Attribute）。
- `acc` 翻译成库的“线程局部状态”重载，`acc` 变量在体内的名字被改成局部状态结构的字段。
- `yield expr;` 把 `loom {}` 当成带值的块，翻译成一个立即调用的 lambda（和 lq 的做法一样）。
- 诊断编号用 `LM` 前缀，放进一个新的诊断范围，不占 april 的 AP 号段。
- Loom 的语法分析是独立的小文法，输出宿主 AST 节点；不动 april 内核的文法。

## 6. 示例

### 6.1 蒙特卡洛估算 π

```csharp
Double Pi(Int64 n)
{
    return loom {
        acc hits: Int64 = 0 with +;
        for i in 0 .. n par with { chunk: 65536 } {
            Random r = Random.ForIndex(i);          // 每个迭代自己的随机数源
            Double x = r.NextDouble(), y = r.NextDouble();
            if (x * x + y * y <= 1.0) hits += 1;
        }
        yield 4.0 * hits / n;
    };
}
```

### 6.2 矩阵乘法

```csharp
void Mul(Double[,] a, Double[,] b, Double[,] c, Int32 n)
{
    loom {
        for (i, j) in 0 .. n by 0 .. n par {
            Double s = 0;
            for (Int32 k = 0; k < n; k++) s += a[i, k] * b[k, j];
            c[i, j] = s;                            // 下标是 (i, j) 本身，允许
        }
    }
}
```

### 6.3 词频统计（查询加合并）

```csharp
Dictionary<String, Int32> Count(Array<String> lines)
{
    return loom {
        par lines
          | flat (l => l.Split(' '))
          | group by (w => w)
          | map (g => (g.Key, g.Count()))
          | collect unordered
    }.ToDictionary();
}
```

### 6.4 前缀和和归一化

```csharp
Array<Double> Normalize(Array<Double> xs)
{
    return loom {
        let total = par xs | sum;
        yield par xs | map (x => x / total) | collect;
    };
}
```

### 6.5 流水线

```csharp
loom {
    pipeline Etl(src: Channel<String>) -> Channel<Row> with { capacity: 128 } {
        stage parse(line)    => Row.Parse(line)           par 4;
        stage valid(row)     { if (!row.Ok) skip; yield row; }
        stage enrich(row)    => Enrich(row)               par 8;
    }
    Channel<Row> rows = Etl(input);
}
```

## 7. 实现路线

1. **库**（`System.Threading.Loom`，文件放 `core_lib/System/Threading/Loom/`，测试放 `test/unittest/core_lib/System/Threading/Loom/`）：
   先补 `Parallel.For` / `ForEach` 缺的线程局部状态重载（`localInit / body / localFinally`，`acc` 要翻译成它），再写 `Par.For`、`ForEach`、`Do`、`Spawn/Join`、`Reduce`、`LoomQuery` 的基本阶段；PLINQ、Dataflow、`Barrier` 在 core_lib 里都没有，查询、流水线（建在 `Channels.cs` 上）、栅栏要自己做。先写库和测试，不碰编译器。
2. **前端子集 1**：`loom { par xs | ... }`、`for ... par`、`par { }`、`spawn/join`，只做翻译，不做检查。
3. **静态检查**：`LM100` 到 `LM103`（数据竞争），再加 `acc` 和 `atomic`。
4. **管道、通道**：`pipeline` 和 `stage`。
5. **kernel 和 team**：`kernel`、`team`、`phase`，库里加分块和向量化。
6. 每一步都要有对应的解释器、JIT、GC 压力模式的测试。

## 8. 待决定的问题

1. `loom` 作为触发词是否和宿主程序里的标识符冲突：只在“`loom` 后紧跟 `{` 或 `with`”时识别，其余按标识符处理。
2. `par xs | ...` 里的 `|` 与宿主的按位或冲突：只在 `par` 开头的查询里把 `|` 当阶段分隔符，阶段内的表达式要按位或必须加括号。
3. 浮点归约的可复现性：`deterministic: true` 的开销，是否默认打开。
4. `acc` 的合并函数是否允许有副作用（不允许，只能是纯函数，靠约定）。
5. GPU 或分布式后端：kernel 的语法不变，换库的实现；这一版不做，也不为它留语法。
6. `loom` 块能否在迭代器和 await 方法里用：翻译出的 lambda 要遵守局部函数当前的限制（状态机里的 lambda 不能提前调用局部函数）。
