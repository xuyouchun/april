# Step 7: the words of a language (contextual keywords)

Status: **design, to be confirmed** (2026-12-07). Part of `docs/merged-languages-phase5.md` (step 7) and `docs/common-lexer.md` (L1).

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

A **word** of a language is a word of its pattern that is not a token of cs and not a token of the lexicon of the language. Rules:

1. In a file or a block that does not have the language, nothing changes (the word is a name).
2. In a file or a block that has the language, the word is a **name that can also be the word**: the token has both values (`possible_values` = `{word, name}`); the analyzer takes the one that the grammar asks at that place, as it does for `get`, `add`, `where` of cs.
3. Two languages with the same word: each has its own value (the range of the language), the token has all of them.
4. When both readings fit (a statement `shout x;` is a declaration of `x` with the type `shout`, and the statement of the language), the fork is decided as every fork (`docs/common-lexer.md` L4): the order of `using language`, with the warning `AP0007` `ambiguous_reading`. The language does not silently take every use of the name.
5. After the translation (phase 5, pass 2) the code that is left is read by cs alone: the words are names again. The entries are inside the translated spans, so no word is left.

## 3. The design

### 3.1 The service of the language (`apl_service.cpp`, `apl_pattern.cpp`)

- `get_node_value(name, token)` of a language with `base csharp` gives, for a name that is not known (the lexicon has none, and cs has none: the service asks cs once and caches the answer) and has the form of a word (letters, digits, `_`; not starting with a digit), a **word value**: `range.value(kinds + 1 + index)`, the index in the order that the pattern says them. For the names that cs knows (`name`, `where`, `code_end`) it says unknown, so the builder goes on with cs as it does now (`__token_value`: owner first, then the plain name).
- `get_token_string(value)` gives the word. `get_token_property(value)`: the same property as the keywords of the lexicon (`{false, false, false}`).
- The words are kept in the service (`__words`: text and value), in the order of their first use. `apl_pattern_info_t` does not need them: they are found when the builder asks for the tokens, and the builder asks for all the tokens of the pattern before the first read.
- `april lang info` lists them (`words: shout`).

### 3.2 The reader of the language

- A language of April with `base csharp` and words has as its token reader `contextual_keyword_reader_t(cs reader, words)` (for a language with no words it is the cs reader as it is now). The reader for a block and for a file member is the same object.
- `contextual_keyword_reader_t` gets a `probe()`: `__keyword_probe_t` wraps the probe of the base reader and marks the candidate's token (a name that is a word: `possible_values = {word, name}`, `value = unknown_token_value`), as `__keyword_enumerator_t::__mark` does. Without a probe `merged_token_reader_t::can_read_all` is false and the file cannot be read as merged.
- In the merged reader the cs candidate and the candidate of the language have the same extent, so they are **one token with the values of both** (`__merge`; L3). Two members that both wrap the cs reader give two candidates of the same extent: the values are put once (`__merge` has to drop the repeated `name`: to check and test).

### 3.3 What does not change

The grammar, the analyzer, the AST builders, the lexicon of the languages that have one (their words are their tokens already), `lq` and `lm` in blocks (they keep `contextual_keywords_t` as it is; they only get the probe).

## 4. Questions

1. **Words by use, or declared?** With the design above a word is any pattern token that has the form of a word and that nobody knows. The cost: a typo of a token name (`nmae` for `name`) is a word now, not an error `unknown token`; it shows when the code is read ("unexpected token") and in `april lang info`. The other way is to declare the words (`%word shout par;` in the pattern, or `GetWords()` in the class `Language`), so a typo stays an error. *Proposal: by use* (it is how `lq/text.src` is written: `from`, `select` bare), with the list in `lang info` and a test for the typo. Say if you prefer declared.
2. **`lq` and `lm` as members of a file.** They are written in C++, they have no `$+`, so they are used in blocks only. To use `from x in xs select x` in a file they need an entry (`$+primary: $lq_query`), their builders in the file form, and their words (the same mechanism as here). It is a feature on its own (7b), not the word wiring. *Proposal: do 7a (this page) first, decide 7b after it* (by what the use of the words shows).
3. **A statement that is also a declaration** (rule 4): the language wins by the order of `using language`, and the warning tells it. Is this what you want, or should the declaration win (the word is a name unless nothing else fits)?

## 5. The steps and the tests

1. The service: words (3.1). Test: `cw` in a file and in a block; `lang info` lists the word.
2. The reader and the probe (3.2). Tests:
   - `Int32 shout = 3;` and `shout + 1` in a file that has `cw` (the word is a name where the grammar asks a name);
   - `shout x` where the language has it (an expression, a statement, a member, a declaration);
   - the same word in two languages (two values), and the word of a language that is not in the file (a name);
   - `shout x;` as a statement: the fork and `AP0007` (rule 4);
   - a word that is a contextual word of cs (`where`, `get`): unchanged;
   - the typo of a token name (question 1).
3. The regression: the files that have no member are read as before (the cs reader is not wrapped), so the whole suite and `test_jit`. The cost of the probe is one lookup of the text of every name in a file that has a language with words (a small table; `contextual_keywords_t::find` is a loop today: it becomes a hash set).

## 6. Risks

- **Words that are names in cs code of the file** (`shout` as a variable): the token has both values, the grammar asks one. When a language has a word that is a very common name (`data`, `item`), the forks of rule 4 can be many: each is told with `AP0007` when the rank decides. The author of a language should choose words that are not names.
- **Values**: the words take values after the kinds of the lexicon in the range of the language; a language with 2^k words is not a case (the range has room).
- **Pass 1 and pass 2**: pass 2 reads with the members that are not translated, not with the words of the translated ones (their code is gone). Checked by the test of the use of the word as a name after a translation.
