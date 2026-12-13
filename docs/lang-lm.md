# 语言 lm（Loom）：实现说明

> 语言本身（语法、各种构造、示例）见它的说明文档：`april lang document loom`（`core_lib/System/Compiler/Languages/doc/Loom.zh.md` 和 `.en.md`，示例会被运行）。名字是 `loom`，别名（也是文件扩展名）是 `lm`。本文只记实现。

Loom 是嵌入宿主语言（C#）的并行语言，做法和 lq 一样：分析 `modules/lang_lm` 的语法（`text.src`），翻译成 `System.Threading.Loom.Par` 的调用，再走现有的编译、JIT、native 流程。设计见 [loom-design.md](loom-design.md)，库见 `core_lib/System/Threading/Loom/`。

别名由语言工厂登记（`simple_lang_factory_t::add_lang_alias`，`modules/april/compiler.cpp`），语言可以任意嵌套。

## 实现

- `modules/lang_lm/text.src`：Loom 的语法，接在 cs 的语法后面（表达式、语句、类型名是 cs 的）。
- `lm_ast.cpp`：每个构造的 AST 构建器，翻译成 cs 的调用和 lambda 节点。造节点的函数在 `include/modules/common_ast_maker.h`，lq 也用。
- `lm_service.cpp`：上下文关键字（`par`、`map`、`sum` 等）在宿主代码里是名字，在 Loom 的代码里是关键字，由 token 读取器标记，分析器取合适的那个。标记的代码是 `modules/compile` 里通用的 `contextual_keywords_t`（词表）和 `contextual_keyword_reader_t`（读取器），语言的服务只往词表里加自己的词，lq 也用它。它们的编码（`lm_token_t`，`k_par` 等）定义在 `lm_tree.h`，不在 cs 里：语言只给自己的 token 从 1 开始编号，不知道别的语言用了什么。分析器看到的值是“编码 + 语言的区间起点”：区间由语言 id 算出（`lang_token_range_t`，`modules/compile`，每种语言 1024 个值，id 从 1 到 31），所以不同语言的值不会相同，不需要事先分配。语法分支值（`lm_branch_t`，`lm_query` 等）同样如此，用 `lang_branch_range_t`（区间在 cs 的分支之后，语言 id 1 到 29）。语言的服务用自己的区间负责“名字到值”（`get_node_value`）、“值到字符串”（`get_token_string`）和属性（`get_token_property`）。加一种语言不需要改别的语言。
- 测试：`test/unittest/lm/`（`test_lm.py`），错误用例在 `test/unittest/errors/lm_*.cs`。

## 还没有的

设计稿里这些还没做：`with { ... }` 选项、`acc` 累加器、`atomic`、`stop`、`pipeline`、`kernel`、`team`、数据竞争检查（`LM100`...）、`join all/any`、`loom { }` 块和 `yield`。翻译阶段的限制（`par { }` 的分支数、二维循环带 `step`）现在是带消息的异常，不是带位置的诊断，和 lq 一样。
