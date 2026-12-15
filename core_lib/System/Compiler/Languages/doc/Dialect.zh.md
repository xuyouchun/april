# 语言 dialect {#summary}

`dialect` 是创造语言的语言：`.dialect` 文件是几行文字写成的一种语言（名字、词法、语法，以及每条规则给出的 C# 文本），编译器把它变成一个用 April 写的语言的类，不需要手写 C# 类。包含它的库把这个语言提供给导入它的程序：该语言的块 `<%name ... %>` 会被替换成 dialect 给出的文本。

名字：`dialect`（名字，也是它的文件扩展名）、`dl`（别名）、`System.Compiler.Languages.Dialect`（全名）。用 `april lang document dialect` 阅读本文，用 `april lang document dialect --section operators` 只看一节；`--lang en` 是英文版。`april lang new Tools.Calc` 会生成一个能用的 dialect 项目，可以在它的基础上修改。

## 快速开始 {#quickstart}

`.dialect` 文件和 `.cs` 一样是源文件：放在项目的文件列表里（`<path>*.dialect</path>`），或者写在命令行上（`april build calc.dialect -o out`），生成的库里就有这个语言。

```dialect
import System;                                  // import 和 using 行：类和它的动作使用
using System;

dialect Calc                                    // 命名空间.类名
{
    name "calc";                                            // 语言的名字和别名（都可以不写）
    alias "cc";
    info { description "Arithmetic with Int64."; }          // 可选：<info><description>...</description></info>

    tokens                                                  // 可选，词法；默认是 `tokens base csharp;`
    {
        space  skip = [ \t\r\n]+ ;
        number      = [0-9]+ ;
    }

    operators expr over factor                              // 规则 `expr`：在规则 `factor` 的操作数上的各级运算符
    {
        left "+" "-" ;                                      // 第一级的优先级最低
        left "*" "/" => op == "/" && b == "0L" ? fail(op, "division by zero") : "(" + a + " " + op + " " + b + ")" ;
    }

    rule factor
    {
        number     => number + "L" ;
        "(" e:expr ")" => e ;
    }

    root expr ;                                             // 块是什么：值是代替它的 C# 表达式
}
```

构建它，再问这个语言怎么处理一个块。程序用 `import calc;` 使用这个库（程序集的名字：这里是文件名）：

```text
april build calc.dialect -o out
april lang eval calc "(1 + 2) * 7" out/calc.apl          21
```

## 语法 {#syntax}

文件由几行 `import` 和 `using`，以及一个 `dialect` 块组成。它的各部分：

- **`dialect 全名 { ... }`** 类（最后一个点之前是命名空间；全名也是语言的全名，`<%全名 ...%>`）。
- **`name "名字";`** 语言的名字（1-16 个小写字母），**`alias "a", "b";`** 别名（1-8 个小写字母和数字，第一个是字母；`alias` 可以写多次）。两者都不是必须的：没有名字的语言用别名和全名指明（`<%Tools.Plain ... %>`），什么都没有的只能用全名。一个名字或别名只能属于一个语言。
- **`target csharp;`** 动作生成的代码所属的语言。目前只有 `csharp`（也是默认值）；写别的会报 "target ... is not supported yet"。以后动作生成其他语言的节点时用这里指明（docs/merged-languages.md），只能写一次。
- **`entry kind rule;`** 这个语言的代码在**文件**里从哪里开始（文件头写了 `using language x;` 的 `.cs` 或 `.ap` 文件，docs/merged-languages.md）：这条规则被加到文件语法的公共规则 `kind` 上，于是语言的代码可以直接写在 C# 允许这类代码的地方，不用再套 `<%x ... %>`。可用的 kind：`primary` 和 `operand`（表达式，规则的结果文本会加括号）、`statement`（语句）、`member`（类或结构的成员）、`declaration`（文件的项）、`namespace_item`（命名空间的项）和 `type_name`（类型名）。**运算符**有自己的 kind：`binary_operator`、`prefix_operator` 和 `postfix_operator`：入口是词法里的一个 *token*，由词法说明它是什么（`pow binary "*" = "**" ;`：优先级和结合方向取 C# 运算符 `*` 的；`prefix "!"`、`postfix "++"` 同理），并且带一个动作：`entry binary_operator pow => "Math.Pow(" + left + ", " + right + ")" ;`（`left` 和 `right`，或 `operand`，是操作数的代码；操作数可以是含有本语言运算符的 C# 代码，会再多翻译一轮）。动作给出的代码取代整个表达式（加括号）。`rule` 是文件里的一条 `rule`，或 `operators` 的名字。可以写多次（每个 kind 一条规则，或一条规则用于多个 kind）。默认没有 entry：不写的语言只能在块里用。entry 的代码由它的规则的动作翻译，和块一样；C# 也能读同一段代码时 C# 优先，所以要选 C# 没有的形式（`^ name`、自己的词）。语言的块 `<%x ... %>` 照旧读：entry 在块里不起作用。
- **`info { key "文本"; ... }`** 详情：`<info><key>文本</key>...</info>`（author、copyright、url、version、description、usage）。
- **`doc "Name.md";`** 或 **`doc { en "Name.en.md"; zh "Name.zh.md"; "zh-CN" "Name.zhcn.md"; }`** 语言的说明文档：每种语言的 Markdown 文本所在的资源名（语言是区域名：`en`、`zh`、`zh-CN`；一个单词，有 `-` 时写成字符串）。第一个是默认的；`doc "Name.md";` 是不分语言的文档。资源是项目 `<resources>` 里的文件，名字就是这里写的。`april lang document calc` 显示文档，`april lang list` 显示它的第一段。
- **`tokens { ... }`** 词法（见下）。**`tokens base csharp;`** 是默认的：用 C# 的词法读代码，不是规则名字的 token 就是 C# 的 token（`name`、`number` 等）。
- **`rule 名字 { 候选; 候选; ... }`** 候选是一串元素，然后是 `=> 动作`，再是 `;`。
- **`operators 名字 over 操作数 { 级; ... }`** 由几级运算符组成的规则。
- **`root 候选`** 根：块就是它的元素（代码的结束不算元素）。
- **`flag 候选`**（可选）标记后面的代码（``` ``x 代码 ```）：见下。
- **`code { ... }`** 类的成员，用 C# 写。
- **`param key = value | value;`** 语言的参数：文件用 `using language x(key: value);` 选择取值，第一个值是默认值。在备选项前写 **`when key == value:`**（或 `!=`）让它只属于该取值：每种取值组合各生成一份模式，构建时逐个检查（某个组合下规则没有备选项是错误）。root 和 flag 不能写 guard。组合最多 256 个。见 docs/lang-params.md。

### 词法 {#tokens}

`tokens { ... }` 是词法的文本：每种 token 一条规则，`名字 [skip|fragment|words [nocase]] = 模式 ;`。`words nocase` 让关键字忽略字母大小写（`Begin`、`begin`、`BEGIN` 是同一个关键字）；`tokens { base csharp words nocase a, b ; }` 对上下文词同样有效。`nocase when case == insensitive`（或 `!=`）让它取决于方言的某个 `param`：文件用 `using language x(case: insensitive);` 选择，不写时取参数的默认值。（自带词法的方言在块 `<%x ... %>` 里是按独立语言读取的，块上的参数没有地方传进去，所以只有默认值生效。）

```text
digit    fragment = [0-9] ;                  其他规则的一部分：它不产生 token
space    skip     = [ \t\r\n]+ ;             有 skip 的规则读出来后丢掉
comment  skip     = "//" [^\n]* ;
block    skip     = nested("/*", "*/") ;     里面可以有注释的注释
number            = digit+ ("." digit+)? ;
name              = [A-Za-z_] [A-Za-z0-9_]* ;
string            = "\"" ([^"\\] | "\\" .)* "\"" ;
```

模式有字符串（`"text"`，转义有 `\n \t \r \\ \" \xHH \uHHHH`）、字符类（`[a-z]`、`[^"]`、`\d \w \s`）、`.`（除换行外的任何字符）、分组 `( )`、选择 `|`、重复 `* + ? {n} {n,} {n,m}`、片段的名字，以及 `nested("open", "close")`。规则可以有条件：`transpose = "'" when prev in (name, number, ")") and not space_before ;`。读出的 token 是所有规则里最长的一个（长度相同时取前面的规则）。语法里的字面量（`"+"`、`"sum"`）是不需要规则的 token；是单词的字面量是关键字：规则 `name` 的、文本相同的 token。

### 元素 {#elements}

*元素*是一个名字（词法的 token 或者规则）或一个字面量（`"("`、关键字），前面可以有标签（`e:expr`；名字本身就是它自己的标签），后面可以有后缀：

| 后缀 | 含义 | 值 |
|---|---|---|
| 无 | 一个 | `String` |
| `?` | 零个或一个 | `String`，没有时是 `null` |
| `*` `+` | 零个或多个、一个或多个 | `String[]` |
| `% "sep"` `%+ "sep"` | 一个或多个，用字面量分隔的列表 | `String[]` |
| `%* "sep"` | 可以为空的列表 | `String[]` |

token 的值是它的文本，规则的值是它的动作给出的值。字面量没有值（除非有标签）。没有动作的候选必须有一个有值的元素（它就是候选的值）。

```dialect
import System;
using System;

dialect Lists.Languages.Sums
{
    name "sums";
    tokens { space skip = [ \t\r\n]+ ; number = [0-9]+ ; }

    rule total
    {
        "sum" "[" items:number* "]" => "Sum(new Int64[] { " + String.Join(", ", items) + " })" ;
    }

    root total ;
}
```

### 动作 {#actions}

动作是一个给出 C# 文本的 April 表达式。标签是变量（`String`，列表是 `String[]`）。动作在第一个不在文本或字符里的 `;` 处结束。另外有两个调用：`fail("消息")` 和 `fail(标签, "消息")`，是块的代码的错误（AP0034），位置在标签处（列表取第一个）；`fail` 是 `String` 类型的表达式，所以可以用在条件表达式里。`warn("消息")` 和 `warn(标签, "消息")` 在同样的位置报告警告（AP4030），翻译继续进行（它给出 `""`，所以可以作为文本的一部分）。`context` 是这个块的 `LanguageContext`：文件（`context.FileName`）、代码的位置、书写形式（`context.Form`）、`context.NewName("t")`、`context.Position(...)`（见类的文档）。动作能看到文件的 using；`code { }` 里的方法直接用名字调用。

## 运算符 {#operators}

`operators expr over factor { ... }` 用几级运算符生成规则 `expr`。一级是 `left`、`right`、`prefix` 或 `postfix`，加上运算符（文本）和可选的 `=> 动作`。各级从最低优先级到最高优先级。一级的动作里，标签是 `a`、`op`、`b`（二元），`op`、`a`（前缀），`a`、`op`（后缀）。默认的动作把结果放进括号：`(a op b)`、`(op a)`、`(a op)`。

```dialect
import System;
using System;

dialect Mini.Languages.Powers
{
    name "powers";
    tokens { space skip = [ \t\r\n]+ ; number = [0-9]+ ; }

    operators expr over atom
    {
        left "+" "-" ;
        left "*" ;
        right "^" => "Pow(" + a + ", " + b + ")" ;
        prefix "-" ;
        postfix "!" => "Fact(" + a + ")" ;
    }

    rule atom
    {
        number => number + "L" ;
        "(" e:expr ")" => e ;
    }

    root expr ;
}
```

## 与宿主的关系 {#host}

根给出一个表达式的 C# 文本：它代替块的位置（放在括号里）。使用 C# 词法的语言按词法给的名字（`name`、`number`）认识 C# 的 token；它们在编译时不检查。

**标记（flag）。** `flag 候选` 是标记（``` ``x 代码 ```）后面的代码：它有自己的候选，所以语言自己知道代码在哪里结束。没有它时，标记取根，以及根能匹配的最长的代码：有语句的根会取走表达式后面的 `;`（`Double d = ``x 4 / 2;` 会少了 `;`）。有了它，代码只是候选匹配的部分：`flag e:expr => e ;` 是一个表达式，`;` 是宿主的。

**辅助代码。** `code { ... }` 是类的成员，用 C# 写：动作调用的方法（`static String Number(String text)`）。文本原样复制到它所在的位置；文本、字符和注释里的花括号不计数。生成的类是 `partial` 的，所以成员也可以写在同一个项目的 `.cs` 文件里：`namespace X; public partial class Name { static String Helper(...) { ... } }`（辅助方法用基类的 `Fail("消息")` 报告代码的错误）。给 dialect 一个命名空间（`dialect X.Name`），在 `.cs` 里写同一个：没有命名空间的 dialect 会放进它自己的命名空间，两部分就成了两个类。这时 C# 的错误在 `.cs` 文件的行上。语言 `sci` 就是这样做的（`Scientific.dialect` 和 `Scientific.cs`）；`code { }` 用来写少量成员。

**编译器生成什么。** C# 文本保持文件的行：每个动作在它自己的行（列不同），所以动作里的 C# 错误在 `.dialect` 文件的正确的行上。模式、词法和读取语法树的代码（每个候选和每一级一个方法，`__Eval` 按规则找到节点的方法）在最后一行之后。有多个候选的规则有分支 `rule__1`、`rule__2`……；运算符的各级是 `name`、`name__2`……

## 示例 {#examples}

库里用 dialect 写的语言是可以阅读的示例：`core_lib/System.ScientificComputing/Language/Scientific.dialect`（语言 `sci`，辅助代码在 `Scientific.cs`，还有它的文档），以及 `test/unittest/dialect/`（`calc.dialect`：左结合运算符、词法和 `fail`；`mini.dialect`：右结合、前缀和后缀运算符、`%*` 列表、`*`、`?`、带命名空间的全名；`words.dialect`：C# 的词法）。`april lang new Tools.Calc` 生成一个新的，带文档和测试。

## 错误 {#errors}

文件的语法由模式检查，所以它的错误是分析器的错误（`expected ";"`、`unexpected token "@"`，AP0002 和 AP0003）。文件的其他错误（AP0035）带着行号和文件文本报告：未知的名字、重复使用的标签、以自己开头的规则（左递归，分析器做不了：用运算符或者列表）、缺少根、词法的错误、语言的名字。这时文件对 C# 来说是一段注释（第一行的列移动了两个字符）。动作里的 C# 错误是 C# 错误，在动作所在的行。`fail` 报告的块的代码的错误是 AP0034。

## 限制 {#limits}

- dialect 语言自己的词不能当名字：`import using dialect name alias target entry info doc tokens base csharp code operators over rule root flag left right prefix postfix`（规则和标签不能叫 `code` 或 `root`；`name`、`alias`、`flag` 和 `entry` 可以是 token 和标签的名字，如 `n:name`）：模式里它们是关键字。
- 动作是到下一个不在文本（`"..."`）或字符（`'...'`）里的 `;` 为止的文本：括号里的 `;`（带函数体的 lambda）会结束它。少了 `;` 会让动作吞掉后面的行，错误在文件末尾报告（`expected "}"`）。`$"..."` 里的 `{...}` 里不能有引号。
- 元素分组 `( a b )*` 和候选内部的选择不在语法里：用规则。
- 根给出表达式的 C# 文本（像 `calc` 那样）；给出语句的语言以后再做。
- 间接的左递归检查不出来。
