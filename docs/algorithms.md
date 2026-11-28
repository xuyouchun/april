# Algorithms and collections

`Collections.Algorithms` (`core_lib/System/Collections/Algorithms.cs`) has the algorithms of the collections in one place. They work
on the items of a `Span<T>` (an array, a part of it, the items of a list by `list.AsSpan()`), so the arrays, the lists and the spans do
not have an algorithm each: `Array.Sort`, `List<T>.Sort` and `Algorithms.Sort(span)` are the same code.

## The order of the items

An algorithm that orders the items has three forms:

```csharp
Algorithms.Sort<Int32>(span);                                  // the order of the type: T is an IComparable<T>
Algorithms.Sort<Int32>(span, (x, y) => y - x);                 // a Comparison<T> (a delegate)
Algorithms.Sort<Pair, ByKey>(span, new ByKey());               // a comparer that is a struct: TComparer : IComparer<T>
```

The third one is called without a delegate or a virtual call (the generic code is made for the struct): the sort of an `Int32`
has the comparison of `Int32` in it. `NaturalComparer<T>`, `DelegateComparer<T>`, `ReverseComparer<T, TComparer>` are the comparers
of the library.

| Group | Functions |
|---|---|
| Sort | `Sort` (introsort, not stable), `StableSort` (merge sort), `IsSorted`, `PartialSort(span, middle)`, `NthElement(span, nth)` |
| Search in a sorted span | `LowerBound`, `UpperBound`, `BinarySearch` (the index, or the complement `~` of the place) |
| Heap | `MakeHeap`, `PushHeap`, `PopHeap`, `SortHeap`, `IsHeap` (a max heap by the comparer) |
| Order | `Reverse`, `Rotate`, `Shuffle(span, random)`, `Swap`, `NextPermutation`, `PreviousPermutation` |
| Search | `IndexOf`, `LastIndexOf`, `Contains`, `Count`, `Any`, `All` (a value, or a `Predicate<T>`), `MinIndex`, `MaxIndex`, `Mismatch`, `Equal`, `LexicographicalCompare` |
| Remove, partition | `Remove`, `RemoveIf`, `Unique` (they give the count of the items that are kept, at the start of the span), `Partition`, `StablePartition` |

`Array` has `Sort`, `StableSort`, `IndexOf`, `LastIndexOf`, `BinarySearch`, `Fill`, `Clear`, `Copy`, `Resized`.
`List<T>` has `AsSpan`, `Sort`, `StableSort`, `BinarySearch`, `AddRange`, `InsertRange`, `RemoveRange`, `RemoveAll`,
`GetRange`, `Exists`, `TrueForAll`, `Find`, `FindLast`, `FindIndex`, `FindLastIndex`, `FindAll`, `ForEach` (`List<T>.Sort()` takes the
default order of the type, `Comparer<T>.Default`, so `T` has no constraint).

`Algorithms.Sort<Pair, ByKey>(array, comparer)` with an array of a struct of the program does not find the method (the conversion of an
array to a span of the struct with the explicit type arguments); pass `new Span<Pair>(array)`, or use `Array.Sort<Pair, ByKey>(array, comparer)`.

## Collections

| Type | |
|---|---|
| `HashSet<T>` | `Add` (false when it has it), `Contains`, `Remove`, `UnionWith`, `IntersectWith`, `ExceptWith`, `SymmetricExceptWith`, `IsSubsetOf`, `IsSupersetOf`, `Overlaps`, `SetEquals`, `TryGetValue` |
| `SortedSet<T>` | the same in order (an AVL tree): `Min`, `Max`, `TryGetFloor`, `TryGetCeiling` |
| `SortedDictionary<K, V>` | the keys in order (AVL tree): `MinKey`, `MaxKey`, `TryGetFloor`, `TryGetCeiling`, the enumerator in order |
| `PriorityQueue<TElement, TPriority>` | the smallest priority first (binary heap): `Enqueue`, `Dequeue`, `Peek`, `TryDequeue`, `TryPeek` |
| `LinkedList<T>` | `LinkedListNode<T>` (`Value`, `Next`, `Previous`, `List`), `AddFirst/Last/Before/After`, `Remove`, `Find`, `FindLast` |
| `BitArray` | `Get`, `Set`, `this[]`, `SetAll`, `Not`, `And`, `Or`, `Xor`, `CountOnes`, `Any`, `All`, `IndexOf` |
| `Dictionary<K, V>` | new: `TryAdd`, `GetValueOrDefault`, `ContainsValue`, `Remove(key, out value)` |

`Reverse` and `Contains` of an array, and `Reverse` of a list, are those of Linq (a static or instance method of the type with the
name of a Linq method is found before the extension method, and makes the call of Linq an error): use `Algorithms.Reverse(span)`.

The enumerators of the new collections go through a copy of the items (`foreach` while the collection is changed is allowed).
In a generic class with two overloads, one of the type `T` and one of a class of `T` (`Remove(T)` and `Remove(LinkedListNode<T>)`), the
code of the class calls the one that it means by a method that has one meaning (the call by the name can choose the one of `T`).

## Other things that came with it

`Random` (xoshiro256**, `Next`, `NextInt64`, `NextDouble`, `NextBytes`, `NextGaussian`), `Guid`, `Version`, `HashCode`, `BitConverter`
(the bytes and the bits of the numbers; `Math_DoubleToBits` natives), `Convert` (the numbers in a base, hexadecimal, base 64, `ToInt32(Double)`),
the members of `String` that ignore the case (`StringComparison.Ordinal / OrdinalIgnoreCase`), `Split` with options, `IndexOfAny`, `Trim(Char)`,
`Join(String, IEnumerable<String>)`, and the members of `Char` (`IsPunctuation`, `IsSymbol`, `IsControl`, `IsAscii*`, `ConvertToUtf32`).
