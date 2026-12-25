# The public rules of `common.src`: what else can be moved there

`modules/compile/common.src` has the rules that the languages share (`$expression`, `$statement`, `$type_name`, `$member`, ...). A public rule has no
alternatives in the file: cs gives its alternatives (`$+member: $base_method | ...`), and every other language adds its own with `$+name: ... ;`. A language
refers only to these rules (see `language-independence.md`).

Today the public rules are the **expression layer** (primary, operand, operators, type names, cast, `is` patterns, constants, accessor), the **units of
a file** (declaration, namespace item, member, using, import, mname), and the **pieces of a declaration** (parameter, generic parameters and constraints,
attributes, modifiers, initializer item). What is missing is the **kinds** of the units: `$member` says "a member of a type", but a language that adds
a form of a method, or a property that is written another way, cannot say "a method" or "a property": it can only add a whole new alternative of `$member`
that makes the node by itself.

## 1. When a rule is made public

A rule of cs is moved to `common.src` when at least one of these is true:

1. **A language wants to extend it**: it adds a form (`await foreach` to the for-each statement, a `record` to the types, `get; set;` shortcuts to a property).
2. **A language refers to it as a part**: it takes a method as it is, or a type, in a rule of its own (`lm` wants a `$body`, `extensions` a `$method`
   to which it adds `this`).
3. **Its node is a contract**: the node that the rule makes is read by a declaration, a translator, the lowering (`method`, `property`, `event`, `type`...),
   so that more than one language can make it.

A rule that is only the syntax of one detail of C# stays private (`base_impl_operator`, the list of the names of the operators; `base_cvalue`).

## 2. How a rule is moved (the mechanism is cheap)

For a rule `$base_x` that is public as `$x`:

1. `common.src`: `$x: ;` with the comment (what it is, the node that it makes: the contract).
2. `lang_cs/text.src`: `$+x: $base_x ;` (the rule keeps its name and its builder: no change of the builder, no change of the nodes).
3. Where cs (and the other languages) *use* the rule inside another rule, `$base_x` is replaced by `$x`, so that the alternatives of the other languages are seen
   there too (`$base_type` inside `$member`: `$type`).

The node of the rule does not change: it is the one that cs makes today. A language that adds an alternative makes the same node (`common_node_maker_t`,
`common_ast.h`: since step 3 of the plan of the independence the node classes are in `compile`).

What it costs: one more rule in the analysis tree for each public rule (an alternative that has one branch). It was measured that the tree is 0.3% of the
time of a compile, the matching is 25% of it; one level more is not seen, but each step is measured by `bench`.

## 3. The inventory

Names: no prefix, the words of the node (`$if_statement`, not `$if_st`). The node column is the node that cs makes today.

### Tier 1: the units of a type (the request: type, method, property, event, field)

| New rule | cs rule today | Node | Why |
|---|---|---|---|
| `$type` | `base_type` (class, struct, interface, enum) | `type` | records, a language of classes; `$member` has `$base_type` inside |
| `$method` | `base_method` (the operators and the conversions too) | `method` | extensions (`this`), a language of functions |
| `$field` | `base_impl_fields` (`$member` refers to `$field` that is not defined: a mistake of the file, to fix) | `fields` | |
| `$property` | `base_property` | `property` | |
| `$event` | `base_event` | `event` | |
| `$property_accessor` | `base_impl_fake_method` (get, set, init, add, remove, raise) | `fake_method` | a language adds an accessor form (`lazy`) |
| `$enum_field` | `base_impl_enum_fields` (its item) | `enum_field` | |
| `$type_def` | `base_type_def` | `type_def` | |
| `$namespace` | `base_namespace` | `namespace_` | |
| `$method_name` | the `name \| operator ...` of `base_method` | | the name of a method that is an operator or a conversion: a language adds its own operators |

### Tier 2: the statements

The alternatives of `$statement` are named, so that a language replaces or extends one (the `await foreach`, a `repeat ... until`).

| New rule | cs rule today | Node |
|---|---|---|
| `$if_statement`, `$while_statement`, `$do_while_statement`, `$for_statement` | `base_if_st`, ... | `if_st`, ... |
| `$for_each_statement` | `base_for_each_st` | `for_each_st` |
| `$using_statement` and `$lock_statement` (the two are one rule today: split) | `base_using_st` | `using_st`, `lock_st` |
| `$switch_statement`, `$case`, `$try_statement`, `$catch_clause` | `base_switch_st`, `base_case`, `base_try_st`, `base_catch` | |
| `$variable_statement` | `base_defination_st` | `defination_st` |
| `$local_function` | `base_local_function_st` | |
| `$return_statement`, `$yield_statement`, `$throw_statement`, `$break_statement`, `$continue_statement`, `$goto_statement`, `$label_statement` | | |
| `$expression_statement`, `$statement_group` (a block of statements, `checked { }` too) | | |

`$block` (exists) is `$statement_group`'s inside; it stays.

### Tier 3: the forms of an expression

| New rule | cs rule today | Why |
|---|---|---|
| `$lambda` | `base_lambda` | `async x => ...`, a language of its own lambdas |
| `$new_expression`, `$new_array`, `$array_initializer` | `base_new`, `base_new_array`, `base_array_initializer` | collections (`new [] { }`), literals |
| `$call`, `$index` | `base_function`, `base_index` | a language adds a call form (`f!(x)`, `a?[i]`) |
| `$throw_expression`, `$typeof_expression`, `$default_expression`, `$with_expression`, `$checked_expression` | | `with` is a form that other languages (records) extend |
| `$await_expression` | `base_await_exp` -> the language `async` (see `docs/async.md`) | the first one that leaves cs |
| `$tuple_type` | `base_tuple_args` | records, deconstruction |

### Tier 4: the parts

`$general_type_name` (`List<T>`, `System.Int32`), `$array_type_name`, `$generic_arguments` (`<int, long>`), `$generic_argument`, `$argument` (an item of
`$argument_list`), `$expression_list` (`a, b`), `$parameter_list` (`$parameter` separated by commas), `$attribute` (an attribute group `[A, B(1)]`).
They are public because a language that adds a type form or a call form needs them as parts: they are moved when a language asks (not before).

### What stays private

`base_cvalue` (the constants are `$constant`), `base_impl_operator` (the list of the tokens of the operators of a method), `base_decorate` (it is `$modifiers`), the
`cs_*_args` that are private to a rule, the deconstruction statements (`base_deconstruct_*`: the forms of C# for a tuple; `$variable_statement` is the
general one), and the groups `__item`, `__assign`.

## 4. The order of the work

| Step | What | Test |
|---|---|---|
| A | The language `async`: `$await_expression`, the contextual keyword (below) | `await_sync.cs`, the tests of the tasks, the core library |
| B | Tier 1 (the units of a type): the rules and the references inside `$base_type` and `$member`; fix the `$field` that is not defined | the whole suite (the nodes do not change) |
| C | Tier 2 (the statements) | the whole suite |
| D | The language `async`, part 2: `await foreach`, `await using`, `async` lambdas, on the rules of tiers 2 and 3 | the tests of the async | **done**: the words only, as the public rules `$await_modifier`, `$async_modifier` (common.src) that the language async fills; the statements and the lambda stay cs |
| E | Tier 3, tier 4 when a language asks | the whole suite, `bench` |

Each step is a change of the text of the patterns (`text.src`) and of a line in `common.src`: the builders and the nodes are untouched, so that the
risk is the one of the ambiguities: a rule that is public is read where it is used, and the alternatives of the other languages may match what an
alternative of cs matched. The checks: the `merge-*` benchmarks of `bench` (the languages together), `april lang rules` (the list), and the whole suite
after each tier.

## 5. A rule to keep when a rule is moved

A public rule has no alternative in `common.src`: **cs is the language that gives the first ones**, and a language that is read before cs in a file
(`using language dynamic; using language csharp;`) has its alternatives first. If a language needs its alternative to win over the one of cs
(`await (x)` is a call of `await` in cs when `await` is a name), it must be before cs in the file (and in the list of languages of a project).
