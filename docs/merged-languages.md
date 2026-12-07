# Files that have more languages

A file can have the syntax of more than one language, without a block `<%x ... %>`: the patterns (`text.src`) of the languages are merged into the patterns of the file, and the analyzer reads the code with all of them.

## `using language`

```
import System;

using System;
using language c;          // one language in a statement, no commas

class Program { ... int* p = &x; ... }
```

- The statements are at the head of the file, with the `import` and `using` ones (the comments are skipped), and they are not part of the code that cs reads (they are made blank: the places of the rest do not change).
- A file `.ap` is a file of cs that has the languages that it says, a file `.cs` can say them too. `using language csharp;` is cs, it is always the first language.
- The order of the statements is the priority of the languages: when two of them match the same code, the first wins. The languages that are not said do not take part.
- `<%x ... %>` and ``` ``x ``` stay as they are: they say the language of their code, which is not merged with the one around it.

## The project

```
<project>
    <name>app</name>
    <languages>
        <language>c</language>
    </languages>
    <files> ... </files>
</project>
```

The languages of the project are the languages of each of its files of cs (`.cs`, `.ap`); the file adds its own after them.

## Which languages can be merged

A language is merged when its service says how (`create_merged_service`, `merge_analyze_pattern` of `lang_service_base_t`). Now:

| language | merged |
|---|---|
| `c` | yes: `*p`, `&x`, `p->x`, `int*`, `sizeof`, `stackalloc` in the code of cs |
| `lq`, `lm` | no (their code is in a block: `<%lq ... %>`) |
| the languages that are written in April | not yet (they translate their code to text, the node API is the next step) |

A language that cannot be merged is an error: `language "name" cannot be one of the languages of a file` (every language that is built in can be one since step 7b: `lq` and `lm` too).

## How it is made

- `global_context_t::merged_lang_id_of(members)` makes a language for the list of ids (the first is cs); its service is the services of the members, one over the other (each member makes its service over the one before it), and its patterns are those of cs, with each member's `merge_analyze_pattern`.
- The values of the tokens and of the branches of a language are in its own range (the id of the language), so the nodes of a member do not need the language of the file: `lang_branch_range_t::owner_of(value)`.
- `%language` / `$+` / the public rules of the common patterns (`modules/compile/common.src`) are the mechanism for the languages that are written with patterns only.

Tests: `test/unittest/test_merged_languages.py`, `test/unittest/merged`.
