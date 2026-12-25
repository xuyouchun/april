# Step 7: the words of a language (contextual keywords)

Status: **7a decided and written** (2026-12-07): the words are declared in the lexicon (`base csharp` then `words shout, par ;`), they are contextual words; 7b (`lq`/`lm` as members of a file) is done too (section 7). Part of `docs/merged-languages-phase5.md` (step 7) and `docs/common-lexer.md` (L1).

## 1. What is missing (checked, not assumed)

The language `cw` is written in April with `base csharp` (no lexicon of its own), and its pattern has a word that cs does not read as a token:

```
$cw_x: shout name ;
$+primary: $cw_x ;
```

| code | result today |
|---|---|
| `Int32 y = shout x;` in a file with `using language cw;` | `unknown token shout` (analyze_tree.cpp, `__token_value`): the pattern is refused |
| `<%cw shout x %>` in a block | the same error |
| a word that cs already has as a token (`where`, `get`, `add`: `__Eqks` in `cs_token_reader.cpp`) | works: the value is the one of cs |
| a word that cs has as a reserved keyword (`from`, `foreach`) | works as a keyword, and it is a keyword everywhere (as in cs: `Int32 from = 3;` is an error with no member too) |

So the sentence of `merged-languages-phase5.md` 4.1 ("the mechanism exists, only the wiring is missing") was too short. The mechanism of the *reader* exists (`token_data_t::possible_values`, `contextual_keywords_t`, `contextual_keyword_reader_t`: `lq` and `lm` use it in blocks). Missing are: (a) the service of a language of April does not know words, (b) the reader of such a language has no words, (c) the reader that has words has no probe, so the merged reader cannot use it.

## 2. What it should do

A **word** of a language is a word that its lexicon declares (`base csharp`, `words shout, par ;`); a word that cs has as a token is the token of cs. Rules:

1. In a file or a block that does not have the language, nothing changes (the word is a name).
2. In a file or a block that has the language, the word is a **name that can also be the word**: the token has both values (`possible_values` = `{word, name}`); the analyzer takes the one that the grammar asks at that place, as it does for `get`, `add`, `where` of cs.
3. Two languages with the same word: each has its own value (the range of the language), the token has all of them.
4. When both **rules** fit the same tokens (a statement `shout x;` is a declaration of `x` with the type `shout` in the grammar of cs, and a statement in the grammar of the language), nothing new is added: it is the rule of phase 5 (4.7). The patterns are in the order of `using language`, cs first; the leaf of the rule that is first in the text wins, so **cs wins** (the declaration). The weights (`!`) do not matter for it: they work inside a language only (4.7 of phase 5). The author of a language chooses a form that cs does not have (`^ name ;`, `shout ( name )`, a punctuator of its own): a form that is a subset of the syntax of cs (`word name ;`) is never taken, and that is the rule, not an error. This is a decision about the *syntax*; the readings of the *characters* (L4 forks, `AP0007`) are not involved: here the tokens are the same. A warning "this code is read by cs, not by cw" is possible later (4.7 of phase 5), it is not in this step.
5. After the translation (phase 5, pass 2) the code that is left is read by cs alone: the words are names again. The entries are inside the translated spans, so no word is left.

## 3. The design

### 3.1 The declaration and the service of the language (`lang_lexicon.cpp`, `apl_service.cpp`)

- **The declaration** (decided): the words are the keywords of the language, and the language says them in its lexicon, after the base:

  ```
  base csharp
  words shout, par ;
  ```

  `lexicon_t::words()` gives them (in the order of the text, repeated ones are one). A lexicon that has rules has no `words` line: its keywords are tokens of it. They are **contextual words**: the token has both values (`word`, `name`).
- `get_node_value(name, token)` of a language with `base csharp`: asks cs first (`name`, `where`, `code_end` are cs's, as before); when cs does not know it and the text is one of the words, the value is the **word value**: `range.value(1 + index)` (a base lexicon has no kinds). A name that is not a token of cs and not a word is still the error `unknown token` (the typo of a token name, `nmae`, is caught).
- `get_token_string(value)` gives the word. `get_token_property(value)`: the one of the keywords of the lexicon (`{false, false, false}`). The kind of a word in the tree that the language gets is its text.
- `april lang info` shows the lexicon text (`lexicon: base csharp ... words ...`), so the words are listed.

### 3.2 The reader of the language

The languages are equal (`docs/common-lexer.md`): the reader of C# does not know the words of another language and does not mark them. The language gives the word itself.

- **In a file** (cs and the language are members): the language of April with words has a **word probe** of its own, `__word_probe_t`. It reads an identifier at the place (the shared `__read_name`, so the extent is the whole identifier: `shout2` is not the word `shout`), and when the text is one of the words of the language it gives one candidate: the same extent as the `name` that the probe of C# gives, the value of the word. Nothing is given when the text is not a word. It wraps no other reader and does not ask the one of C#. The language has an own lexer (`has_own_lexer`) when it has words, and has a probe, so `merged_token_reader_t::can_read_all` holds.
- The merged reader groups the two candidates (same extent) in **one token with the values of both** (`__merge`; L3): `{name, word}`. Two languages with the same word: the token has the values of all. The values are put once (`__merge` drops a repeated `name`: to check and test).
- **In a block** (`<%cw shout x %>`: the language is the only reader): the reader is the one of the C family (what `base csharp` means: a language that has no lexer of its own borrows the reader of the family, not the language of C#) plus the words: `contextual_keyword_reader_t` over it (`new_contextual_keyword_enumerator`), as `lq_token_reader_t` does. It has no probe (a block is read in a row).
- `lq` and `lm` keep their readers as they are (`lq_token_reader_t`, `lm_token_reader_t`). Giving them the word probe is 7b (they have to be members of a file first).

### 3.3 What does not change

The grammar, the analyzer, the AST builders, the lexicon of the languages that have one (their words are their tokens already), `lq` and `lm` in blocks (they keep `contextual_keywords_t` and their readers as they are), the reader of C# (it is not touched).

## 4. Questions

1. **Words by use, or declared?** **Decided (2026-12-07): declared**, in the lexicon (`words shout, par ;`): the words are the keywords of the language and the lexicon of the language says them, they are not inferred from the pattern; they are contextual words. A typo of a token name stays an error (`unknown token`).
2. **`lq` and `lm` as members of a file.** **Decided: 7b, after 7a.** They are written in C++, they have no `$+`, so they are used in blocks only. To use `from x in xs select x` in a file they need an entry (`$+primary: $lq_query`), their builders in the file form, and their words (the same mechanism as here). It is a feature on its own (7b), not the word wiring. 
3. **A statement that is also a declaration** (rule 4): **decided (2026-12-07)**: no weights; the order of `using language` with cs first decides, so cs wins; the author of a language avoids the form. The weights `!` of cs (5 places in `modules/lang_cs/text.src`: `!:=` twice, `!:>`, `!:case` and `!:default`, `!:\(`) resolve ambiguities inside cs only: the experiment was done (2026-12-07): `!:case`, `!:default` and `!:\(` (the deconstruction) are removed, the suite passes (1039 + `test_basic`/`test_class`/`test_tuple` again: 225); `!:>` (generic arguments: without it `Array<Exception> items = ...` is not a declaration, the library does not build) and the two `!:=` (`new { x = 1 }`, `with { x = 1 }`: `anonymous_type.cs`, `with_expression.cs`, `object_initializer.cs` fail) must stay, so 3 weights are left, all inside cs and none for a rule between languages. Decided: `!` is not refused in a member: a weight works between the rules of one language only, and the language that is before wins over a later one whatever the weights are (done: `language_rank`, 4.7 of phase 5).

## 5. The steps and the tests

1. The service: words (3.1). Test: `cw` in a file and in a block; `lang info` lists the word.
2. The reader and the probe (3.2). Tests:
   - `Int32 shout = 3;` and `shout + 1` in a file that has `cw` (the word is a name where the grammar asks a name);
   - `shout x` where the language has it (an expression, a statement, a member, a declaration);
   - the same word in two languages (two values), and the word of a language that is not in the file (a name);
   - `shout x;` as a statement of the language: it is read as the declaration of cs (rule 4), and a statement of another form (`shout ( x ) ;`) is the one of the language;
   - a word that is a contextual word of cs (`where`, `get`): unchanged;
   - the typo of a token name (question 1): `nmae` is an error `unknown token`.
3. The regression: the files that have no member are read as before (the cs reader is not wrapped), so the whole suite and `test_jit`. The cost of the probe is one lookup of the text of every name in a file that has a language with words (a small table; `contextual_keywords_t::find` is a loop today: it becomes a hash set).

## 6. Risks

- **Words that are names in cs code of the file** (`shout` as a variable): the token has both values, the grammar asks one. A word that is a very common name (`data`, `item`) is still a name wherever the grammar of the language does not ask the word, and where both rules fit cs wins (rule 4), so the cost is a rule of the language that is never taken, not a wrong program. The author of a language should choose words and forms that cs does not have.
- **Values**: the words take values after the kinds of the lexicon in the range of the language; a language with 2^k words is not a case (the range has room).
- **Pass 1 and pass 2**: pass 2 reads with the members that are not translated, not with the words of the translated ones (their code is gone). Checked by the test of the use of the word as a name after a translation.

## 7. 7b: `lq` and `lm` as members of a file (done, 2026-12-08)

`using language lq;` and `using language lm;` work in a file, with each other, with `c` and with the languages of April. They are written in C++ and build the nodes of cs themselves (no translation to text, no entries), so the work is the same as for `c`, plus the words:

- **Services** (`lq_service.*`, `lm_service.*`): `create_merged_service` makes the service over the ones before it (`__merged`); `merge_analyze_pattern` adds the rules of the language as a segment `%language lq` (its root is cut out: the root of the file is the one of cs) and the entries: `$+primary: $lq_query ;` for lq; `$+primary: $lm_query | $lm_spawn | $lm_join ;` and `$+statement: $lm_for | $lm_do ;` for lm. The rules of the segment are private (`lq::lq_from`): `get_node_value` takes the owner away, and a merged service says nothing for names that are not its own (a keyword of lq is not a token of another language).
- **Words**: the reader of the language has a probe (`new_contextual_keyword_probe`, the same code as the probe of the words of April: `__token_reader.h`), and the service has an own lexer. In a file where not all the members have a probe (`c` has none), the readers are one over the other and the merged service wraps the reader below with `contextual_keyword_reader_t`.
- **The id of the language** in the builders: a file has a language of its own (the merged one), so `context.lang->get_id()` is not the id of lq or lm. The builders take it from the value of the branch (`lang_branch_range_t::owner_of`).
- **Statements of lm**: the loop and the parallel branches are expressions of cs in a block (`<%lm for ... %>;`). In a file they are statements: the expression is wrapped in an expression statement (`build_lm_ast(..., in_file)`).
- **Public rules for lm**: lm names two private rules of cs (`$base_impl_single_expression` and `$base_method_body`; they were called `$_single_expression` and `$method_body` then). A segment cannot name them, so the common patterns have `$simple_expression` and `$body` as public rules (`$+simple_expression: $_single_expression ;`, `$+body: $method_body ;` in cs), and `lm/text.src` names them.
- **What cs wins** (rule 4): `par xs;` and `join t;` as statements are declarations in cs; lm has them as expressions (`par xs | sum`, `join t` in an expression), never as statements.
- **Tests**: `lq_file.ap`, `lm_file.ap`, `lql_both.ap`, `lq_others.ap` (with `c` and `cw`), `test_lq_and_lm_are_members_of_a_file`.

