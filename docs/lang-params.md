# Parameters of a language: `using language x(key: value);`

A file gives parameters to a language that it says: `using language lq(case: insensitive, block: word);`. The keys and the values are words (or a text in quotes);
`()` and the parameters are optional.

* **The language declares them** (`lang_service_base_t::declare_params`): the key, the values it can have, and its default. A key or a value that the language
  does not declare is an error of the file (`language "x" has no parameter "k"`). The parameters are part of the identity of the language of the file: two files
  that give different parameters have different merged languages (and patterns).
* **The default of a key comes from the environment** (see below): the main language of the code gives it to the languages that are written in it. The final
  value of a key is: what the site says (`using language`, the block, the expression), else what the file says for that language, else the environment (when the
  language has that value), else the default of the language. A language knows the keys, not the languages that give them.
* **The text of the pattern is made by the language** (`merge_analyze_pattern_with_params(context, pattern, params)`): the merging takes what it adds as the final
  text and does not read it. `expand_pattern_text(text, params, result, error)` (modules/compile/pattern_text.cpp) is a helper that a language can use or not:
  `${key}` is the value, and the lines `%if key == value`, `%if key != value`, `%else`, `%end` keep one branch (the lines of the others are blank, so the lines of
  the errors are the lines of the text).
* **A language of April** (a class that derives from `Language`) overrides `GetParams()` (a line for each key: `key=value1|value2`, the first value is the default)
  and `GetPatternFor(values)` (the final text for a combination; null: `GetPattern()`); `GetPattern()` has the alternatives of all the combinations (the names of
  its rules and branches are those of all of them). The compiler asks the pattern of a combination once, when a file uses it. A **dialect** says it in the file:
  `param word = negate | invert;` and `when word == invert: ... ;` before an alternative (docs/dialect.md, `april lang document dialect`): the pattern of each
  combination is made and checked when the dialect is built.
* The project's list of languages has no parameters yet.

## Sites and the environment

A language is used at a **site**: the head of a file (`using language x(k: v);`), a block (`<%x(k: v) ... %>`), an expression (`` `x(k: v) ... ``), or no site at all
when the language is read in the middle of the code of another one (a query in an expression: `var q = from item in list select item;`). The parameters are
against the name of the language (`<%x(` and `` `x( ``: a space before the `(` makes it the start of the code of the block), they are read as in `using language`,
and what is wrong with them is an error (AP0034) at the site: the code of the block is skipped to its end flag.

* **Main languages** are the ones that a file is written in (its extension says it): cs, and vb. They have the classes and the methods (c is not one: it has the
  statements only). A main language **takes no parameters**: it only gives the **environment**, the values that the languages written in it have by default
  (`is_main_language`, `publish_default_params`): the keys `case` (`sensitive` | `insensitive`), `block` (`brace` | `end`), `phrases` (`joined` | `split`:
  `orderby` or `Order By`) and `index` (`square` | `paren`: the brackets of an index, `a[i]` or `a(i)`; collections takes it). The keys are a vocabulary that the languages agree on (the main language says the ones that it knows; a language takes the ones
  that it declares and ignores the others). cs gives `case: sensitive`, `block: brace`, `phrases: joined`; a file of `.ap` has no main language of its own and has
  the values of cs.
* **The environment of a block** is the one of the code that has it, with what the language of the block resolved for the keys that it declares: the code that is
  inside the block (a block in the block, a language that is read in it) gets those values for the keys that it does not say. So the environment goes down
  from the nearest code that has a value for the key. (A block of a language that reads whole files, vb in a file of cs, starts again from its own values and its own grammar:
  `<%vb ... %>` is statements and ``` ``vb ... ``` is the longest expression that can be read; the languages of the host that read whole files are not in the block,
  its small languages are. When a file has many languages that give a value for a key, the first one in the order of the languages gives it.)
* **The parameters that the file says** for a language (`using language lq(case: insensitive);`) go with it to the blocks of the same language that are in the file.
* The environment is part of the identity of the language of a block: the same language in two environments is two merged languages.

```
using System; using System.Linq;
...
var a = <%lq(case: insensitive) from x in xs SELECT x * 2 %>;        // the words of lq are not sensitive to the case
var b = ``lq(case: insensitive) from x in xs Select x * 2;           // the same, as an expression
var c = <%lq(case: insensitive) from x in xs where x > 1
                                SELECT (<%lq from y in xs SELECT y * x %>).Count() %>;   // the one inside has the case of the one that has it
```

**What the parameter does not change.** The words that belong to the host are read by the reader of the host (`from`, `in`, `where` of a query are words of cs): a
cs that is not sensitive to the case does not exist, and in a language that is (vb) they are read by its reader. The parameter `case` of lq changes the words that
lq adds (`select`, `orderby`, `group`, `by`, `let`, `join`, `on`, `equals`, `into`, `ascending`, `descending`).

**Languages that take `case` today:** lq, lm, records, extensions, dynamic (the ones that have contextual words of their own: `declare_case_param`, `params_ignore_case`, `owned_keywords_t`
in `__token_reader.h`; a language that has such words does the same three things: declares the key, keeps the case in `apply_params`, and makes the reader of a member with
the words that the parameters say). The others (collections, patterns, ranges, async, c, literals) have no words of their own: no parameters yet.
The key `case` is a word of cs: the head of a file accepts it as a key (`using language lq(case: insensitive);`).

`compile.cpp` uses the parameters for two things only: the final text of the patterns (`merge_analyze_pattern_with_params`), and to give the final values to the language that was
made for the file or the block (`apply_params`, `create_member_token_reader(context, params)`), so that its reader has the case of its words. It reads no condition itself: what a
parameter means is the business of the language.

## The case of the words

A language that is not sensitive to the case of its words says it in its lexicon: `ident words nocase = ...;` (the keywords of its own rules) or `base csharp words nocase a, b ;`
(`words nocase when case == insensitive`, or `!=`, makes it depend on a parameter: the key must be a `param` of the dialect and the value one of its values, else the language is
not loaded. `lexicon_t::ignore_case(params)` evaluates it; `tokenize` and `reader` take the case that the language has. A language of April with a lexicon of its own is read as a
language of its own in a block, so the parameters that a block says have no place there: `<%x(k: v) ... %>` is an error for it, and only the default value applies.)
(the contextual words): `Begin`, `begin` and `BEGIN` are the same word, and the text of the token is the one that the code has. It is a property of the language that reads
(its reader), not a parameter of the others: the words of the languages of a file are matched by the reader that reads them. (The names of the code, the lookup of
a variable or a member without the case, are not in the lexicon: they are for the nodes that the language that is not sensitive builds.)


## Names of the languages

* The **name and the aliases** of a language (`collections`, `lm`, `lq`) are **not sensitive to the case**: `using language Collections;`, `Imports Language LM` are the same language (`simple_lang_factory_t::get_lang_id`: the exact name first, then the one with the case folded).
  Two languages cannot have names that are the same without the case: the second one is refused (`language name "x" is used twice`). The **full name** (the namespace and the name of the class, `System.ScientificComputing.Scientific`) is sensitive to the case.
* When two languages have the same name, the file chooses the language by its full name and gives it a name of its own: `using language xx = Full.Name;` (cs), `Imports Language xx = Full.Name` (vb). `xx` is the name that the language has in the file
  for the code that it embeds (`<%xx ... %>`); the names that the language had are not names of it in the file any more (`using lang xx = Full.Name;` is the same for the blocks only).
