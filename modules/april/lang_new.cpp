#include <april.h>
#include "lang_new.h"

#include <cctype>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <vector>

namespace X_ROOT_NS::modules::april {

    namespace {

        namespace fs = std::filesystem;

        ////////// ////////// ////////// ////////// //////////
        // The texts of the files: @FULL@ is the full name of the language, @CLASS@ its class, @NS@ its namespace, @WORD@ its name, @PROJECT@ the project (and the assembly).

        const char * const dialect_text = R"~(// The language @WORD@ (<%@WORD@ 1 + 2 * 3 %>): arithmetic with Int64. It is a dialect (docs/dialect.md): the pattern, the lexicon and the text that the block becomes.
// Build it with `april build @PROJECT@.project -o out`; read its document with `april lang document @WORD@ out/@PROJECT@.apl`.
import System;
using System;

dialect @FULL@
{
    name "@WORD@";
    info { summary "Arithmetic with Int64"; description "Arithmetic with Int64."; version "1.0"; }
    doc { en "@FULL@.en.md"; zh "@FULL@.zh.md"; }

    tokens
    {
        space skip = [ \t\r\n]+ ;
        number = [0-9]+ ;
    }

    operators expr over factor
    {
        left "+" "-" ;
        left "*" "/" => op == "/" && b == "0L" ? fail(op, "division by zero") : "(" + a + " " + op + " " + b + ")" ;
    }

    rule factor
    {
        number => number + "L" ;
        "(" e:expr ")" => e ;
    }

    root expr ;
}
)~";

        const char * const csharp_text = R"~(// The language @WORD@ (<%@WORD@ 1 + 2 * 3 %>): arithmetic with Int64. It is a class of April that derives from Language (the pattern, the lexicon and the translation are
// written by hand; a dialect, `april lang new --kind dialect`, is shorter when the language is a grammar and the text that each rule gives).
// Build it with `april build @PROJECT@.project -o out`; read its document with `april lang document @WORD@ out/@PROJECT@.apl`.
import System;

using System;
using System.Compiler.Languages;

@NAMESPACE_LINE@
[Language("@WORD@", Doc = "en=@FULL@.en.md;zh=@FULL@.zh.md", Info = "<info><summary>Arithmetic with Int64</summary><description>Arithmetic with Int64.</description><version>1.0</version></info>")]
public class @CLASS@ : Language
{
    // The grammar: the rules are $name, the tokens are the names of the lexicon (number) and the literals; `$:` is the whole code.
    public override String GetPattern() =>
        "$expr: $term ((\\+ | -) $term)* ;\n"
        + "$term: $factor ((\\* | /) $factor)* ;\n"
        + "$factor: number | \\( $expr \\) ;\n"
        + "$: $expr code_end? ;";

    // The lexicon: a rule for each kind of token.
    public override String GetLexicon() => "space skip = [ \\t\\r\\n]+ ;\nnumber = [0-9]+ ;";

    // The C# text of an expression, term or factor.
    static String Emit(ParseNode node)
    {
        if (node.Is("factor"))
        {
            ParseToken first = node.Token(0);
            if (first.Is("number"))
                return first.Text + "L";

            return "(" + Emit(node.Node(1)) + ")";
        }

        String result = Emit(node.Node(0));
        for (Int32 k = 1; k < node.ChildCount; k += 2)
        {
            ParseToken op = node.Token(k);
            ParseNode right = node.Node(k + 1);

            if (op.Text == "/" && right.Text == "0")
                throw new LanguageException("division by zero", op.Line, op.Column);

            result += " " + op.Text + " " + Emit(right);
        }

        return result;
    }

    // The text that takes the place of the block: the value is an expression of C#.
    public override String Translate(ParseTree tree, LanguageContext context)
    {
        return Emit(tree.Root.Node(0));
    }
}
)~";

        const char * const project_text = R"~(<?xml version="1.0" encoding="utf-8" ?>

<project>

    <name>@PROJECT@</name>

    <files>
        <file>
            <path>@SOURCE@</path>
        </file>
    </files>

    <resources>
        <resource>
            <path>doc/@CLASS@.en.md</path>
            <name>@FULL@.en.md</name>
        </resource>
        <resource>
            <path>doc/@CLASS@.zh.md</path>
            <name>@FULL@.zh.md</name>
        </resource>
    </resources>

</project>
)~";

        const char * const test_text = R"~(/* EXPECT

7
2
42

*/

// Run it: april run test/@TESTFILE@ out/@PROJECT@.apl   (out is where the project was built)
import System;
import @PROJECT@;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(<%@WORD@ 1 + 2 * 3 %>);
        Console.WriteLine(<%@WORD@ (10 - 4) / 3 %>);

        Console.WriteLine(<%@WORD@ 40 + 2 %>);
    }
}
)~";

        const char * const doc_en = R"~(<!-- test: import System; import @PROJECT@; using System; -->
# The language @WORD@ {#summary}

`@WORD@` is a small language for arithmetic with `Int64`: a block `<%@WORD@ ... %>` in C# code holds an expression such as `1 + 2 * 3`, and the compiler turns it into C#.

<!-- Replace this paragraph: what the language is for, in one or two sentences. `april lang list` shows it. -->

Names: `@WORD@` (the name), `@FULL@` (the full name). The library needs one line, `import @PROJECT@;`. Read this document with `april lang document @WORD@`, one part of it with `april lang document @WORD@ --section operators`.

## Quick start {#quickstart}

An expression is the value of the block.

```csharp
Console.WriteLine(<%@WORD@ 1 + 2 * 3 %>);
Console.WriteLine(<%@WORD@ (10 - 4) / 3 %>);
```
```output
7
2
```

## Syntax {#syntax}

The code of a block is one expression. Spaces and lines do not matter.

<!-- Say what else the code can be: statements, comments. -->

## Values and types {#values}

Every value is an `Int64`.

<!-- The types of the values, and how they are the types of the host. -->

## Literals {#literals}

A number is digits: `0`, `42`.

<!-- Every kind of literal of the language. -->

## Operators {#operators}

| Operator | Meaning | Priority |
|---|---|---|
| `*` `/` | the product and the quotient (the whole part) | 2 |
| `+` `-` | the sum and the difference | 1 |

A higher priority is read first; the operators of a level go from the left to the right. Parentheses `( )` group. A division by the literal 0 is an error of the code.

## Indexing {#indexing}

The language has no indexes.

<!-- Delete this section, or describe `a[i]`, slices... -->

## Statements {#statements}

The language has no statements: a block is an expression.

<!-- Delete this section, or describe them. -->

## Functions {#functions}

The language has no functions.

<!-- Describe the functions of the language and the ones of the library. -->

## The host {#host}

A block is a part of the C# method that has it.

<!-- How the variables of the method are used, and what type the value of the block has. -->

## Examples {#examples}

```csharp
Int64 total = <%@WORD@ 100 / (2 + 3) * 4 %>;
Console.WriteLine(total);
```
```output
80
```

## Errors {#errors}

The errors of the code are told with the line and the column of the block, as the ones of C#:

```text
error AP0002: unexpected token "x"
error: division by zero
```

## Limits {#limits}

Only `Int64`: there are no fractions and no overflow checks.

<!-- What the language cannot do yet. -->
)~";

        const char * const doc_zh = R"~(<!-- test: import System; import @PROJECT@; using System; -->
# 语言 @WORD@ {#summary}

`@WORD@` 是一个做 `Int64` 算术的小语言：C# 代码里的块 `<%@WORD@ ... %>` 放一个表达式，例如 `1 + 2 * 3`，编译器把它变成 C#。

<!-- 替换这一段：一两句话说明语言用来做什么，`april lang list` 会显示它。 -->

名字：`@WORD@`（名字）、`@FULL@`（全名）。使用库需要一行：`import @PROJECT@;`。用 `april lang document @WORD@` 阅读本文，用 `april lang document @WORD@ --section operators` 只看一节。

## 快速开始 {#quickstart}

表达式是块的值。

```csharp
Console.WriteLine(<%@WORD@ 1 + 2 * 3 %>);
Console.WriteLine(<%@WORD@ (10 - 4) / 3 %>);
```
```output
7
2
```

## 语法 {#syntax}

块的代码是一个表达式。空格和换行不影响含义。

<!-- 说明代码还可以是什么：语句、注释。 -->

## 值与类型 {#values}

所有的值都是 `Int64`。

<!-- 值的类型，以及它们与宿主类型的对应。 -->

## 字面量 {#literals}

数是一串数字：`0`、`42`。

<!-- 语言的每一种字面量。 -->

## 运算符 {#operators}

| 运算符 | 含义 | 优先级 |
|---|---|---|
| `*` `/` | 积和商（取整） | 2 |
| `+` `-` | 和与差 | 1 |

优先级高的先算，同一级从左到右。括号 `( )` 用来分组。除以字面量 0 是代码的错误。

## 下标 {#indexing}

这个语言没有下标。

<!-- 删除本节，或说明 `a[i]`、切片等。 -->

## 语句 {#statements}

这个语言没有语句：块就是一个表达式。

<!-- 删除本节，或说明语句。 -->

## 函数 {#functions}

这个语言没有函数。

<!-- 说明语言的函数和库的函数。 -->

## 与宿主的关系 {#host}

块是它所在的 C# 方法的一部分。

<!-- 说明如何使用方法的变量，以及块的值是什么类型。 -->

## 示例 {#examples}

```csharp
Int64 total = <%@WORD@ 100 / (2 + 3) * 4 %>;
Console.WriteLine(total);
```
```output
80
```

## 错误 {#errors}

代码的错误和 C# 的错误一样，带有块所在的行和列：

```text
error AP0002: unexpected token "x"
error: division by zero
```

## 限制 {#limits}

只有 `Int64`：没有小数，也不检查溢出。

<!-- 语言目前做不到的事。 -->
)~";

        std::string __fill(std::string text, const std::map<std::string, std::string> & values)
        {
            for (const auto & value : values)
            {
                size_t position = 0;
                while ((position = text.find(value.first, position)) < 0x7FFFFFFF)
                {
                    text.replace(position, value.first.size(), value.second);
                    position += value.second.size();
                }
            }

            return text;
        }

        bool __is_word_char(char c, bool first)
        {
            return c == '_' || std::isalpha((unsigned char)c) || (!first && std::isdigit((unsigned char)c));
        }

    }   // anonymous namespace

    // The parts of a full name.
    bool april_lang_split_name(const std::string & full_name, std::string & space, std::string & name, std::string & error)
    {
        std::vector<std::string> parts;
        std::string part;

        for (char c : full_name + ".")
        {
            if (c == '.')
            {
                if (part.empty())
                {
                    error = "the name of the language '" + full_name + "' is not Namespace.Class";
                    return false;
                }

                parts.push_back(part);
                part.clear();
            }
            else if (__is_word_char(c, part.empty()))
            {
                part.push_back(c);
            }
            else
            {
                error = "the name of the language '" + full_name + "' is not Namespace.Class (letters, digits and _ in its words)";
                return false;
            }
        }

        name = parts.back();
        space.clear();

        for (size_t k = 0; k + 1 < parts.size(); k++)
            space += (space.empty()? "" : ".") + parts[k];

        return true;
    }

    // The name that a class has when none is told.
    std::string april_lang_default_word(const std::string & class_name)
    {
        std::string word;
        for (char c : class_name)
        {
            if (std::isalpha((unsigned char)c))
                word.push_back((char)std::tolower((unsigned char)c));
        }

        if (word.size() > 16)
            word.resize(16);

        return word;
    }

    // The files.
    bool april_lang_new_files(const lang_new_request_t & request, std::map<std::string, std::string> & files, std::string & project, std::string & error)
    {
        std::string space, name;
        if (!april_lang_split_name(request.full_name, space, name, error))
            return false;

        std::string word = request.word.empty()? april_lang_default_word(name) : request.word;

        bool word_ok = !word.empty() && word.size() <= 16;
        for (char c : word)
            word_ok = word_ok && c >= 'a' && c <= 'z';

        if (!word_ok)
        {
            error = request.word.empty()? "the class '" + name + "' has no name for the language: tell one with --name"
                                        : "the name of the language '" + word + "' is 1-16 lowercase letters";
            return false;
        }

        project = space.empty()? name : space;

        if (!request.kind.empty() && request.kind != "dialect" && request.kind != "csharp")
        {
            error = "the kind of the language '" + request.kind + "' is dialect or csharp";
            return false;
        }

        bool csharp = request.kind == "csharp";

        std::map<std::string, std::string> values = {
            { "@FULL@", request.full_name }, { "@CLASS@", name }, { "@NS@", space }, { "@WORD@", word }, { "@PROJECT@", project },
            { "@SOURCE@", csharp? "*.cs" : "*.dialect" }, { "@TESTFILE@", name + (csharp? "Test.cs" : ".cs") }, { "@NAMESPACE_LINE@", space.empty()? std::string() : "namespace " + space + ";" },
        };

        if (csharp)
            files[name + ".cs"]             = __fill(csharp_text, values);
        else
            files[name + ".dialect"]        = __fill(dialect_text, values);
        files[project + ".project"]         = __fill(project_text, values);
        files["doc/" + name + ".en.md"]     = __fill(doc_en, values);
        files["doc/" + name + ".zh.md"]     = __fill(doc_zh, values);
        files["test/" + name + (csharp? "Test.cs" : ".cs")] = __fill(test_text, values);
        return true;
    }

    // Makes the files.
    bool april_lang_new(const lang_new_request_t & request)
    {
        std::map<std::string, std::string> files;
        std::string project, error;

        if (!april_lang_new_files(request, files, project, error))
        {
            std::cerr << "error: " << error << std::endl;
            return false;
        }

        fs::path root = fs::path(request.directory.empty()? std::string(".") : request.directory) / project;
        std::error_code ec;

        // Nothing is written over a file, unless it is told.
        if (!request.force)
        {
            for (const auto & file : files)
            {
                if (fs::exists(root / file.first, ec))
                {
                    std::cerr << "error: the file '" << (root / file.first).generic_string() << "' is there (--force writes it again)" << std::endl;
                    return false;
                }
            }
        }

        for (const auto & file : files)
        {
            fs::path path = root / file.first;
            fs::create_directories(path.parent_path(), ec);

            std::ofstream out(path, std::ios::binary);
            out << file.second;

            if (!out)
            {
                std::cerr << "error: cannot write the file '" << path.generic_string() << "'" << std::endl;
                return false;
            }

            std::cout << path.generic_string() << "\n";
        }

        std::string space, name;
        april_lang_split_name(request.full_name, space, name, error);

        std::string word = request.word.empty()? april_lang_default_word(name) : request.word;
        std::string out_dir = (root / "out").generic_string();
        std::string test_file = name + (request.kind == "csharp"? "Test.cs" : ".cs");

        std::cout << "next:\n"
                  << "  april build " << (root / (project + ".project")).generic_string() << " -o " << out_dir << "\n"
                  << "  april run " << (root / "test" / test_file).generic_string() << " " << out_dir << "/" << project << ".apl\n"
                  << "  april lang document " << word << " " << out_dir << "/" << project << ".apl\n";

        std::cout.flush();
        return true;
    }

}   // namespace X_ROOT_NS::modules::april
