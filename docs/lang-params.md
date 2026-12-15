# Parameters of a language: `using language x(key: value);`

A file gives parameters to a language that it says: `using language lq(case: insensitive, block: word);`. The keys and the values are words (or a text in quotes);
`()` and the parameters are optional.

* **The language declares them** (`lang_service_base_t::declare_params`): the key, the values it can have, and its default. A key or a value that the language
  does not declare is an error of the file (`language "x" has no parameter "k"`). The parameters are part of the identity of the language of the file: two files
  that give different parameters have different merged languages (and patterns).
* **The default of a key** can come from a language of the file (`publish_default_params`, called in the order of `using language`; a key that is set stays):
  the language that reads a style gives it to the ones that have the key and were not told. The final value of a key is: what the file says, else the
  published default (when the language has that value), else the default of the language. A language knows the keys, not the languages that give them.
* **The text of the pattern is made by the language** (`merge_analyze_pattern_with_params(context, pattern, params)`): the merging takes what it adds as the final
  text and does not read it. `expand_pattern_text(text, params, result, error)` (modules/compile/pattern_text.cpp) is a helper that a language can use or not:
  `${key}` is the value, and the lines `%if key == value`, `%if key != value`, `%else`, `%end` keep one branch (the lines of the others are blank, so the lines of
  the errors are the lines of the text).
* **A language of April** (a class that derives from `Language`) overrides `GetParams()` (a line for each key: `key=value1|value2`, the first value is the default)
  and `GetPatternFor(values)` (the final text for a combination; null: `GetPattern()`); `GetPattern()` has the alternatives of all the combinations (the names of
  its rules and branches are those of all of them). The compiler asks the pattern of a combination once, when a file uses it. A **dialect** says it in the file:
  `param word = negate | invert;` and `when word == invert: ... ;` before an alternative (docs/dialect.md, `april lang document dialect`): the pattern of each
  combination is made and checked when the dialect is built.
* A block (`<%x ... %>`) has no parameters of its own: the language of the block has its defaults.
* The project's list of languages has no parameters yet.

The parameters are not used for anything but the final text of the patterns (the merging of `compile.cpp`).
