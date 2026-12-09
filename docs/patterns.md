# The language `patterns` (`pat`)

Status: v1 done (2026-12-09); v2 (property patterns, `_`, `var`, `switch` expressions, patterns in `case` labels) done 2026-12-10. It is the first of the languages of the package `modern` (`patterns`, `records`, `collections`, `ranges`: the forms that the newer versions of C# have, written as languages that are added to cs; see `docs/merged-languages.md`).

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

Example (v2):

```csharp
String s = o switch { null => "none", String t when t.Length > 3 => "long " + t, { } => "other" };
```

After `and` the pattern is about the value as the left one left it: `o is Int32 and > 5` compares the `Int32` (a cast), `o is Int32 n and n > 5` has the variable.

The value that is tested is evaluated once. A pattern of one test (`is null`, `is not null`, `is 5`, `is not T`) is `==`, `!=`, `is`, `!(... is ...)` as it was in cs; a pattern of more keeps the value in a hidden variable (`x is var __pat_1`, always true) and the tests are about it.

## How it is made

- `modules/compile/common.src` declares the public rules `$is_pattern` (what follows `is`), `$type_pattern` (`T`, `T name`) and `$constant`; cs gives them `$declaration_exp | $type_name_exp` and `$cvalue`.
- `modules/lang_patterns/text.src`: `$+is_pattern: $pat_top` (the rules of a form that cs has alone, `T`, `T name`, are not in `$pat_top`: the grammar is not ambiguous). Only `$pat_top` has a builder; the tokens and the nodes of the rest come to it in order and it reads them to the tree of the pattern (`pat_ast.cpp`, `not` before `and` before `or`, the groups).
- The result is an expression of the family of cs, `lang_cs::cs_pattern_expression_t` (`include/modules/lang_cs/pattern.h`): the operator `is` of cs (`cs_lang_service_t::build_expression`) asks it for `lower(ctx, object, token)`, that returns the expressions of the system (`==`, `<`, `is`, `&&`, `!`, ...), and they take its place. The pattern is never compiled.
- The language has no tokens of its own (it uses `not`, `and`, `or` of the C family) and one branch, `pat_top`.

## `switch` expressions

`subject switch { pattern (when cond)? => expr, ... }` is an operand (`10 + y switch {...}` is `10 + (y switch {...})`, as the `switch` binds as a primary). It is lowered in the AST to a chain `(subject is var __swx_N) && p1 ? r1 : p2 ? r2 : ... : throw new InvalidOperationException(...)`. The variables that a pattern declares are seen by its `when` and its result; when no arm matches the exception is thrown; a last arm `_ =>` (without `when`) ends the chain.

## `case` labels

`case > 5:`, `case 1 or 2:`, `case String s when s.Length > 1:`, `case Item { Size: 3 }:`. The rule `$case_label` is public (common.src): cs gives it `$cs_declaration_exp | $expression`, and `patterns` adds `$pat_case`. The label is a `pattern_expression_t` (`include/modules/compile.h`); a switch that has one is lowered as a switch of strings is (the value in a hidden variable, a chain of tests that give an index). The test of a pattern is made and walked by its case, in the analysis step after the expression of the switch (`case_ast_node_t::__lower_patterns`): the variables that the pattern declares are defined in the region of the case before the condition (`when`) and the statements are analyzed. `switch (v) { case var x: }` is not the form of this (the variable has the type of the value).

## Left

Positional patterns (`(1, 2)`, `Point(x, y)`) and list patterns (`[1, .., 5]`): a tuple with named items exposes only the names (not `Item1`...), and `Deconstruct` returns `void`, so it cannot be a part of a chain of tests. `is` in a `where` of a generic, the decimal constant (`x is 1.5m`).

Tests: `test/unittest/class/patterns_language.cs`, `patterns_properties.cs`, `patterns_switch.cs`, `patterns_case.cs`, `is_patterns.cs`, `declaration_expressions.cs`, `nullable/flow_patterns.cs`.
