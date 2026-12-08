# Phase 5: languages written in April, in the files that have more languages (design)

Status: design, nothing of it is written. The phases before it are in `docs/merged-languages.md` (3: `using language`, c merges) and `docs/languages-in-april.md` (4: the nodes `SyntaxNode` / `Ast`, `TranslateNode`, the printer).

## 1. The goal

A file `.ap` (or `.cs`, or a project) says `using language pw;` where `pw` is a language written in April (a class of `Language`, or a `.dialect`), and the code of `pw` is written in the code of C#, without a block `<%pw ... %>`:

```
using language pw;
...
Double r = a ^ b ^ c;          // `a ^ b ^ c` is pw, the rest is cs
```

The parts that are pw are translated by `TranslateNode` / `Translate` of the language (the nodes of phase 4, written as C# by the printer), and the result takes the place of the code in the file. `<%x ... %>` stays as it is (the language of the block only, never merged).

Not in this phase: the split of C# out of the compiler (phase 6), conflict warnings. The languages that have a lexicon of their own are opened by the common lexer (`docs/common-lexer.md`, steps L1-L5), which is the lexer side of this phase.

## 2. What the code is now (facts that decide the design)

1. **A language of April does not build ast nodes of cs.** The service of a language of April (`modules/lang_apl/apl_service.cpp`) builds one generic node, `apl_ast_node_t` (rule name + the tokens and nodes that it matched), for each branch of its pattern. The `build_ast` of the merged service goes through the services of the members first, so a branch of a member is built by it; but a cs builder that gets such a node as a child does not know it (`c` makes real cs nodes in C++, `c_ast.cpp`, that is why it can merge).
2. **The embedded blocks already do "translate, then read the text as tokens".** `analyzer_element_reader_t::__append_translation` (`analyze_tree.cpp`): the code of a block is analyzed with the language of the block, `translate` gives a text, the text is read with the reader of the host, the tokens get the place of the block (and the `/*@line:column*/` marks of `LanguageContext.Mark` give them the place inside the block), and they are the tokens of the host in that place. This is the way that reaches cs with all its checks (ambiguity, types, errors with places).
3. **The merge of patterns is done by text** (`merge_analyze_pattern`, `$+name`, `%language owner`, the public rules of `common.src`), and the leaf that wins is chosen by weight, then by the place of the node in the text (the order of `using language`).
4. **One lexer for a file.** The tokens of a file are made by the lexer of cs. A language of April has the lexicon `base csharp` (the same tokens) or a lexicon of its own (`calc`, `scientific`, every dialect that says `tokens { ... }`). The second kind cannot be in the same file as cs yet: two lexers cannot read the same characters (`1.5i`, `A \ b`, `#` comments of sci are not tokens of cs). The design that removes it is `docs/common-lexer.md`: each language registers its own reader, the readings that do not agree are all kept as paths, and the analyzer (synchronized by the place in the code) drops the ones that the syntax cannot follow.
5. **The pattern of a language of April cannot name a rule of C#** (`a branch of C# cannot be used in the pattern ... yet`, `apl_service.cpp`). The public rules of the common patterns (`primary`, `operand`, `statement`, `member`, ...) are not visible to it, and `expression` is private to cs today.
6. A language of April lives in the process of the compiler through the host (`LanguageHost.cs`, run by the interpreter): `translate(node, block, info, text, error)` gives text. The node tree of phase 4 is printed by `ToCode()`.

## 3. Two decisions (to confirm)

### 3.1 The back end: from the nodes to *tokens*, not to hand-made C++ ast nodes

The plan said "later direct C++ AST conversion". After the facts above I propose to **drop** it as the way to get the code into the compiler, and to keep the printer as the back end, with positions:

- Making the cs nodes by hand needs, for each kind of node of `SyntaxNode`, the same code that the builders of cs have (`on_commit`, wrappers like `expression_ast_node_t` > `_single_expression`, `name_unit`, `general_type_name`, positions: see how long `__pointer_type_builder_t` of `c_ast.cpp` is for one type). It would duplicate `lang_cs/ast_builder.cpp` and every change of C# would have to be made twice.
- The tokens go through the analyzer of cs, so the result is the same as if the user had written the code: all checks, all errors, and the future changes of cs (phase 6) come free.
- What the direct conversion would give, we get another way: **the positions** (`Ast.At(node, parseNode)`, the printer writes the marks `/*@l:c*/` through the context, so an error of C# is told at the code of the language), and **nesting** (`RawCode(language, text)` of another language is printed as the block `<%language text %>`, that the reader already handles).

The direct conversion stays possible later for one case: a reader of the nodes that works on the tokens (not text), when the cost of printing and reading text shows in a profile (it is 2-5 ms for a tree today). That is phase 5c, not needed now.

### 3.2 Where the translation is done: two passes over the file

Options:

| | how | problem |
|---|---|---|
| A. late expansion | the member node stays in the ast of cs as an `embedded` expression node; it is translated when the method is compiled (the types of the host variables are then known: the item "Types of the host variables" of `languages-in-april.md`) | needs the cs text of a fragment to be read as a node of the *right kind* (expression, statement, member) with no outer token stream: an entry rule for each kind (the `flag_start` roots can be used); every pass that looks at the ast before the compile (flow of nullables, generic casts) cannot see inside |
| **B. two passes (proposed)** | pass 1 reads the file with the merged pattern, the members' nodes are *recorded* (span, language, node) and replaced by a placeholder; the languages translate the records; pass 2 reads the file again with the tokens of the spans replaced by the tokens of the translations, with cs alone | the file is read twice (2-5 ms each); the errors of pass 1 are the syntax errors and pass 2 is not run when there are any |

B uses what exists (point 2 above) and the translations are all done before cs sees the code, which is what the blocks do. A is a better design for the types of the host variables, and it is not closed by B: the record of pass 1 is the same data.

## 4. The design of B

### 4.1 Which languages can be members (the check)

At the merge (`merged_lang_id_of`): a member that is a language of April is accepted when its lexicon is `base csharp`. Until the common lexer (`docs/common-lexer.md`, L5) is done, a language that has a lexicon of its own is an error: `language "sci" has a lexicon of its own: it cannot be one of the languages of a file yet` (the languages that have their own tokens are used in blocks). When L5 is done the check is removed.

Contextual keywords: a word of a pattern that is not a keyword of cs (`from`, `par`, `where`) has to match a `name` token whose text is the word, in the file that has the language only, or every identifier called `from` of the file breaks. **The mechanism exists**: a token with more values (`__Nws`, `token_data_t::possible_values`; `__Eqks` of the cs reader for `add`, `get`, `where` ...; `contextual_keywords_t` in `token_reader.cpp` for the words of `lq` and `lm`). What is missing is only the wiring: the merged reader adds the value of the word of the member to the `name` token of cs, in the files that have the member (`docs/common-lexer.md`, 3.2 and 4.2, step L1). The first version may still refuse the words, and the contextual words are step 7.

### 4.2 The pattern: what a member can say, how the parts are put together

The pattern of a member is the text that exists (phase 2): its own rules, `%public_end`, then `$+name: ...;` for the public rules that it extends. What is new:

- **The member can name the public rules** (`$expression`, `$statement`, `$block`, `$name_list` ...): the check of `apl_service.cpp` accepts the names that the common patterns declare as public, nothing else of cs. The common patterns get what is missing as public rules: `expression` (an alias of the private root of the expressions: `$+expression: $_expression ;`, the place matters for the left cycle, see the note in `project-merged-patterns`), `block`, `argument_list`. Public rules are the only door between the languages.
- **For a block `<%x ... %>`** the pattern of a language that names public rules is the common patterns + its own (the same text that the merge makes for the file, with the language alone). So the same pattern works in a block and in a file.
- **The merger writes the text**: cs common + cs, then for each member in the order of `using language`: `%language <owner>` and its rules (its root `$:` is dropped, as c does). `owner_of(value)` already decodes the values to the languages.

### 4.3 The entries: where a member starts

An *entry rule* is a rule of a member that a `$+public` alternative names (`$+primary: $pw_power ;` → `pw_power`). The scan of the pattern (`scan_apl_pattern`) records them, with the public rule that each one is in (`primary`, `operand`, `statement`, `member`, `declaration`, `type_name`: the kind of the code).

The service of the member builds the entry with a special builder (`__entry_builder_t`, in `apl_service.cpp`), that:

1. builds the `apl_ast_node_t` as now (the whole subtree of the member, with the places of the tokens);
2. appends a record to the list of the file: `{ offset, length, lang_id, kind, node }` (the offset and the length are of the first and the last token of the subtree; the list is in the merged service of the file: `merged_embedded_t`);
3. returns a *placeholder* of the kind: a literal `0` for `primary` and `operand`, an empty statement group for `statement`, nothing for `member` and `declaration`, `System.Object` for `type_name`. The placeholder is only there so that the cs builders around it do not fail; the ast of pass 1 is thrown away.

A rule that is not an entry (a rule inside of a member) is built as now: it is part of the subtree.

### 4.4 The translation

Between the passes (in `analyzer_element_reader_t`, where the file is read, for a file whose language is a merged one): for each record in the order of the offsets,

```
lang_translate_service_t::translate(node, block, info, text, error)     // as __append_translation does it
```

with `info.form = 2` (written in the code of the file: `LanguageContext` has `Form`), `block` the span of the record, and the text taken as the kind says: an expression is put in brackets (`(text)`), a statement and a member are as they are, a type name in no brackets. The messages (errors, warnings, informations) go to the log with the place of the span; the marks `/*@l:c*/` are the places in the file now (not in a block): the `begin_line`/`begin_column` of the info are the place of the first character of the span, as for a block.

Nested records (an entry inside the code of another entry, e.g. `pw` in an argument of `pm`) are not possible: the entry builder is called on the inner one first and its record is inside the outer span. The outer wins, the inner one is dropped, and the language of the outer one reads it (it is part of its subtree, in its own rules). The list is made of the records that are not inside another one.

### 4.5 Pass 2: the tokens

The reader of the file gives the tokens of the file as now, except that the tokens that are in a span of a record are *not* given: the tokens of its translation (read with the reader of cs, with the places and the marks) are given in their place, as `__append_translation` does for a block. Nothing else of the pipeline changes (the tokens go to the analyzer with the merged-less pattern of cs: the pattern of cs + `c` when `c` is also a member, the `pw` rules are not in it).

Pass 2 needs the pattern of the file without the April members: the merged language has two patterns now, the **pass-1 pattern** (cs + all members) and the **pass-2 pattern** (cs + the members that are built into the compiler, c). Both are made by the same merge (`merge_analyze_pattern` with a flag).

Errors: if pass 1 has errors they are the errors of the file (the syntax errors of the code of cs and of the members are told once) and pass 2 is not run. Else the errors of pass 2 are the ones of the code that the translations made, told at the place of the mark.

### 4.6 The side of April

- `Ast.At(SyntaxNode node, ParseNode source)` / `Ast.At(node, line, column)`: the place that the node comes from; `ToCode()` writes `/*@line:column*/` before the code of a node that has one (through `LanguageContext.Mark`, now the language does it by hand).
- `Language.Translate` of a language of a file gets `context.Form == 2` and the whole file name; the languages that wrote text for a block keep working (their text is put in brackets as an expression).
- A language says what it is a language of with the public rule that it extends: no new attribute.
- `RawCode(language, text)` with a language that is not `csharp` is printed as `<%language text %>`: the reader of pass 2 reads it as a block (the ordinary embedding).
- Dialect: `target csharp;` is checked now; the entries of a dialect are told by it: `entry primary expr;`, `entry statement stmt;` (done: see the status; there is no default entry).

### 4.7 Priorities and conflicts

**The rule (2026-12-07).** The order of `using language` is the order of the languages (cs is first, the common patterns are cs's). When two rules read the same code, the leaves that they make are compared as follows (`__leaf_less`, `analyze_tree.cpp`):

1. The rules that the two leaves matched are listed from the first one, and the **first pair that is different** is taken. If the two rules are **of two different languages**, the language that is before wins, **whatever the weights are** (`!:token`). This is what makes cs win over a member on the same code, and a member over a later member: it is told by the rank of the language of the node (`analyze_node_t::language_rank`: 0 for the common patterns and cs, 1 for the first `%language` of the pattern of the file, 2 for the next one; the builder counts the `%language` lines), not by the place of the rule in the text.
2. If the two rules are of **the same language**, the weights decide (the leaf that has the greater sum wins), and when they are equal, the rule that is first in the text (the index of the node). So a weight works between the rules of one language only: cs has three of them today (`!:>` of the generic arguments, `!:=` of the initializers of `new` and `with`), a member can have its own, and none of them can make a language win over an earlier one.
3. The weights are looked at only when the sums are different: the code that has no weight (and a file that has one language) is compared as before.

Two members that match the same code: the earlier one. A conflict that is not decided (the same weight and the same place) stays "ambiguous syntax", as now. A form of a member that is a subset of the syntax of cs (`word name ;`: the declaration of cs reads it too) is never taken: the author of a language chooses a form that cs does not have (`^ name ;`, a punctuator of its own). The warning "this code is read by cs, not by pw" is AP0008 (`ambiguous_language`, 2026-12-08): when two leaves that the rules of two languages made are merged, and the first rules that they do not share (the newest ones) begin and end at the same tokens, and the one of the language that is earlier in the file is taken, it is told once at the code: `this code is read as the code of cs, the code of wa can read it too`. It is not told when the later language wins (the words of lm, `par xs | ...` against the declaration of cs), nor when the rules do not cover the same code, nor for a language that has no `%language` segment of its own (its rules have the rank of cs; lc is such a language).

What the position of a rule in the text means: the leaves are compared by the rules that they matched, from the first one, by the **position of the definition** of each rule (not by the order of the alternatives of a rule: moving `$defination_st` before `$expression_st` in `$+statement` changes nothing), so it is a rule that depends on where each rule is written in the pattern. A weight is the explicit way to say the other thing inside a language. (`c` has no weights: its pattern uses none.)

Test: `members/lib_wt.cs`, `wt_cross.ap` (a rule of a member that has a weight and reads `Int32 y;` does not win over the declaration of cs: the output has no line of the member), `wt_inner.ap` (two rules of one member read `^a;`, the one that has the weight is taken).

## 5. The steps (each one has a test and is useful alone)

1. **Public rules for the members.** `expression`, `block`, `argument_list` in `common.src` and cs `text.src`; the pattern of a language of April may name the public rules; the pattern of a block is common + own for them. Test: a language with `base csharp` that uses `$expression` in a block (`<%pe ( 1 + 2 ) %>`).
2. **Check of the members** (lexicon of its own = error, with the message above, until `docs/common-lexer.md` L5). Test: `sci`, `calc` in a file.
3. **Entries and records** (4.3): the builder, the list, the placeholders; no translation yet. A test that prints the records (a debug mode like `APRIL_DUMP_LANG=records`).
4. **Translation and pass 2** (4.4, 4.5) for the kinds `primary` and `operand` (expressions). Test: `pw`, `pm`, `pt` of `test/unittest/syntax_node` in a file with `using language pw;` without blocks: the same outputs as the blocks.
5. **Statements, members, type names.** Test for each kind, and a language that extends two.
6. **Positions:** `Ast.At`, the marks in a file, an error of C# in the translation told at the code of the language; the dialect `entry`. 
7. **Contextual keywords** (4.1: the wiring of the merged reader, `docs/common-lexer.md` L1), then `lq` and `lm` (they are written in C++ and have no `$+`, but their words are the same case); the common lexer (`docs/common-lexer.md`, L2-L5) opens the languages with a lexicon of their own.

## 6. Risks and questions

- **The placeholders of pass 1** are the weak point: a cs builder that checks something of the node (a `return` that needs a value, a `member` that needs a name) can fail on the placeholder. The check of pass 1 is the pattern and the build; if a builder fails on a placeholder, the placeholder of that kind changes. The test of step 5 covers every kind.
- **Pass 2 reads the file again**: the cost is a second read; a cache of the first tokens (not the ast) is possible if it shows. Files without April members do not do two passes.
- **Spans in the middle of a line of cs** (`Double r = a ^ b ^ c;`): the tokens of the span are the tokens of `a ^ b ^ c`; the translation's tokens take them with one mark, so the column of an error of C# in the text is the one of the span's start unless the language marks inside.
- **Entries in the middle of a left-recursive public rule** (`$+operand`, `$+binary_operator`): a member that adds an operator makes records of one operator token, not of an expression (`a ^ b` is `operand ^ operand`; the translation needs the operands). Proposal: a language that adds operators declares them with a *level* (`operators` of the dialect), and the entry is the whole expression `operand op operand` of the operator (the engine knows the priorities: `level << 8`); the node API of phase 4 is the same. This case is the hardest one and is left to the end of step 5.
- **Question 1:** do you accept 3.1 (the printer with marks as the back end, direct C++ nodes only as a later optimization, 5c)?
- **Question 2 (answered):** the common lexer is designed first, as a reader registered by each language and an analyzer synchronized by the place (`docs/common-lexer.md`); the members with `base csharp` are the first users of the readers (L1).
- **Question 3:** is B (two passes) the right base, with A (late expansion, for the types of the host variables) as the later idea?

## 7. Status (2026-12-07)

- **Step 2 (the members), done:** the languages written in April are members of a file, the ones with a lexicon of their own too (the check of 4.1 is not there: `docs/common-lexer.md`, L5 status). `test_members.py`.
- **Step 3 (entries and records), done for `primary`:** `apl_pattern_info_t::entries`, `__build_entry` (the placeholder is a constant `0`), `APRIL_DUMP_LANG=records`. Entries are made only in a file (the service is `__merged`): in a block the rules are the nodes of the language. The records are not kept in a list yet.
- **Step 1 (public rules), done:** `$expression`, `$block`, `$argument_list` are in `common.src` (public) and `$+expression: $_expression`, `$+block: $statement_group_st`, `$+argument_list: $arguments` in cs. A pattern that names a rule it does not have (or adds to one with `$+`) names the public rules of the file (`apl_pattern_info_t::public_rules`): a language with `base csharp` is read with the rules of cs in its block (the pattern of the block is cs without its root + `%language name` + the pattern of the language). What the language gets for a node of cs: a node with the name of the public rule, its place, and the code (the text from the source) as the one token of kind `code`, so `node.Text` is the code. Tokens of a segment are asked as `owner::name` and then as `name` (the analyzer), the languages that have the owner strip it. A language that has its own lexicon and names public rules in a block is not done (cs tokens are needed with the tokens of the lexicon).
- **Step 4 (records, translation, pass 2), done for `primary` and `operand`:** `ast_context_t::entries` collects `analyze_entry_record_t` (`s`, `length`, `lang`, `kind`, `node`) in the first reading of a file that has a member that translates (`analyze_ast`; `__language_of_second_reading`). When the first reading has no error, `__translate_entries`: the records that are not inside another are put in order, each is translated by the service of its language (`info.form = 2`, `info.name` = the language), an expression is put in brackets, the text of the file is rebuilt (the code of cs as it is), it is the source of the file from now on (as a dialect's translation), and it is read again with the members that do not translate (cs, `c`). The tree that the language gets has the entry as the first node of its root (`apl_ast_node_t` wrapper made by `__build_entry`): the root rule of the language must reach the entry rule first. A translation that fails is told at its code in the file (`embedded_translate_error`), the text is `0`. A file that has the member and no code of it is read once. Test: `test_members.py` (`lib_pn.cs`).
- **Step 5 (the other kinds), done:** the placeholder of the first reading is made by the kind of the entry (`__build_entry`): `primary` and `operand` a constant 0; `statement` an empty group of statements (the value is `statement`); `type_name` the type name `System.Object` (a `type_name` node that holds a `general_type_name` of `System`, `Object`); `member` and `declaration` the constant too (the grammar around them takes it as nothing). The text of the translation is not put in brackets for the kinds that are not an expression. Tested in a statement (after `if`, `for`, in a block, in a lambda), in a class and in a struct (members), at the head and the end of a file (declarations), as the type of a field, a parameter, a result, a generic argument, an array, a cast. Test: `lib_kinds.cs` (`ks`, `km`, `kd`, `kt`), `test_the_kinds_of_code`. **The items of a namespace, done:** `declaration` is the items of a file, and the body of a namespace had its own list, so a language could not add a declaration inside a namespace. It is a public rule now: `$namespace_item` (`common.src`; `$+namespace_item: $namespace | $type | $type_def` in cs, used by the body of `$namespace`). A language adds an item of a namespace with `$+namespace_item: $rule ;` (as `kd` in `lib_kinds.cs`), next to `$+declaration` for the file; `using` and `[assembly: ...]` stay in the file only. Test: `kd_ns.ap` (a language in a namespace, and in a namespace in a namespace).
- **Step 6 (positions), done:** the made text of a file (`__translate_entries`) has an origin: `file_t::origin` (`code_origin_t`, `compile.h`) keeps the text that the user wrote and a list of spans (`code_origin_span_t`): the text of the user that is copied, and each part that a language made, cut at its marks `/*@line:column*/` (the line and the column are in the code of the language, from 1: `LanguageContext.At` / `Mark`). `code_file_t::resolve(cu)` (`core.h`; the default is the unit itself) gives the unit as the user wrote it: a unit in a copied text goes one to one, a unit in a made part is told at its mark, or at the whole code of the language when it has none, and a unit that is from a copied text to a made part (or the other way) goes from the place of the first to the end of the second. The logger (`console_logger_t::log`, `format_code_line` in `compile.cpp`) resolves a unit before it writes the file, the line, the column and the line of the code with its marks, so the errors in the code after a translation, in the lines after a translation that has more than one line, and in the translation, are told in the text of the user. Test: `test_the_errors_are_told_at_the_text_of_the_user` (`lib_pos.cs`: `po` has a mark, `pu` has none; `po_error.ap`, `pu_error.ap`). `Ast.At` (the node API of the phase 4) is the same thing as `LanguageContext.At`: a language marks with it; the dialect `entry` line is not done. Gotcha: `size_t` is 32 bits in this code base (`unsigned long`), so `string::find` results are `string_t::size_type`, or `npos` is never reached.
- **Step 7 (the words of a language):** designed in `docs/merged-languages-step7.md`, waiting for confirmation. The sentence of 4.1 ("only the wiring is missing") is too short: the service of a language of April does not know words at all (`unknown token`, in a file and in a block).
- **The dialect `entry` line, done (2026-12-08):** `entry kind rule;` in a `.dialect` file (kinds: primary, operand, statement, member, declaration, namespace_item, type_name; `rule` is a `rule` or an `operators` name; errors AP0035: unknown kind, not a rule, told twice) makes `$+kind: $rule ;` in the pattern of the class, and `Translate` takes the entry as the rule it is (`if (__r.Is("@entry")) return __Eval(__r.Node(0));`: the root that the compiler makes for the record of an entry has the rule `@entry`, `__build_entry`). There is no default entry (`$+primary: $root` would put public rules in the pattern of every dialect: a block of a language that has a lexicon of its own would be read as a file); a language says what it enters. A language that has a lexicon of its own and public rules (`$+...`) is read in a block with its own rules only (`apl_pattern_without_extensions`): the entries have no use there (it was a format error). Test: `test_dialect.py::TestDialectEntries`, `dialect/entries.dialect`, `entry_own.dialect`.
- **A language that has a lexicon of its own and names public rules in a block, done (2026-12-08):** the block is read as a file that has the language: the pattern is cs without its root + `%language x` + the pattern of the language without its entries (`apl_pattern_without_extensions`), the tokens are read at the same places by the reader of cs and by the one of the language (`merged_token_reader_t`, `apl_lang_service_t::create_token_reader`; as a member of a file the reader is the one of the language alone, `create_member_token_reader`), and the tokens that have no owner are asked to cs. Test: `lib_ox.cs`, `ox_block.cs`.
- **The operators of a language, done (2026-12-08):** a rule of the lexicon can say `name binary "*" = "**" ;` (also `prefix "!"`, `postfix "++"`): the token is an operator of the language that has the priority and the direction of the operator of C# that it is like (`lexicon_t::operator_of`; the service gives its token property and operator property, `apl_lang_service_t::get_operator_property`). The pattern adds the token to the public rule: `$+binary_operator: pow ;` (`prefix_operator`, `postfix_operator`). In the first reading of a file the analyzer of the expressions (`analyze_stack_t`) is told where each operator and its operands are (`analyze_stack_context_t::on_operator`: the places of the expressions are kept by `analyze_stack_element_t::unit`); the service of the language makes the entry of the expression (`build_operator_entry`): the whole expression is the code of the entry, the kind is `binary_operator`, `prefix_operator` or `postfix_operator`, and the tree that the language gets has the elements in the order of the code: `left op right`, `op operand` or `operand op`, each operand is a node of the rule `operand` that has the code of cs (`Text`), the operator is its token. The translation is put in brackets as an expression. An operand can have the code of a language too (`a ** b ** c`: the outer expression is translated, its operands are copied): the text is read again with the languages, a round more (`__translate_entries`, up to 32). The dialect says it with `entry binary_operator pow => action ;` (`left`, `right`, `operand`). Tests: `lib_op.cs`, `op_use.ap`, `entry_ops.dialect`. Position of an error after more than one round are the ones of the made text (the origin is made once).
- **Left:** a language that names public rules in its rules and has no own lexicon (a base lexicon) is done; what is left is not a gap of phase 5: operator entries of a language that is `base csharp` have no tokens to be operators (it needs a lexicon of its own), the operators that have a left and a right that cs reads as other operators in the same place (`~~` against `~ ~`: cs wins and AP0007 tells it).
