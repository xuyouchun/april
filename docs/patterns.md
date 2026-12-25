# The language `patterns` (`pat`)

Status: v1 done (2026-12-09); v2 (property patterns, `_`, `var`, `switch` expressions, patterns in `case` labels) done 2026-12-10; v3 (positional patterns, tuple switch, list patterns) done 2026-12-13. It is the first of the languages of the package `modern` (`patterns`, `records`, `collections`, `ranges`: the forms that the newer versions of C# have, written as languages that are added to cs; see `docs/merged-languages.md`).

```csharp
using language patterns;        // or: using language modern;

if (o is null) ...
if (o is not String and not Int32) ...
if (o is Int32 n and > 10) ...
if (x is >= 1 and <= 9) ...
if (c is 'a' or 'e' or 'i') ...
if (x is not (1 or 2)) ...
```

## What stays in cs, what is here

cs has `x is T` and `x is T name` (a type, with a variable or without it) and no more: **`null`, `not`, `and`, `or`, constants and comparisons after `is` are the language `patterns`**. A file that needs them has `using language patterns;` (a project: `<languages><language>patterns</language></languages>`, as `core_lib` has). `and`, `or` and `not` are no more operators of cs (`a and b` is `a && b`, `not a` is `!a`, in a `where N >= 0 && N <= 100` too): the lexer of the C family gives them as keyword or name (`__Eqks`), so they are still good names of variables, and the grammar of `patterns` takes the keyword.

`not` is a keyword only after `is`, `and`, `or`, `not` (`x is not String` is not the declaration of a variable `String` of the type `not`); elsewhere it is a keyword or a name as `and` and `or` are.

## The forms

| Form | Is |
|---|---|
| `null`, `5`, `-5`, `"a"`, `'a'`, `true` | `x == constant` |
| `> 5`, `>= 5`, `< 5`, `<= 5` | the comparison |
| `T`, `T name` | the type test (`T name` declares the variable) |
| `not p` | `!(p)` (`not 5` is `x != 5`) |
| `p and q`, `p or q` | `&&`, `||`; `not` binds before `and`, `and` before `or` |
| `(p)` | the group |
| `_` | the discard: always true |
| `var name` | declares `name` of the type of the value: always true |
| `{ A: p, B.C: q }`, `T { A: p } name` | the property pattern: the value is not null (and is a `T`), and each member matches its pattern (`B.C` is the extended form: `B: { C: q }`) |
| `(p, q)`, `T(p, q) name` | the positional pattern: the items of a tuple (`Item1`, `Item2`...), or of the `Deconstruct` of a type, match `p`, `q` (`T` and `name` as in a property pattern) |
| `[p, q]`, `[p, .., q]`, `[p, ..r]` | the list pattern: the value has that count of items (at least that count with `..`) and each item matches; the ones after `..` are counted from the end; `..r` is a pattern about the items between (a slice) |

Example (v2):

```csharp
String s = o switch { null => "none", String t when t.Length > 3 => "long " + t, { } => "other" };
```

After `and` the pattern is about the value as the left one left it: `o is Int32 and > 5` compares the `Int32` (a cast), `o is Int32 n and n > 5` has the variable.

The value that is tested is evaluated once. A pattern of one test (`is null`, `is not null`, `is 5`, `is not T`) is `==`, `!=`, `is`, `!(... is ...)` as it was in cs; a pattern of more keeps the value in a hidden variable (`x is var __pat_1`, always true) and the tests are about it.

## How it is made

- `modules/compile/common.src` declares the public rules `$is_pattern` (what follows `is`), `$type_pattern` (`T`, `T name`) and `$constant`; cs gives them `$declaration_exp | $type_name_exp` and `$cvalue`.
- `modules/lang_patterns/text.src`: `$+is_pattern: $pat_top` (the rules of a form that cs has alone, `T`, `T name`, are not in `$pat_top`: the grammar is not ambiguous). Only `$pat_top` has a builder; the tokens and the nodes of the rest come to it in order and it reads them to the tree of the pattern (`pat_ast.cpp`, `not` before `and` before `or`, the groups).
- The result is an expression of the family of cs, `compile::common_pattern_expression_t` (`include/modules/common_ast.h`): the operator `is` of cs (`cs_lang_service_t::build_expression`) asks it for `lower(ctx, object, token)`, that returns the expressions of the system (`==`, `<`, `is`, `&&`, `!`, ...), and they take its place. The pattern is never compiled.
- The language has no tokens of its own (it uses `not`, `and`, `or` of the C family) and one branch, `pat_top`.

## `switch` expressions

`subject switch { pattern (when cond)? => expr, ... }` is an operand (`10 + y switch {...}` is `10 + (y switch {...})`, as the `switch` binds as a primary). It is lowered in the AST to a chain `(subject is var __swx_N) && p1 ? r1 : p2 ? r2 : ... : throw new InvalidOperationException(...)`. The variables that a pattern declares are seen by its `when` and its result; when no arm matches the exception is thrown; a last arm `_ =>` (without `when`) ends the chain.

## `case` labels

`case > 5:`, `case 1 or 2:`, `case String s when s.Length > 1:`, `case Item { Size: 3 }:`. The rule `$case_label` is public (common.src): cs gives it `$base_declaration_exp | $expression`, and `patterns` adds `$pat_case`. The label is a `pattern_expression_t` (`include/modules/compile.h`); a switch that has one is lowered as a switch of strings is (the value in a hidden variable, a chain of tests that give an index). The test of a pattern is made and walked by its case, in the analysis step after the expression of the switch (`case_ast_node_t::__lower_patterns`): the variables that the pattern declares are defined in the region of the case before the condition (`when`) and the statements are analyzed. `switch (v) { case var x: }` is not the form of this (the variable has the type of the value).

## Positional patterns and list patterns

```csharp
if (t is (1, "a")) ...                                  // a tuple
if (p is Point(0, var y)) ...                           // a type that has Deconstruct(out, out)
String d = (a, b) switch { (1, 2) => "x", (> 5, _) => "y", _ => "z" };
if (numbers is [1, .., 5]) ...                          // an array, a List<T>, a String: Length or Count, and an indexer
if (numbers is [var first, .. var rest]) ...            // rest is a copy of the items between (System.RangeHelper.Slice)
```

What a positional pattern does depends on the type of the value, that is not known when the pattern is made (the lowering is made while the code is read). The
pattern makes a **late expression** (`late_expression_t`, `include/modules/compile.h`): its first expression is the value, and the walker (`__walk_late`,
`modules/compile/ast_utils.cpp`) walks it, asks `resolve(ctx, type)` for the expression that is made for the type, appends it (it is the one that is compiled and
the one that gives the type of the expression) and walks it. `lang_patterns` has two of them:

| class | for | made |
|---|---|---|
| `__deconstruct_late_t` | positional | a tuple: `value.Item1 is var d0 && value.Item2 is var d1`; a class or a struct: `(value.Deconstruct(out var d0, out var d1), true)` (a class is first tested `value != null`) |
| `__count_late_t` | list | `value.Length` for an array and a type that has it, `value.Count` for the others; or the test of it (`value != null && value.Length == 3`, `>= 2` with `..`) |

The hidden variables `d0`, `d1`... (`__pat_pN_k`) are the subjects of the patterns of the items. The names of a tuple type are not seen (the items are read as `ItemN`: the variable that has the value is
declared by `is var`, that has none). A list item is `value[i]`, an item after `..` is `value[value.Length - k]`; a slice pattern is `RangeHelper.Slice(value, RangeHelper.Of(a, false, b, true))`.

The tests keep the context that makes them (`__keep_context_t`, made in the memory of the compiler): the closures of the late expression make their expressions when the type is known.

Errors: AP5340 (the type is not a tuple and has no class or struct form, or a list pattern of a type that has no `Length` or `Count`), AP5341 (the count of the items of a tuple, `(1, 2, 3)` of a pair); a type that has no
method `Deconstruct` is AP3207 as a call of it is.

## Left

- `case Point(0, 0):` (a typed positional pattern, with no name after it, as the label of a `case`) is read by cs as the call of a method, whatever the order of the languages is: write the name, `case Point(0, 0) p:` (the forms `is`, `switch` arms, and `case (1, 2):` are not ambiguous).
- A list pattern has no designation (`[1, 2] name`), and a positional pattern that has no type has none; a list is a type that has `Length` or `Count` and an indexer of `Int32` (a `Span`, a type that is only an `IEnumerable<T>` has no pattern).
- `is` in a `where` of a generic, the decimal constant (`x is 1.5m`).

Tests: `test/unittest/class/patterns_language.cs`, `patterns_properties.cs`, `patterns_positional.cs`, `patterns_list.cs`, `patterns_switch.cs`, `patterns_case.cs`, `errors/patterns_positional_*.cs`, `errors/patterns_list_type.cs`, `is_patterns.cs`, `declaration_expressions.cs`, `nullable/flow_patterns.cs`.
