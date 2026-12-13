# The common lexer: every language reads its own tokens, the analyzer chooses (design)

Status: design, nothing of it is written. It is the lexer side of `docs/merged-languages-phase5.md` (the languages that are written in April, in the files of other languages) and it opens the languages that have a lexicon of their own (`calc`, `scientific`, the dialects with `tokens { ... }`) to the files of other languages.

## 1. The goal and the decisions

Several languages (C#, the languages of April, `c`, ...) are the languages of one file. They are equal: none of them is the host. Each one has its own way to split the code in tokens, and the ways do not agree on the same characters:

```
var r = a # b           // language A: `#` is an operator    language B: `#` starts a comment
var r1 = Y', r2 = Z'    // language A: `'` is a transpose    language B: `'` starts a string
```

Decisions (agreed):

1. **There is no common table of tokens. A language registers its own *reader*.** The reader of C# is the one that exists (`cs_token_reader.cpp`), the reader of a language of April is made from its lexicon (`lexicon_t`). The common layer does not know how a string, a character or a comment is read (they have a lot of forms: `"..."`, `@"..."`, `$"...{x}..."`, `"""..."""`, `'x'`, `//`, `/* */`, `#...`): it knows only what a reader gives (section 3).
2. **The languages do not depend on each other.** A reader does not know about the others, and a language does not alias its tokens to the ones of C#. A token has the values of the language that read it (`owner_of(value)` says which).
3. **When the readers do not agree, all the possibilities are kept** and the analyzer chooses: a possibility that the syntax cannot follow is dropped (the way `Dictionary<int, List<int>>>` drops the right shift today, but without the help of the grammar being lucky). What is left after the syntax is decided by the order of `using language`.
4. **The analyzer is synchronized by the *position* in the code**, not by the number of the token (section 5). Not a lookahead that tries a possibility and goes back: that was considered and it was refused, because it decides by a finite number of tokens.

## 2. What exists (the facts that the design stands on)

1. **The analyzer (`analyze_tree.cpp`) is parallel and in lockstep.** `analyze_context_t::go(keys, tag, out_value)` gives *one* token (the set of its keys) to *every* leaf of the stack tree (`__leaves`); the new leaves replace the old ones. Leaves that are the same (path node, node, parent) are merged (`__merge_leaves`); two merged leaves that have different actions are an `ambiguous_syntax` error and the first created is kept (`__check_ambiguity`). The actions (the matched nodes, with `begin_tag`/`end_tag` that are indexes of the elements) are executed only when one leaf is left (`__execute_actions`).
2. **A token can have more than one value** (`__Nws(v1, v2, ...)`, `token_data_t::possible_values`, value `unknown_token_value`). `__push_token` gives all of them as keys of the same `go`. C# uses it for `>>` (`right_shift` or `right_angle` + a ghost token of no width: `{empty, right_angle}`), `<`, `+`, `-`, `++`, `--`, `!`, `:` and the contextual words (`__Eqks`: `add`, `get`, `where`, ... are a keyword or a `name`). `contextual_keywords_t` (`token_reader.cpp`) does the same for the words of `lq` and `lm`. **This is already "the same characters, more than one reading" for the readings that have the same extent.** What it cannot do is the readings that have different extents (`1.5i` / `1.5 i`, `#...` to the end of the line / `#` `b`).
3. **The elements are an array** (`analyzer_element_reader_t::__items`): the tokens, the ast nodes of embedded blocks (a flag replaces a range of tokens), indexes in `tag.index`. `next_tag` is `index + 1` (or the end of a flag). The builders of the ast walk the tags of a matched range. The reader reads **lazily**, one element at a time (`element_at(index)`, `next()`).
4. **A token that is invisible** (a comment: `token_property_t::is_invisible`) is a token that goes through the leaves without a change of their state (`__invisible_stack_t`).
5. **The state can be kept and restored** (`__keep_state`/`__restore_state`: the tree of stacks, the position of the reader, the matched items). The error recovery uses it (`__detect`, `__try_missing_keys`), with `__quiet` (no errors are told).
6. **The reader of C#** is a hand-written `cs_token_enumerator_t::next()`. Its state, all of it (`include/modules/common_token.h`, `modules/compile/common_token_reader.cpp`):
   - `__p`: the place;
   - `__pending` and `__next_token`: tokens that were made *with* the one that was given (the parts of an interpolated string: `$"a{x}b"` is read as the chain of tokens `( "a" + (x) + "b" )` or `String . Format ( ... )`, all of them with the extent of the whole string; the ghost token of `>>`). Both are empty between two tokens;
   - `__is_pending` (the last token is `is`: `not` is a keyword) and `__square_pending` (the last token is `[`: `assembly`);
   - `__last_value()` (the last token that was made: a `+`/`-` followed by a digit is a sign unless the last token is a `name` or a `cvalue`);
   - a global side effect: `core::nullable_directive_seen = true` when a `#` is read.
   So it **can start at any place** if the three things of the left side are given (`last value`, `after is`, `after [`), and the chain is taken whole.
7. **`lexicon_t` (`include/modules/lang_lexicon.h`)** reads all the code at once (`tokenize`). Its rules say what the language needs: `skip` (comments, spaces), `fragment`, `nested("/*", "*/")`, `nested("{", "}", csharp)` (a hole), `when prev in (...)`, `space_before`, `line_start`, `bracket == "("`, and the longest match. The matching code can be used from any place.
8. **The blocks `<%x ... %>` and ``` ``x ``` are read at the place of the token that opens them** (`__read_embedded`): the other language analyzes the code, and the result (ast or the tokens of its translation) takes the place of the code. It is done when the element is read, and the errors are told when the token is pushed (`__log_token_error`).

## 3. The reader of a language

### 3.1 The interface

```
reader.read(position, left) -> candidates
```

`position` is where the previous token of the path ends. `left` is the left context *of this language on this path*: the last token that the language read there (it is what `prev in (...)`, `bracket`, `line_start`, `__last_value`, `__is_pending` ask). The reader skips its own spaces. It returns **zero or more candidates**; zero means that the language reads nothing there (it has no token that starts with those characters): then the language has no way through that place, and that is not an error.

A **candidate** is a chain of tokens (almost always one token) that has an extent `[begin, end)`:

| field | meaning |
|---|---|
| `tokens` | the chain: the values are of the language, the data (`token_data_t`: the decoded text of a string, the number, the lexical error) is its own. The chain of an interpolated string and the pair of `>>` are chains. |
| `begin`, `end` | the extent of all the chain (the tokens in it may have no width: the ghost token, the synthetic tokens of `String.Format`) |
| `trivia` | the candidate is invisible to the grammar (a comment, spaces): it goes through the leaves without a change (fact 4) |
| `language` | which language it is of (it is also in the values) |

Nothing else. What a string is, what escapes it has, how a raw string counts its quotes, where a comment ends, are inside the reader; the common layer does not see them. A language that has more forms of a string has more rules (or a longer function) in *its* reader, and chooses among them by itself (the longest wins, or the order of the rules, as now). The common layer only sees what that language reads at that place.

**What a language does not read.** A reader appends nothing when it does not read at the place (the end of the code, a character that no rule has): there is no "unknown" candidate. When no language reads a place that is not spaces, the merged reader makes the token itself (`unreadable_token_value`, the error `unknown_token`; it is the character and the ones after it that are the same or are of a word); the analyzer tells it as an unexpected token. A lexicon that is the only language of the code stops there (`token_probe_t::stops_at_unreadable`, as `tokenize` does). A reading that is an error of the language (a comment that is not closed) is still a candidate (`unknown` flag): the others win over it.

### 3.2 The readers that exist

- **C#**: the function that exists with the three things of the left side put in the interface (`last value`, `after is`, `after [` are given, not remembered by the enumerator; `__last()` of the heap goes away from the logic); the chain is `{ the token } + __next_token + __pending`. `core::nullable_directive_seen` must be set when the token is *taken* (a path that is dropped must not set it): the reader says it in the candidate (a flag) and the analyzer does it at the commit (section 6).
- **A language of April with `base csharp`**: it has no reader of its own. Its words that are not keywords of C# (`from`, `par`) are contextual: they become *a candidate with the same extent* as the `name` token of C# (the value of the word of that language is added to the values of the token: the mechanism of `__Eqks` and `contextual_keywords_t`, and the merge of 4.2).
- **A language of April with a lexicon of its own**: a reader made from the `lexicon_t` (`read_at(position, left)`: the rules are tried at the position, the longest wins as now, the conditions use `left`). `prev in (...)` is the last token of this language on the path; when the previous token was not read by this language, the condition is false.
- **`c`** and the languages in C++ that use `contextual_keywords_t` (`lq`, `lm`): as C# (the reader of C# + contextual words).

### 3.3 What a lexicon needs to say what the readers of C# say

Today's lexicon cannot say a **raw string** (`"""..."""`: the closing is as many quotes as the opening) or a **here document** (`<<END ... END`): the pattern language has a closing that is fixed. One new form of pattern: `delimited(open, close)` where the closing repeats what the opening matched, for example `delimited("\"{3,}", "same")`. It is a change of the lexicon only, and it is not needed by the first steps.

### 3.4 What the common layer knows about what swallows

Some candidates take characters of the code that the other languages would read: comments, strings, characters, blocks (`nested(...)`). The common layer must know the *start* of them for **one message only** (a hint at the merge: "`#` starts a comment in `sci` and an operator in `pw`"):

- a lexicon: its rules that have a class with `^`, `.`, `nested` or an unbounded repeat, and the first characters of their pattern;
- C#: a small table that the reader gives (`"`, `@"`, `$"`, `"""`, `'`, `//`, `/*`, `#`). It is not used to read.

The hint decides nothing. The syntax decides (section 1.3).

## 4. The token graph

### 4.1 The nodes are the places

A node of the graph is a place in the code (the end of a candidate) with the left context of each language there. The code has one node at the start. For each place that a path reaches, each registered reader is asked once: the answers are kept by `(place, language, left)`; so a code that has no conflict is read once per language at each place, and the paths that go through the same place share the answers.

A **path** is a chain of candidates from the start to the end of the code. There are as many paths as the readers give. In a code with no conflict there is one. The paths that go through the same place and the same left context are the same path from there (they share the rest).

### 4.2 Candidates at one place

At one place the readers give their candidates. They are put in groups by the **end**:

- candidates of the same end, each of **one token**: they are the same token with more values: `__Nws(v1, v2, ...)` of the languages (`owner_of` tells who). *No new mechanism*: it is what C# does with `<` (`less`, `left_angle`), and with the contextual words. Example: the `name` of C#, the `name` of `pw`, the word `par` of `pw`: one token with three values. Two languages that read the same `"abc"` the same way give one token with two values.
- candidates of the same end with a chain of more than one token (an interpolated string, `>>` of C#): they are not merged; each chain is a path of its own (it has its own tokens in the array: section 5.4).
- candidates of different ends: different paths from the place. They meet again where their ends are the same place.

### 4.3 The trivia

A comment is a candidate with `trivia`. It is a token of the path with the *invisible* value: the leaves go through it without a change of state (fact 4) and the builders see it where they see comments now. `var r = a # b` has the paths: `var r = a # b` (A: `#` is an operator) and `var r = a [comment]` (B), and they meet at the end of the line. Spaces are not tokens (each reader skips its own).

## 5. The analyzer is synchronized by the place

### 5.1 What changes

A leaf has a **frontier**: the place where its path is. The analyzer does not take "the next token" but the next place:

```
while there are leaves that are not at the end:
    f = the least frontier of the leaves
    ready = the leaves whose frontier is f ; the other leaves wait (they are kept as they are)
    candidates at f = the answers of the readers for the left contexts of the ready leaves
    for each group of candidates of the same end e (and each chain of them):
        go(group's keys) on the ready leaves    ->  new leaves with the frontier e
    leaves = the new ones + the waiting ones
    merge the leaves that have the same frontier
```

A leaf that cannot follow any candidate **dies** (that is the way a path is dropped: the example 2 below). If at the end of a step *no* leaf is left, it is a format error as now. One leaf in total (the leaves of all the frontiers) is the condition to execute the actions, as now: `__leaves.size() == 1` means that the paths that are left are the same one.

When all the code has a single path (every candidate set has one group), the loop is the same as now: the frontier is the next token, no leaf waits. The code of today must go through the same steps with no difference in the result (and in time: the ready set is the whole set; the check is one comparison).

### 5.2 Examples

```
var r = a # b
```
After `a` (frontier 9), the readers at 9: A gives `#` (an operator, end 11), B gives a comment (`# b`, end 13, trivia). The leaves A (frontier 11) and B (frontier 13): A reads `b` (end 13): now both have frontier 13. At the end of the line both ways are complete: the leaves are merged by the identity (same path node, same node) and the actions differ → **the tie is decided by the order of `using language`** (5.5): the one that is first wins.

```
var r1 = Y', r2 = Z'
```
After `Y`: A gives `'` (transpose, when `left` is a `name`); B gives a string `', r2 = Z'` (end after the last `'`). Leaf B reads the string and is at the end of the line; it expects a `,` or `;` after `var r1 = Y`, and the string is a `cvalue`: **the leaf B dies** at the string. Leaf A goes on: `,` `r2` `=` `Z` `'`(transpose again: the reader of A is asked at the last `'` with `left = Z`; the reader of B is not asked there, because no leaf of B is at that place). One path is left, and A is chosen with no rule.

The `>>` of C# is not changed: one candidate that is a chain (the token with two values + the ghost token).

### 5.3 The structure that the analyzer needs

- `__stack_node_value_t` of a leaf has the **frontier** (and the rank of its path, 5.5).
- `analyze_context_t::go` gets the group (keys, end) and works on the ready leaves; the waiting leaves are appended to the result (the code that does `__leaves.clear(); __append_leaves(new)` keeps them). `__merge_leaves` compares leaves of the same frontier only. `keep_state`/`restore` store the frontier.
- the end of the code: the end key is pushed when no leaf has a frontier before the end of the code.

### 5.4 The elements and the tags

The elements of the paths are all in the array (`__items`), each token knows `begin`/`end`. The builders of the ast walk the tags with `next_tag`, which is the next element: with paths that is wrong, the next element of an other path may be there. The fix: when the leaves are one (the paths are decided and the actions are executed), the tokens of the leaf that is left are linked with a `succ` field; `next_tag` follows `succ` when it is set and the next index when it is not (the code without paths has no `succ`). The ones that were dropped stay in the array and are never reached. (The stack nodes know their tags: `__stack_node_value_t::child_tag`, so the chain of the winner is found from the leaf.)

### 5.5 The tie of the paths

When two leaves are merged and their actions differ (`__check_ambiguity`), it is an `ambiguous_syntax` error today. Two leaves that came from different paths are not an error: the **rank** of a path is the order of the language of its first candidate that is not the one of the other path (the order of `using language`, C# first); the leaf of the better rank is kept. The rank is part of the leaf (`__leaf_less` uses it before the serial). A tie of the same rank stays an error as now.

### 5.6 What must not happen on a path that is dropped

The tokens of a path that dies were read; things that are done when a token is read or pushed must not be done for it:

| today | the change |
|---|---|
| `__log_token_error` (an unclosed string, a literal that overflows) when the token is pushed | the error is kept with the token and told when the token is on the path that is left (at the commit, with the actions) |
| `core::nullable_directive_seen` when `#` is read | a flag in the candidate; it is set at the commit |
| the code of a block `<%x ... %>` / ``` ``x ``` is analyzed and translated when the token is read (`__read_embedded`) | an explicit block is read by the language that opens it at the place where it starts; the candidate that is a block is made with the analysis in `__quiet` mode, its errors are kept with it and told at the commit. A path where the opening characters are inside a string of another language never asks for it |
| the warnings of the lexicons of the readers | the same: kept with the candidate |

### 5.7 The error recovery

`__detect`, `__try_missing_keys`, the insertion and the deletion of tokens (`insert`, `delete_`) work on the index of the elements and on one position. For the code that has no paths they stay as they are. When a recovery is needed while a leaf still waits (the paths are not decided), the recovery is not tried: the error is told at the place where the leaves die (the same message), with the tokens that were expected by the leaf that went the farthest. This is the part that is least known; it is decided with a test (the syntax errors of a file with two languages).

## 6. The steps (each one has a test and is useful alone)

**L1. The registry and the readers (the engine is not changed).**
- The interface of the reader (3.1), the registry in `global_context_t` (the readers of the members of the merged language, by the order of `using language`).
- The reader of C# as the interface: the left context is given, the chain is taken whole. The old `next()` is made with the new one, so the result of every file is the same (the whole test suite).
- The reader of a lexicon: `read_at`.
- The merged reader: groups the candidates of the same end of one token into one token with more values; **when there is a conflict of different ends, the first reader wins** (so L1 is the same as "the order decides" and not yet "the syntax decides"). It is enough for the languages that do not conflict: `base csharp` members with contextual words (the contextual words of phase 5), and the lexicons that read other characters than C# (`@` names, `\`).
- Test: a language with a lexicon of its own, in a file with C#, that has tokens that C# has not; the contextual words.

**L1 status (done, 2026-12-07).** What is in the code:
- `token_candidate_t`, `token_probe_t`, `token_reader_t::probe()` (`include/modules/compile.h`). A candidate has the flags `trivia`, `unknown` (a language that cannot read the character: it loses to any other candidate) and `ends_code` (a lexicon stops at its first error: when it is the only reader, the code ends there, as `tokenize` does).
- C#: `cs_token_enumerator_t::restart(place, left)`, `next_in_chain()`, `cs_token_probe_t`. The left side is only the token before: `is` and `[` are known from its value, the sign of a number from `left->value`.
- Lexicon: `lexicon_t::reader()` and `lexicon_reader_t::read_at(position, state)`; the state (`prev` and the open brackets) is kept by the probe for each token that it made. A comment is read as spaces in this step (`lexicon_read_t::comment` is there for L4).
- `merged_token_reader_t` (`modules/compile/token_reader.cpp`): used by the merged service when every language that has its own lexer (`has_own_lexer()`: cs, c, a language of April with a lexicon) has a probe; `c` has none yet, so a file with `c` keeps the old reader. Rules: candidates of the same end that are one token each are one token with all the values (data of the first that has a meaning; two with a meaning are not put together); otherwise the first language wins; `unknown` candidates are dropped when another language reads.
- A language of April with a lexicon is not one of the languages of a file (phase 5), except to read its tokens: `APRIL_DUMP_LANG=merged_tokens` writes the tokens of a file (`test/unittest/common_lexer`).
- `APRIL_PROBE_READ=1` reads every language with its probe, one token after the other: the tests of the lexer (594), of the languages (276) and the library System (byte for byte the same `System.apl`) give the same result as the readers in a row. The same variable makes `april dump lexicon` compare `read_at` with `tokenize`.
Open for L2 and later: the cs token for `#` sets `core::nullable_directive_seen` when it is read (L3); the probe makes the tokens that a path that is dropped will not use (memory only).

**L2. The frontier (the engine).** 5.1 and 5.3 with a test language pair that makes the two examples of 5.2 (a tokenizer of the test is made by hand: the paths are given, not read), and the whole test suite with no change. The paths that are dropped, the merge by the rank (5.5). The error recovery of 5.7 is not changed yet: it is off while a leaf waits.

**L2 status (done, 2026-12-07).** The frontier is made with **forks**, not with leaves that wait: the places where the readings disagree are given as one element, the lanes of the fork go on from copies of the same leaves, and the leaves of the lanes that live are the leaves after it. What is in the code:
- `fork_token_value` (-7, `core.h`): a token whose data has `lanes` (a vector of token chains). The element reader (`analyzer_element_reader_t::__append_fork`) makes the element `fork` and appends the items of the lanes after it; `analyze_fork_t` (`__analyze_tree.h`) has the index, the end and the lanes (`[begin, end)` of items) and `chosen`. The analyzer pushes the fork element with `__push_fork` and goes on at `fork->end`.
- `analyze_context_t::fork_begin / fork_lane_begin / fork_lane_end / fork_end`: the leaves of the fork are the *templates*; a lane starts with a copy of each of them (a sibling node, so the lane changes only its own nodes), the lane has no execution of the actions (`__in_fork`), a lane that cannot match a token is dead (its nodes were removed by the token), the leaves of the lanes that live are merged by their identity at the end (the lane that came first wins: it is the order of the readings, `__check_ambiguity` is not told for it) and the templates are removed.
- What the code means is chosen by the leaf that is left: each copy has an action `fork_choice(fork, lane)` (the first of its actions, so it is executed before the events of the lane). When it is executed `chosen` is set, and `next_tag` follows it (`__resolve_tag`: a fork element is skipped to the first item of the lane that is chosen, the last item of a lane goes to `fork->end`). The errors of the tokens of the lane (`__log_token_error`) are told then, not when the lane is pushed (`on_fork_chosen`).
- The recovery of the errors: the forks that are between the last kept state and the failing place are flattened (the first lane stays, `flatten_forks`) before a repair is tried, and the analysis goes again (the first reading is what the code had before the forks). `insert` and `delete_` keep the indices of the forks.
- The producer: the merged enumerator (`__read`, `__take`, `__fork`) reads at a place; a candidate that has `alternative = true` is another reading of the place. The lanes go on (each one reads with its own `left` tokens, one token at a time, the lane that is behind) until all end in the same place (at most 64 steps: if they do not meet the first reading is taken, as before); the tokens after the place are read once, with the left tokens of the first lane. A comment that is a reading is a candidate with `trivia` and no token (an empty lane).
- The lexicon: the rule modifier `maybe` (`comment maybe skip = "#" [^\n]* ;`, also `words`/`skip` in any order): when the longest rule is maybe, the best of the others is the other reading; when it is not, the best maybe rule that fits is. `tokenize` reads a maybe rule as any rule, only the probe gives both (`lexicon_read_t::others`). A language of April whose lexicon has a maybe rule reads with the probe (`new_probe_enumerator`).
- Tests: `test/unittest/common_lexer/fork_lib.cs` (`fkboth`, `fkop`, `fkcomment`: `#` is a comment or an operator) and `fork_run.cs`, `fork_e*.cs` in `test_common_lexer.py::TestForks`: both fit -> the first lane (the comment); only the operator fits -> the operator; only the comment fits -> the comment; a fork after a comment; a code that no lane fits (the error is told with the first reading).
- Left for later steps: the warning for the example 1 (both fit, the rank decides) is L4; a lane of the fork is a chain of tokens that the languages read (nested forks are not read: inside a lane the first reading is taken); the tokens after the join are read with the left tokens of the first lane (a language that wants its own left token there reads what the first lane says, 5.2); the token errors are deferred (above) but the side effects of the readers (`nullable_directive_seen`) are not (L3); `__push_end` at a fork that is the end of the code uses the tag of the last item of the last lane; the message of an error whose code starts with a fork that no lane fits is "unexpected token" with the text of the end (the first lane is empty).

**L3. The tokens and the side effects.** 5.4 (`succ`), 5.6 (the errors and the effects are told at the commit). Test: an error of an unclosed string in a path that is dropped is not told; one that is on the path that is left is told at its place; the `#` of C# in a path that is dropped does not set the flag.

**L3 status (done, 2026-12-07).** Most of it was done with L2 (the fork element makes `succ` unnecessary: `chosen` of the fork is the link, set by the action of the leaf that is left, 5.4). What is in the code:
- The effect of a token is a datum of the token: `token_data_t::effects` (bits `token_effect_*`, `core.h`), and `apply_token_effects` does it. The reader of C# no longer sets `nullable_directive_seen` when it reads `#`: the token (a comment) has the bit `token_effect_nullable_directive`. The analyzer applies the effects of a token, and tells its error, in the one place (`__log_token_error`): when the token is pushed on the code, or, for a token in a lane of a fork, when the lane is chosen (`on_fork_chosen`). A lane that is dropped does nothing (test: `a # b /* c`, the operator reading has a comment that is not closed, nothing is told).
- The code of a block: a lane that has the opening of a block (`embed_token_value`) is not a lane, the first reading is taken (the block is read by `__read_embedded` where the reader of the elements finds it, not in a lane). The same as before for such places; what is left for L4 is the place where a block opening is inside a string of another language.
- The warnings of the lexicons of the readers: there are none yet (nothing to defer).
- Left: the tokens that are read by the probe and not pushed (a reading that stops at an error) do not do their effects any more: the flag `nullable_directive_seen` is set when the `#` is pushed, not when it is read (a file whose analysis stops before the `#` does not have it: the errors of the file are told anyway).

**L4. The readers do their conflicts.** The merged reader of L1 gives all the candidates; the first-reader-wins rule goes away. The two examples of 5.2 with real languages (`sci` with `#` and `'`, a language with `#` as an operator). The hint of 3.4 at the merge.

**L4 status (done, 2026-12-07; the example with two real languages waits for L5).** What is in the code:
- First-reader-wins is gone in the merged reader (`__read`): the candidates of a place that end in the same place are one token (as before); the candidates that end elsewhere are other readings of the place (`alternatives`), so the place is a fork whose lanes are all the readings, and the grammar tells (lanes are read on until they meet). The reading that comes first (the first item) is lane 0. In the reading of a lane (`with_alternatives = false`) the others are still dropped (one level of forks, not a tree).
- The readers do their own conflicts: the `maybe` rules of a lexicon (L2) and now the candidates of different languages with a different extent.
- The warning when the rank decides: if the grammar accepts more lanes of a fork and the leaves merge (or the final leaves are picked), the leaf that is kept is the code, and one warning `AP0007` (`ambiguous_reading`) is told at the fork token, once per fork: `"# b" is read as a comment, it can be read as the tokens "#" "b" too`. It is a warning, the compile goes on. (`__note_reading_tie` looks at the `fork_choice` actions of the two leaves.) A fork where the grammar rules one lane out tells nothing.
- The hint of 3.4 is this warning (it tells what the readings are when it matters, at the place where the code has both), not a static table of the starts of what swallows: that table is not written (it would tell about code that the grammar accepts in one way only).
- Fixed on the way: `xlogger_t::log_warning` did not give the code to the logger (it was never used).
- Test: `TestForks` (`fork_e7.cs`: `a # b` and `;` on the next line, both readings fit, the comment is taken, one warning; `fork_run.cs` has one warning for the first of three).
- Not tested end to end: a cross-language conflict between real languages of a file (needs L5: only the languages that read like C# can be in a file now).

**L5. The languages with a lexicon of their own in a file** (the check of 4.1 of phase 5 is removed): `sci`, `calc`, the dialects, in a file with C# and `using language`.

**L5 status (first slice done, 2026-12-07; it is steps 2 and 3 of phase 5, docs/merged-languages-phase5.md).** The languages written in April are members of a file now, those that have a lexicon of their own too. What is in the code:
- `apl_lang_service_t::create_merged_service` always makes the service (the check "has a lexicon of its own" of 4.1 is not written: it is gone); `merge_analyze_pattern` adds `%language <name>` and the pattern without its root (`apl_pattern_without_root`). The root `$:` of a language is for its block only.
- The tokens that a segment names are asked with the owner before them (`owner::name`, `analyze_tree_builder_t::__token_value`): the service of the language gives the kind of its lexicon, else goes on with the name that cs has (so a language can have a token `name` of its own and cs keeps its `name`). The names without an owner are those of the languages before it. The rules were scoped before: `get_node_value` strips `owner::`.
- Entries: the rules that a `$+public: $rule` names (`apl_pattern_info_t::entries`). The builder of an entry (`__build_entry`) makes the node of the language as before and returns a constant `0` of cs as the placeholder; `APRIL_DUMP_LANG=records` writes `language public_rule rule 'text'` for each. The records are not kept in a list yet; only `primary` is checked (a constant is the placeholder for it).
- The lexer conflicts, end to end: a member with `note maybe skip = "#" [^
]*` and `hash = "#"`: `Int32 z = A # B;` is the operator (the comment would take the `;`), `4 # B;` + a line is a comment, when both fit the comment is taken and `AP0007` tells the other one. The reading of the lanes skips the tokens that the grammar does not see (the comment of cs is "a comment" in the message).
- Test: `test_members.py` (`members/lib_pw.cs`, `lib_lx.cs`).
- Left of phase 5: the public rules `expression`, `block`, `argument_list` (step 1), the other kinds of entries (statement, member, declaration, type_name: their placeholders), the list of the records and the translation, pass 2 (steps 4-6), the blocks of a language that names public rules. The contextual words of a pattern that cs does not have.

**L6. The reader of the languages of the C family (decided 2026-12-07; it replaces "a lexicon for C#").** The built-in languages (`cs`, `c`, `lq`, `lm`) do not use a lexicon: each one has a reader in C++, and the readers share what they can (the reading of numbers, comments, strings, names). The lexicon is for the languages written in April. The reader of C# is split from the module of the language and becomes the reader of the C family (`lang_cfamily`); `c`, `lq` and `lm` use it, they do not wrap the reader of `cs`. Why not a lexicon for C#: the list at the end of this section (12 things that a lexicon cannot say yet, one of them, the strings that have holes, stays in C++ anyway).

Steps (each one has a test: the suite does not change):
1. **The common reader** (`modules/compile/common_token_*.cpp`, `include/modules/common_token.h`, since 2026-12-13; it was the module `lang_cfamily`): the token values (`common_token_value_t`, the enum that the grammar of C# names), the classes of the characters (name prefix, number prefix), the reader of C# as it is (`common_token_enumerator_t`, `common_token_probe_t`, `common_token_reader_t`, the strings that have holes). It is in `compile`: it knows `core` and `compile` only, and a language reads its code with it without naming another language. (`lang_cfamily` has the grammar, the service and the ast of C# for now: `docs/language-independence.md`.)
2. **A reader class for each language, derived from the reader of the family** (`cs_token_reader_t`, `c_token_reader_t`, `lq_token_reader_t`, `lm_token_reader_t`): the class says the options of the language and what it adds, instead of wrapping the reader of `cs`. `c` has the token `->` as an option (`cfamily_reader_options_t::arrow`, read in the switch: a `>` that is alone after the `-`); `lq` and `lm` mark the names that are their keywords (`new_contextual_keyword_enumerator`, the function that `contextual_keyword_reader_t` uses too, which stays generic: the languages of April use it). The probe of the family is there, but `c`, `lq` and `lm` do not give it yet (`c`: the `->` would be a reading of other length than the `-` of cs, and the order would take the `-`; `lq`/`lm`: the probe that marks the words is step 7), so a file that has them is read as before.
3. **The shared functions**: the functions of `token_enumerator_base_t` (white space, comments, numbers, names, escapes, strings, characters) are the part that another reader uses: a language that has its own reader derives from the base and calls them. What is only C# stays in the family reader (`1.5m`, the strings with holes).
4. `base csharp` of a language of April is the reader of the family as it is now; it can be generalised to `base <name>` (any registered reader, e.g. `base c`).
5. Not planned: a lexicon of C#, a probe written in April. A probe of April (the host of `lang_host.h`, `LanguageHost`) is an escape for a language that no lexicon can say (indentation, a state that is kept); its interface would be flat (`Int32[]`: begin, length, kind, flags) and its answers kept by (place, left). It is decided when a language needs it.

What stays for later (phase 6): `delimited` (3.3, when a language of April has here documents), the recovery with paths (5.7).


### Why C# does not get a lexicon: what it needs (checked against the code, 2026-12-07)

The idea that was looked at: with a lexicon of C#, `base csharp` would be a lexicon text like the others and C# a member like any other. It was not taken (the reader of the family does the same with no language that is a host, and the 12 items below are the cost of the other way); the list is kept as the record of it. Checked in `modules/lang_cs/cs_token_reader.cpp` (the switch of `next()`), `cs_interpolated.cpp`, `modules/compile/token_reader.cpp` (`__read_string`, `__read_char`, `__read_number`, `__read_name`, `__read_unknown`, the comments) and `modules/lang_apl/apl_service.cpp` (what a lexicon token carries). Not checked: how much slower the engine of the lexicon is than the switch (to be measured), and the characters that `al::is_word` / `is_name_prefix` / `is_numeric_prefix` take (the table in `utils.h`; the lexicon needs the same classes).

**What the lexicon can say today (no change):** the punctuators with the longest match (`<<=`, `>>=`, `??=`, `=>`, `...`, `..`, `::`, `&&`, `||` ...); the reserved keywords by `words` (`__Eqk`: 83 of them), as literals; `//` and `/* */` as `skip` rules (the one of C# is not nested); `"..."`, `@"..."` (`""` is a quote), `'x'` as the extent of a rule; names; the number forms as the extent (`0x`, `0b`, `_`, `1e3`, suffixes); the tokens that depend on the one before (`prev in (...)`: `after is`, `after [`, the sign of a number after something that is not a name or a value).

**What is missing, in the order of how much work it is:**

| # | In C# today | A lexicon cannot | What it needs |
|---|---|---|---|
| 1 | A token has **more than one value**: `<` is `{less, left_angle}`, `>` `{greater, right_angle}`, `+` `{add, positive}`, `-` `{sub, minus}`, `++`/`--` `{left_increment, right_increment}` (and the decrement), `!` `{logic_not, null_forgiving}`, `:` `{question_colon, base_mark}` (`__Nws`) | A rule has one kind | A rule that says its values: `less = "<" values (less, left_angle) ;` (the same `token_data_t::possible_values` that step 7 uses for the words) |
| 2 | The **contextual words** `add async and get global init or required remove raise set where when with yield` (15 `__Eqks`) are `{k_word, name}` | A literal that is a word has one kind (the keyword) | The same as 1 on a word: `contextual (get, set, ...)` in the rule `words`. This is the step 7 mechanism (`docs/merged-languages-step7.md`): do step 7 first, and L6 gets it for free |
| 3 | `>>` is a **chain of two tokens**: `{right_shift, right_angle}` and a token of no length `{empty, right_angle}` (`__next_token`), so a generic `A<B<C>>` can use it | A rule makes one token | A rule that says a chain: `shift_right = ">>" chain ((right_shift, right_angle), (empty, right_angle)) ;`. The candidate already holds a chain (`token_chain_t`), the engine side is small |
| 4 | **Look-ahead** in a few places: `partial` is a keyword only before `class struct interface void`; `assembly` only after `[` and before `:`; `not` only after `is` or before `(`; `?[` is a token unless `]` or `,` follows; `?.` unless a digit follows; the quote form ``` ``name ``` needs a space after it | `when` has `prev`, `space_before`, `line_start`, `bracket`, but nothing about what comes after | `when next in ("class", "struct", ...)` / `when not next in (...)`, with the white space skipped (a condition on the characters after the match, read at the place, not a token) |
| 5 | **The value of a literal** is made by the reader: a number is parsed (`al::try_parse_numeric`, overflow and format errors), a decimal `1.5m` keeps its text, a string has its escapes made (`\n ሴ \U...` as a pair of surrogates when `char_t` is 16 bits), a character is checked (empty, too long). The token carries it in `token_data_t` | The tokens of a lexicon have **no data** (`apl_service.cpp`: `token_data_t *` is null) | Not a rule of the lexicon: a table of **value makers** by kind, in C++ (`number -> __read_number_or_decimal`, `string -> __read_string`, `char -> __read_char`). The lexicon finds the extent; the maker gets the extent and fills the data. The functions of `token_reader.cpp` are reused as they are |
| 6 | **The errors inside a token**: an unterminated string or character (`string_format_error`, `char_format_error`), an unterminated comment (`comment_end_missing`), a bad escape, a number that overflows: the token is made, **with the error** and the extent that was read, and the reading goes on | When no rule fits, the character is `unreadable` (length 1, `ends_code`, the message "the character ... cannot be read"); a string that does not end is not a string | A rule that may end at the end of the line or of the code and says the error: `string = "\"" (...)* ("\"" \| eol error string_format_error) ;`. The value maker (5) tells the errors of the content (the escapes). The tests that check the messages of the lexer (594) decide how exact it must be |
| 7 | **`@name`** (a verbatim identifier) is a `name` token whose **text has no `@`** (`__new_token_with_text`), never a keyword. `@"..."` and `@$"` are strings | The text of a token is its extent | A rule that says the text: `verbatim_name = "@" name text 1.. ;` (the text from the offset 1), outside the `words` rule so it is never a keyword |
| 8 | **Comments and directives are tokens** of the value `comment` (the grammar does not see them, they are `trivia` of the candidate). `#nullable enable` is a comment with `token_effect_nullable_directive`, that the analyzer applies when the token is *taken* | A `skip` rule that is a comment is a `trivia` candidate (done in L2), but it has no effect | `directive skip effect nullable_directive = "#" [^\n]* ;`: a flag of the rule that goes to `token_data_t::effects`. The candidate has to say it (section 6, the commit) |
| 9 | **Interpolated and raw strings** (`$"a{x}b"`, `$@"..."`, `"""..."""`, `$$"""..{{x}}.."""`, `cs_interpolated.cpp`, 745 lines) | Both the *extent* (a hole `{...}` may have strings and braces; `{{` and `}}`; the end of a raw string is as many quotes as the opening; `$$` counts the braces) and the *result*: the reader **makes the tokens** of `String.Format("a{0}b", x)` and reads the characters of each hole again with the same reader, so the tokens have their places in the source | This is a lowering, not a lexical rule. `delimited(open, close)` of 3.3 gives the extent of a raw string with no holes (and it is needed for any language that has here documents), but the strings with holes stay a **native rule**: `string_hole = native(cs_interpolated) ;`, a function that gets the place and gives a candidate with a chain. The lexicon names it, the engine calls it. It is the only part of the reader of C# that stays in C++ |
| 10 | **A run of an unknown character** (`__read_unknown`): the same character repeated, and the word characters after it; the error `unknown_token` | `unreadable` is one character | The recovery should be the same, or the messages and the places of the errors of a test change: either a rule `unknown = [^known] ... ;` with the longest match that is the last, or `unreadable` takes the same run. Decided by the tests of the errors |
| 11 | The **values of the tokens are the enum of C#** (`common_token_value_t`), not the range of a language (`lang_token_range_t::value(kind + 1)`) that a lexicon makes | A lexicon kind is an index of the range | The names of the rules are the names of the enum (`left_bracket = "(" ;`) and the service of C# maps a kind to the enum by its name: a table made once. The analyzer and the grammar of C# do not change |
| 12 | The **embedded block** token ``` ``lq ``` (`embed_token_value`, with a full name `System.Compiler.Languages.Linq` and a space after it) | A kind that is not in the enum | The same as 11 for a value that is not a name of a rule: `embed = "``" name ("." name)* when next in (space) ;` and a table entry |

**The order of the work, if a lexicon of C# is ever done** (not planned):

1. Step 7 (the values of a token, words): items 1 and 2 are its mechanism.
2. The engine, three small things: values and chain of a rule (1, 3), look-ahead (4), the text of a token (7). Test: a language of the tests that has them.
3. The value makers and the effects (5, 8) and the errors in a token (6): after them the lexicon can be compared with the reader.
4. `delimited` (9, the raw string) and the native rule for the strings with holes.
5. The lexicon of C# itself (`modules/lang_cs/cs.lexicon`, a resource), item 10 and 11 by the tests. Gate: with `APRIL_PROBE_READ=1` the result of the lexicon is, token by token, the same as the reader of C# (594 tests of the lexer, 276 of the languages, `System.apl` byte for byte, the messages of the errors), and the time of the compile of `System` is not more than the one of today by a margin that is decided before (the hot path of section 7).
6. Only then: the reader of C# in C++ may be kept as a fast path (the same tokens) or removed.



## 7. Risks and questions

- **The hot path.** The analyzer is the center of the compile time. L2 must keep the code with no conflict as fast as it is: measured with the suite and with `System.apl`, before and after.
- **The size of the graph.** A comment of a language that does not end (an unclosed block comment, `/*`) makes a path that reaches the end of the file: a leaf that is far from the other ones. The leaves are kept until one is left; a file with a path that is long has a lot of memory in the tokens of the other path. A limit: a path that is `N` places behind the best one without a change is dropped (with a message).
- **The left context of a reader that has no token on the path** (`prev in (...)` at the start of the code, or after a token of an other language): the condition is false. It is the rule that is easy to say and it may be wrong for a language that wants "after anything but a name"; the lexicon says it with `not prev in (...)`.
- **The ghost token of C#** (`>>`) and the new frontier: the chain is one candidate, so its tokens are given one after the other to the leaf, with no waiting. The cs grammar that needs `{empty, right_angle}` is unchanged.
- **The order of `using language` as the rank**: it is the same order that the patterns have in the text (phase 3), so the two rules (the weight of the leaf, the place of the node) and this one do not disagree.
- **Question 1 (answered: yes):** the hint at the merge ("`#` starts a comment in A and is an operator in B") is output. It is information only (the syntax decides).
- **Question 2 (answered: yes):** the paths that are decided by the rank (the example 1 of 5.2: both are right) give a *warning* at the code that has them ("`a # b` is read by `pw`; `sci` reads it as a comment"). It is told at the commit (5.6), once per place, and it is not an `ambiguous_syntax` error.
