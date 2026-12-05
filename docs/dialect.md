# Dialect: a language in a few lines

> The document of the language, with the syntax and the examples, is `april lang document dialect` (`core_lib/System/Compiler/Languages/doc/Dialect.en.md` and `.zh.md`); this file keeps it and the notes of the implementation.

A `.dialect` file is the text of a language that is written in April (docs/languages-in-april.md) without the C# class: the compiler reads it and makes
the class (it derives from `System.Compiler.Languages.DialectLanguage`: the pattern, the lexicon and the code that reads the tree). The file is a source like
a `.cs` one: it is in the files of a project (`<path>*.dialect</path>`) or on the command line (`april build calc.dialect -o dir`), and the library that is
made has the language.

The files are the code of a language of the framework too, `dialect` (the extension of the file is its name), as `.lq` or `.lm` are: its grammar is a pattern
and its lexicon is a text, both in `modules/lang_dialect/text.src`; the analyzer of the framework matches the file with them, and the compiler of the
dialect (`modules/lang_dialect/dialect_compiler.cpp`) reads the tree, checks it and writes the C# text.

```
import System;                                  // import and using lines: the ones of the class and its actions
using System;

dialect Calc                                    // Namespace.Class
{
    name "calc";                                            // the name of the language, and its aliases (none of them is needed)
    alias "cc";
    info { description "Arithmetic with Int64."; }          // optional: <info><description>...</description></info>
    doc { en "Calc.en.md"; zh "Calc.zh.md"; }               // optional: the documents (resources of the project), one for each language

    tokens                                                  // optional, the lexicon (include/modules/lang_lexicon.h); `tokens base csharp;` is the default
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

## The parts

- **`dialect Full.Name { ... }`** the class (the namespace is the part before the last dot; it is the full name of the language, `<%Full.Name ...%>`).
- **`name "name";`** the name of the language (1-16 lowercase letters), **`alias "a", "b";`** its aliases (1-8 lowercase letters and digits, the first is a letter; `alias` can
  be told more than once). Neither is needed: a language that has no name is told by its aliases and by its full name (`<%Tools.Plain ... %>`), and one that has
  nothing of them only by its full name. The name and the aliases are used by one language only.
- **`info { key "text"; ... }`** the details: `<info><key>text</key>...</info>` (author, copyright, url, version, description, usage).
- **`doc "Name.md";`** or **`doc { en "Name.en.md"; zh "Name.zh.md"; "zh-CN" "Name.zhcn.md"; }`** the documents of the language: the name of the resource that has the
  text (Markdown) of each language (a culture: `en`, `zh`, `zh-CN`; a word, or a string when it has a `-`). The first is the default; `doc "Name.md";` is a document that has no language.
  The resources are the files of the `<resources>` of the project (docs/resources.md), with the names that are told here. It makes `Doc = "en=Calc.en.md;zh=Calc.zh.md"` in `LanguageAttribute`;
  `april lang document calc` shows the text, `april lang list` the first paragraph of it (docs/lang-command.md). A language is told once; a name has no `;` and no `=`.
- **`tokens { ... }`** the lexicon text as it is (the rules of `lang_lexicon.h`; its errors are told at their lines of the file). Without it the lexer of C# reads the
  code and the names that are not rules are its tokens (`name`, `number`...).
- **`rule name { alternative; alternative; ... }`** an alternative is a sequence of elements, then `=> action`, then `;`.
- **`operators name over operand { level; ... }`** a level is `left`, `right`, `prefix` or `postfix`, the operators (texts), and an optional `=> action`.
  The levels go from the lowest priority to the highest. The default action puts the result in parentheses: `(a op b)`, `(op a)`, `(a op)`.
- **`root alternative`** the root: the block is its elements (the end of the code is not one of them).
- **`flag alternative`** (optional) the code that follows a flag (``` ``x code ```): it has an alternative of its own, so the language itself tells where it ends. Without it the flag
  takes the root, and the longest code that the root matches: a root that has statements takes the `;` after an expression (`Double d = ``x 4 / 2;` is left without its `;`). With it
  the code is only what the alternative matches: `flag e:expr => e ;` is an expression, and the `;` is the one of the host. (The pattern is `$: flag_start $dialect_flag code_end? | root code_end? ;`:
  `flag_start` is a token that the analyzer adds before the code of a flag for the language that names it, as it adds `code_end` after the code.)
- **`code { ... }`** members of the class, in C#: the methods that the actions call (`static String Number(String text)`). The text is copied where it is written; the braces in texts,
  characters and comments are not counted.

**The helpers in another file.** The class that is made is `partial`, so the members that `code { }` would have can be written in a `.cs` file of the same project:
`namespace X; public partial class Name { static String Helper(...) { ... } }` (a helper tells a mistake of the code with `Fail("message")`, that the base class has). Give the
dialect its namespace (`dialect X.Name`) and write the same one in the `.cs` file: a dialect without a namespace is put in a namespace of its own, and the two parts would be
two classes. The errors of C# are then at the lines of the `.cs` file. `Scientific.dialect` does it (`Scientific.cs`); `code { }` is for a few members.

An *element* is a name (a token of the lexicon, or a rule) or a literal (`"("`, a keyword), with a label before it (`e:expr`; a name is its own label), and a suffix:

| suffix | meaning | the value |
|---|---|---|
| none | one | `String` |
| `?` | none or one | `String`, `null` when it is absent |
| `*` `+` | none or more, one or more | `String[]` |
| `% "sep"` `%+ "sep"` | a list of one or more, separated by the literal | `String[]` |
| `%* "sep"` | a list that can be empty | `String[]` |

The value of a token is its text, the value of a rule is what its action gave. A literal has no value (unless it has a label). An alternative that has no action must have
one element that has a value (it is its value).

## The actions

An action is an expression of April that gives the C# text. The labels are variables (`String`, `String[]` for the lists); in an operator level they are `a`, `op`, `b`
(binary), `op`, `a` (prefix), `a`, `op` (postfix). The action ends at the first `;` that is not in a text or a character. Two calls are added: `fail("message")` and
`fail(label, "message")`, an error of the code of the block (AP0034) at the place of the label (the first one of a list); `fail` is an expression of type `String`, so it can be
used in a conditional. The usings of the file are the ones that the action sees; the methods of `code { }` are called by their names.

## What the compiler makes

The C# text has the lines of the file: each action is at its own line (the columns are not the same), so the errors of C# in an action are at the right line of the
`.dialect` file. The pattern, the lexicon and the code that reads the tree (a method for each alternative and each level, `__Eval` that finds the method of a node by its
rule) are after the last line. A rule that has more than one alternative has the branches `rule__1`, `rule__2`...; the levels of operators are `name`, `name__2`...

The syntax of the file is checked by the pattern, so its errors are those of the analyzer (`expected ";"`, `unexpected token "@"`, AP0002 and AP0003). The other errors
of the file (AP0035) are told with their lines and the text of the file: a name that is not known, a label used twice, a rule that starts with itself
(a left recursion, that the analyzer cannot do: use operators or a list), a missing root, the errors of the lexicon, the names of the language. The file is then a comment for C#
(its first line has the columns moved two chars). A mistake of C# in an action is an error of C# at the line of the action.

## Limits (v1)

- The words of the language of the dialect are not names: `import using dialect name alias info doc tokens base csharp code operators over rule root flag left right prefix postfix`
  (a rule or a label cannot be `code` or `root`; `name`, `alias` and `flag` can be the names of tokens and labels, as in `n:name`): the pattern has them as keywords.
- The action is the text to the next `;` that is not in a text (`"..."`) or a character (`'...'`): a `;` in brackets (a lambda with a body) ends it. A missing `;`
  makes the action take the next lines, and the error is told at the end of the file (`expected "}"`).
- The groups of elements `( a b )*` and the alternation inside an alternative are not in the syntax: use a rule.
- The root gives C# text of an expression (the way of `calc`); the languages that give statements come later.
- A language that uses the lexer of C# knows the tokens of C# by the names that the lexer gives (`name`, `number`); they are not checked at compile time.
- The left recursion that is indirect is not found.
- In `$"..."` the holes (`{...}`) must not have a quote in them (the action ends at the first `;` out of the text).

## Tests

`test/unittest/test_dialect.py` and `test/unittest/dialect/*`: `calc.dialect` (left operators, a lexicon, `fail`), `mini.dialect` (right, prefix and postfix operators, `%*` lists,
`*`, `?`, a full name with a namespace), `words.dialect` (the lexer of C#), the programs `run_*.cs` that use the built libraries, and the `bad_*.dialect` files with their errors.
The code is in `modules/lang_dialect` (`text.src`: the pattern and the lexicon of the files; `lang_dialect.cpp`: the definition of the language and its translation;
`dialect_compiler.cpp`: reads the tree, checks it, writes the C# text; `include/modules/lang_dialect.h`). The language is added in the constructor of
`april_compiler_t` (modules/april/compiler.cpp); the analyzer asks it to translate the file (`__translate_file` in modules/compile/analyze_tree.cpp), and the C# text
becomes the source of the file, so the errors of C# are at the lines of the file. The base class is in `core_lib/System/Compiler/Languages/Dialect.cs`.
