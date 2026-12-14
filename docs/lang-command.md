# april lang: the languages that can be embedded

`april lang` tells what languages a block `<%name ... %>` can have, their details and their documents. It does not compile a program: it loads the libraries that it is
given (or the ones that are next to `System.apl`: `System.*.apl`), asks their languages the way the compiler does (docs/languages-in-april.md), and reads the documents
from the resources of the assemblies.

```
april lang list [files ...]                    the languages: name, aliases, source, a summary
april lang check [files ...]                   the documents of the languages: are they there, are they read, have they a summary
april lang info <language> [files ...]         the details of one language (not its document)
april lang document <language> [files ...]     the document of one language
april lang translate <language> <code> [files ...]   the C# text that the language makes of a block
april lang eval <language> <code> [files ...]        the value of a block (it is run)
april lang tokens <language> <code> [files ...]      the tokens that the language reads from the code
april lang new <Namespace.Class> [--dir d] [--kind csharp]   the files of a new language (a dialect project, or a class of Language)
```

`files` are libraries (`.apl`), or sources and projects (they are built as `april run` does, and the languages of their libraries are found). Without files the libraries next to
`System.apl` are used. `<language>` is its name (`sci`'s `science`), an alias, or its full name (`System.ScientificComputing.Scientific`).

The languages of the compiler (`dialect`, `linq`, `loom`, `c`, `csharp`, `async`, `collections`, `dynamic`, `extensions`, `literals`, `patterns`, `ranges`, `records`) are always in the list, with the source `built-in`, and they have documents (below): the resources `Compiler/Languages/doc/<Name>.en.md` and `.zh.md` of `System.apl` (`core_lib/System/System.project`). The examples of a document are run by `test/unittest/test_lang_docs.py`; a block ` ```members ` holds declarations that the examples need (members of the class of the program), a block ` ```types ` holds types of the file (a static class of extension methods), neither has an output block. A language has a **name** (`linq`) and,
when it has one, an **alias** that is its short form (`lq`); the alias is the usual extension of its files (`.lq`), and the name can be one too. Both tell the language in a block
(`<%lq ... %>`, `<%linq ... %>`) and in the command (`april lang info lq`).

## list

```
NAME     ALIASES  SOURCE                      SUMMARY
dialect           built-in                    `dialect` is the language that makes languages: a `.dialect` file is the text of a lang...
linq     lq       built-in                    `linq` (the alias is `lq`) is the language of queries: a block `<%lq ... %>` in C# code...
science  sci      System.ScientificComputing  Numbers, vectors and matrices as expressions in a block of C#: ...
```

The summary is the first paragraph of the document (its first text that is not a title, a comment, a table or a block of code, in one line, cut to 90 characters), in the
language that `document` would choose; a language that has no document shows its `description`. `--format json` gives an array of objects (`name`, `aliases`, `class`,
`source`, `summary`, `documents`).

## check

`april lang check [files ...]` looks at the documents that every language says that it has (`Doc = "en=...;zh=..."`, `doc { }` of a dialect) and tells what is wrong, as a build would
need it: the resource is not there or cannot be read (an **error**), it is empty (error), a culture is told twice (error), the language says no document at all (**warning**), the document
has no summary, a first paragraph after the title (warning). Each language is a line, `name  ok|warning|ERROR  cultures`, with its problems under it, and the end tells the numbers
(`4 languages, 0 errors, 1 warnings`). `--format json` gives `{"languages": [{"name", "documents", "problems": [{"level", "message"}]}], "errors", "warnings"}`.
The exit code is 1 when there is an error (`error: the check found N errors`), so it can be a step of a build; warnings do not change it.

## info

Only the details of `LanguageAttribute.Info`: the full name, the aliases, the source, then `author`, `copyright`, `url`, `version`, `description`, `usage` and the other keys,
and the languages of the documents (`documents: en, zh`). The text of the document is not shown: that is `document`. `--format json` has the same in an object.

## document

```
april lang document sci                         the document, in the language of the system
april lang document sci --lang zh               the Chinese one
april lang document sci --list                  the languages and the sections of the document
april lang document sci --section operators     only one section (with its sub sections)
april lang document sci --format json           {"language", "culture", "resource", "text"}
```

**The language of the document.** `--lang` (`en`, `zh`, `zh-CN`; the case and `_` or `-` do not matter), else the environment: `APRIL_LANG`, `LC_ALL`, `LC_MESSAGES`, `LANG`,
`LANGUAGE`, and on Windows the language of the user. For each wish: the same culture, then the language of it (`zh-CN` takes `zh`), then a culture of the language
(`zh` takes `zh-CN`). When there is none: the document that has no language, then `en`, then the first. When `--lang` is told and the document is another one, a `note:` is written
to the error stream. The exit code is 0.

**The sections.** A document is Markdown. A title can end with an id, `## Operators {#operators}`: `--section` takes the id (the case does not matter), else the title or the start
of it, and shows the title and what follows it up to the next title of the same level or a higher one. The ids are not shown in the text. The lines in a block of code (```` ``` ````)
are not titles. `--list` shows the ids:

```
documents: en, zh   (shown: en)
sections:
  summary       The language sci
    quickstart    Quick start
```

## translate, eval, tokens

Ask a language what it does with the code of a block, without a program of your own. `<code>` is the text that is between `<%name` and `%>`; `--file <path>` reads it from a file
(`--file -`: from the standard input), which is for code of many lines. The language is found as for `info`, and the libraries (`files`) are the ones that it is in.

```
april lang translate sci "[1, 2; 3, 4] \\ [5, 6]"
System.ScientificComputing.Sci.LDiv(System.ScientificComputing.Sci.VCat(...), System.ScientificComputing.Sci.HCat(...))

april lang eval sci "1 + 2"                                              3
april lang eval sci --statement --with "Double x = 3;" "x = x * 2; print(x)"     6
april lang tokens sci "a = 4;"
name 'a' 1:1
= '=' 1:3
number '4' 1:5
; ';' 1:6
```

- **translate** writes the text that the language gives for the block (the one that the compiler puts in the place of the block). The block is the value of `var value = <%name code %>;`, so an error
  of the code is told as the compiler tells it (`AP....`, with the line of the probe), and the exit code is 1. `--statement` has no effect on it.
- **eval** compiles and runs a program that writes the value of the block: `Console.WriteLine(<%name code %>);`, or with `--statement` the block as a statement, `<%name code %>;` (it writes
  by itself, with the `print` of the language). The program is in a process of its own and the exit code of it is the one of the command. The builds are made in a temporary directory
  (the cache of the user is not touched).
- **tokens** writes one token on each line: `kind 'text' line:column` (the text has `\n`, `\t` as escapes; the numbers are of the code, from 1). For a language that has a lexicon of its
  own they are all the tokens that the lexicon reads, without the ones that it skips. A language that reads the tokens of C# (`tokens base csharp`) shows those that its pattern takes, as the compiler gives them.
- **--with "C# statements"** are written before the block: the variables that the code uses (a language reads the variables of the C# that it is in: `Double x = 3;`). They are for translate and eval.

The program is made in a temporary directory, with `import <assembly>; using <namespace of the language>;`, and removed at the end. It is the compiler that does the work: the hooks are the variable `APRIL_DUMP_LANG`
(`translate` or `tokens`; the text of the block is written to the standard output, and the block is the number 0 in the rest of the program), which is read by `analyze_tree.cpp` and `apl_service.cpp`, as `APRIL_DUMP_XIL` is for `dump xil`.
The languages of the compiler (`dialect`, `linq`, `loom`, `c`) can be run with `eval` only: they have no text or tokens to show.

## new

`april lang new Tools.Calc` makes the project of a language that works, to be changed: the dialect `Tools.Calc` (arithmetic with `Int64`), the project, the documents with the standard sections
in English and Chinese, and a program that tests it. With **--kind csharp** the language is a class of April that derives from `Language` (the pattern, the lexicon and `Translate` are written by hand:
the way for a language that a dialect cannot say), with the files `Calc.cs`, `Tools.project`, `doc/Calc.{en,zh}.md` and `test/CalcTest.cs`. **--kind dialect** is the default.

```
Tools/Calc.dialect          the language (name "calc"; docs/dialect.md)
Tools/Tools.project         the project: the dialect, and the documents as resources
Tools/doc/Calc.en.md        the documents: every standard section (see below), the examples run
Tools/doc/Calc.zh.md
Tools/test/Calc.cs          a program with EXPECT: april run Tools/test/Calc.cs build/Tools.apl
```

- The full name is `Namespace.Class` (or `Class`). The directory and the assembly are named as the namespace (`Tools`; as the class when there is none).
- **--name word** is the name of the language (1-16 lowercase letters); the default is the class in lowercase. **--dir** is where the directory of the project is made (default: the current one).
  A file that is there is not written over: the command fails, unless **--force** is told. **--kind** is `dialect` or `csharp` (another one is an error).
- The end of the output tells what to do next: `april build Tools/Tools.project -o Tools/out`, `april run Tools/test/Calc.cs Tools/out/Tools.apl`, `april lang document calc Tools/out/Tools.apl`.
- The comments `<!-- ... -->` in the documents are what is left to write (a comment of one line is not shown by `document`). The examples of the documents are tested as the others (`lang_docs.py check`).

## The documents of a language

A language tells them in its attribute, `Doc = "en=Sci.en.md;zh=Sci.zh.md"`, and the project has the files as resources with those names:

```
dialect System.ScientificComputing.Scientific
{
    name "science";
    doc { en "System.ScientificComputing.Scientific.en.md"; zh "System.ScientificComputing.Scientific.zh.md"; }
}
```

```xml
<resources>
    <resource><path>Language/doc/Scientific.en.md</path><name>System.ScientificComputing.Scientific.en.md</name></resource>
    <resource><path>Language/doc/Scientific.zh.md</path><name>System.ScientificComputing.Scientific.zh.md</name></resource>
</resources>
```

The names of resources are looked up in all the loaded assemblies (docs/resources.md): begin them with the name of the project. A name that is not a resource is an error of `document`
(`the document 'X' of the language 'y': the document is not found`). A language written in C# has `[Language("x", Doc = "...")]`.

**The documents of the languages of the compiler** are resources of `System.apl` (the project `core_lib/System/System.project` lists them), named
`System.Compiler.Languages.<Class>.<culture>.md` (`Linq`, `Loom`, `C`, `Dialect`; `en` and `zh`), and their files are in `core_lib/System/Compiler/Languages/doc/`. The table of the built-in languages
(`april_builtin_languages` in `modules/april/lang_cli.cpp`) tells the names, and `april lang` reads the resources of `System.apl` (the libraries that are loaded have it, else it is loaded for the reading).
After a change of them rebuild the library: `bin/april build core_lib/System/System.project -o .`. The document of `dialect` has no examples to run: its blocks ```` ```dialect ```` are whole files, and the test builds each of them.

The usual sections of a document (the ids are the same in all the languages, so `--section` does not depend on the language): `summary` (the title and the first paragraph),
`quickstart`, `syntax`, `values`, `literals`, `operators`, `indexing`, `statements`, `functions`, `host`, `examples`, `errors`, `limits` (and the ones that the language needs, `complex`, `sparse`...).

**The examples.** A block of code (```` ```csharp ````) that is followed by a block ```` ```output ```` is run by `test/unittest/lang_docs.py` (`python lang_docs.py fill doc.md` writes the output, `check` compares it;
the top of the document tells the program what it imports: `<!-- test: import System; using System; -->`), and `test_lang_docs.py` runs them for every document, and checks that the languages of
a document have the same examples (the comments of the code may differ) and the same sections. A comment of one line (`<!-- ... -->`) is not shown by `document`.

## Exit codes and errors

0 done; 1 a language or a document is not found, a library cannot be loaded, the code of a block is wrong (`error: ...` on the error stream, or the errors of the compiler); 2 the command line is wrong (`ERROR: ...`).
`eval` ends with the exit code of the program.

## How it is made

`april_xcompiler_t::lang` (modules/april/compiler.cpp) loads the libraries in a host of the languages (`exec::create_language_host`, the same that the compiler uses; the first library
is its main assembly), reads `LanguageHost.DocOf`, and gives the entries to `april_lang_run` (modules/april/lang_cli.cpp), which does the choice of the document, the sections and
the output. The text of a document is read by `LanguageHost.DocumentOf(index, entry)` (`System.Runtime.Resource`). The tests are `test/unittest/test_lang_cli.py`.

`translate`, `eval` and `tokens` take the entry of the language (`april_lang_pick`), write a probe program in a temporary directory, and start `april check` (with `APRIL_DUMP_LANG`) or
`april run --interpret` on it as a process of its own: a second session of the interpreter after the host of the languages in the same process was not stable (a crash that came now and then). `tokens` of a language that has a
lexicon of its own does not need the probe: the lexicon is read from the host (`get_pattern`, `get_lexicon`) and the code is tokenized in the process (`__lang_tokens` in compiler.cpp).
