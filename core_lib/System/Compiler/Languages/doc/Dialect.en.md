# The language dialect {#summary}

`dialect` is the language that makes languages: a `.dialect` file is the text of a language in a few lines (its name, its lexicon, its grammar, and the C# text that each rule gives), and the compiler turns it into the class of a language that is written in April, with no C# class to write by hand. The library that has it gives the language to the programs that import it: a block `<%name ... %>` of that language is replaced by the text that the dialect gives for its code.

Names: `dialect` (the name, and the extension of its files), `dl` (the alias), `System.Compiler.Languages.Dialect` (the full name). Read this document with `april lang document dialect`, one part of it with `april lang document dialect --section operators`; `--lang zh` is the Chinese one. `april lang new Tools.Calc` makes the project of a dialect that works, to be changed.

## Quick start {#quickstart}

A `.dialect` file is a source like a `.cs` one: it is in the files of a project (`<path>*.dialect</path>`), or on the command line (`april build calc.dialect -o out`), and the library that is made has the language.

```dialect
import System;                                  // import and using lines: the ones of the class and its actions
using System;

dialect Calc                                    // Namespace.Class
{
    name "calc";                                            // the name of the language, and its aliases (none of them is needed)
    alias "cc";
    info { description "Arithmetic with Int64."; }          // optional: <info><description>...</description></info>

    tokens                                                  // optional, the lexicon; `tokens base csharp;` is the default
    {
        space  skip = [ \t\r\n]+ ;
        number      = [0-9]+ ;
    }

    operators expr over factor                              // the rule `expr`: levels of operators over the operands of the rule `factor`
    {
        left "+" "-" ;                                      // the first level has the lowest priority
        left "*" "/" => op == "/" && b == "0L" ? fail(op, "division by zero") : "(" + a + " " + op + " " + b + ")" ;
    }

    rule factor
    {
        number     => number + "L" ;
        "(" e:expr ")" => e ;
    }

    root expr ;                                             // what the block is: the value is the C# expression that takes its place
}
```

Build it, and ask the language what it does with a block. A program uses the library with `import calc;` (the name of the assembly: here the one of the file):

```text
april build calc.dialect -o out
april lang eval calc "(1 + 2) * 7" out/calc.apl          21
```

## Syntax {#syntax}

The file is a few lines of `import` and `using`, then one `dialect` block. Its parts:

- **`dialect Full.Name { ... }`** the class (the namespace is the part before the last dot; it is the full name of the language, `<%Full.Name ...%>`).
- **`name "name";`** the name of the language (1-16 lowercase letters), **`alias "a", "b";`** its aliases (1-8 lowercase letters and digits, the first is a letter; `alias` can be told more than once). Neither is needed: a language that has no name is told by its aliases and by its full name (`<%Tools.Plain ... %>`), and one that has nothing of them only by its full name. The name and the aliases are used by one language only.
- **`target csharp;`** the language of the code that the actions make. `csharp` is the only one now (and the default); another is the error "target ... is not supported yet". It is the place where the actions will make nodes of other languages (docs/merged-languages.md), told once.
- **`entry kind rule;`** where the code of the language starts in a **file** that has it (`using language x;` at the head of a `.cs` or `.ap` file, docs/merged-languages.md): the rule is added to the public rule `kind` of the grammar of the file, so the code of the language is read where C# has that kind of code, with no `<%x ... %>` around it. The kinds: `primary` and `operand` (an expression: the text of the rule is put in brackets), `statement`, `member` (of a class or a struct), `declaration` (an item of a file), `namespace_item` (an item of a namespace) and `type_name`. **The operators** have their own kinds, `binary_operator`, `prefix_operator` and `postfix_operator`: the entry is a *token* of the lexicon that says what it is (`pow binary "*" = "**" ;`: the priority and the direction are those of the operator `*` of C#; `prefix "!"`, `postfix "++"` the same) and it has an action, `entry binary_operator pow => "Math.Pow(" + left + ", " + right + ")" ;` (`left` and `right`, or `operand`, are the code of the operands, that can be code of C# that has an operator of the language too: it is translated in a round more). The code that the action gives takes the place of the whole expression (in brackets). `rule` is a `rule` or the name of `operators` of the file. It can be told more than once (a rule for each kind, or a rule for more kinds). There is no entry by default: a language that has none is used in blocks only. The code of an entry is translated by the action of its rule, as that of a block; where C# reads the same code too, C# wins, so choose forms that C# has not (`^ name`, a word of your own). A block `<%x ... %>` of the language is read as ever: the entries have no use there.
- **`info { key "text"; ... }`** the details: `<info><key>text</key>...</info>` (author, copyright, url, version, description, usage).
- **`doc "Name.md";`** or **`doc { en "Name.en.md"; zh "Name.zh.md"; "zh-CN" "Name.zhcn.md"; }`** the documents of the language: the name of the resource that has the text (Markdown) of each language (a culture: `en`, `zh`, `zh-CN`; a word, or a string when it has a `-`). The first is the default; `doc "Name.md";` is a document that has no language. The resources are the files of the `<resources>` of the project, with the names that are told here. `april lang document calc` shows the text, `april lang list` the first paragraph of it.
- **`tokens { ... }`** the lexicon (see below). **`tokens base csharp;`** is the default: the lexer of C# reads the code, and the names that are not rules are its tokens (`name`, `number`...).
- **`rule name { alternative; alternative; ... }`** an alternative is a sequence of elements, then `=> action`, then `;`.
- **`operators name over operand { level; ... }`** a rule that is made of levels of operators.
- **`root alternative`** the root: the block is its elements (the end of the code is not one of them).
- **`flag alternative`** (optional) the code that follows a flag (``` ``x code ```): see below.
- **`code { ... }`** members of the class, in C#.
- **`param key = value | value;`** a parameter of the language: a file chooses its value (`using language x(key: value);`), the first value is the default. **`when key == value:`** (or `!=`) before an alternative makes it an alternative of that value only: the pattern is made for each combination of the values, and each one is checked when the file is built (a rule that has no alternative for a combination is an error). The root and the flag have no guard. At most 256 combinations. See docs/lang-params.md.

### The lexicon {#tokens}

`tokens { ... }` is the text of a lexicon: a rule for each kind of token, `name [skip|fragment|words [nocase]] = pattern ;`. `words nocase` makes the keywords not sensitive to the case of their letters (`Begin`, `begin` and `BEGIN` are one keyword); `tokens { base csharp words nocase a, b ; }` does the same for the contextual words. `nocase when case == insensitive` (or `!=`) makes it depend on a `param` of the dialect: a file chooses it with `using language x(case: insensitive);`, and the default value of the parameter is the one when it says nothing. (A dialect that has a lexicon of its own is read as a language of its own in a block, `<%x ... %>`: the parameters of the block have no place to go there, so only the default applies.)

```text
digit    fragment = [0-9] ;                  a part of other rules: it makes no token
space    skip     = [ \t\r\n]+ ;             a rule that has skip is read and left out
comment  skip     = "//" [^\n]* ;
block    skip     = nested("/*", "*/") ;     a comment that has comments in it
number            = digit+ ("." digit+)? ;
name              = [A-Za-z_] [A-Za-z0-9_]* ;
string            = "\"" ([^"\\] | "\\" .)* "\"" ;
```

A pattern has strings (`"text"`, with the escapes `\n \t \r \\ \" \xHH \uHHHH`), classes (`[a-z]`, `[^"]`, `\d \w \s`), `.` (any character but a new line), groups `( )`, alternatives `|`, repeats `* + ? {n} {n,} {n,m}`, the names of fragments, and `nested("open", "close")`. A rule can have a condition: `transpose = "'" when prev in (name, number, ")") and not space_before ;`. The token that is read is the longest one of all the rules (the first rule when two are of the same length). The literals of the grammar (`"+"`, `"sum"`) are tokens that need no rule; a literal that is a word is a keyword: a token of the rule `name` that has its text.

### Elements {#elements}

An *element* is a name (a token of the lexicon, or a rule) or a literal (`"("`, a keyword), with a label before it (`e:expr`; a name is its own label), and a suffix:

| suffix | meaning | the value |
|---|---|---|
| none | one | `String` |
| `?` | none or one | `String`, `null` when it is absent |
| `*` `+` | none or more, one or more | `String[]` |
| `% "sep"` `%+ "sep"` | a list of one or more, separated by the literal | `String[]` |
| `%* "sep"` | a list that can be empty | `String[]` |

The value of a token is its text, the value of a rule is what its action gave. A literal has no value (unless it has a label). An alternative that has no action must have one element that has a value (it is its value).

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

### Actions {#actions}

An action is an expression of April that gives the C# text. The labels are variables (`String`, `String[]` for the lists). The action ends at the first `;` that is not in a text or a character. Two calls are added: `fail("message")` and `fail(label, "message")`, an error of the code of the block (AP0034) at the place of the label (the first one of a list); `fail` is an expression of type `String`, so it can be used in a conditional. `warn("message")` and `warn(label, "message")` tell a warning (AP4030) at the same places, and the translation goes on (it gives `""`, so it can be a part of the text). `context` is the `LanguageContext` of the block: the file (`context.FileName`), the place of the code, how it is written (`context.Form`), `context.NewName("t")`, `context.Position(...)` (see the document of the class). The usings of the file are the ones that the action sees; the methods of `code { }` are called by their names.

## Operators {#operators}

`operators expr over factor { ... }` makes the rule `expr` from levels. A level is `left`, `right`, `prefix` or `postfix`, the operators (texts), and an optional `=> action`. The levels go from the lowest priority to the highest. In the action of a level the labels are `a`, `op`, `b` (binary), `op`, `a` (prefix), `a`, `op` (postfix). The default action puts the result in parentheses: `(a op b)`, `(op a)`, `(a op)`.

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

## The host {#host}

The root gives the C# text of an expression: it takes the place of the block (in brackets). A language that uses the lexer of C# knows the tokens of C# by the names that the lexer gives (`name`, `number`); they are not checked at compile time.

**Flags.** `flag alternative` is the code that follows a flag (``` ``x code ```): it has an alternative of its own, so the language itself tells where it ends. Without it the flag takes the root, and the longest code that the root matches: a root that has statements takes the `;` after an expression (`Double d = ``x 4 / 2;` is left without its `;`). With it the code is only what the alternative matches: `flag e:expr => e ;` is an expression, and the `;` is the one of the host.

**Helpers.** `code { ... }` has members of the class, in C#: the methods that the actions call (`static String Number(String text)`). The text is copied where it is written; the braces in texts, characters and comments are not counted. The class that is made is `partial`, so the members can be written in a `.cs` file of the same project: `namespace X; public partial class Name { static String Helper(...) { ... } }` (a helper tells a mistake of the code with `Fail("message")`, that the base class has). Give the dialect its namespace (`dialect X.Name`) and write the same one in the `.cs` file: a dialect without a namespace is put in a namespace of its own, and the two parts would be two classes. The errors of C# are then at the lines of the `.cs` file. The language `sci` does it (`Scientific.dialect` and `Scientific.cs`); `code { }` is for a few members.

**What the compiler makes.** The C# text has the lines of the file: each action is at its own line (the columns are not the same), so the errors of C# in an action are at the right line of the `.dialect` file. The pattern, the lexicon and the code that reads the tree (a method for each alternative and each level, `__Eval` that finds the method of a node by its rule) are after the last line. A rule that has more than one alternative has the branches `rule__1`, `rule__2`...; the levels of operators are `name`, `name__2`...

## Examples {#examples}

The languages of the library that are made as dialects are the examples to read: `core_lib/System.ScientificComputing/Language/Scientific.dialect` (the language `sci`, with its helpers in `Scientific.cs` and its documents), and `test/unittest/dialect/` (`calc.dialect`: left operators, a lexicon and `fail`; `mini.dialect`: right, prefix and postfix operators, `%*` lists, `*`, `?`, a full name with a namespace; `words.dialect`: the lexer of C#). `april lang new Tools.Calc` makes a new one, with its documents and its test.

## Errors {#errors}

The syntax of the file is checked by the pattern, so its errors are those of the analyzer (`expected ";"`, `unexpected token "@"`, AP0002 and AP0003). The other errors of the file (AP0035) are told with their lines and the text of the file: a name that is not known, a label used twice, a rule that starts with itself (a left recursion, that the analyzer cannot do: use operators or a list), a missing root, the errors of the lexicon, the names of the language. The file is then a comment for C# (its first line has the columns moved two chars). A mistake of C# in an action is an error of C# at the line of the action. An error of the code of a block, told by `fail`, is AP0034.

## Limits {#limits}

- The words of the language of the dialect are not names: `import using dialect name alias target entry info doc tokens base csharp code operators over rule root flag left right prefix postfix param when` (a rule or a label cannot be `code` or `root`; `name`, `alias`, `flag` and `entry` can be the names of tokens and labels, as in `n:name`): the pattern has them as keywords.
- The action is the text to the next `;` that is not in a text (`"..."`) or a character (`'...'`): a `;` in brackets (a lambda with a body) ends it. A missing `;` makes the action take the next lines, and the error is told at the end of the file (`expected "}"`). In `$"..."` the holes (`{...}`) must not have a quote in them.
- The groups of elements `( a b )*` and the alternation inside an alternative are not in the syntax: use a rule.
- The root gives C# text of an expression (the way of `calc`); the languages that give statements come later.
- The left recursion that is indirect is not found.
