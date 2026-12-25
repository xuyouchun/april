# The language `collections` (`col`)

Status: done (v1, 2026-12-10). The third of the languages of the package `modern` (`patterns`, `records`, `collections`; `ranges` follows).

```csharp
using language collections;          // or: using language modern;

var d = new Dictionary<String, Int32> { ["a"] = 1, ["b"] = 2 };       // index initializer
var q = new Q { Inner = { X = 2 }, List = { 4, 5 } };                  // nested member initializer
List<Int32> a = [1, 2, ..other, 5];                                    // collection expression, spread
Int32[] b = [1, 2];  HashSet<Int32> s = [1, 2];  IEnumerable<Int32> e = [1];
Dictionary<String, Int32> m = ["a": 1, ..other_map];                   // dictionary expression
Take([1, 2, 3]);  return [];  field = [1];                              // any place that has a type
```

## The initializers (`new T { ... }`)

cs has `new T { A = 1 }`, `new List<Int32> { 1, 2 }` and `{ k, v }` items (the rule `$base_new_assign`). The public rule `$new_init_item` (common.src) is where the items are: cs adds its form, `collections` adds two:

| Form | Is |
|---|---|
| `[k] = v`, `[a, b] = v` | `target[k] = v` (the indexer) |
| `Name = { items }` | the items are about `target.Name` (it is not made again): `Name = { X = 2 }` is `target.Name.X = 2`, `Name = { 4, 5 }` is `target.Name.Add(4)`, ... The items are the same forms, so they nest |

How: `argument_name_type_t::index` (`argument_t::keys`) and `::nested` (`argument_t::nested_inits`); `new_ast_node_t::__walk_init` makes the assignments, with a target that it makes again for each use. The nodes of the language are `new_assign` nodes of cs (`col_ast.cpp`, `__init_node_t`).

## The collection expressions

`[a, ..b, k: v]` has **no type of its own**: it is made for the type that the context wants (a declared variable, a field, a parameter, a return, an argument of a call, an item of another collection expression). Where no place wants a type (`var x = [1];`, `foreach (var x in [1, 2])`, `[1, 2].Length`) it is an **array** of its items (`settle_collection_as_array` in ast_utils.cpp; the grammar is `$+primary: $col_list`); `var x = [];` and the items that have no common type (or keys) are errors.

It is the `tuple_expression_t` of core with `is_collection` (the items, and `item_kinds`: value, spread, key, pair_value). The tuple machinery that tells the type later (`retarget`: variable, return, field, argument) is the same, and `lowered` is the expression that makes the collection (`__lower_collection` in ast_utils.cpp). An argument that has no type is an `atype_t::collection`: it matches a param of an array, a generic with one argument, or two (a dictionary).

| Type that is wanted | What is made |
|---|---|
| `T[]` | a `List<T>` that is converted by `ToArray` |
| `Span<T>`, `ReadOnlySpan<T>` | the array, that the implicit conversion makes a Span |
| `List<T>`, and a type that a `List<T>` is assigned to (`IEnumerable<T>`, `IList<T>`, `IReadOnlyList<T>`, ...) | a `List<T>` |
| a class that is an `ICollection<T>` or an `ISet<T>` (`HashSet<T>`, `SortedSet<T>`) | the class (it needs a constructor without params) |
| `Dictionary<K, V>`, `IDictionary<K, V>`, `IReadOnlyDictionary<K, V>`, an `IDictionary<K, V>` class | the dictionary: `k: v` is `Set(k, v)` (a key that is written twice has the last value), `..d` adds its pairs |

The calls are those of `System.Collections.CollectionExpression` (`core_lib/System/Collections/CollectionExpression.cs`: `With`, `WithRange`, `WithSet`, `WithSetRange`, `WithPair`, `WithPairs`, `ToArray`), nested so that the items are added in the order that they are written: `[1, ..a, 3]` is `With(WithRange(With(new List<Int32>(), 1), a), 3)`. A collection expression (or a tuple) that is an item is made for the type of the item (`List<List<Int32>> x = [[1, 2], [3]]`).

The grammar (`modules/lang_collections/text.src`): `$col_list: [ ... ] ;`, an alternative of the public rule `$operand`; `..` is the spread, `:` between a key and its value. `col_ast.cpp` makes the tuple.

## Limits (v1)

- An array goes through a list (two allocations); a `new T[] { ... }` for the items that are all values is the faster way, not done.
- A type that has only an `Add` method (not an `ICollection<T>`, `ISet<T>` or `IDictionary<K, V>`) is not made: the error is AP3225. `Queue`, `Stack`, `LinkedList` are not collections of this kind (they have `Enqueue`, `Push`...).
- An overload is chosen by the param that can be made (an array, a generic of one or two arguments): two overloads that can both be made are the ambiguity of cs, no "better conversion" rule.
- The items of a spread are `IEnumerable<E>` (an array, a list, ...), not a Span; the items are not converted when the element types differ by more than an implicit conversion of each item (`[..intList]` for `List<Int64>` is not made).

Tests: `test/unittest/class/collections_initializers.cs`, `collections_expressions.cs`, `errors/collections_target_invalid.cs`, `errors/collections_untyped.cs`.

## Library notes (round 5)

* `foreach` over a `String` (`String.GetEnumerator()` gives a `CharEnumerator`).
* The non-generic `IEnumerable` / `IEnumerator` exist (items are objects). They are not bases of `IEnumerable<T>`; instead `IEnumerable<T>` converts
  implicitly to `IEnumerable` by a generic conversion operator that is declared on the target: `static IEnumerable op_Implicit<T>(IEnumerable<T> source)`
  (a generic method named `op_Implicit`; `implicit operator` syntax cannot carry generic params). It wraps the source in `ObjectEnumerable<T>` /
  `ObjectEnumerator<T>`. So every collection of the library (it is an `IEnumerable<T>`) can be passed where an `IEnumerable` is expected, and the
  collections do not implement the non-generic interface themselves. The lookup is `__find_generic_conversion` in `core.cpp`.
* `ImmutableList<T>` (Collections/ImmutableList.cs), `ToImmutableList()`, `ToImmutableArray()`.
* PLINQ: `AsParallel()` gives a `ParallelQuery<T>` (Linq/ParallelEnumerable.cs, built on `LoomQuery<T>`): Select, Where, SelectMany, Take, Skip, Distinct,
  OrderBy, ForAll, Any, All, Count, Sum, Min, Max, Aggregate, ToArray, ToList, AsSequential. It is not an `IEnumerable<T>` (the LINQ operators would be ambiguous), it has
  `GetEnumerator()` for foreach.
* `Enum.GetValues(Type)`, `GetValues<T>()`, `GetNames`, `HasFlag`; `ValueTuple<..>` is a typedef of `Tuple<..>` (there is no `IntPtr`: use `Ptr`).
* `Exception.StackTrace` exists but is empty: the runtime keeps no frames yet.
* A lazy query (`Select`, `Where` ... an iterator method) can be enumerated again: `GetEnumerator()` of the state object gives itself the first time and a
  new object that starts again the next times (`ast.cpp`, the iterator lowering).
