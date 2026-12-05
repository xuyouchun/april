# 语言 lm（Loom）

> 语言的说明文档是 `april lang document loom`（`core_lib/System/Compiler/Languages/doc/Loom.zh.md` 和 `.en.md`，示例会被运行）；本文保留它和实现说明。名字是 `loom`，别名（也是文件扩展名）是 `lm`。

Loom 是嵌入宿主语言（C#）的并行语言，做法和 lq 一样：代码写在宿主代码的 `<%lm ... %>` 或 ``` ``lm ``` 里，由 `modules/lang_lm` 的语法（`text.src`）分析，翻译成 `System.Threading.Loom.Par` 的调用，再走现有的编译、JIT、native 流程。设计见 [loom-design.md](loom-design.md)，库见 `core_lib/System/Threading/Loom/`。

## 名字和别名

嵌入的语言有短名和全名，写哪个都一样：

| 语言 | 短名 | 全名 |
|---|---|---|
| Loom | `lm` | `loom` |
| Linq | `lq` | `linq` |

`<%lm ... %>`、`<%loom ... %>`、``` ``lm ```、``` ``loom ``` 是同一种语言。别名由语言工厂登记（`simple_lang_factory_t::add_lang_alias`，`modules/april/compiler.cpp`），语言可以任意嵌套：lm 里写 lq，lq 里写 lm，lm 里写 lm。

## 用法

代码里要有 `using System.Threading.Loom;`：翻译出来的是 `Par.xxx(...)` 的调用，`sum`、`avg`、`group by` 是这个命名空间里的扩展方法，也靠它。

一个 `<%lm ... %>` 是一个构造，值是一个表达式（有值的构造给值，其余是 void 调用，后面加 `;` 当语句）。

### 数据并行查询

```csharp
Int32 total = <%lm par xs | map (x => x * x) | filter (x => x % 2 == 1) | sum %>;
Int32[] top = <%lm par xs | sort by (x => x) desc | take (3) | collect %>;
```

`par 源` 之后是用 `|` 连接的阶段。源是一个简单表达式（名字、成员、调用、下标），阶段里的表达式写在括号里，括号里的 `|` 是宿主的按位或。

| 阶段 | 翻译 |
|---|---|
| `map (f)` `filter (p)` `flat (f)` | `.Map(f)` `.Filter(p)` `.Flat(f)` |
| `take (n)` `skip (n)` | `.Take(n)` `.Skip(n)` |
| `sort` `sort by (k)` `sort by (k) desc` | `.SortBy(x => x)` `.SortBy(k)` `.SortByDescending(k)` |
| `group by (k)` `distinct` | `.GroupBy(k)` `.Distinct()` |
| `scan (op, id)` `reduce (op, id)` | `.Scan(op, id)` `.Reduce(op, id)` |
| `sum` `min` `max` `avg` `count` | `.Sum()` `.Min()` `.Max()` `.Average()` `.Count` |
| `any (p)` `all (p)` `foreach (f)` `collect` | `.Any(p)` `.All(p)` `.ForEach(f)` `.Collect()` |

`par xs` 本身翻译成 `Par.From(xs)`。

### 并行 for

```csharp
<%lm for i in 0 .. n par { c[i] = a[i] + b[i]; } %>;          // [0, n)
<%lm for i in 0 .. n step 4 par { ... } %>;
<%lm for x in items par { Process(x); } %>;
<%lm for (i, j) in 0 .. rows by 0 .. cols par { m[i, j] = F(i, j); } %>;
```

分别翻译成 `Par.For(a, b, i => {...})`、`Par.For(a, b, step, i => {...})`、`Par.ForEach(xs, x => {...})`、`Par.For2D(a, b, c, d, (i, j) => {...})`。二维的范围不带 `step`。

### 并行分支、任务

```csharp
<%lm par { a = Load("a"); b = Load("b"); { c = Parse(); d = Check(c); } } %>;   // 2 到 4 个分支
Task<Int32> t = <%lm spawn Heavy(x) %>;       // Par.Spawn(() => Heavy(x))
Task w = <%lm spawn { Work(); } %>;           // Par.Start(() => { Work(); })
Int32 r = <%lm join t %>;                     // Par.Join(t)
```

`par { }` 里每一条语句是一个分支（块是一个分支），翻译成 `Par.Do(() => {...}, ...)`。`spawn 表达式` 有值，是 `Task<T>`；`spawn { 语句 }` 没有值，是 `Task`，用 `Par.Wait(w)` 等待。库里把无值的版本叫 `Start`、`Wait`，不叫 `Spawn`、`Join`：编译器的重载选择会让 `Spawn(() => F())` 和 `Join(task)` 取到无值的那一个。

## 实现

- `modules/lang_lm/text.src`：Loom 的语法，接在 cs 的语法后面（表达式、语句、类型名是 cs 的）。
- `lm_ast.cpp`：每个构造的 AST 构建器，翻译成 cs 的调用和 lambda 节点。造节点的函数在 `modules/lang_cs/ast_maker.h`，lq 也用。
- `lm_service.cpp`：上下文关键字（`par`、`map`、`sum` 等）在宿主代码里是名字，在 Loom 的代码里是关键字，由 token 读取器标记，分析器取合适的那个。标记的代码是 `modules/compile` 里通用的 `contextual_keywords_t`（词表）和 `contextual_keyword_reader_t`（读取器），语言的服务只往词表里加自己的词，lq 也用它。它们的编码（`lm_token_t`，`k_par` 等）定义在 `lm_tree.h`，不在 cs 里：语言只给自己的 token 从 1 开始编号，不知道别的语言用了什么。分析器看到的值是“编码 + 语言的区间起点”：区间由语言 id 算出（`lang_token_range_t`，`modules/compile`，每种语言 1024 个值，id 从 1 到 31），所以不同语言的值不会相同，不需要事先分配。语法分支值（`lm_branch_t`，`lm_query` 等）同样如此，用 `lang_branch_range_t`（区间在 cs 的分支之后，语言 id 1 到 29）。语言的服务用自己的区间负责“名字到值”（`get_node_value`）、“值到字符串”（`get_token_string`）和属性（`get_token_property`）。加一种语言不需要改别的语言。
- 测试：`test/unittest/lm/`（`test_lm.py`），错误用例在 `test/unittest/errors/lm_*.cs`。

## 还没有的

设计稿里这些还没做：`with { ... }` 选项、`acc` 累加器、`atomic`、`stop`、`pipeline`、`kernel`、`team`、数据竞争检查（`LM100`...）、`join all/any`、`loom { }` 块和 `yield`。翻译阶段的限制（`par { }` 的分支数、二维循环带 `step`）现在是带消息的异常，不是带位置的诊断，和 lq 一样。
