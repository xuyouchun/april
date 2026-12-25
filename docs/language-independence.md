# Who uses the C family, and what (inventory, 2026-12-13)

Generated from the sources by a script: for each language that is built over the C family (`lang_cfamily`), what its C++ takes from it. It is the list that decides the vocabulary of the compiler that the languages share (see "Plan" below).


## Progress

- **Step 1 done (2026-12-13): the embedded mode is a merge.** `global_context_t::block_lang_id_of(block_lang, host_lang)` makes the language of a block (`block(lq+cs)`, a merged language that is registered like the ones of the files) from the language of the block and the members of the language of the code that has it. A language says that it has the form of a block with `merge_block_analyze_pattern` (its segment keeps the root); the nine languages that had `get_analyze_pattern` have it (c, lq, lm, patterns, collections, ranges, records, extensions, dynamic), and `get_embedded_analyze_pattern`, `get_embedded_extension_pattern` and the `get_xxx_analyze_pattern` of those languages are gone. The service of the language of the block is the top one of the chain (`__merged_lang_t` makes them in reverse order for a block). Regression: 894 + 337 passed.
- **Step 2 done (2026-12-13): the common reader is in `compile`.** The token values and the reader (the enumerator, the probe, the options, the forms and the tags of the strings, the classes of the characters) were `lang_cfamily` and are `compile` now: `common_token_value_t`, `common_token_reader_t`, `common_token_enumerator_t`, `common_token_probe_t`, `common_reader_options_t`, `common_forms_t`, `common_tag_t` (`include/modules/common_token.h`, `modules/compile/common_token_*.cpp`). The values did not change (the enum is the one of the grammar of C#, keywords included). What is left of step 2: the keywords that records, patterns, lm and extensions name in C++ (21 values) go away with the node contracts of step 3 (`decorate`, `$modifiers`), and the token properties (the operator table) stay in the service of C# until step 5.
- **Step 3 done (2026-12-13): the branches and the node classes of the common contracts are in `compile`.** The branch values `impl_single_expression`, `impl_fields`, `impl_members` and `new_assign` went from `cfamily_branch_type_t` to `xbranch_value_t` (and to the `X_BRANCH_ENUM` macro of `compile/__ast.h`), so a language names them as `xbranch_value_t::X` / `common_branch_value_t::X`. The classes moved to `include/modules/common_ast.h` and `modules/compile/common_ast.cpp`: `impl_single_expression_ast_node_t`, `impl_function_name_expression_ast_node_t`, `new_assign_ast_node_t`, `impl_fake_method_ast_node_t`, `impl_fields_ast_node_t` (and the alias `_fields_item_ast_node_t`), and the pattern nodes `common_single_node_t`, `common_members_node_t`, `common_pattern_expression_t` (were `cfamily_*`; `lang_cfamily/pattern.h` is gone). The nodes of an expression of C# that only the provider makes stay in `lang_cfamily`. Tested: 869 passed, 1 skipped (class, merged languages, language, patterns, errors, diagnostics, docs, dialect, lexer, lexicon, basic, cli, tree, embed, members, attributes, lq, lm, collection).
- **Step 4 done (2026-12-13): the node maker is in `compile`.** `cfamily_node_maker_t` (14 methods: `to_name`, `name_of`, `new_node`, `at`, `token`, `expression`, `name_expression`, `member_expression`, `lambda`, `block_lambda`, `block_of`, `typed_lambda`, `static_call`, `call`, `member`) is `compile::common_node_maker_t` in `include/modules/common_ast_maker.h` (header only; it is built on the nodes of the compiler and on `common_ast.h`, and takes no header of `lang_cfamily`). `lang_cfamily/ast_maker.h` is gone. The nine languages that used it (lq, lm, patterns, collections, records, ranges, extensions, dynamic) include `<modules/common_ast_maker.h>` and name no `lang_cfamily` symbol for it. Tested: 97 (collection, extension, embed, lm, lq, merged, pattern_extend) + 327 passed (member_ranges, language_context, tuple, basic, class, members, language).
- **Step 5 done (2026-12-13): the properties of the common vocabulary and the service of it are in `compile`.** The table of the tokens (what is an operator, its priority, arity, direction, the pairs of the brackets, what is invisible) and the operators that the system ones lack (`?`, `:`, `,`) were the service of C# and are `compile` now: `include/modules/common_token_property.h` + `modules/compile/common_token_property.cpp` (`common_token_property_t`, `get_common_token_property`, `get_common_operator_property`, `get_common_token_string`, `common_is_operator`), `common_operator_t` (`common_token/__common_operator_type.h`, `common_operator_type.cpp`); `lang_cfamily/utils.h` is gone. New `compile::common_lang_service_t` (`include/modules/common_service.h`, `modules/compile/common_service.cpp`): the reader of the tokens, the properties, the default build of the expressions, the public rules of `common.src`, the names of the common branches. `lang_base_t::new_common_service()` makes it. The ten languages of code (c, lq, lm, patterns, collections, ranges, records, extensions, dynamic, literals) are made over it and no longer over the service of C# (`new_cfamily_service` is not called by them); `cfamily_lang_service_t` is a `common_lang_service_t` and has only what is of C# (the rules, the nodes, `build_expression` of `this/base/is/?/,`, `detect_missing_element`). Found by tracing the calls to the wrapped service: the languages of code never used it (a file, a block and a lone language are merged languages, with the service of cs as the lowest of the chain); only the languages of April (`apl`: dialect, calc, words, science) did, they keep `new_cfamily_service` until step 7 (their grammar is parsed over the rules of cs). Tested: 281 + 712 passed, 2 skipped (lq, lm, collection, extension, embed, merged, patterns, ranges, context, lang cli/tree/docs, dialect, lexer, lexicon, errors, diagnostics, members, attributes, tuple, scientific, cli, language, class, basic).
- **Step 6 done (2026-12-13): the `->` of c is the semantic of the public rule `$accessor`.** The grammar was already the rule (`$+accessor: -> ;` in `lang_c/text.src`); what is new is the semantic. `lang_service_base_t::expand_accessor(context, token, sink)` (default false; `lang_service_extension_t` passes it down the chain) says what a mark that a language added to the links of a chain means in the simple expression, by the tokens that it puts in a `compile::common_expression_sink_t`. The builder of the simple expression (`impl_single_expression`, still in `lang_cfamily` until step 7) asks the top service of the language of the code (`ast_context_t::lang`) about each token that is not one of the common ones (the owner of the value is not 0). c answers for its `->` (`p->x` is `p.Value.x`) in `c_lang_service_t::expand_accessor`. Gone: `cfamily_token_hook_t`, `cfamily_expression_sink_t`, `build_hooked_single_expression` and the builder that wrapped the one of cs, `build_c_single_expression`, the interception of `impl_single_expression` in `c_lang_service_t::build_ast`: no language code is in the builder of the family any more, and another language that adds a mark to `$accessor` needs only its own `expand_accessor`. Tested: 2 (`basic/lang_c.cs`) + 152 + 349 passed, 1 skipped (merged, embed, lq, lm, lang cli, collection, extension, patterns, context, ranges, errors, diagnostics, dialect).
- **Step 7 done (2026-12-13): cs is a package of its own again.** The grammar (`modules/lang_cs/text.src`), the service (`cs_lang_service_t`), the ast nodes and builders (`cs_branch_type_t`, `ast.h`, `ast_builder.h`, `cs_analyze_tree.h`), the expressions of cs (`cs_condition_expression_t`) and the language `cs_lang_t` (the merge of `cfamily_lang_t` and the old `cs_lang_t`) are in `modules/lang_cs/` and `include/modules/lang_cs/` (namespace `lang_cs`, the names `cfamily_*` are `cs_*` again); the module `lang_cfamily` and its headers are gone, and `april_compiler` is `core compile lang_april`. `lang_cs.h` has the log codes of cs. The languages of code have no include of cs any more (they take `common_token.h`, `common_token_property.h`, `common_ast.h`, `common_service.h`). The only thing that the compiler asks of the package of cs is the service that the languages of April (apl) wrap: `compile::set_base_service_creator(&lang_cs::create_cs_service)` is called by the package when it is loaded (first), and `lang_base_t::new_base_service(args)` (was `new_cfamily_service`) uses it. The names `cs` and `csharp` that the compiler still has in a few places (`lang_id_of("cs")` as the lowest language of a file, the segment `csharp`) are the name of the default language of the files, not a symbol of the package. Tested after `april cache clean`: 993 passed, 2 skipped (lq, lm, collection, extension, embed, merged, patterns, ranges, context, lang cli/tree/docs, dialect, lexer, lexicon, errors, diagnostics, members, attributes, tuple, scientific, cli, language, class, basic).

## What it says

Every language that is built over the family uses the family in the same seven ways. The grammar is not one of them (the patterns of the languages name only the public rules of `common.src`, no `$cs_*`): the dependency is all in the C++.

| # | What the languages take | Who | How much |
|---|---|---|---|
| 1 | **The reader**: `cfamily_token_reader_t` (+ options, forms, tags, the enumerator) | c, lq, lm, records, extensions, dynamic, literals | the reader is already neutral (it "knows nothing of C#": it makes token values) |
| 2 | **Token values**: `name`, punctuation, operators, keywords `k_*` | 9 languages; `name` by all; 50 values in all, 21 of them keywords (15 by records) | the values are the enum of the grammar of C# |
| 3 | **Branch values**: the kinds of nodes | 21 values: c, lq, lm, apl, records, extensions, patterns | 2 are public rules (`type_name`, `statement`); 13 are the kinds of members (records, extensions); 6 are parts of an expression |
| 4 | **The node maker** `cfamily_node_maker_t` (calls, lambdas, names, members) | lq, lm, patterns, collections, records | 14 methods; most of them used by lq and lm only |
| 5 | **Node classes**: `cfamily_single_node_t` (5 languages), `cfamily_members_node_t` (extensions), `impl_single_expression_ast_node_t`, `impl_function_name_expression_ast_node_t` (c), `impl_fields_ast_node_t`, `impl_fake_method_ast_node_t` (records), `__AstName(new_assign)` (collections), `cfamily_pattern_expression_t` (patterns) | | the classes of the nodes of the grammar of C# |
| 6 | **The service**: every language wraps one (`new_cfamily_service` + `lang_service_extension_t`) | all 11 | the tokens, the operators, the build of expressions, the ast of the nodes that C# has |
| 7 | **The patterns**: `get_embedded_analyze_pattern` (8 languages), `get_embedded_extension_pattern` (c) | all but literals, apl | the embedded mode: the grammar of C# under the language |

Other modules: `compile/lang_service.cpp` only (`new_cfamily_service` calls `create_cfamily_service`).

## What is neutral already, and what is not

- **Neutral, in the compiler already**: the public rules and the node contracts of `common.src`; `common_branch_value_t` (`import`, `using_`, `mname`); the reader (`cfamily_token_reader_t`: it reads, it does not know the grammar); the merging of the patterns by segments (`%language`, `$+`).
- **Not neutral**: the token values (the enum of the grammar of C#), the branch values and the classes of the nodes (`ast.h`, `ast_builder.h`: the nodes that make the semantic tree of C#), the node maker (built on the classes), the service (a service of C#: the tokens and the operators of C#).

## Decided (2026-12-13, user)

- The languages are independent: a language does not name another one. It names the public rules (`$expression`) and the vocabulary of the compiler; someone has to give alternatives to the public rules (cs does), and a file that does not have such a language has an error that names the rule.
- **The embedded mode** (`<%lq ... %>` in the code of another language): the language that the block names is the one of the highest priority, and the other languages of the environment (the ones of the file, then the ones of the project) are after it. It is the order rule of the files (`docs/merged-languages.md`), for the block. It is not "that language alone over a copy of the grammar of C#" (that is why `get_embedded_analyze_pattern` exists, and why lq lacked the definitions of the public words: the other languages were not there).
- The vocabulary of the compiler is as small as the table above (coarse): it grows when a language needs a word.
- The move of 2026-12-13 (the C family in the compiler) stays as a step: everything works, and the vocabulary goes down to `compile` one step at a time, each step with a regression. The last step moves the grammar, the service and the nodes of C# back into the package of cs.

## Plan

Each step is built, tested and left in the tree.

1. **The embedded mode as a merge.** The block `<%lq ... %>` makes a segment of the patterns of the languages of the file, with the language of the block first. What `get_embedded_analyze_pattern` and `get_embedded_extension_pattern` do goes. (First: find out how the blocks are built now, and what lq lacks.)
2. **Tokens**: the token values that the reader makes (names, punctuation, operators, the keywords of the grammar) become `compile::token_value_t` words of the common vocabulary (`name`, `member_point`, `left_bracket` ... 29 values that the languages use besides the keywords). The keywords that only records uses (`k_class`, `k_public` ...) are not read as token values by C++ of records: the node contract is `decorate` (flags of modifiers), `$modifiers` public rule. The reader moves to `compile` (it is neutral).
3. **Branches and the node classes**: the kinds of members (`field`, `method`, `property`, `event`, `type`, `type_def`, `impl_fields`, `generic_params`, `generic_constraints`, `param`, `attributes`, `decorate`, `arguments`) and the kinds of the parts of an expression (`method_body`, `cvalue`, `type_name_exp`, `name_unit`, `declaration_exp`, `impl_single_expression`) become common branch values (`common_branch_value_t` grows), with their nodes (`cfamily_single_node_t`, `cfamily_members_node_t` ... in `compile`).
4. **The node maker** moves to `compile` as the one factory of the common nodes (14 methods).
5. **The service**: the tokens and the operators of the common vocabulary are the properties of the compiler, not of a service; the languages do not wrap a service of C#, they have only their own (`lang_service_extension_t` over nothing).
6. **c and its `->`**: the hook (`cfamily_token_hook_t`) is the only code of a language in the builder of a simple expression. It becomes the semantic of the public rule `$accessor` (a language that adds an accessor says what it makes).
7. **cs is a package of its own again**: the grammar (`text.src`), the builders and the service of C# go back to `lang_cs`; `lang_cfamily` has the reader only. The compiler has no reference to cs, as the check of `docs/merged-languages.md` says.

## Open

- Step 1 first: how a block `<%x ... %>` is read now (the files `analyze_tree.cpp`, `compile.cpp`), and which of the tests depend on it (`test_lq.py`, `test_lm.py`).
- Whether the node classes of step 3 can be only the common ones, or whether some (the node of an expression of C#) stay with the provider and the compiler asks for them by the contract (`create_node(branch)`).
- Step 2 changes the numbers of the token values: the lexicon, the properties of the tokens and the cache of the compiled files depend on them.

## Inventory

(Generated by a script from the sources; the names of the node maker methods marked `derived` are found by name in the files of the languages that derive from it, so a few may be a call of something else.)

### By language

#### lang_c

- Files: `c_ast.cpp`, `c_service.cpp`, `c_service.h`, `c_tree.cpp`, `lang_c.cpp`
- Headers: `modules/lang_cfamily/ast_builder.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `left_bracket`, `member_point`, `name`, `right_bracket`
- Branch values (`cfamily_branch_type_t::x`): `impl_single_expression`, `statement`, `type_name`
- Node maker (`cfamily_node_maker_t` methods): -
- Node classes and builders: `impl_function_name_expression_ast_node_t`, `impl_single_expression_ast_node_t`
- Reader, lexer: `cfamily_reader_options_t`, `cfamily_token_hook_t`, `cfamily_token_reader_t`
- Service, hooks: `cfamily_expression_sink_t`, `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `build_hooked_single_expression`, `get_embedded_extension_pattern`
- Other types: -

#### lang_lq

- Files: `lang_lq.cpp`, `lq_ast.cpp`, `lq_service.cpp`, `lq_service.h`, `lq_tree.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `name`
- Branch values (`cfamily_branch_type_t::x`): `type_name`
- Node maker (`cfamily_node_maker_t` methods): `call (derived)`, `expression (derived)`, `lambda (derived)`, `member_expression (derived)`, `name_expression (derived)`, `name_of (derived)`, `static_call (derived)`, `to_name (derived)`, `typed_lambda (derived)`
- Node classes and builders: `cfamily_single_node_t`
- Reader, lexer: `cfamily_token_reader_t`
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_lm

- Files: `lang_lm.cpp`, `lm_ast.cpp`, `lm_service.cpp`, `lm_service.h`, `lm_tree.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `k_foreach`, `name`
- Branch values (`cfamily_branch_type_t::x`): `method_body`
- Node maker (`cfamily_node_maker_t` methods): `at (static)`, `block_lambda (derived)`, `block_of (derived)`, `call (derived)`, `expression`, `lambda (derived)`, `member (derived)`, `name_expression (derived)`, `name_of (derived)`, `static_call (derived)`, `to_name (derived)`
- Node classes and builders: `cfamily_single_node_t`
- Reader, lexer: `cfamily_token_reader_t`
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_patterns

- Files: `lang_patterns.cpp`, `pat_ast.cpp`, `pat_service.h`, `pat_tree.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/pattern.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `arrow`, `base_mark`, `comma`, `dot_dot`, `greater`, `greater_equal`, `k_and`, `k_not`, `k_or`, `k_switch`, `k_when`, `left_angle`, `left_brace`, `left_bracket`, `left_square`, `less`, `less_equal`, `member_point`, `minus`, `name`, `question_colon`, `question_mark`, `right_angle`, `right_brace`, `right_bracket`, `right_square`, `sub`
- Branch values (`cfamily_branch_type_t::x`): `cvalue`, `declaration_exp`, `name_unit`, `type_name_exp`
- Node maker (`cfamily_node_maker_t` methods): `expression`, `name_of`, `to_name`, `token`
- Node classes and builders: `cfamily_pattern_expression_t`, `cfamily_single_node_t`
- Reader, lexer: -
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: `cfamily_pattern_expression_t`

#### lang_collections

- Files: `col_ast.cpp`, `col_service.h`, `col_tree.cpp`, `lang_collections.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `base_mark`, `dot_dot`, `left_square`, `name`, `right_square`
- Branch values (`cfamily_branch_type_t::x`): -
- Node maker (`cfamily_node_maker_t` methods): `name_of`
- Node classes and builders: `__AstName`, `cfamily_single_node_t`
- Reader, lexer: -
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_ranges

- Files: `lang_ranges.cpp`, `rng_ast.cpp`, `rng_service.h`, `rng_tree.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `bit_xor`, `dot_dot`
- Branch values (`cfamily_branch_type_t::x`): -
- Node maker (`cfamily_node_maker_t` methods): -
- Node classes and builders: -
- Reader, lexer: -
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_records

- Files: `lang_records.cpp`, `rec_ast.cpp`, `rec_service.cpp`, `rec_service.h`, `rec_tree.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `add`, `assign`, `base_mark`, `equal`, `k_base`, `k_class`, `k_get`, `k_init`, `k_is`, `k_out`, `k_override`, `k_private`, `k_protected`, `k_public`, `k_set`, `k_static`, `k_struct`, `k_this`, `k_virtual`, `left_bracket`, `logic_and`, `logic_not`, `logic_or`, `member_point`, `name`, `question_colon`, `question_mark`
- Branch values (`cfamily_branch_type_t::x`): `impl_fields`, `arguments`, `attributes`, `decorate`, `event`, `field`, `generic_constraints`, `generic_params`, `method`, `param`, `property`, `type`, `type_def`, `type_name`
- Node maker (`cfamily_node_maker_t` methods): `block_of`, `call`, `expression`, `member_expression`
- Node classes and builders: `impl_fake_method_ast_node_t`, `impl_fields_ast_node_t`, `cfamily_single_node_t`
- Reader, lexer: `cfamily_token_reader_t`
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_extensions

- Files: `ext_ast.cpp`, `ext_service.cpp`, `ext_service.h`, `ext_tree.cpp`, `lang_extensions.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `k_static`, `k_this`, `name`
- Branch values (`cfamily_branch_type_t::x`): `impl_fields`, `event`, `field`, `generic_constraints`, `generic_params`, `method`, `param`, `property`, `type`, `type_def`
- Node maker (`cfamily_node_maker_t` methods): -
- Node classes and builders: `cfamily_members_node_t`
- Reader, lexer: `cfamily_token_reader_t`
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_dynamic

- Files: `dyn_ast.cpp`, `dyn_service.cpp`, `dyn_service.h`, `dyn_tree.cpp`, `lang_dynamic.cpp`
- Headers: `modules/lang_cfamily/ast_maker.h`, `modules/lang_cfamily/cfamily_analyze_tree.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `name`
- Branch values (`cfamily_branch_type_t::x`): -
- Node maker (`cfamily_node_maker_t` methods): -
- Node classes and builders: -
- Reader, lexer: `cfamily_token_reader_t`
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: `get_embedded_analyze_pattern`
- Other types: -

#### lang_literals

- Files: `lang_literals.cpp`, `literal_check.cpp`, `literal_check.h`
- Headers: `lang_cfamily.h`
- Token values (`cfamily_token_value_t::x`): -
- Branch values (`cfamily_branch_type_t::x`): -
- Node maker (`cfamily_node_maker_t` methods): -
- Node classes and builders: -
- Reader, lexer: `cfamily_forms_t`, `cfamily_reader_options_t`, `cfamily_tags_t`, `cfamily_token_enumerator_t`, `cfamily_token_reader_t`
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: -
- Other types: -

#### lang_apl

- Files: `apl_lang.cpp`, `apl_service.cpp`, `apl_service.h`
- Headers: `modules/lang_cfamily/ast_builder.h`, `modules/lang_cfamily/services.h`
- Token values (`cfamily_token_value_t::x`): `name`
- Branch values (`cfamily_branch_type_t::x`): `statement`
- Node maker (`cfamily_node_maker_t` methods): -
- Node classes and builders: -
- Reader, lexer: -
- Service, hooks: `lang_service_extension_t (compile)`, `new_cfamily_service`
- Functions: -
- Other types: -

#### lang_dialect

Nothing of the family.

### Other modules that name the family

- `modules/compile`: `lang_service.cpp`

### Token values used, by how many languages

| token | languages |
|---|---|
| `name` | apl, c, collections, dynamic, extensions, lm, lq, patterns, records |
| `base_mark` | collections, patterns, records |
| `dot_dot` | collections, patterns, ranges |
| `left_bracket` | c, patterns, records |
| `member_point` | c, patterns, records |
| `k_static` | extensions, records |
| `k_this` | extensions, records |
| `left_square` | collections, patterns |
| `question_colon` | patterns, records |
| `question_mark` | patterns, records |
| `right_bracket` | c, patterns |
| `right_square` | collections, patterns |
| `add` | records |
| `arrow` | patterns |
| `assign` | records |
| `bit_xor` | ranges |
| `comma` | patterns |
| `equal` | records |
| `greater` | patterns |
| `greater_equal` | patterns |
| `k_and` | patterns |
| `k_base` | records |
| `k_class` | records |
| `k_foreach` | lm |
| `k_get` | records |
| `k_init` | records |
| `k_is` | records |
| `k_not` | patterns |
| `k_or` | patterns |
| `k_out` | records |
| `k_override` | records |
| `k_private` | records |
| `k_protected` | records |
| `k_public` | records |
| `k_set` | records |
| `k_struct` | records |
| `k_switch` | patterns |
| `k_virtual` | records |
| `k_when` | patterns |
| `left_angle` | patterns |
| `left_brace` | patterns |
| `less` | patterns |
| `less_equal` | patterns |
| `logic_and` | records |
| `logic_not` | records |
| `logic_or` | records |
| `minus` | patterns |
| `right_angle` | patterns |
| `right_brace` | patterns |
| `sub` | patterns |

### Branch values used

| branch | public rule of common.src with that name | languages |
|---|---|---|
| `type_name` | yes | c, lq, records |
| `impl_fields` | no | extensions, records |
| `event` | no | extensions, records |
| `field` | no | extensions, records |
| `generic_constraints` | no | extensions, records |
| `generic_params` | no | extensions, records |
| `method` | no | extensions, records |
| `param` | no | extensions, records |
| `property` | no | extensions, records |
| `statement` | yes | apl, c |
| `type` | no | extensions, records |
| `type_def` | no | extensions, records |
| `impl_single_expression` | no | c |
| `arguments` | no | records |
| `attributes` | no | records |
| `cvalue` | no | patterns |
| `declaration_exp` | no | patterns |
| `decorate` | no | records |
| `method_body` | no | lm |
| `name_unit` | no | patterns |
| `type_name_exp` | no | patterns |

### Node maker methods used

| method | languages |
|---|---|
| `expression` | lm, patterns, records |
| `call (derived)` | lm, lq |
| `lambda (derived)` | lm, lq |
| `name_expression (derived)` | lm, lq |
| `name_of` | collections, patterns |
| `name_of (derived)` | lm, lq |
| `static_call (derived)` | lm, lq |
| `to_name (derived)` | lm, lq |
| `at (static)` | lm |
| `block_lambda (derived)` | lm |
| `block_of` | records |
| `block_of (derived)` | lm |
| `call` | records |
| `expression (derived)` | lq |
| `member (derived)` | lm |
| `member_expression` | records |
| `member_expression (derived)` | lq |
| `to_name` | patterns |
| `token` | patterns |
| `typed_lambda (derived)` | lq |
