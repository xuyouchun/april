# 调试（设计）

目标：IDE 里能下断点、单步、看调用栈和变量、异常时中断。分期：P0 配置和调试信息，P1 解释器的调试引擎和 `april debug`，P2 IDE，P3 异常中断、条件断点、表达式求值，P4 JIT/native。

## 1. 编译配置

配置是一组有名字的构建设置，放在 **solution** 里。内置 `Debug` 和 `Release` 始终存在，solution 可以重写它们，也可以加自己的（`base=` 继承）。

```xml
<solution>
    <configurations>
        <configuration name="Debug">
            <optimize>0</optimize>
            <debug>embed</debug>            <!-- none | embed | file -->
            <defines>DEBUG;TRACE</defines>
        </configuration>
        <configuration name="Release">
            <optimize>2</optimize>
            <debug>none</debug>
            <defines>TRACE</defines>
        </configuration>
        <configuration name="Profile" base="Release"><debug>file</debug></configuration>
    </configurations>
    <default-configuration>Debug</default-configuration>
    ...
</solution>
```

| 设置 | 放在哪 |
|---|---|
| `optimize`、`debug` | 只在 solution 的配置里；project 里写了是配置格式错误 |
| `doc`、`defines` | solution 的配置给默认值，project 可以改（见下） |
| `nullable`、`files`、`imports`、`usings`、`type` | project，不随配置变 |

project 里：`<doc>` 对所有配置生效；`<configurations><configuration name="Release"><doc>xml</doc></configuration></configurations>` 按配置设置，里面只许 `doc` 和 `defines`。

优先级（低到高）：内置默认 < solution 的配置 < project 的 `<doc>` < project 的按配置设置 < 命令行（`--optimize`、`--debug`、`--doc`）。`defines` 是叠加的：配置的符号 + project 的 `<defines>` + `-D`。

- Debug 的 `optimize` 是 0，同时关掉 xil 优化、内联、融合指令和 OSR，序列点按最终的 xil 下标记录。Release 取默认启用 xil 优化加 native 优化的那一级（`-O 2`）。
- 命令行：`april build x.solution -c Release`（`--configuration`）；没有 solution 的 project 和单个源文件只能用内置的 Debug 和 Release；名字不存在是错误（退出码 1）。不写 `-c` 就是 `<default-configuration>`，再没有就是 Debug。
- 输出目录默认 `bin/<配置名>/`（solution 构建时相对于 solution 所在目录，单独构建 project 时相对于 project 所在目录）；`-o` 覆盖。
- 配置展开成具体的选项后进编译缓存的 key。
- 内置默认 doc 是 `none`；System.project 自己写 `<doc>embed</doc>`。

## 2. 调试信息

`debug` 为 `embed` 时是程序集的资源 `<名>.apdb`，为 `file` 时是 apl 旁的文件 `<名>.apdb`（读取方式同文档，见 documents.md）。内容：

- 文件表：路径和内容哈希（源码改了没重新编译时断点标为失效）。
- 每个方法：序列点（xil 下标 → 文件、起止行列），局部变量表（名字、类型、槽位、起止下标），参数名，隐藏标记（lambda 闭包、async 状态机、内嵌语言翻译出来的代码：单步跳过，映射回用户方法）。

`april dump debug` 列出它。栈遍历器也用来填 `Exception.StackTrace`。

## 3. 调试引擎

- 调试构建里序列点是真实的 `seq_point` 命令，只检查一个原子标志；断点是命中表里的标志，不改写命令，不调试时零开销。
- 单步进入、跳过、跳出：调用深度加下一个序列点。
- 全停：命中的线程在钩子里等调试器，其它线程在安全点停住（复用停世界机制）。
- 栈：解释器帧链（方法、当前命令、帧基址）；变量按运行时类型布局格式化。
- 异常：抛出时中断（首次机会、未处理）。
- 表达式：先做变量路径 `a.b[2]`，再用进程内编译会话做完整表达式（属性 getter 和 `ToString` 带超时）。
- 不做 Edit and Continue。

## 4. 进程和协议

被调试程序是独立进程，stdio 留给程序，调试通道走命名管道。协议是 DAP 的子集（`setBreakpoints`、`stackTrace`、`scopes`、`variables`、`next`、`stepIn`、`stepOut`、`continue`、`evaluate`，事件 `stopped`、`output`、`terminated`）。命令行：`april debug <程序> --pipe <名>`。测试用 Python 写 DAP 客户端，不需要 GUI。

## 5. IDE

行号区点击设断点，当前行高亮，断点失效灰色；F5、F9、F10、F11、Shift+F11；面板：调用堆栈、局部变量、监视、断点；暂停时悬停显示值；工具栏的配置下拉框（选择存在工作区设置里）；F5 用当前配置，没有调试信息时提示用 Debug 重新构建。Release 的库（System.apl）没有调试信息，单步不进入（仅我的代码）。

## 6. JIT 和 native（P4）

同一张序列点表：LLVM 里在序列点处检查标志，命中则调用 `april_debug_hit(点)`；局部变量放影子帧。语义和解释器一致，不依赖 windbg 或 lldb。前几期的调试会话固定走解释器。

## 7. 风险

内嵌语言块（Linq、Loom 等）的位置映射靠代码单元，第一版给整块的位置；async 和迭代器的单步语义放 P3 之后；遍历对象时要保持暂停（GC 不会搬动）。

## P0 实现状态

已完成：配置系统（solution/project/命令行、`bin/<配置名>/`）、`--debug none|embed|file`、调试信息输出、`april dump debug`、测试 `test/unittest/test_debug.py`。

调试信息是文本（资源 `<程序集名>.apdb`，或 `--debug file` 时 apl 旁边的 `<名>.apdb`）：

```
apdb 1 <程序集名>
method M:a.P.Main()              ← 与文档相同的 id
source C:\path\a.cs
point <xil 序号> <行>:<列>-<行>:<列>   ← 语句的第一条 xil 和它在源码里的位置（行、列从 1 起）
local <槽位> var|temp <名字> : <类型>
```

收集点：`method_t::compile` 在 xil 优化之后调用 `core::debug_info_hook`（`modules/compile/debug_support.cpp`）；`expression_xilx_t`、`local_assign_xilx_t`、`return_xilx_t` 写 xil 时记录 `debug_point_t`；资源由写程序集前的 `core::late_resources_hook` 放进 apl。

没做（留到 P1 及以后）：局部变量的作用域范围、`return;` 等没有表达式的语句、`Exception.StackTrace`（要运行时按 xil 序号反查 apdb）、一条语句里多个子表达式的精确起点（现在是表达式自己的位置，行号是对的）。

已知的旧问题：一个 solution 用 `-O 2` 编译带常量局部变量的程序会断言 `cvalue != cvalue_t::nan`（expression.cpp:4477），单独编译 project 或单文件没有这个问题；与调试信息无关。

## P1 实现状态（解释器调试引擎）

`april run --interpret --debug-port N prog.cs`（或 `april debug prog.cs --debug-port N`）：解释器在本机 `127.0.0.1:N` 上监听，等客户端连上并发 `run` 才开始执行程序。传输用 TCP 回环（不是命名管道：`os_socket.h` 已经跨平台），消息是每行一个 JSON：

| 请求 | 说明 |
|---|---|
| `{"cmd":"setBreakpoints","source":"路径","lines":[8,15]}` | 替换该文件的断点；路径不分大小写和 `/`、`\` |
| `{"cmd":"run","stopOnEntry":true}` | 开始执行；`stopOnEntry` 在第一条有调试信息的语句停住 |
| `continue` / `next` / `stepIn` / `stepOut` | 只在停住时有效 |
| `stackTrace` | `frames: [{id,name,source,line,column,endLine,endColumn}]` |
| `disconnect` | 清断点，程序自己跑完 |

事件：`{"event":"stopped","reason":"breakpoint|step|entry"}`、`{"event":"terminated","exitCode":0,"unhandled":false}`。每个请求可带 `id`，回复里原样带回（`ok`、`error`）。

实现：调试器是独立的库 `april_debug.dll`（`modules/debug/debug.cpp`，接口 `include/modules/debug.h`）：协议、断点、单步、变量的引用表都在里面，不依赖解释器。解释器这一侧在 `modules/exec/debug_target.cpp`（实现 `debug::target_t`：栈帧、局部变量、参数、对象字段，按运行时类型格式化），并通过 `debug::engine_t` 告诉调试器“方法做好了”“语句到了”。调试开着时（环境变量 `APRIL_DEBUG_PORT`）解析器不内联、不融合、不分层，命令和 xil 一一对应，每个有调试点的 xil 前面放一条 `__debug_command_t`（`commands.cpp`），先调 `debug_hit` 再执行原命令；断点是调试点里的原子标志。apdb 的 `name <类型>.<方法>#<xil 数>` 是解释器能认出方法的键（编译器的 doc id 解释器拿不到）。断点只在“行首”的调试点生效（同一行的后续点不停）。

还有两个请求：`{"cmd":"scopes","frame":0}` 回 `Locals`、`Arguments` 两个 `reference`；`{"cmd":"variables","reference":R}` 回 `[{name,type,value,reference}]`（`reference` 非 0 表示有子项：对象的字段、结构体的字段，用同一个请求展开）。apdb 里多了 `param <序号> <名字> : <类型>`（实例方法的 this 是 0）。

没做：数组项、`evaluate`、异常中断、多线程全停（现在命中的线程停住，别的线程若在跑不会被拦；单线程程序没有问题）、`--debug file`（只读嵌入资源 `.apdb`）、`Exception.StackTrace`、`pause`。

## 异常（P1 续）

- `Exception.StackTrace`：抛出时（`throw` 命令与运行时抛出）由解释器写入 `Exception.__trace`（第三个字段），每帧一行 `   at 类型.方法`；调试运行且有 `.apdb` 时附 ` in 文件:line N`。
- 请求 `setExceptionBreakpoints{thrown:true}`：抛出时停下，事件 `stopped{reason:"exception", text:"类型: 消息"}`，调用栈为抛出处。未捕获异常的现场栈已展开，不做实时停止。

## 数组与 evaluate（P1 续）

- 数组变量的值为 `{length=N}`，展开后子项名为 `[0]`、`[1]`…（多维数组按一维展开，最多 1000 项）。
- 请求 `evaluate{expression, frame?}`：支持变量名（局部、参数、`this` 的字段）后接任意个 `.成员` 与 `[下标]`；不支持运算与方法调用。返回 `result{name,type,value,reference}`，失败返回 `ok:false` 与原因。

## P2 实现状态（IDE）

- `devtools/common/processes/DebugSession.cs`：起 `april run --interpret --debug-port N`、连接 TCP、读写 JSON 行；输出行、事件、结束都走回调（非窗口线程）。
- `devtools/ide/core/Breakpoints.cs`（按文件的断点行，路径不分大小写和斜杠）、`DebugService.cs`（状态 Idle/Running/Paused、调用栈、局部变量/参数、`Expand`、`Evaluate`、继续/单步/停止、抛出时中断；事件经 `post` 回到窗口线程）。
- `devtools/ide/output/DebugPanel.cs`：Call Stack（双击切换栈帧并跳转）和 Variables（树，对象和数组按需展开）两个停靠面板，默认与 Output 同组成标签页。
- `CodeEditor`：行号区左侧 16px 的断点边距（点击切换，红点），当前执行行有黄色底和箭头。
- `IdeShell`：Debug 菜单和命令：`Alt+F5` 开始调试，`Shift+F5` 停止，`F9` 断点，`F10/F11/Shift+F11` 单步，暂停时 `F5` 继续，`debug.breakOnThrown`；停住时自动打开并定位到栈顶位置。
- 测试：`test/unittest/devtools/debug_session.cs`（会话层）、`ide_debug.cs`（主窗口：F9、Alt+F5、停住、F10、F5）；`ide_shell.cs` 的菜单行加了 Debug(13)。
- 未做：监视窗口（`DebugService.Evaluate` 已有）、悬停显示值、断点列表面板、配置下拉框、断点持久化到工作区设置、编辑后断点行随文本移动。

## 变量显示的修正

- 调试运行时（`exec_zero_frames`）每个新栈帧先清零：未赋值的局部变量显示 `null` / `0`，不再读栈上的残留值（残留的对象指针会让调试器崩溃：`op3.cs` 带 `using language lq` 的程序在第一行停住时读 `list` 就崩了）。
- 编译器生成的变量（名字以 `__` 开头：闭包 cell、foreach 临时量）不在 Locals 里显示。

## IDE 的三处修改

- 工具栏的“开始调试”用新图标 `IconKind.Debug`（甲虫），不再和 Run 相同。
- 行号区左侧的断点边距里鼠标是向右的箭头（`CursorKind.ArrowRight`；Windows 上由系统箭头水平翻转得到，其他后端暂用普通箭头）。`Window` 现在在控件处理完 `OnMouseMove` 之后才取光标，控件可以按位置改光标。
- 程序停住时，鼠标停在变量上显示 `名字 = 值 (类型)`：`CodeEditor.ExpressionAt` 取光标处的 `a.b[2].c` 路径，`DebugHover` 回调由外壳用 `DebugService.Evaluate` 计算；`Window.RestartToolTip` 让晚到的结果也能显示。

## 调试显示(VS 风格)

- 调试点覆盖整条语句(`point <xil> l:c-l:c`,end 列不含);声明、`return;` 也有点。
- `setBreakpoints` 回复带 `breakpoints:[{requested,line,column,endLine,endColumn}]`:断点落在没有代码的行时吸附到同一方法内的下一个有代码的行;`line` 为 0 表示没有绑定。程序集稍后加载时引擎发 `{"event":"breakpoints","source":...,"breakpoints":[...]}`。
- IDE:断点语句范围深红底(浅色主题浅红底)+ 边距红点,未绑定为空心圆;当前语句只涂 `stackTrace` 给的范围(黄底、范围内文字变深)+ 黄色箭头;当前行行尾显示本行出现的局部变量/参数的值(最多 4 个)和 `<= N ms elapsed`(只在单步之后)。
- 未做:修改条(绿/黄条)和 CodeLens。
- 单步的停靠点还包括:语句块的 `{` 和 `}`(空命令 `xil_smp_t::empty`,标签不占位置)、`break`/`continue`、foreach 每次迭代的 `int item`(范围从 `(` 之后到 `in` 之前)。单步按"行 + 列"变化判断(`point_t::stmt_start`),同一行的 `arr` 和 `int item` 是两步;断点仍按行(`line_start`)。
- 块的定界符由**语言**决定,编译器核心不扫描文本:语言在 AST 里给出位置——`statement_group_t::places` / `method_body_t::places`(`block_places_t{begin,end}`)和 `for_each_st` 的 `item_unit`。C# 取 `{` `}` 记号(`cs_ast_builder.cpp`);VB 取方法头那一行(`Sub Main()`)和 `End Sub`、块末尾的 `End If` / `Next` / `Loop`(`vb_service.cpp` 的 `build_ast` 包装)。核心只在 `debug_mark_xilx_t` 里按这些位置发停靠点(`core::debug_braces_hook`,方法编译前后调用)。语句末尾的空白和换行不计入范围。
- `april_launcher(_w).exe` 现在在 `bin/jit/`。
