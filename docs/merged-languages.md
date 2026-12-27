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
- C# is a language like the others (`using language csharp;`), nothing has it without saying so, except a file `.cs`: its extension says that it is C# (see the order below). A file `.ap` has no language by default.
- The order is the priority of the languages: when two of them match the same code, the first wins. The languages that are not said do not take part.

### The order of the languages of a file

1. `april` itself, always the first (its rules are those of the language of the file).
2. The languages of the project (`<languages>`) that the file does not say, in the order of the project.
3. The languages that the file says (`using language`), in the order of the file. A language that the file says and the project has too is the one of the file: it counts as not in the project, so a file can put a language of the project where it wants.
4. `csharp`, last, only when the file is `.cs` and does not say it. If the file says `using language csharp;` it is where it is said.

Packages of languages are expanded before the order is made. A file `.ap` that has no language at all (neither the project's nor its own) is an error that tells to add `using language csharp;`.
- `<%x ... %>` and ``` ``x ``` say the language of their code, which is the first of the languages of the block: **the language of the block, then the languages of the code that has the block** (2026-12-13; before, the block was read with the language alone, over a copy of the grammar of cs). `<%lq ... %>` in a file that has cs and c is read with `lq, cs, c`; a block in a block has the languages of the outer one after its own. The root of the block is the root of its language (the segment of the language has it), the public rules are those of the languages that come after it (a block of lq in a file that has no language that gives `$expression` is an error that tells so). A language that is a translator (the languages that are written in April) keeps being read alone. The service of the language of the block is the top one, so that its keywords are seen over the tokens of the others. Code: `global_context_t::block_lang_id_of`, `lang_service_base_t::merge_block_analyze_pattern`.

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

## Where C# lives (phase 6, step 1: 2026-12-08)

C# is a language like the others: its module `lang_cs` is a shared library of its own, `april_lang_cs`, and the compiler (`april_compiler`: `core`, `compile`, `lang_april`) does not link it. The library has the grammar (`modules/lang_cs/text.src`), the service, the ast nodes and the builders of C# (since 2026-12-13 they are back in the package: the move into the compiler was a step, see "The C family was in the compiler" below). What the compiler keeps is the common vocabulary that every language is built over: the reader and the tokens (`common_token.h`), the properties of the tokens (`common_token_property.h`), the nodes of the contracts (`common_ast.h`, `common_ast_maker.h`) and the service of that vocabulary (`common_service.h`). The compiler has no reference to a symbol of `lang_cs`; it asks the package of cs for the service that the languages of April are made over (`set_base_service_creator`). The check: `april_compiler` links without `april_lang_cs`.

| library | modules | links |
|---|---|---|
| `april_base` | global common algorithm arch os lib mm | |
| `april_compiler` | core compile lang_april | `april_base` |
| `april_lang_cs` | lang_cs (a package: `languages/`; only the name of the language) | `april_compiler` |
| `april_lang_apl` | lang_apl lang_dialect (a package: `languages/`; the engine of the languages that are written in April) | `april_compiler` |
| `april_lang_c`, `april_lang_lq`, `april_lang_lm` ... | lang_c, lang_lq, lang_lm ... (the language packages) | `april_compiler` |
| `april_runtime`, `april_exec`, `april_native` | as before | `april_compiler` |

The languages of code are made over the service of the common vocabulary of the compiler (`common_lang_service_t`, `include/modules/common_service.h`), and in a file over the services of the languages before them, the one of cs the lowest. The public interface of the C family that the languages take is `include/modules/lang_cfamily/` (it was `include/modules/lang_cs/` until 2026-12-13): `ast.h`, `ast_builder.h`, `cfamily_analyze_tree.h`, `services.h`. The node maker (`common_ast_maker.h`), the nodes of the common contracts (`common_ast.h`), the properties of the tokens (`common_token_property.h`) and the reader of the tokens (`common_token.h`) are in the compiler (steps 2-5 of `docs/language-independence.md`).

## Language packages (phase 6, step 2: 2026-12-08)

`lq`, `lm` and `c` are libraries of their own, `april_lang_lq`, `april_lang_lm`, `april_lang_c`: a language package (`include/modules/lang_package.h`). The `april` program does not link them: when it starts it loads them, in this order (the ids of the languages follow it): `cs`, `apl`, `c`, `lq`, `lm` (`modules/april/lang_packages.cpp`, `april_compiler_t`). A package exports one function, `april_language_package_<name>`, made with `X_LANG_PACKAGE(<name>)`, that registers its languages and their names in the factory:

```cpp
X_LANG_PACKAGE(lq)
{
    auto id = factory->register_lang_t<lang_lq::lq_lang_t>();
    factory->add_lang_alias(id, _T("linq"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Linq"));
}
```

- The library is looked for in the subdirectory `languages` of the directory of the program (`languages/april_lang_<name>.dll`, `languages/libapril_lang_<name>.so`), then in `../lib/languages`. A default package that is not there is skipped: its language is then unknown (`<%lq ... %>` is an error as a language that does not exist).
- `APRIL_LANG_PACKAGES=c,lq` (names separated by `,` or `;`) is the list that is loaded instead of the default one; a package of it that cannot be loaded is told on the standard error.
- `april_lang_cs` and `april_lang_apl` are packages too (2026-12-12), the first two, and the program does not link them: `cs` (C#) and `apl` (the engine of the languages that are written in April, `dialect` with them) are loaded before the others, always (`mandatory_language_packages`), and the program does not start without them. The engine of `apl` is given to the factory as an extension (`simple_lang_factory_t::set_extension` / `get_extension`, the interface `lang_apl::apl_engine_t` of `include/modules/lang_apl_api.h`): the program adds languages and scans patterns through it. The library of `cs` is loaded first by its path, so the others find it by its name. `APRIL_LANG_PACKAGES` does not name them. The languages ids follow the order of the loading: cs, apl, then the list.
- The build with no shared libraries (`APRIL_SHARED_MODULES=OFF`) links the packages and calls their functions (`APRIL_STATIC_LANGUAGES`).

The packages do not link `april_lang_cs` (2026-12-12): each of them links `april_compiler` only, and the base of the C family is there (since 2026-12-13, see "The C family is in the compiler" below): a language of code asks `lang_base_t::new_common_service()` (the service of the common vocabulary, `common_lang_service_t`; only the languages of April still ask `new_cfamily_service(args)`), and says what a mark that it adds to `$accessor` means with `lang_service_base_t::expand_accessor` (c reads `->` so). The embedded patterns of step 1 (`get_embedded_analyze_pattern`, `get_embedded_extension_pattern`) and the hook `cfamily_token_hook_t` are gone. No package has to be loaded before another for that: cs is still the first one (`mandatory_language_packages`), because it is the language that a file has by default.

## The C family was in the compiler (2026-12-13, until step 7 of `docs/language-independence.md`)

History: on 2026-12-13 (option B) the grammar, the service and the nodes of C# were moved from `lang_cs` into the compiler as `lang_cfamily`, so that the other languages could use them, and the steps 1-6 of `docs/language-independence.md` moved to `compile` the vocabulary that the languages really use (the reader, the tokens, their properties, the node classes and the node maker, the service of the vocabulary, the semantic of `$accessor`). Step 7 moved what was left of C# back: the grammar `modules/lang_cs/text.src` (the rules are `$cs_*`), the service `cs_lang_service_t`, the nodes and the builders (`base_branch_type_t` ...), the expressions that cs adds (`base_condition_expression_t`) and `cs_lang_t`; headers `include/modules/lang_cs/`, namespace `lang_cs`. The text below is the record of the option B.

- The indirection `compile::cfamily_base_t` (the package of cs gave the base to the compiler) is gone: a language calls the functions of `lang_cfamily` that the compiler links (`create_cfamily_service` is declared in `compile.h` for `lang_base_t::new_cfamily_service`, so that `compile` does not include the family).
- The name of the grammar segment of C# is still `csharp` (`%language csharp`): it is the name of the language, not of the module.
- Left: `$cs_*` stay as the names of the rules (a rename is a change of the patterns of every language and of the docs).

## Packages of languages and the usings of a project (2026-12-09)

A **package of languages** is a name that stands for the languages of its members: `using language modern;` is `using language` of each of them. It is not a keyword or a syntax of its own: `using language` takes a language or a package, and the names of the languages (with their aliases) and of the packages are one set of names (a package that has the name of a language is an error, as two languages that have one name).

- The members are the **full names** of languages (`System.Compiler.Languages.Linq`), or names of other packages. A short name or an alias is an error (`is not a full name`): the package of one library cannot take the language of another that has the same short name. A package that has other packages is expanded in place, the first of the repeated languages stays (the order of the members is the order of the priority of the languages, as the order of `using language` is), and a package that includes itself is an error that tells the chain (`a -> b -> a`).
- A package is made in C++ (`simple_lang_factory_t::add_lang_package`, `lang_factory_t::get_lang_package`; `global_context_t::expand_lang_names` does the expansion for `using language` of a file and for `<languages>` of a project), or in a project:

```xml
<project>
    <packages>
        <package>
            <name>everything</name>
            <package>pointers</package>
            <language>System.Compiler.Languages.Linq</language>
        </package>
    </packages>
    <languages><language>everything</language></languages>   <!-- the default languages of the files: names of languages or of packages -->
    <usings><using>System</using></usings>                    <!-- the namespaces that all the files use (what `global using` is in C#) -->
    ...
</project>
```

- `<usings>`: each file of the project has the `using` of the namespaces (they are added to its document, `document_ast_node_t::on_walk`; `code_file_t::get_default_usings`). Positions of the code are not changed (nothing is added to its text).
- Tests: `test_merged_languages.py` (`merged/package`, `merged/package_errors`).

## cs is a language of the file (2026-12-09)

The grammar of cs is a language of a file as the others are: a segment `%language csharp` of the patterns, in the place that `using language csharp;` has in the list.

- A file that says no language (no `using language`, no `<languages>` in its project) is cs, as ever (the text of its patterns has no segments).
- A file that says languages has them, and none else, in the order that they are said (those of the project first, then those of the file; a name that is repeated stays at its first place). cs is one of them only when it is said: `csharp`, `cs` and `System.Compiler.Languages.CSharp` are the same name (the members of a package of languages can only be full names).
- What cs gives to all the languages is not a language: the lexer, the expressions and the builders are the lowest service of the file, they are there when `csharp` is not said. Its grammar is not: `$type_name`, `$expression`... have no alternative then, and a syntax error of such a file tells it (`using language csharp;` adds it).
- The order of the languages is the order of the rules when two of them read the same code (AP0008, the weights `!` work inside one language), cs is one of them: `using language csharp; using language records;` is what the files had before this change.
- The second reading of a file that has languages that translate (records) has cs in it (the text that they made is C#), at the place it had, or the first one.
- The language c is a language that adds to the public rules, as the others (see below); it does not change a rule of cs.

## Public rules, and how to tell them (2026-12-09)

- The public rules are in `modules/compile/common.src`, and `april lang rules` lists them with what they are. A language names them (`$expression`) and adds its alternatives to them (`$+type_name: ... ;`).
- A name that has no prefix is a public rule. The rules that a language has of its own have its prefix and are private to it: `base_` (the rules that build the nodes of the common contract, those of cs and the ones that vb builds as cs: `$base_param`, `$base_impl_single_expression`), `lq_`, `lm_`, `pat_`, `rec_`, `c_`. (The names of the branches that the builders know, `_expression`, keep their names: the pattern says `base_impl_expression`, and the service of cs maps it back, `__branch_name_of_rule`.) A language that names a rule `base_x` gets the error "the rules that begin with base_ build the nodes of the common contract and are private to it".
- The contract of a public rule is the node that it makes: `$parameter` is a `param`, `$generic_parameters` a `generic_params`, `$generic_constraint_list` a `generic_constraints`, `$attribute_list` an `attributes`, `$modifiers` a `decorate`. A rule that has no builder of its own (`$accessor`, `$chain_suffix`) is not a node: its tokens are the tokens of the rule that has it (the simple expression), so the builder of that rule reads them.
- The hooks that c needs are `$accessor` (`.` `?.` in cs, `->` in c: the links of a chain), `$chain_suffix` (nothing in cs, `++` and `--` in c: `*p++` is `*(p++)`) and `$type_name` (the pointer type `Int32*`).
- The place of a public rule decides its left cycles (see `__left_cycle_t`). It is where cs adds its first alternatives (the segment csharp), whatever the order of the languages is: the alternatives that a language adds before cs are kept and read there, before those of cs (`__deferred` of the tree builder). Without it a language that adds to `$type_name` before cs would move the rule before the array type of cs, and the tree would not end.

## april is the first language of every file (2026-12-09)

Every file has a language that it does not say: **april** (`modules/lang_april`). Its rules are the first segment of the patterns (`%language april`), before the
languages of `using language`, so the rank of the nodes of the languages of the file is one more than it was. It is not a member (`using language april;` is not
needed, and it is not a name that the file can say), and it cannot be taken away: a file that has no grammar of cs still has its imports and its usings.

- april reads the structure of a file: `import a.b;`, `from x import y;`, and the usings (`using System;`, `using static System.Math;`, `using Text = System.Text;`,
  `using lang x = ...;`, and **`using language x;`**). The rules are `$+import`, `$+using_directive`, `$+declaration` (the usings of a file) and `$+mname` (a dotted name,
  a public rule: cs uses it for `namespace`), and the private rule `$base_using`.
- The body of a namespace has the public rule `$using_directive*` where it had `$base_using*`; cs has only the `using (...) { }` statement.
- `using language x;` is code: the loader still reads these lines before the grammar (it needs the languages to make the patterns; it reads `import`, `from` and `using`
  statements at the head), but it does not make them blank any more: the grammar reads their tokens (`using name mname ;`, `language` is a name, not a keyword) and the node
  is a `using` that does nothing (`is_language`). Another word in its place is an error at the word (`unexpected using namespace "languages"`).
- The flat patterns (a file that is cs alone, the languages that are embedded in a block) have the rules of april without a segment: they are rank 0 as the rules of cs.
- **The code is in `modules/lang_april`** (`include/modules/lang_april.h`): `text.src` (the patterns), `april_pattern.cpp`, `april_ast.cpp` (the builders of the nodes
  `mname`, `import` and `using`, over the common branch values of the compiler). The code is in `april_compiler` (since 2026-12-13): april has no service of its
  own, the service of the C family (`cs_lang_service_t`), that is the lowest one of every file, gives its patterns (`merge_head_pattern`, a virtual that the services over it pass down) and builds its
  nodes (`build_ast`: `is_april_branch`).
- `namespace` and `[assembly: ...]` are rules of cs.

## c in a file

`using language c; using language csharp;` is C in the code of C#: `Point* p;` is the definition of a pointer (the pointer type has a weight), `*p++` is `*(p++)`, `p->x`, `sizeof`, `stackalloc`. Where cs and c read the same code differently the language that is first in the file decides, as it does for the other languages; c is not one of the languages that change a rule of cs.

## Token ranges and the order of the languages (cs and vb in one file)

- **Each language reads its own tokens.** Every language has a range of token values (1024 values: the first 256 are the common vocabulary — names, constants, punctuation — as that language reads it, the rest are its own words). A token that a language read cannot be taken by the rules of another one: `name` of lq and `name` of vb are two values. Where two languages read the same characters the token has the values of both (`possible_values`), and the grammar takes the one that fits. The builders see the common kinds only (`lang_token_range_t::kind_of`).
- **What the languages share** is structure: the end of a line (`line_end`, read by the language that has lines) and the forms of the literals have the value of each language of the file.
- **No word has a priority.** `using language vb;` in a cs file: `Integer a = 10;` and `Int32 x = 3;` both read when vb is before cs (the type of vb is a rule of `$type_name`). When cs is first, `Integer` is a name of cs and the file says `type "Integer" is not defined`: the language that is first in the file reads what both can read. Tests: `test_merged_languages.py` (`cs_vb_vb_first.cs`, `cs_vb_cs_first.cs`).
- **A language tells where its token is not the one the others expect.** `lang_service_base_t::get_ambiguous_token_note(chosen, other)`: the language of the value that the grammar took says a warning about the other values of the same characters. vb says it for its `=` (a comparison) where another language reads an assignment: `x = 3;` in a cs file that has `using language vb;` reads as a comparison, and the warning is at the `=`. A language that wants to warn about its own tokens declares it the same way; the analyzer asks no language by name.
