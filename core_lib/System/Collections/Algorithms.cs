/*
 *  System.dll
 *
 *  Algorithms: the algorithms of the collections (sort, search, heap, partition ...), one place for all of them. They work on the
 *  items of a Span<T> (an array, or a part of it; a List<T> gives one by AsSpan()), so the arrays, the lists and the spans do not
 *  have an algorithm each: Array.Sort, List<T>.Sort and Algorithms.Sort(span) are the same code.
 *
 *  The order of the items is given in one of three ways: the order of the type (T is an IComparable<T>), a Comparison<T> (a
 *  delegate), or a comparer that is a struct (TComparer : IComparer<T>), that is called without a delegate or a virtual call:
 *  the code of a sort of Int32 has the comparison of Int32 in it.
 *
 *  The functions that move the items are not stable, but StableSort and StablePartition. A position that is not in the span is an
 *  OutOfRangeException.
 */

namespace Collections;

////////// ////////// ////////// ////////// //////////

// The order of the type: T is an IComparable<T>.
public struct NaturalComparer<T> : IComparer<T>
    where T : IComparable<T>
{
    public Int32 Compare(T x, T y) => x.CompareTo(y);
}

// The order that a delegate gives.
public struct DelegateComparer<T> : IComparer<T>
{
    public DelegateComparer(Comparison<T> comparison)
    {
        __comparison = comparison;
    }

    public Int32 Compare(T x, T y) => __comparison(x, y);

    private Comparison<T> __comparison;
}

// The order of a comparer that is an object (Comparer<T>.Default).
internal struct ComparerBox<T> : IComparer<T>
{
    public ComparerBox(IComparer<T> comparer)
    {
        __comparer = comparer;
    }

    public Int32 Compare(T x, T y) => __comparer.Compare(x, y);

    private IComparer<T> __comparer;
}

// The opposite order of a comparer.
public struct ReverseComparer<T, TComparer> : IComparer<T>
    where TComparer : IComparer<T>
{
    public ReverseComparer(TComparer comparer)
    {
        __comparer = comparer;
    }

    public Int32 Compare(T x, T y) => __comparer.Compare(y, x);

    private TComparer __comparer;
}

////////// ////////// ////////// ////////// //////////

public static class Algorithms
{
    // The mutating algorithms that work on an array: a span that is not over an array is copied to one, and written back at the end.
    private static Span<T> __Work<T>(Span<T> span) => span.IsPointer ? new Span<T>(span.ToArray()) : span;

    private static Void __Back<T>(Span<T> span, Span<T> work)
    {
        if (span.IsPointer)
            work.CopyTo(span);
    }

    ////////// ////////// ////////// ////////// //////////
    // Sort

    // Sorts the items in the order of the type (not stable).
    public static Void Sort<T>(Span<T> span) where T : IComparable<T>
        { Span<T> work = __Work(span); __Sort(work.Items, work.Offset, work.Offset + work.Length, new NaturalComparer<T>()); __Back(span, work); }

    public static Void Sort<T>(Span<T> span, Comparison<T> comparison)
        { Span<T> work = __Work(span); __Sort(work.Items, work.Offset, work.Offset + work.Length, new DelegateComparer<T>(comparison)); __Back(span, work); }

    public static Void Sort<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        { Span<T> work = __Work(span); __Sort(work.Items, work.Offset, work.Offset + work.Length, comparer); __Back(span, work); }

    // Sorts the items: the items that are equal stay in their order.
    public static Void StableSort<T>(Span<T> span) where T : IComparable<T>
        { Span<T> work = __Work(span); __StableSort(work.Items, work.Offset, work.Offset + work.Length, new NaturalComparer<T>()); __Back(span, work); }

    public static Void StableSort<T>(Span<T> span, Comparison<T> comparison)
        { Span<T> work = __Work(span); __StableSort(work.Items, work.Offset, work.Offset + work.Length, new DelegateComparer<T>(comparison)); __Back(span, work); }

    public static Void StableSort<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        { Span<T> work = __Work(span); __StableSort(work.Items, work.Offset, work.Offset + work.Length, comparer); __Back(span, work); }

    // Whether the items are in order.
    public static Boolean IsSorted<T>(Span<T> span) where T : IComparable<T>
        => __IsSorted(span.Items, span.Offset, span.Offset + span.Length, new NaturalComparer<T>());

    public static Boolean IsSorted<T>(Span<T> span, Comparison<T> comparison)
        => __IsSorted(span.Items, span.Offset, span.Offset + span.Length, new DelegateComparer<T>(comparison));

    public static Boolean IsSorted<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        => __IsSorted(span.Items, span.Offset, span.Offset + span.Length, comparer);

    // Puts the middle smallest items at the start of the span, in order; the others are in no order.
    public static Void PartialSort<T>(Span<T> span, Int32 middle) where T : IComparable<T>
        => __PartialSort(span, middle, new NaturalComparer<T>());

    public static Void PartialSort<T>(Span<T> span, Int32 middle, Comparison<T> comparison)
        => __PartialSort(span, middle, new DelegateComparer<T>(comparison));

    public static Void PartialSort<T, TComparer>(Span<T> span, Int32 middle, TComparer comparer) where TComparer : IComparer<T>
        => __PartialSort(span, middle, comparer);

    // Puts the item that is at the position nth in a sorted span at that position: the items before it are not larger, the ones after
    // it are not smaller (in no order).
    public static Void NthElement<T>(Span<T> span, Int32 nth) where T : IComparable<T>
        => __NthElement(span, nth, new NaturalComparer<T>());

    public static Void NthElement<T>(Span<T> span, Int32 nth, Comparison<T> comparison)
        => __NthElement(span, nth, new DelegateComparer<T>(comparison));

    public static Void NthElement<T, TComparer>(Span<T> span, Int32 nth, TComparer comparer) where TComparer : IComparer<T>
        => __NthElement(span, nth, comparer);

    ////////// ////////// ////////// ////////// //////////
    // Search in a span that is sorted

    // The index of the first item that is not before the value (the length of the span if there is none).
    public static Int32 LowerBound<T>(Span<T> span, T value) where T : IComparable<T>
        => __LowerBound(span.Items, span.Offset, span.Length, value, new NaturalComparer<T>());

    public static Int32 LowerBound<T, TComparer>(Span<T> span, T value, TComparer comparer) where TComparer : IComparer<T>
        => __LowerBound(span.Items, span.Offset, span.Length, value, comparer);

    // The index of the first item that is after the value (the length of the span if there is none).
    public static Int32 UpperBound<T>(Span<T> span, T value) where T : IComparable<T>
        => __UpperBound(span.Items, span.Offset, span.Length, value, new NaturalComparer<T>());

    public static Int32 UpperBound<T, TComparer>(Span<T> span, T value, TComparer comparer) where TComparer : IComparer<T>
        => __UpperBound(span.Items, span.Offset, span.Length, value, comparer);

    // The index of an item that equals the value; when there is none, the complement (~) of the index where it would be.
    public static Int32 BinarySearch<T>(Span<T> span, T value) where T : IComparable<T>
        => __BinarySearch(span.Items, span.Offset, span.Length, value, new NaturalComparer<T>());

    public static Int32 BinarySearch<T>(Span<T> span, T value, Comparison<T> comparison)
        => __BinarySearch(span.Items, span.Offset, span.Length, value, new DelegateComparer<T>(comparison));

    public static Int32 BinarySearch<T, TComparer>(Span<T> span, T value, TComparer comparer) where TComparer : IComparer<T>
        => __BinarySearch(span.Items, span.Offset, span.Length, value, comparer);

    ////////// ////////// ////////// ////////// //////////
    // Heap: the largest item is the first (a max heap, in the order of the comparer).

    // Makes the items a heap.
    public static Void MakeHeap<T>(Span<T> span) where T : IComparable<T>
        { Span<T> work = __Work(span); __MakeHeap(work.Items, work.Offset, work.Length, new NaturalComparer<T>()); __Back(span, work); }

    public static Void MakeHeap<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        { Span<T> work = __Work(span); __MakeHeap(work.Items, work.Offset, work.Length, comparer); __Back(span, work); }

    // The last item is added to the heap that the others are.
    public static Void PushHeap<T>(Span<T> span) where T : IComparable<T>
        { Span<T> work = __Work(span); __PushHeap(work.Items, work.Offset, work.Length, new NaturalComparer<T>()); __Back(span, work); }

    public static Void PushHeap<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        { Span<T> work = __Work(span); __PushHeap(work.Items, work.Offset, work.Length, comparer); __Back(span, work); }

    // The first (the largest) item goes to the end, the others are a heap.
    public static Void PopHeap<T>(Span<T> span) where T : IComparable<T>
        { Span<T> work = __Work(span); __PopHeap(work.Items, work.Offset, work.Length, new NaturalComparer<T>()); __Back(span, work); }

    public static Void PopHeap<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        { Span<T> work = __Work(span); __PopHeap(work.Items, work.Offset, work.Length, comparer); __Back(span, work); }

    // Sorts the items of a heap.
    public static Void SortHeap<T>(Span<T> span) where T : IComparable<T>
        { Span<T> work = __Work(span); __SortHeap(work.Items, work.Offset, work.Length, new NaturalComparer<T>()); __Back(span, work); }

    public static Void SortHeap<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        { Span<T> work = __Work(span); __SortHeap(work.Items, work.Offset, work.Length, comparer); __Back(span, work); }

    public static Boolean IsHeap<T>(Span<T> span) where T : IComparable<T>
        => __IsHeap(span.Items, span.Offset, span.Length, new NaturalComparer<T>());

    public static Boolean IsHeap<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        => __IsHeap(span.Items, span.Offset, span.Length, comparer);

    ////////// ////////// ////////// ////////// //////////
    // Minimum and maximum

    // The index of the smallest item (the first one when some are equal); -1 for an empty span.
    public static Int32 MinIndex<T>(Span<T> span) where T : IComparable<T>
        => __Extreme(span, true, new NaturalComparer<T>());

    public static Int32 MinIndex<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        => __Extreme(span, true, comparer);

    // The index of the largest item (the first one when some are equal); -1 for an empty span.
    public static Int32 MaxIndex<T>(Span<T> span) where T : IComparable<T>
        => __Extreme(span, false, new NaturalComparer<T>());

    public static Int32 MaxIndex<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        => __Extreme(span, false, comparer);

    ////////// ////////// ////////// ////////// //////////
    // Order of the items

    public static Void Swap<T>(Span<T> span, Int32 i, Int32 j)
    {
        if (i < 0 || i >= span.Length || j < 0 || j >= span.Length)
            throw new OutOfRangeException();

        T[] a = span.Items;
        Int32 o = span.Offset;
        T t = a[o + i];
        a[o + i] = a[o + j];
        a[o + j] = t;
    }

    // The items in the opposite order.
    public static Void Reverse<T>(Span<T> span)
    {
        T[] a = span.Items;
        Int32 i = span.Offset, j = span.Offset + span.Length - 1;

        while (i < j)
        {
            T t = a[i];
            a[i] = a[j];
            a[j] = t;
            i++;
            j--;
        }
    }

    // The items go left by the count (the first ones come after the last); a negative count goes right.
    public static Void Rotate<T>(Span<T> span, Int32 count)
    {
        Int32 n = span.Length;
        if (n < 2)
            return;

        Int32 k = count % n;
        if (k < 0)
            k += n;

        if (k == 0)
            return;

        // The three reverses: [0, k), [k, n), and all.
        Reverse(span.Slice(0, k));
        Reverse(span.Slice(k, n - k));
        Reverse(span);
    }

    // The items are put in a random order (the Fisher-Yates shuffle).
    public static Void Shuffle<T>(Span<T> span, Random random)
    {
        T[] a = span.Items;
        Int32 o = span.Offset;

        for (Int32 i = span.Length - 1; i > 0; i--)
        {
            Int32 j = random.Next(i + 1);
            T t = a[o + i];
            a[o + i] = a[o + j];
            a[o + j] = t;
        }
    }

    // The next (the previous) order of the items, in the lexicographic order of the permutations; false when the items are in the
    // last (the first) one: they are put in the first (the last) one then.
    public static Boolean NextPermutation<T>(Span<T> span) where T : IComparable<T>
        => __Permute(span, true, new NaturalComparer<T>());

    public static Boolean NextPermutation<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        => __Permute(span, true, comparer);

    public static Boolean PreviousPermutation<T>(Span<T> span) where T : IComparable<T>
        => __Permute(span, false, new NaturalComparer<T>());

    public static Boolean PreviousPermutation<T, TComparer>(Span<T> span, TComparer comparer) where TComparer : IComparer<T>
        => __Permute(span, false, comparer);

    ////////// ////////// ////////// ////////// //////////
    // Search

    public static Int32 IndexOf<T>(Span<T> span, T value) where T : IEquatable<T>
    {
        T[] a = span.Items;
        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            if (a[span.Offset + k].Equals(value))
                return k;
        }

        return -1;
    }

    public static Int32 IndexOf<T>(Span<T> span, Predicate<T> match)
    {
        T[] a = span.Items;
        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            if (match(a[span.Offset + k]))
                return k;
        }

        return -1;
    }

    public static Int32 LastIndexOf<T>(Span<T> span, T value) where T : IEquatable<T>
    {
        T[] a = span.Items;
        for (Int32 k = span.Length - 1; k >= 0; k--)
        {
            if (a[span.Offset + k].Equals(value))
                return k;
        }

        return -1;
    }

    public static Int32 LastIndexOf<T>(Span<T> span, Predicate<T> match)
    {
        T[] a = span.Items;
        for (Int32 k = span.Length - 1; k >= 0; k--)
        {
            if (match(a[span.Offset + k]))
                return k;
        }

        return -1;
    }

    public static Boolean Contains<T>(Span<T> span, T value) where T : IEquatable<T> => IndexOf(span, value) >= 0;

    // The number of the items that equal the value (that the predicate accepts).
    public static Int32 Count<T>(Span<T> span, T value) where T : IEquatable<T>
    {
        T[] a = span.Items;
        Int32 count = 0;

        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            if (a[span.Offset + k].Equals(value))
                count++;
        }

        return count;
    }

    public static Int32 Count<T>(Span<T> span, Predicate<T> match)
    {
        T[] a = span.Items;
        Int32 count = 0;

        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            if (match(a[span.Offset + k]))
                count++;
        }

        return count;
    }

    public static Boolean Any<T>(Span<T> span, Predicate<T> match) => IndexOf(span, match) >= 0;

    public static Boolean All<T>(Span<T> span, Predicate<T> match)
    {
        T[] a = span.Items;
        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            if (!match(a[span.Offset + k]))
                return false;
        }

        return true;
    }

    // The index of the first item where the spans are not equal (the length of the shorter one when it is a prefix of the other
    // one; -1 when they are equal).
    public static Int32 Mismatch<T>(Span<T> left, Span<T> right) where T : IEquatable<T>
    {
        Int32 n = left.Length < right.Length? left.Length : right.Length;

        for (Int32 k = 0; k < n; k++)
        {
            if (!left.Items[left.Offset + k].Equals(right.Items[right.Offset + k]))
                return k;
        }

        return left.Length == right.Length? -1 : n;
    }

    public static Boolean Equal<T>(Span<T> left, Span<T> right) where T : IEquatable<T>
        => left.Length == right.Length && Mismatch(left, right) < 0;

    // The order of two spans as the words of a dictionary: the first items that differ, or the shorter one is before.
    public static Int32 LexicographicalCompare<T>(Span<T> left, Span<T> right) where T : IComparable<T>
    {
        Int32 n = left.Length < right.Length? left.Length : right.Length;

        for (Int32 k = 0; k < n; k++)
        {
            Int32 c = left.Items[left.Offset + k].CompareTo(right.Items[right.Offset + k]);
            if (c != 0)
                return c;
        }

        return left.Length < right.Length? -1 : (left.Length > right.Length? 1 : 0);
    }

    ////////// ////////// ////////// ////////// //////////
    // Remove and partition: the items that are kept are moved to the start of the span, the count of them is returned (the
    // rest of the span has what it had).

    // Removes the items that equal the value.
    public static Int32 Remove<T>(Span<T> span, T value) where T : IEquatable<T>
    {
        T[] a = span.Items;
        Int32 kept = 0;

        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            T item = a[span.Offset + k];
            if (!item.Equals(value))
            {
                a[span.Offset + kept] = item;
                kept++;
            }
        }

        return kept;
    }

    // Removes the items that the predicate accepts.
    public static Int32 RemoveIf<T>(Span<T> span, Predicate<T> match)
    {
        T[] a = span.Items;
        Int32 kept = 0;

        for (Int32 k = 0, n = span.Length; k < n; k++)
        {
            T item = a[span.Offset + k];
            if (!match(item))
            {
                a[span.Offset + kept] = item;
                kept++;
            }
        }

        return kept;
    }

    // Removes the items that equal the item before them (it is for a span that is sorted).
    public static Int32 Unique<T>(Span<T> span) where T : IEquatable<T>
    {
        if (span.Length == 0)
            return 0;

        T[] a = span.Items;
        Int32 kept = 1;

        for (Int32 k = 1, n = span.Length; k < n; k++)
        {
            T item = a[span.Offset + k];
            if (!item.Equals(a[span.Offset + kept - 1]))
            {
                a[span.Offset + kept] = item;
                kept++;
            }
        }

        return kept;
    }

    // The items that the predicate accepts go before the others (not stable): the index of the first one that is not accepted.
    public static Int32 Partition<T>(Span<T> span, Predicate<T> match)
    {
        T[] a = span.Items;
        Int32 i = span.Offset, j = span.Offset + span.Length - 1;

        while (i < j)
        {
            while (i <= j && match(a[i]))
                i++;

            while (i < j && !match(a[j]))
                j--;

            if (i < j)
            {
                T t = a[i];
                a[i] = a[j];
                a[j] = t;
                i++;
                j--;
            }
        }

        // The first item that is not accepted: i is at it, or after the last item when all are accepted.
        while (i <= span.Offset + span.Length - 1 && match(a[i]))
            i++;

        return i - span.Offset;
    }

    // As Partition, the items keep their order.
    public static Int32 StablePartition<T>(Span<T> span, Predicate<T> match)
    {
        Int32 n = span.Length;
        T[] a = span.Items;
        T[] rejected = new T[n];
        Int32 kept = 0, other = 0;

        for (Int32 k = 0; k < n; k++)
        {
            T item = a[span.Offset + k];
            if (match(item))
            {
                a[span.Offset + kept] = item;
                kept++;
            }
            else
            {
                rejected[other] = item;
                other++;
            }
        }

        for (Int32 k = 0; k < other; k++)
            a[span.Offset + kept + k] = rejected[k];

        return kept;
    }

    ////////// ////////// ////////// ////////// //////////
    // The engine: the arrays, the range [lo, hi) of the items.

    // Introsort: quicksort with the median of three, heapsort when the recursion is too deep, insertion sort of the small ranges.
    internal static Void __Sort<T, TComparer>(T[] a, Int32 lo, Int32 hi, TComparer c) where TComparer : IComparer<T>
    {
        if (hi - lo < 2)
            return;

        Int32 depth = 0;
        for (Int32 n = hi - lo; n > 1; n >>= 1)
            depth += 2;

        __IntroLoop(a, lo, hi, depth, c);
    }

    private static Void __IntroLoop<T, TComparer>(T[] a, Int32 lo, Int32 hi, Int32 depth, TComparer c) where TComparer : IComparer<T>
    {
        while (hi - lo > 16)
        {
            if (depth == 0)
            {
                __HeapSort(a, lo, hi - lo, c);
                return;
            }

            depth--;

            // The median of three is the pivot, that is put at lo.
            Int32 mid = lo + (hi - lo) / 2;
            __MedianToFirst(a, lo, mid, hi - 1, c);
            T pivot = a[lo];

            Int32 i = lo + 1, j = hi - 1;
            while (true)
            {
                while (i <= j && c.Compare(a[i], pivot) < 0)
                    i++;

                while (i <= j && c.Compare(pivot, a[j]) < 0)
                    j--;

                if (i >= j)
                    break;

                T t = a[i];
                a[i] = a[j];
                a[j] = t;
                i++;
                j--;
            }

            // The pivot goes to its place, j.
            T p = a[lo];
            a[lo] = a[j];
            a[j] = p;

            // The smaller part is sorted by the call, the larger one by the loop.
            if (j - lo < hi - j - 1)
            {
                __IntroLoop(a, lo, j, depth, c);
                lo = j + 1;
            }
            else
            {
                __IntroLoop(a, j + 1, hi, depth, c);
                hi = j;
            }
        }

        __Insertion(a, lo, hi, c);
    }

    // The median of the items at i, j, k is put at i.
    private static Void __MedianToFirst<T, TComparer>(T[] a, Int32 i, Int32 j, Int32 k, TComparer c) where TComparer : IComparer<T>
    {
        if (c.Compare(a[j], a[i]) < 0)
            __SwapItems(a, i, j);

        if (c.Compare(a[k], a[j]) < 0)
        {
            __SwapItems(a, j, k);

            if (c.Compare(a[j], a[i]) < 0)
                __SwapItems(a, i, j);
        }

        // The median is at j.
        __SwapItems(a, i, j);
    }

    private static Void __SwapItems<T>(T[] a, Int32 i, Int32 j)
    {
        T t = a[i];
        a[i] = a[j];
        a[j] = t;
    }

    private static Void __Insertion<T, TComparer>(T[] a, Int32 lo, Int32 hi, TComparer c) where TComparer : IComparer<T>
    {
        for (Int32 i = lo + 1; i < hi; i++)
        {
            T item = a[i];
            Int32 j = i - 1;

            while (j >= lo && c.Compare(item, a[j]) < 0)
            {
                a[j + 1] = a[j];
                j--;
            }

            a[j + 1] = item;
        }
    }

    // Merge sort with a buffer: stable.
    internal static Void __StableSort<T, TComparer>(T[] a, Int32 lo, Int32 hi, TComparer c) where TComparer : IComparer<T>
    {
        if (hi - lo < 2)
            return;

        T[] buffer = new T[(hi - lo) / 2 + 1];
        __Merge(a, buffer, lo, hi, c);
    }

    private static Void __Merge<T, TComparer>(T[] a, T[] buffer, Int32 lo, Int32 hi, TComparer c) where TComparer : IComparer<T>
    {
        if (hi - lo <= 12)
        {
            __Insertion(a, lo, hi, c);
            return;
        }

        Int32 mid = lo + (hi - lo) / 2;
        __Merge(a, buffer, lo, mid, c);
        __Merge(a, buffer, mid, hi, c);

        // The two halves are in order: nothing to do when the last of the first is not after the first of the second.
        if (c.Compare(a[mid - 1], a[mid]) <= 0)
            return;

        // The first half is copied to the buffer, and merged with the second one into the array.
        Int32 n = mid - lo;
        for (Int32 k = 0; k < n; k++)
            buffer[k] = a[lo + k];

        Int32 i = 0, j = mid, d = lo;
        while (i < n && j < hi)
        {
            if (c.Compare(a[j], buffer[i]) < 0)
            {
                a[d] = a[j];
                j++;
            }
            else
            {
                a[d] = buffer[i];
                i++;
            }

            d++;
        }

        while (i < n)
        {
            a[d] = buffer[i];
            i++;
            d++;
        }
    }

    internal static Boolean __IsSorted<T, TComparer>(T[] a, Int32 lo, Int32 hi, TComparer c) where TComparer : IComparer<T>
    {
        for (Int32 k = lo + 1; k < hi; k++)
        {
            if (c.Compare(a[k], a[k - 1]) < 0)
                return false;
        }

        return true;
    }

    private static Void __PartialSort<T, TComparer>(Span<T> span, Int32 middle, TComparer c) where TComparer : IComparer<T>
    {
        if (middle < 0 || middle > span.Length)
            throw new OutOfRangeException();

        if (middle == 0)
            return;

        T[] a = span.Items;
        Int32 o = span.Offset;

        // A heap of the middle smallest items so far (the largest of them is the first).
        __MakeHeap(a, o, middle, c);

        for (Int32 k = middle; k < span.Length; k++)
        {
            if (c.Compare(a[o + k], a[o]) < 0)
            {
                T t = a[o];
                a[o] = a[o + k];
                a[o + k] = t;
                __SiftDown(a, o, 0, middle, c);
            }
        }

        __SortHeap(a, o, middle, c);
    }

    // Quickselect.
    private static Void __NthElement<T, TComparer>(Span<T> span, Int32 nth, TComparer c) where TComparer : IComparer<T>
    {
        if (nth < 0 || nth >= span.Length)
            throw new OutOfRangeException();

        T[] a = span.Items;
        Int32 lo = span.Offset, hi = span.Offset + span.Length, target = span.Offset + nth;

        while (hi - lo > 16)
        {
            Int32 mid = lo + (hi - lo) / 2;
            __MedianToFirst(a, lo, mid, hi - 1, c);
            T pivot = a[lo];

            Int32 i = lo + 1, j = hi - 1;
            while (true)
            {
                while (i <= j && c.Compare(a[i], pivot) < 0)
                    i++;

                while (i <= j && c.Compare(pivot, a[j]) < 0)
                    j--;

                if (i >= j)
                    break;

                __SwapItems(a, i, j);
                i++;
                j--;
            }

            __SwapItems(a, lo, j);

            if (j == target)
                return;

            if (target < j)
                hi = j;
            else
                lo = j + 1;
        }

        __Insertion(a, lo, hi, c);
    }

    internal static Int32 __LowerBound<T, TComparer>(T[] a, Int32 offset, Int32 length, T value, TComparer c) where TComparer : IComparer<T>
    {
        Int32 lo = 0, hi = length;

        while (lo < hi)
        {
            Int32 mid = lo + (hi - lo) / 2;
            if (c.Compare(a[offset + mid], value) < 0)
                lo = mid + 1;
            else
                hi = mid;
        }

        return lo;
    }

    internal static Int32 __UpperBound<T, TComparer>(T[] a, Int32 offset, Int32 length, T value, TComparer c) where TComparer : IComparer<T>
    {
        Int32 lo = 0, hi = length;

        while (lo < hi)
        {
            Int32 mid = lo + (hi - lo) / 2;
            if (c.Compare(value, a[offset + mid]) < 0)
                hi = mid;
            else
                lo = mid + 1;
        }

        return lo;
    }

    internal static Int32 __BinarySearch<T, TComparer>(T[] a, Int32 offset, Int32 length, T value, TComparer c) where TComparer : IComparer<T>
    {
        Int32 lo = __LowerBound(a, offset, length, value, c);

        if (lo < length && c.Compare(a[offset + lo], value) == 0)
            return lo;

        return ~lo;
    }

    // The heap: the item at i has the items at 2i + 1 and 2i + 2 (the indexes are from the offset), and is not before them.
    internal static Void __MakeHeap<T, TComparer>(T[] a, Int32 offset, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        for (Int32 k = length / 2 - 1; k >= 0; k--)
            __SiftDown(a, offset, k, length, c);
    }

    private static Void __SiftDown<T, TComparer>(T[] a, Int32 offset, Int32 k, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        T item = a[offset + k];

        while (true)
        {
            Int32 child = 2 * k + 1;
            if (child >= length)
                break;

            if (child + 1 < length && c.Compare(a[offset + child], a[offset + child + 1]) < 0)
                child++;

            if (c.Compare(item, a[offset + child]) >= 0)
                break;

            a[offset + k] = a[offset + child];
            k = child;
        }

        a[offset + k] = item;
    }

    internal static Void __PushHeap<T, TComparer>(T[] a, Int32 offset, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        if (length < 2)
            return;

        Int32 k = length - 1;
        T item = a[offset + k];

        while (k > 0)
        {
            Int32 parent = (k - 1) / 2;
            if (c.Compare(a[offset + parent], item) >= 0)
                break;

            a[offset + k] = a[offset + parent];
            k = parent;
        }

        a[offset + k] = item;
    }

    internal static Void __PopHeap<T, TComparer>(T[] a, Int32 offset, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        if (length < 2)
            return;

        __SwapItems(a, offset, offset + length - 1);
        __SiftDown(a, offset, 0, length - 1, c);
    }

    internal static Void __SortHeap<T, TComparer>(T[] a, Int32 offset, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        for (Int32 n = length; n > 1; n--)
        {
            __SwapItems(a, offset, offset + n - 1);
            __SiftDown(a, offset, 0, n - 1, c);
        }
    }

    internal static Void __HeapSort<T, TComparer>(T[] a, Int32 offset, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        __MakeHeap(a, offset, length, c);
        __SortHeap(a, offset, length, c);
    }

    internal static Boolean __IsHeap<T, TComparer>(T[] a, Int32 offset, Int32 length, TComparer c) where TComparer : IComparer<T>
    {
        for (Int32 k = 1; k < length; k++)
        {
            if (c.Compare(a[offset + (k - 1) / 2], a[offset + k]) < 0)
                return false;
        }

        return true;
    }

    private static Int32 __Extreme<T, TComparer>(Span<T> span, Boolean smallest, TComparer c) where TComparer : IComparer<T>
    {
        if (span.Length == 0)
            return -1;

        T[] a = span.Items;
        Int32 best = 0;

        for (Int32 k = 1, n = span.Length; k < n; k++)
        {
            Int32 order = c.Compare(a[span.Offset + k], a[span.Offset + best]);
            if (smallest? order < 0 : order > 0)
                best = k;
        }

        return best;
    }

    private static Boolean __Permute<T, TComparer>(Span<T> span, Boolean next, TComparer c) where TComparer : IComparer<T>
    {
        T[] a = span.Items;
        Int32 o = span.Offset, n = span.Length;

        // The last item that is before (after) the item that follows it.
        Int32 i = n - 2;
        while (i >= 0 && (next? c.Compare(a[o + i], a[o + i + 1]) >= 0 : c.Compare(a[o + i], a[o + i + 1]) <= 0))
            i--;

        if (i < 0)
        {
            Reverse(span);
            return false;
        }

        // The last item after (before) it, that is swapped with it.
        Int32 j = n - 1;
        while (next? c.Compare(a[o + j], a[o + i]) <= 0 : c.Compare(a[o + j], a[o + i]) >= 0)
            j--;

        __SwapItems(a, o + i, o + j);
        Reverse(span.Slice(i + 1, n - i - 1));

        return true;
    }
}
