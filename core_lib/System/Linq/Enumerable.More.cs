/*
 *  System.dll
 *
 *  System.Linq.Enumerable: the other methods of .NET that the collections have: OfType, Cast, Append, Prepend, TakeLast, SkipLast, Chunk, the
 *  methods By (DistinctBy, UnionBy, IntersectBy, ExceptBy, MaxBy, MinBy, CountBy), Order, ToHashSet.
 *
 *  A type has no default equality or order that a comparer is not given for: the methods that do not take a comparer use
 *  the default one of the type (as the others of Enumerable do). The ones that make a collection are iterators.
 */

namespace Linq;

using Collections;

////////// ////////// ////////// ////////// //////////

public static partial class Enumerable
{
    // ---- OfType, Cast

    // The items that are of the type (a null is not); the sequence is of objects: a sequence of a class type is one of them (IEnumerable<out T>).
    public static IEnumerable<TResult> OfType<TResult>(this IEnumerable<Object> source)
    {
        foreach (Object item in source)
        {
            if (item is TResult)
                yield return (TResult)item;
        }
    }

    // The items as the type: an InvalidCastException for one that is not of it.
    public static IEnumerable<TResult> Cast<TResult>(this IEnumerable<Object> source)
    {
        foreach (Object item in source)
            yield return (TResult)item;
    }

    // ---- Append, Prepend

    // The items, then the item.
    public static IEnumerable<T> Append<T>(this IEnumerable<T> source, T element)
    {
        foreach (T item in source)
            yield return item;

        yield return element;
    }

    // The item, then the items.
    public static IEnumerable<T> Prepend<T>(this IEnumerable<T> source, T element)
    {
        yield return element;

        foreach (T item in source)
            yield return item;
    }

    // ---- The last items

    // The last count items (all of them when there are not so many).
    public static IEnumerable<T> TakeLast<T>(this IEnumerable<T> source, Int32 count)
    {
        if (count <= 0)
            yield break;

        Queue<T> last = new Queue<T>();
        foreach (T item in source)
        {
            if (last.Count == count)
                last.Dequeue();

            last.Enqueue(item);
        }

        foreach (T item in last)
            yield return item;
    }

    // The items but the last count ones.
    public static IEnumerable<T> SkipLast<T>(this IEnumerable<T> source, Int32 count)
    {
        if (count <= 0)
        {
            foreach (T item in source)
                yield return item;

            yield break;
        }

        Queue<T> held = new Queue<T>();
        foreach (T item in source)
        {
            if (held.Count == count)
                yield return held.Dequeue();

            held.Enqueue(item);
        }
    }

    // The items in arrays of the size (the last one may have less).
    public static IEnumerable<T[]> Chunk<T>(this IEnumerable<T> source, Int32 size)
    {
        if (size < 1)
            throw new OutOfRangeException("The size must be 1 or more.");

        List<T> chunk = new List<T>();
        foreach (T item in source)
        {
            chunk.Add(item);

            if (chunk.Count == size)
            {
                yield return chunk.ToArray();
                chunk = new List<T>();
            }
        }

        if (chunk.Count > 0)
            yield return chunk.ToArray();
    }

    // ---- Sets by a key

    // The first item of each key.
    public static IEnumerable<T> DistinctBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector,
                                                     IEqualityComparer<TKey> comparer)
    {
        HashSet<TKey> seen = new HashSet<TKey>(comparer);

        foreach (T item in source)
        {
            if (seen.Add(keySelector(item)))
                yield return item;
        }
    }

    // The items of both collections, the first of each key.
    public static IEnumerable<T> UnionBy<T, TKey>(this IEnumerable<T> first, IEnumerable<T> second,
                                                  Delegate<TKey, T> keySelector, IEqualityComparer<TKey> comparer)
    {
        HashSet<TKey> seen = new HashSet<TKey>(comparer);

        foreach (T item in first)
        {
            if (seen.Add(keySelector(item)))
                yield return item;
        }

        foreach (T item in second)
        {
            if (seen.Add(keySelector(item)))
                yield return item;
        }
    }

    // The items of the first collection whose key is one of the keys, each key once.
    public static IEnumerable<T> IntersectBy<T, TKey>(this IEnumerable<T> first, IEnumerable<TKey> second,
                                                      Delegate<TKey, T> keySelector, IEqualityComparer<TKey> comparer)
    {
        HashSet<TKey> keys = new HashSet<TKey>(second, comparer);

        foreach (T item in first)
        {
            if (keys.Remove(keySelector(item)))
                yield return item;
        }
    }

    // The items of the first collection whose key is not one of the keys, each key once.
    public static IEnumerable<T> ExceptBy<T, TKey>(this IEnumerable<T> first, IEnumerable<TKey> second,
                                                   Delegate<TKey, T> keySelector, IEqualityComparer<TKey> comparer)
    {
        HashSet<TKey> keys = new HashSet<TKey>(second, comparer);

        foreach (T item in first)
        {
            if (keys.Add(keySelector(item)))
                yield return item;
        }
    }

    public static IEnumerable<T> DistinctBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector)
        => DistinctBy<T, TKey>(source, keySelector, EqualityComparer<TKey>.Default);

    public static IEnumerable<T> UnionBy<T, TKey>(this IEnumerable<T> first, IEnumerable<T> second, Delegate<TKey, T> keySelector)
        => UnionBy<T, TKey>(first, second, keySelector, EqualityComparer<TKey>.Default);

    public static IEnumerable<T> IntersectBy<T, TKey>(this IEnumerable<T> first, IEnumerable<TKey> second, Delegate<TKey, T> keySelector)
        => IntersectBy<T, TKey>(first, second, keySelector, EqualityComparer<TKey>.Default);

    public static IEnumerable<T> ExceptBy<T, TKey>(this IEnumerable<T> first, IEnumerable<TKey> second, Delegate<TKey, T> keySelector)
        => ExceptBy<T, TKey>(first, second, keySelector, EqualityComparer<TKey>.Default);

    // ---- The least and the greatest by a key

    // The item that has the least key (the first one of them).
    public static T MinBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector, IComparer<TKey> comparer)
    {
        Boolean first = true;
        T best = default(T);
        TKey bestKey = default(TKey);

        foreach (T item in source)
        {
            TKey key = keySelector(item);

            if (first || comparer.Compare(key, bestKey) < 0)
            {
                best = item;
                bestKey = key;
            }

            first = false;
        }

        if (first)
            throw new InvalidOperationException("The sequence has no items.");

        return best;
    }

    // The item that has the greatest key (the first one of them).
    public static T MaxBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector, IComparer<TKey> comparer)
    {
        Boolean first = true;
        T best = default(T);
        TKey bestKey = default(TKey);

        foreach (T item in source)
        {
            TKey key = keySelector(item);

            if (first || comparer.Compare(key, bestKey) > 0)
            {
                best = item;
                bestKey = key;
            }

            first = false;
        }

        if (first)
            throw new InvalidOperationException("The sequence has no items.");

        return best;
    }

    public static T MinBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector)
        => MinBy<T, TKey>(source, keySelector, Comparer<TKey>.Default);

    public static T MaxBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector)
        => MaxBy<T, TKey>(source, keySelector, Comparer<TKey>.Default);

    // ---- Counting by a key

    // The count of the items of each key, the keys in the order that they are found in.
    public static IEnumerable<KeyValuePair<TKey, Int32>> CountBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector,
                                                                          IEqualityComparer<TKey> comparer)
    {
        List<TKey> keys = new List<TKey>();
        Dictionary<TKey, Int32> counts = new Dictionary<TKey, Int32>(comparer);

        foreach (T item in source)
        {
            TKey key = keySelector(item);
            Int32 count;

            if (counts.TryGetValue(key, out count))
            {
                counts[key] = count + 1;
            }
            else
            {
                keys.Add(key);
                counts.Add(key, 1);
            }
        }

        foreach (TKey key in keys)
            yield return new KeyValuePair<TKey, Int32>(key, counts[key]);
    }

    public static IEnumerable<KeyValuePair<TKey, Int32>> CountBy<T, TKey>(this IEnumerable<T> source, Delegate<TKey, T> keySelector)
        => CountBy<T, TKey>(source, keySelector, EqualityComparer<TKey>.Default);

    // ---- The order of the items themselves

    // The items, ordered by the comparer.
    public static IOrderedEnumerable<T> Order<T>(this IEnumerable<T> source, IComparer<T> comparer)
        => new OrderedEnumerable<T>(source, comparer);

    // The items, the greatest first.
    public static IOrderedEnumerable<T> OrderDescending<T>(this IEnumerable<T> source, IComparer<T> comparer)
        => new OrderedEnumerable<T>(source, new ReverseComparer<T>(comparer));

    public static IOrderedEnumerable<T> Order<T>(this IEnumerable<T> source)
        => Order<T>(source, Comparer<T>.Default);

    public static IOrderedEnumerable<T> OrderDescending<T>(this IEnumerable<T> source)
        => OrderDescending<T>(source, Comparer<T>.Default);

    // ---- Conversion

    // A set of the items.
    public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source, IEqualityComparer<T> comparer)
        => new HashSet<T>(source, comparer);

    public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source)
        => new HashSet<T>(source, EqualityComparer<T>.Default);
}

////////// ////////// ////////// ////////// //////////

// Compares the items the other way round.
public class ReverseComparer<T> : IComparer<T>
{
    public ReverseComparer(IComparer<T> comparer)
    {
        __comparer = comparer;
    }

    public Int32 Compare(T x, T y) => __comparer.Compare(y, x);

    private IComparer<T> __comparer;
}
