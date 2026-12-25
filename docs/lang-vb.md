# The language vb: a language of whole files, in C++


Status: M0-M7 are done; the completion plan (section 3.2) added most of the rest of the language, and its last part lists what is left. The plan below is what was found when the code was read (2026-12-16), and the milestones that follow from it. `docs/lang-params.md` has the rules for the parameters
and the environment that a main language gives; this file is about the language itself.

## 1. What vb is

A language that reads whole files, as cs does (`is_main_language`): its extension (`.vb`) says that a file is written in it. It takes no parameters. It has its own lexer (the end
of a line is a token, `_` continues a line, `'` starts a comment, the words are not sensitive to the case), its own patterns (`text.src`) and its own builders of the ast (C++).

**vb is not above or below any other language.** In a project, `.cs` and `.vb` files live together, and a file can have the languages of the project, the ones it says and the one
of its extension; two rules of the same grammar are decided by the order of the languages (what the file says, then `<languages>`, then the extension). What differs between
languages is told by the languages themselves, through their services:

* **The case of the names** is the one of the language that made the node (`lang_service_base_t::ignores_case`, `ast_node_t::case_mode`): vb looks a name up without the case
  (the exact name first, then the only one that is the same without the case; two of them is an error), cs with it, in the same file or project. The nodes of the common rules
  take it from their parents.
* **The names that every file of vb has** (`Len`, `Mid`, `vbCrLf`: the static members of the classes of the library) are `publish_default_usings`.
* **How a file says its languages** (`Imports Language x` here, `using language x;` in cs) is `says_languages_with_imports`.
* **The base service** (`modules/lang_base`, part of the compiler: `base_lang_service_t`): what every merged language is made on, the builders of the nodes of the common
  contract (`common.src`), the rules of april (the imports and the usings of a file) and the common lexer. cs is a language that is put on it, as vb is (the library
  `april_lang_cs` has its grammar and its service only). The rules of a language that build as another one (`vb_x` as `base_x`) use the names of the branches of
  the base (`lang_base/analyze_tree.h`).
* The values that a language like vb gives to the small languages written in it by default (`case`, `block`, `phrases`, `index`) are `publish_default_params`; when a file has
  many such languages, the first one in the order gives them.

## 2. What the code has (the facts)

1. **A language is a module** (`modules/lang_x`): `Makefile`, the package (`X_LANG_PACKAGE`), a service that derives from `lang_service_extension_t(new_common_service())`, the
   tokens and the nodes (`x_tree.h`), the builders (`x_ast.cpp`), `text.src` (compiled to `text.csec` by `tools/text2cpp.py`, a rule in `CMakeLists.txt` for each language).
   The places of `CMakeLists.txt` that name a language: `april_add_module`, `APRIL_MODULE_LIBS`, `april_add_language_package`, `target_link_libraries(... april_compiler)`,
   the dependencies of `april_link_modules`, and the rule of the `text.csec`.
2. **A file has a merged language** (`__file_lang_id` in `compile.cpp`): the members are the languages of the project, those that the file says, and the language of the extension
   (`.cs`: cs). `file_t::load` does that for `ap` and `cs` only; any other extension is `lang_id_of(extension)`, the language alone. A `.vb` file needs the same path as `.cs`
   (the language of the extension is `vb`, and it is a main language: `is_main_language`).
3. **The grammar of the expressions is owned by cs.** `lang_cs/text.src` (707 lines) has the productions of the expressions (`$base_function`, `$base_index`, `$base_new`, `$base_lambda`,
   ... as alternatives of the public rules `$call_expression`, `$index_expression`, ...) and `cs_ast_builder.cpp` (3577 lines) builds their nodes. A `.vb` file has no cs in it, so
   **vb has to say the expressions of its own** (names, constants, members, calls, indexes, the operators, `New`, lambdas) and build their nodes. The operators of a language are
   "like" an operator of cs (`binary "&&"`), so the priority and the building of the operators can be the ones of cs: the tokens of vb are made with the properties of the operators of cs.
4. **A language can build the nodes of a declaration** (`records`: 957 lines, `__record_builder_t`, `common_node_maker_t`): the sub-nodes that the public rules give are used as they
   are. vb adds its forms to `$declaration`, `$namespace_item`, `$member`, `$statement` the same way.
5. **The lexer.** A language that has a lexicon reads with `lexicon_t` (rules `skip`, `fragment`, `nested`, `when prev in (...)`, `line_start`, `words nocase`, ...); the classes that
   make the tokens from it (the enumerator, the probe, the reader) are in `lang_apl/apl_service.cpp` (about 220 lines, anonymous): they have to move to `compile` as a function
   (`new_lexicon_token_reader`) so that a language of C++ can read with a lexicon. The end of a line is a rule of the lexicon (`newline = \r? \n ;`, and the rule that makes
   `_ <newline>` a space is `skip`).
6. **The readers of the languages of a file read at the same places** (`merged_token_reader_t`, `can_read_all`); a file that has only vb has one reader, the one of vb.
7. **`april lang tokens` does not show the tokens of a language of C++** (only the lexicon of a language of April): the lexer of vb is tested through a program.

## 3. Scope: what vb does not do, and what it does

**vb does not do what a small language already has.** A small language is written once and works in cs and in vb (it reads the environment); vb gives it the host words and the line end, nothing more:

| a vb feature | who has it | in vb |
|---|---|---|
| `From x In xs Select x` | lq | not in vb: `Imports Language lq` (the environment makes it `case: insensitive`, `phrases: split`) |
| `Await`, `Async Function` | async | not in vb |
| parallel loops and queries | lm | not in vb |
| patterns (`Is`, `Case Is > 5`, `Not`, `And`/`Or` of patterns, switch expression) | patterns | not in vb: `Select Case` has `Case expr, 1 To 5, Is > 5`; the other pattern forms are the language patterns |
| interpolated strings `$"{x}"`, here documents, suffixes | literals | not in vb (the plain string `"a""b"` is vb) |
| `{1, 2, 3}` collections, `[a, ..b]`, `^1`, `1..3` | collections, ranges | not in vb |
| records, extension methods, `dynamic`, pointers | records, extensions, dynamic, c | not in vb |

**vb does what a host has to have** (what cs has in `lang_cs/text.src`, in the forms of vb), and it adds them as alternatives to the public rules of `common.src`, making the nodes that the
contract of that file names (a `type`, a `method`, a `param`, a `decorate` ...), so the analysis, the lowering and the code generation are the ones that exist:

- **The lexer**: the end of a line as a token (`line_end`), `_` continues a line, `'` and `Rem` comments, strings with `""`, numbers (`&H`, `&O`), the words without the case.
- **The declarations** (`$declaration`, `$namespace_item`, `$member`, `$modifiers`, `$parameter`, `$generic_parameters`): `Imports`, `Namespace`, `Module` (a static class), `Class`, `Structure`, `Interface`, `Enum`,
  `Sub`, `Function`, `Sub New`, `Property` (`Get`/`Set`), fields, `Const`, `Inherits`/`Implements`, `(Of T)`, the modifiers (`Public`, `Private`, `Shared` = static, `Overrides` ...).
- **The statements** (`$statement`): `Dim`, assignment (`=`, `+=`), `If`/`ElseIf`/`Else`, `While`, `Do`/`Loop`, `For`/`Next`, `For Each`, `Select Case`, `Try`/`Catch`/`Finally`, `Throw`, `Return`, `Exit`, `Continue`,
  `Using`, `SyncLock`, the call.
- **The expressions**: constants, names, `.`, calls, indexes `a(i)` (an array name: ArrayHelper.Item), `New`, the operators (`+ - * / \ Mod ^ &`, `= <>`, `And Or Xor Not AndAlso OrElse`, `Is IsNot`), `If(a, b, c)`, `CType`/`DirectCast`/`TryCast`,
  `TypeOf x Is T`, `GetType`, `AddressOf`, lambdas (`Function(x) x + 1`), `Me`, `MyBase`, `Nothing`.
- **The names without the case** (the core looks the exact name up first, then the only one without the case).

Left out until a program needs it: `Event`/`RaiseEvent`/`Handles`, `Option` statements, `On Error`, `ReDim`, `Select Case` with `To`/`Is`, XML literals, `Iterator`, `Operator`, `Custom Event`.

## 3.1 Milestones (each one has a test that runs, in `test/unittest/vb/`)

| # | what | test |
|---|---|---|
| M0 | `new_lexicon_token_reader` in `compile` (the move from `lang_apl`), nothing else changes | `-k "dialect or lexicon"` as it is |
| M1 | the module `lang_vb`: package, service, the lexicon, `.vb` in `file_t::load`, `is_main_language`, the environment, `line_end` | `Module M` ... `End Module` that `april check` accepts; a bad token is told with its line |
| M2 | **the vertical slice**: `Module`, `Sub Main`, `Console.WriteLine("hi")`, `Imports System`: grammar, builders, the entry point, all the way to the run. It proves that the nodes of the contract are enough, and it fixes the shape of a builder of vb | `hello.vb` runs — **done**: rules `vb_X` are built by the cs builder of `cs_X` (words with a cs meaning have the cs token value, `vb_cs_token_of`); own branches `vb_module` (cs type + static patch), `vb_imports` (using), `vb_void` (Sub); `Imports Package X` (the assembly, as `import`; the package System is referenced by every file, in every language: `document_ast_node_t::on_walk` adds it) and `Imports System` (the using); the entry point is `<EntryPoint>` for now |
| M3 | the declarations: `Class`, `Structure`, `Interface`, `Enum`, `Function`, `Property`, fields, `Const`, the modifiers, `Inherits`/`Implements`, `(Of T)` | a class with fields, a property, a method, called from `Main` — **done** (`vb/decl.vb`): Class/Structure/Interface/Enum/Module, `(Of T)`, fields (`vb_fields` + item read the type that comes after the name), `Const`, `ReadOnly Property` with `Get` (`vb_property` drops the cs readonly), `Function` with params, `Sub New` (named as the type by the type builder), `Inherits`/`Implements`; left: `Set`/auto properties need assignment (M4), constraints `(Of T As ...)`, `Implements` on a method |
| M4 | the statements and the operators: `Dim`, `If`, `While`, `Do`, `For`, `For Each`, `Select Case` (a list of values, `1 To 5`, `Is > 5`), `Try`, `Return`, `Exit` | programs that compute: a loop that sums, a recursive function, an exception that is caught — **done** (`vb/stmt.vb`, `loops.vb`, `ops.vb`): operators are the cs tokens (`vb_cs_token_of`: `&`→+, `\\`→/, And/Or/Xor→& | ^, AndAlso/OrElse, Not, Is/IsNot→==/!=), unary -/+ by the first token of an expression, `=` assigns in `vb_assign` and compares elsewhere; Dim/Const, If/ElseIf/Else (also one line), While, Do/Loop (While/Until, both places), For (Step; lowered to the for of cs), For Each, Select Case (a break is added), Try/Catch/Finally, Using, SyncLock, Exit, Continue, Throw, Return; left: `^`, `Do ... Loop` without a test, the step that is a variable, `Set`/auto properties; also done: one-line `If a Then b = 1 Else b = 2` (the statements of a one-line If: assignment, call, `Return`, `Throw`, `Exit`, `Continue`; rule `vb_inline_st`) and `Dim a(9) As Integer`, `Dim m(2, 3) As Integer` (the bounds are upper bounds, it is `Dim a = New Integer(9) {}`; a field too: `Public Cells(3) As Integer` is `Public Cells As Integer() = New Integer(3) {}`); a one-line If has also the statements that end by themselves (`If a Then Dim y = 1`); a method can implement more than one member (`Implements IA.Value, IB.Value`), and the clause is kept in the library (`implements_types`, `implements_names` of the method row), so a type that has a base type of a library is checked against the names too |
| M5 (done: `Dim x As New T(args)`, multi-line lambdas `Function(x) ... End Function`, members without access are public, an empty `Sub` runs, `Implements I.M` clause on a method (see 3.2: it binds the method to the one of the interface, the names may differ), indexers `d("k")` = `get_Item`/`set_Item` (`function_expression_t::lowered`), power `a ^ b` = `Math.Pow`, tuple literals `(1, "a")`, `d(k) += v` (key a name or a constant), `obj.d(k)` of a field or a property, `New T From {..}` / `New T With {.A = 1}`) | the rest of the expressions: `New`, casts, `TypeOf`, `GetType`, `If(a,b,c)`, `AddressOf`, lambdas, `Me`/`MyBase` | the same programs written with objects and delegates |
| M6 (done: variables, fields, methods, members, types, namespaces of the imports; `ignore_case_now()` in core) | the names without the case in the core (exact first, then the only one, two of them is an error) | `console.writeline`, `DIM X`, `x` and `X` as one variable; an error for two members that differ only by case |
| M7 (done for lq, async, lm, patterns, records, c, literals, dynamic, extensions, ranges (`a(1..3)`, `a(^1)`: the symbols `..` and `^` are read by the language, as lm reads `|`) and collections (the key `index`: cs gives `square`, vb gives `paren`: the keys of an initializer are `(k) = v`, and a collection expression is written in braces, `{1, ..a, 9}`, `{"x": 1}`, because `(a, b)` is a tuple and `(a)` a group); the names of the languages are not sensitive to the case (`Imports Language Collections`), `Imports Language xx = Full.Name` names one when two have the same name): `Imports Language x` for lq, async, lm, patterns and records (records declares `block`: vb gives `block: end`, a declaration ends with the line or with `End Record`); lm reads its own symbols `lm_bar` (`|`) and `lm_dots` (`..`) and has `block` (`For i In 0 .. n Par` ... `Next`, `Par` ... `End Par`), extensions has `block` (`Extension(s As String)` ... `End Extension`), the warning AP0008 is not told when the language that loses is the main one (vb), patterns its `pat_arrow` (`=>`), with `new_contextual_symbol_probe`, not the ones of the host; patterns in vb: `x Is > 3 And < 10`, `Is Not`, `Switch { ... }`, `Case > 5`, a type is a pattern only with and/or/not (`x Is String And Not Nothing`; a bare `Is T` is the reference compare of vb); c: `Integer*`, `&x`, `*p`, `SizeOf` work (c reads its own symbols `->` and `c_amp` with a probe; the `&` of vb is the token `ampersand`, mapped to `+` in the expression); literals: `$"n is {n}"` and `"abc"u8` work; the `@""`, here document and `%if block == end` forms are not tried) | the small languages in a vb file: `Imports Language x`, the environment (`case: insensitive`, `block: end`), the `%if block == end` text of their literals, the words `From`/`In`/`Where` | lq, lm, records, async, patterns each in a `.vb` file |

The order is by risk: M2 is a thin line through everything (lexer, grammar, builder, entry point), so that a wrong idea is found with 30 lines of code and not with 3000. M3 to M5 widen it, one family of
constructs at a time, each with its programs. M6 and M7 are what only vb has (the case) and what joins it to the other languages.

Open: the form of the statement that turns a small language on in a vb file (cs: `using language lq;`). The proposal is `Imports Language lq`; the project file (`<language>`) works in both without a new form.

## 3.2 What a program can use today (2026-12)

- **The entry point.** `<EntryPoint>` marks it; when no method has the attribute, the compiler gives it to a `Main` (a `Sub Main` of a module needs no mark).
- **Properties.** `Property P As T` with `Get`/`Set`, and auto properties: `Property Age As Integer`, `Property Age As Integer = 3`, `ReadOnly Property Id As Integer = 7`.
- **Generics.** `(Of T)` on types and methods, constraints as the `where` of cs: `(Of T As IComparable(Of T))`, `(Of T As {Class, New})`, `Function F(Of T As ...)(...)`.
- **Namespaces and names.** `Namespace A.B` ... `End Namespace`; `New Shapes.Pt()` (a dotted type); the names are looked up without the case. In an expression `New T` needs the parentheses (`New T()`).
- **Fields.** `Public P As New Pt()`, `Public L As New List(Of Integer) From {1, 2}`; `Dim x As New T(args)` in a method.
- **`?.`.** `a?.Name`, `a?.Hello()`, `a?.Items(0)` (the indexer `a?.d(k)` is `(a?.d)?.get_Item(k)`); on `Nothing` the result is `Nothing`.
- **`With`.** `With x` ... `End With`: `.Name = v`, `.Count += 2`, `.Items.Add(7)`; a `With` in a `With`.
- **Interfaces.** `Implements I` on a type, and the clause `Implements IShape.Area` on a method: it **binds** the method to that method of the interface, the names may differ
  (`Function GetArea() As Integer Implements IShape.Area`; the method is still called by its own name). One clause per method. The compiler writes the binding as a row of the table
  `interface_impl` like any other implementation; the runtime reads the row and does not look for the method by the name.
- **Indexers, power, tuples, array indexing, ranges, collections, the small languages** as in the milestones above.

### Added in the completion plan (the tests are in `test/unittest/vb_gaps/`, run by `test_vb_gaps.py`)

- **More operators and literals.** `a & b` is `a + "" + b` (`1 & 2` is "12"; the `+` and `-` of the operands still bind tighter than in vb); `a Like p` is `Strings.Like(a, p)` (it binds as a power does); `#1/2/2020#` is `Conversions.ParseDate("1/2/2020")` and the type `Date` is `DateTime` (the file needs `Imports System`); `New With {.X = 1}` is an anonymous type; `Implements I.P` on a property is read (the property implements by name).
- **WithEvents and Handles.** `Dim WithEvents src As New C()` is a plain field, and `Sub F() Handles src.Changed` makes every constructor of the type start with `src.Changed += F` (a type that has none gets one). The events are hooked once, when the object is made: a later `src = New C()` is not hooked again.
- **A call on a call.** `a(0)(1)`, `l(0)(1)`, `F()(1)` is the index of the result (`(a(0))[1]`): it works for arrays and indexers, not for a call of a delegate that a call returns.
- **Properties that have parameters.** With `Default` it is the indexer of the type (`a(i)`); without it, and with only a `Get`, it is the method that has the name (`a.Twice(3)`). One that has a `Set` and no `Default` is still an indexer. `Default` is a word of the language now (it was left out).
- **XML literals.** `Dim x = <a b="1"><c/></a>` is `System.Text.Xml.Linq.XmlLiteral.Of("<a ...>")` (an `XElement`); `<%= a.b %>` in the content or in an attribute is a hole (a name or a chain of names, not any expression). The literal is one line: it begins where a value begins (after `=`, `(`, `,`, `&`, `+`, `Return`, `Then`, `Else`) and ends at the last `>` of the line, so there is one literal on a line, and no multi-line one. Because of this the markers `<% %>` of the embedded languages are not looked for in comments, strings and XML literals of a `.vb` file.
- **On Error.** The statements of the body of a procedure are changed: after `On Error Resume Next` each statement (not a `Dim`, not a label) is in a `try { } catch { }` up to `On Error GoTo 0`; `On Error GoTo Label` puts the statements up to the label in one try whose catch is `goto Label`. Limits: only the statements at the top of the body (a failure in the middle of an `If` skips the whole `If`); a variable that a protected statement declares is not seen after it; `Resume`, `Resume Next` in the handler, and the object `Err` are not there.
- **ByRef and Static.** An argument that is a name, an element or a member can be given to a `ByRef` parameter without a mark (`Inc(a)`): `argument_t::implicit_ref` makes the overload match it with a `ref` param and the call passes it by reference. `Static n As T = v` in a method is a field of the type (instance, but static in a module or a `Shared` method) that has the name `n`: two methods of one type that have a Static of the same name conflict.
- **Functions.** The name of a Function is its result (`F = 7`, `Exit Function`), locals start with the default value (`Dim x As Integer` is 0), `Overloads` / `Default` are read and left out,
  `ParamArray`, named arguments `f(b:=2)`, `Me.New(...)` / `MyBase.New(...)` / `MyClass.New(...)` as the first statement of a constructor, `MyClass`, `If(a, b)` and `If(c, a, b)`,
  `<Extension()>` (the first parameter is the one that is extended), attributes `<X(...)>`.
- **Properties.** `Default Property Item(i As Integer)` and any property that has parameters is the indexer of the type; `Set(v As T)` may name the value.
- **Statements.** `Select Case True` (the cases are conditions), `Erase a`, `ReDim [Preserve] a(n)` (one dimension), `GoTo` and labels (`Top:` alone on a line), `End`, `Using a As New T(), b As T = x`,
  `Yield`, `Iterator Function`, `Async Function` (with `Imports Language async`), `RaiseEvent`, `AddHandler` / `RemoveHandler`.
- **Events.** `Event E(a As T)` is `event System.Action<T>`; `Event E As Handler`; `Custom Event` with `AddHandler` / `RemoveHandler` / `RaiseEvent` accessors.
- **Operators.** `Operator + - * / Mod And Or Xor Not = <> < > <= >= << >>`, `Widening` / `Narrowing Operator CType` (implicit / explicit), `<<` `>>`, `NameOf(x)`, `Out` / `In` on generic parameters.
- **Literals and lexer.** `1L 1S 1I 1UL 1UI 1.5F 1.5R 1.5D &HFFL`, `"a"c`, `Integer?`, a line goes on after a comma, an operator or an open bracket (and before `)`), `:` separates statements, `Option ...` lines are
  read and left out, `Global.` is left out, `Dim a() As Integer = {1, 2}`, `Dim a(1)() As T`, `Dim a As T() = {...}`.
- **The library** `System.Compiler.Languages.VisualBasic` (in `System.apl`): `Strings` (`Len Mid Left Right UCase LCase Trim LTrim RTrim InStr Replace Space StrDup StrReverse Asc Chr`), `Conversion` (`Val Int Fix Hex Oct`),
  `Information` (`IsNothing IsNumeric TypeName`), `Constants` (`vbCrLf vbTab ...`), `Conversions` (`CInt CLng CShort CByte CSByte CUInt CULng CUShort CDbl CSng CDec CBool CStr CChar CObj`, `RedimArray`).
  A `.vb` file has the static members of these classes as names of its own (`file_t::load` gives the default usings `static System.Compiler.Languages.VisualBasic.<class>`).
- **The small languages** need `Imports Language ...`: `lq` (queries: `From x In xs Where ... OrderBy x Descending Select ...`, `Let y = ...`; `Order By` is written `OrderBy` and `Group By ... Into` is not there), `async`
  (`Await`), `literals`, `lm`. A file that has `Imports Language` has no implicit line continuation and no `:` separator (the reader of such a file is the merged one): use `_`.

### Not done yet (the known limits)

- `Option Compare Text` (read, no effect).
- `ReDim` of more than one dimension.
- `Implements` with a list of interface methods on one method, compound assignment `d(k) op= v` with a call as the key.

## 4. Risks

- The expressions are the biggest part (a grammar and the builders of the nodes of the expressions): M4 and M5 are most of the work, and each construct is a loop of grammar,
  builder, and the errors that the analyzer tells for it.
- The lexer that has the end of a line as a token interacts with the readers of the other languages of a file (the small languages read where vb has a line end): the first design
  of M1 is vb alone, and the small languages are M7.
- `.vb` in the project files, the entry point (`Sub Main` has no `[EntryPoint]`), `Module` as a static class, `Imports` as `using`: each is small, and each is a place where cs has code that
  vb has to repeat or share.

## 5. The words belong to the language that names them (design)

**Rule.** A word (a keyword) is owned by the language whose patterns name it. The common vocabulary has no words: it has the punctuation and the operators (`( ) [ ] , . = + ...`),
the name, the constants, the end of a statement and the end of the code. `from`, `in`, `where` of a query are words of lq; `for`, `foreach`, `in` of a parallel loop are words of lm;
`class`, `struct` of a record are words of records; `switch`, `when`, `and`, `or`, `not` of a pattern are words of patterns; `sizeof`, `stackalloc` are words of c. A host (cs, vb) has its
own words too, and they are never the tokens that a small language names.

**How a word is read.** The reader of the host reads the code as it wants (cs: `in` is a keyword; vb: `In` is a keyword; both: a name where it is not). Over it, the words of the small
languages of the file are matched by their text: a token whose text is a word (a name, or a keyword of the host; not a constant, not a string) and is a word of a language gets one more
value, the one of the word of that language (the contextual keywords, `contextual_keywords_t`: today only a *name* gets it, and the values are the keyword, the name and the end of the
list; the change is that a keyword of the host is a token that gets it too). The analyzer gets all the values as keys: the patterns of the host take the value of the host, the patterns
of the language take its own, and the syntax drops what does not fit (as `select` does today). The case of the match is the parameter `case` of that language, whatever the host reader
did with the letters.

**What changes in a language.** Its words are tokens of its own (`lq_token_t::k_from`, `k_in`, `k_where` next to `k_select`), its `text.src` does not change (a name that the language has as
a token is its own before it is looked up in the host: `get_node_value`), and its service has them in the table of the words. Nothing in the host changes, and the language does not
know what host it is in.

**Where it is today** (the words of cs that the patterns of the small languages name, found by reading `text.src`):

| language | words of the host that it names | to make its own |
|---|---|---|
| lq | `from` `in` `where` | `k_from` `k_in` `k_where` (done 2026-12-16) |
| lm | `for` `foreach` `in` | `k_for` `k_foreach` `k_in` |
| records | `class` `struct` | `k_class` `k_struct` |
| patterns | `switch` `when` `and` `or` `not` | the same |
| async | `async` | `k_async` |
| c | `sizeof` `stackalloc` | the same |

**Done so far (2026-12-16).** The enumerator of the contextual words (`token_reader.cpp`, `__keyword_enumerator_t`) gives the word of a language to a keyword of the host too: the token has the
value of the word first, then the ones that the host gave (a keyword, or a keyword and a name). lq owns `from`, `in`, `where`. The languages that are left are in `PENDING` of
`tools/check_language_words.py` (empty since 2026-12-16: lq, lm, records, patterns, async, c own all their words; `sizeof`, `stackalloc` of c are reserved words, `not` of patterns is reserved after `is`, `and`, `or`, `not`:
`contextual_keywords_t::add(.., reserved)`, `add_after`, and the candidate flag `replaces` of the probe drops the name reading), and the test
`test_language_words.py` runs the check.

**A guard.** A check of the `text.src` of the languages that are not hosts (`tools/check_language_words.py`): it fails when a pattern names a word of the vocabulary of cs that is not a token
of the language. It is the test that the rule is kept, and it does not run the compiler.

**What stays shared, and what does not exist in a host.** The punctuation is common (`(` is `(` in cs and in vb). A host may lack a token that a small language names: vb has no `{ }` and no `;`; the
small language says its forms with the parameter `block` (the `%if block == end` text of `docs/lang-params.md`), and the end of a statement of vb is a token of the common vocabulary
(`line_end`) that the patterns of the small languages can name.

Note: `Lib`, `Alias`, `Ansi`, `Unicode`, `Auto` and `Declare` are reserved words (as in VB), so a name like `lib` is written `[lib]` (a project or a namespace that is named `lib` is not read by `Imports`).
