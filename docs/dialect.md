# Dialect: how it is made

> The language itself (the syntax, the actions, the limits, the examples) is told by its document: `april lang document dialect` (`core_lib/System/Compiler/Languages/doc/Dialect.en.md` and `.zh.md`). This file is only the notes of the implementation.

A `.dialect` file is the text of a language that is written in April (docs/languages-in-april.md) without the C# class: the compiler reads it and makes
the class (it derives from `System.Compiler.Languages.DialectLanguage`: the pattern, the lexicon and the code that reads the tree). The file is a source like
a `.cs` one: it is in the files of a project (`<path>*.dialect</path>`) or on the command line (`april build calc.dialect -o dir`), and the library that is
made has the language.

The files are the code of a language of the framework too, `dialect` (the extension of the file is its name), as `.lq` or `.lm` are: its grammar is a pattern
and its lexicon is a text, both in `modules/lang_dialect/text.src`; the analyzer of the framework matches the file with them, and the compiler of the
dialect (`modules/lang_dialect/dialect_compiler.cpp`) reads the tree, checks it and writes the C# text.


## What the compiler makes

The C# text has the lines of the file: each action is at its own line (the columns are not the same), so the errors of C# in an action are at the right line of the
`.dialect` file. The pattern, the lexicon and the code that reads the tree (a method for each alternative and each level, `__Eval` that finds the method of a node by its
rule) are after the last line. A rule that has more than one alternative has the branches `rule__1`, `rule__2`...; the levels of operators are `name`, `name__2`...

The syntax of the file is checked by the pattern, so its errors are those of the analyzer (`expected ";"`, `unexpected token "@"`, AP0002 and AP0003). The other errors
of the file (AP0035) are told with their lines and the text of the file: a name that is not known, a label used twice, a rule that starts with itself
(a left recursion, that the analyzer cannot do: use operators or a list), a missing root, the errors of the lexicon, the names of the language. The file is then a comment for C#
(its first line has the columns moved two chars). A mistake of C# in an action is an error of C# at the line of the action.

## Tests

`test/unittest/test_dialect.py` and `test/unittest/dialect/*`: `calc.dialect` (left operators, a lexicon, `fail`), `mini.dialect` (right, prefix and postfix operators, `%*` lists,
`*`, `?`, a full name with a namespace), `words.dialect` (the lexer of C#), the programs `run_*.cs` that use the built libraries, and the `bad_*.dialect` files with their errors.
The code is in `modules/lang_dialect` (`text.src`: the pattern and the lexicon of the files; `lang_dialect.cpp`: the definition of the language and its translation;
`dialect_compiler.cpp`: reads the tree, checks it, writes the C# text; `include/modules/lang_dialect.h`). The language is added in the constructor of
`april_compiler_t` (modules/april/compiler.cpp); the analyzer asks it to translate the file (`__translate_file` in modules/compile/analyze_tree.cpp), and the C# text
becomes the source of the file, so the errors of C# are at the lines of the file. The base class is in `core_lib/System/Compiler/Languages/Dialect.cs`.
