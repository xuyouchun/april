# Languages written in April

A language of the blocks (`<%name ... %>`) can be written in April: a class that derives from `System.Compiler.Languages.Language`. The compiler (C++)
asks its names, its pattern and its lexicon once, and gives the tree of every block to it as a block of memory (`lang-tree.md`); the language returns the C#
text that takes the place of the block. No process is started: the compiler runs the code of April in its own process, with the interpreter.

This file is about the classes, the marks and the host (phase C of the plan). The registry of the names, the lexicon, `using lang` and the caches come next.

## The classes (`core_lib/System/Compiler/Languages`)

```csharp
[Language("calc", Aliases = "cc", Info = "<info><author>ann</author><version>1.0</version></info>")]
public class Calc : Language
{
    public override String GetPattern() => "...";
    public override String Translate(ParseTree tree, LanguageContext context) => "...";     // C# text
}
```

- `LanguageAttribute(name)`: `Name`, `Aliases` (separated by a comma or a space), `Info` (XML: author, copyright, url, version, description, usage), `Doc` (the documents: the
  language and the resource of each, `"en=Sci.en.md;zh=Sci.zh.md"`, the first is the default; a name with no `=` is a document that has no language. The resources are Markdown
  texts of the project; `april lang document` shows them, see docs/lang-command.md)
  `Support`: what the IDE knows of the language (colors, completion, templates of files): the class that derives from `LanguageSupport` (April.DevTools.Languages), as
  `Namespace.Class` of the assembly that has the language, or `File.apl:Namespace.Class` of another assembly next to it. `april lang list --format json` tells it (`support`) with the
  file of the assembly (`path`); the IDE loads the assembly with `Assembly.Load` (the JIT, or the interpreter) and registers the class (`ExternalLanguages.Load`, devtools/common/processes).
- `Language`: `GetPattern()` (abstract), `GetLexicon()` (virtual, the default is `"base csharp"`), `Translate(ParseTree, LanguageContext)` (abstract). The class needs a constructor without
  parameters.
- `LanguageException(message[, line, column | node | token])`: an error of the code of a block, shown at its place.
- `Translate(ParseTree tree, LanguageContext context)`: **the context** of the block
  (`LanguageContext.cs`). It tells the file (`FilePath`, `FileName`; `AssemblyName` is empty for now), how the code is written (`Form`: `Block` `<%x ... %>`, `Flag` ``` ``x ```, `File`),
  the word that tells the language (`Name`), the text of the block (`Text`) and its place in the file (`BeginLine`, `BeginColumn`, `EndLine`, `EndColumn`). The lines and columns of the tree are
  in the code of the block, `Position(node | token | line, column)` tells the ones of the file (`SourcePosition`). **Messages:** `Error`, `Warning` (AP4030), `Info` (AP1030) at a node, a token or a
  place: they do not stop the translation; when there is an error the block is the number 0 and all the errors are told (the first one first). A `LanguageException` is one more error.
  `NewName("t")` is a name that the file has not got from it yet (`__t1`, `__t2`); `Shared` is a table that lives as long as the compile. `Mark(node | token)` / `At(node, text)` write a mark
  `/*@line:column*/` in the text: the tokens that follow have that place in the code of the block (until the next mark), so an error of C# in the text is told there. `LanguageContext.ForTest(language, text)` makes
  a context for a test.
- `Language` has the helpers of a language that is written by hand: `IsNode`, `IsToken`, `Fail(message)`, `Fail(element, message)`, `Warn(message)`, `Warn(element, message)` (static; they are the ones that the
  actions of a dialect call), and `Context` (static: the context of the block that is translated now; it is only valid while `Translate` runs).
- `CSharp` (`CSharp.cs`): the text of C# that a language writes: `Literal` (text, char, Boolean, Int32, Int64, Double: with the escapes), `Identifier` (a keyword gets `@`), `IsKeyword`, `IsIdentifier`, `Paren`, `Member`,
  `Call`, `Generic`, `Index`, `Cast`, `Binary`, `Unary`, `Conditional`, `Tuple`, `NewArray`, `New`, `Lambda`, `LambdaBlock`. `CodeWriter` writes the statements of many lines with their indentation
  (`Line`, `Open(head)`, `Close()`). Tests: `test/unittest/core_lib/System/Compiler/csharp_text.cs`, `test/unittest/language_context/`.
- `LanguageNames.Check(name, aliases)`: the rules of the names. Name: one word of lowercase letters, 1 to 16 characters. Alias: lowercase letters and digits that
  starts with a letter, 1 to 8 characters. A name or an alias that is longer is an error (the host reports it when it finds the language).
- `LanguageClassAttribute(typeof(Class))`: the mark of the assembly. **The compiler writes it**: a class that has `LanguageAttribute` adds the mark to its assembly
  (`attribute_ast_node_t::__mark_language_class`, ast.cpp), so it is quick to know that an assembly has languages and which classes are (a program cannot list the
  types of an assembly).
- `LanguageHost`: static methods that the compiler calls: `Discover(Assembly)` (finds the marks, checks the names, makes the languages), `Count`,
  `ClassNameOf/NameOf/AliasesOf/InfoOf/DocOf(index)`, `DocumentOf(index, entry)` (the text of the resource of an entry of `Doc`, or null), `PatternOf/LexiconOf(index)`, `TranslateWith(index, address, size)`. A call that fails returns null (or -1), and the
  error is asked by `ErrorLine()`, `ErrorColumn()`, `TakeError()`: an exception is not thrown through the compiler.

## The host (C++)

- `include/modules/lang_host.h`: `apl_language_host_t` (`discover`, `get_pattern`, `get_lexicon`, `translate`), `apl_language_t`, `apl_error_t`. The compiler module
  knows only this interface.
- `exec::create_language_host(rt_context_t&)` (exec.cpp) implements it: it prepares the interpreter as `execute` does (the static constructors of the libraries, the
  collector, the threads), and then runs a call at a time in the same context, so what the languages keep lives as long as the host. The arguments are pushed by
  commands (`new_push_ref_command`, `new_push_int32_command`: a `Type`/`Assembly` of the reflection is the `rt_type_t *` / `rtlib::reflection_assembly_object`, a
  `String` is `rt_string_object_of(rtlib::new_rt_string(text))`), the result is popped by `new_pop_ref_command` / `new_pop_int32_command`.

## The languages in the compiler (`modules/lang_apl`)

- `april_xcompiler_t::__discover_languages` (called by `__init_compiler`): a reference assembly (not System) that has the bytes `LanguageClassAttribute` (the mark that
  the compiler writes) is loaded in one interpreter session (`__language_sessions`, destroyed at the end of the compile: two live hosts crash, and a live host
  breaks the run of the program). The host tells the languages, their patterns and their lexicons, and `april_compiler_t::add_apl_language` registers them.
- `apl_languages_t::add` (include/modules/lang_apl.h): the factory has the name, the aliases and the full name (and the full name without `System.`) of the language; a
  name that another language has is an error (`the name "calc" is used by another language`). A language is `apl_lang_t`: the services of cs, with the tokens of
  the lexicon (`apl_lang_service_t`), the values of the branches that the pattern defines, the pattern, and the markers (`<%` `%>`) that the lexer finds (not
  in a string or a comment). A lexicon `base csharp` leaves the tokens to cs: its pattern can use only the tokens and the branches of cs.
- The built-in languages have full names too: `System.Compiler.Languages.Linq`, `.Loom`, `.C` (the old names stay).
- The root of the pattern (`$:`) is built by the language itself (see the translation below).
- The numbers of the values: 29 languages together (all of them: cs, c, lq, lm, and these), 1023 tokens for each (the rules and the literals of its pattern).

### The translation

A block of a language of April is translated to C# text, which replaces the block in the code (`Twice(<%calc 9 / 3 %>)` is read as `Twice((9L / 3L))`).

- **Services.** `lang_translate_service_t` (compile.h, `lang_service_type_t::translate`): `build_root` builds the root node (the other languages use the hard-wired
  `__root_ast_builder_t`; `ast_factory.cpp` asks the translate service first) and `translate(root, block, text, error)` gives the C# text. `apl_lang_service_t`
  implements it: the named branches of the pattern become `apl_ast_node_t` (the rule name and the elements that were matched, tokens and nodes); the root has
  the rule `""`.
- **The tree.** `translate` writes the nodes with `lang_tree_builder_t` (docs/lang-tree.md; the token kind is the rule of the lexicon, or the text for a literal;
  the lines and columns are relative to the block, the token that ends the code is dropped) and calls `host->translate(index, bytes)`, so the April method
  `Language.Translate(ParseTree, LanguageContext)` reads the tree through `ParseTree` / `ParseNode` / `ParseToken`.
- **Splice.** `analyzer_element_reader_t::__append_translation` (analyze_tree.cpp, used by both forms of embedding, the flag ``x and `<%x ... %>`) wraps the text in
  parentheses, reads it with the lexer of C#, gives each token the text it has and the code unit of the whole block (so an error of C# points to the block), and
  appends the tokens to the elements; so a block is one expression of C#.
- **The code of a flag.** ``x code is read until its language says that it is complete (`find_prefix_end`: the longest prefix that can end). The grammar of the language can have an alternative of its
  own for it: the reader adds the empty token `flag_start` before the code (the languages that name it in their patterns; `analyzer_t::has_flag_start`), the root is
  `$: flag_start $code code_end? | ... ;`, and what the alternative does not match (a `;` after an expression) is not the code. In a dialect: `flag alternative`. The tree does not have the token.
- **The context and the messages (C++).** `apl_language_host_t::translate(index, tree, size, info, text, error)`: `info` (`apl_translate_info_t`, lang_host.h) is written as a text of fields separated by the character 1 and
  read by `LanguageContext.Parse`; the messages come back through `LanguageHost.TakeMessages` (level, line, column and text), as `error.others` (`lang_translate_error_t::level`: 0, 1, 2), also when the translation is done.
  `__append_translation` (analyze_tree.cpp) logs them (AP0034, AP4030 `embedded_translate_warning`, AP1030 `embedded_translate_info`) and reads the marks. The word that tells the language in `<%word` is read back from the source.
- **Errors.** A `LanguageException(message, line, column)` thrown by `Translate` is the log code AP0034 (`embedded_translate_error`) at that line and column of the
  block (the whole block when there are none); the text is then `0`, so the compile goes on and tells the other errors. A syntax error of the pattern is an
  error of the analyzer, as for the other languages.
- **Types of the host variables (not done, assessed).** A block is translated while the host code is being read, before any scope exists, so a language cannot ask the type of `x`. The information is
  there later: `expression_compile_context_t::variable_region->get(name)` (core.h) gives the variable and its type when the method is compiled. A way is an expression of the block that is expanded at that
  point (translate, read the text with the analyzer of cs, make the expression, compile it). The pieces that are not there: the expression classes are in core and the analyzer in compile (a callback
  that the compile module registers is needed); the passes that look at the expressions before the compile (the check of the generic casts, the flow of the nullables) cannot see into a block that
  is not expanded yet; the language host must be alive in that phase. It is a design of its own, not a change of `Translate`: the context has no `Host` for now.
- **Nodes (phase 4 of docs/merged-languages.md).** A language can make a tree of nodes instead of text: it overrides `SyntaxNode TranslateNode(ParseTree, LanguageContext)`
  (`Translate` then is `TranslateNode(...).ToCode()`; the default of `TranslateNode` is `Ast.Raw(Translate(...))`, a language overrides one of the two). The nodes are in
  `core_lib/System/Compiler/Languages/SyntaxNode.cs`: `SyntaxNode` (`Kind`, `Children`, `IsStatement`, `Language`, `ToCode()`) and the factory `Ast`: names, literals, `Member`, `Call`,
  `Index`, `Unary`, `Binary`, `Assign`, `Conditional`, `Lambda`, `Cast`, `New`, the statements (`Local`, `If`, `While`, `Foreach`, blocks...), `RawCode(language, text)` (`Ast.Raw`, `Ast.Code(node)`)
  and the templates `Ast.Expr("Math.Pow($0, $1)", a, b)` / `Ast.Stmt(...)` (`$0`... are the holes, `$$` is a `$`). The printer writes C# and puts the brackets that the operators need
  (`(a + b) * c`; a hole that is a whole argument has none; a `RawCode` that is not a name or a call or a group is an operand in brackets); the statements are written with `CodeWriter`. The
  printer is the first backend: later the compiler reads the nodes without the text (phase 5; the leaves `RawCode` are read by the analyzer of their language). Test: `test/unittest/test_syntax_node.py`.
- **Not done:** a cache of the translations by the hash of the tree; the branches of C# (`$expression`) in the pattern of a language of April (error `a branch of C#
  cannot be used in the pattern ... yet`); contextual keywords for a `base csharp` language.
- **Dialect (phase E2).** A language can be written as a `.dialect` file instead of a C# class: see docs/dialect.md. The files are the code of a language of the framework, `dialect` (module `modules/lang_dialect`: a pattern and a lexicon in `text.src`, as lq and lm have), and the compiler of the dialect reads the tree that the analyzer matched.
- **Gotchas.** The interpreter crashes ("unexpected command: push local object ptr") on a chain of calls that return structs and on expression-bodied members that
  return structs: write block bodies with locals (this is why `ParseNode.IsToken` has no struct returns).

### `using lang`

`using lang xx = Full.Name;` at the head of a file (before any code that is not a comment, an import or a using): in the file the language has the name `xx`
only: its name and its aliases are not names of it any more (`unknown embedded language`), the full name is (it is the one that names the class, it can not be
ambiguous). `xx` has 1 to 8 lowercase letters or digits, and starts with a letter. The directive is read twice: `code_section_builder_t::__apply_using_lang`
(utils.cpp) before the code is cut in sections (the flags `<%xx` are found with the names of the file: `global_context_t::lang_id_in`), and the grammar of cs
(`$using`, `using_ast_node_t::is_language`), that does nothing with it. `using lang = System;` is still the alias of a namespace that is named `lang`.

## Tests

- `april dump languages <file>` (not in the help): builds the file, finds the languages of it and of its libraries, and writes for each one the names, the pattern,
  the lexicon and the result of translating the sample tree (non-ASCII characters as `\uXXXX`).
- `test/unittest/test_language.py`: `language/*.cs` run as programs (the methods of `LanguageHost`, the marks, the rules of the names), and the dump of
  `dump_languages.cs` is compared with `dump_languages.expect`; `bad_name.cs` must be refused with the message of the length.
- `test/unittest/test_language_embed.py`: `language_embed/lib.cs` (the languages `calc`, that has a lexicon of its own, and `words`, that has `base csharp`) is built
  to a library, and the programs of the directory are compiled with it: the names (name, alias, full name, `<%x ... %>`), the errors of the syntax and of the
  lexicon, an unknown language, a name used twice, `using lang` (valid names, names that are not valid any more, wrong directives), and the translation: the
  programs are built, `run_languages.cs` is run with the library (`calc` and `words`), and `div_zero.cs` has the error of the translation at its place.
- `test/unittest/test_lexicon.py`: the lexer of the lexicons alone (`april dump lexicon`).
