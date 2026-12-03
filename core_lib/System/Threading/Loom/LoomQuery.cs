/*
 *  System.dll
 *
 *  LoomQuery<T>: a data parallel query (par xs | map ... | filter ... | sum of the language Loom). Each stage works on all the items
 *  (in parallel) and gives the query of the next stage; the order of the items is the one of the input.
 */

using Collections;
using Linq;
using Numerics;

namespace Threading.Loom;

////////// ////////// ////////// ////////// //////////

public sealed class LoomQuery<T>
{
    private List<T> __items;
    private LoomOptions __options;

    internal LoomQuery(List<T> items, LoomOptions options)
    {
        __items = items;
        __options = options;
    }

    public Int32 Count => __items.Count;

    public LoomOptions Options => __options;

    ////////// ////////// ////////// ////////// //////////
    // Stages

    public LoomQuery<U> Map<U>(Delegate<U, T> f)
    {
        U[] mapped = new U[__items.Count];
        MapBody<T, U> body = new MapBody<T, U>(__items, f, mapped);
        Delegate<Void, Int32> run = body.Run;

        Par.For(0, __items.Count, run, __options);
        return new LoomQuery<U>(ListOf<U>(mapped), __options);
    }

    public LoomQuery<T> Filter(Delegate<Boolean, T> predicate)
    {
        Boolean[] keep = new Boolean[__items.Count];
        FilterBody<T> body = new FilterBody<T>(__items, predicate, keep);
        Delegate<Void, Int32> run = body.Run;

        Par.For(0, __items.Count, run, __options);

        List<T> kept = new List<T>();
        for (Int32 i = 0; i < keep.Length; i++)
        {
            if (keep[i])
                kept.Add(__items[i]);
        }

        return new LoomQuery<T>(kept, __options);
    }

    // Each item gives some items (flat map).
    public LoomQuery<U> Flat<U>(Delegate<IEnumerable<U>, T> f)
    {
        List<U>[] parts = new List<U>[__items.Count];
        FlatBody<T, U> body = new FlatBody<T, U>(__items, f, parts);
        Delegate<Void, Int32> run = body.Run;

        Par.For(0, __items.Count, run, __options);

        List<U> all = new List<U>();
        for (Int32 i = 0; i < parts.Length; i++)
        {
            for (Int32 k = 0; k < parts[i].Count; k++)
                all.Add(parts[i][k]);
        }

        return new LoomQuery<U>(all, __options);
    }

    public LoomQuery<T> Take(Int32 n)
    {
        List<T> taken = new List<T>();
        for (Int32 i = 0; i < n && i < __items.Count; i++)
            taken.Add(__items[i]);

        return new LoomQuery<T>(taken, __options);
    }

    public LoomQuery<T> Skip(Int32 n)
    {
        List<T> rest = new List<T>();
        for (Int32 i = n < 0? 0 : n; i < __items.Count; i++)
            rest.Add(__items[i]);

        return new LoomQuery<T>(rest, __options);
    }

    // The items in the order of their keys (the keys are made in parallel; the order of the items that have the same key is kept).
    public LoomQuery<T> SortBy<K>(Delegate<K, T> key, Boolean descending)
    {
        K[] keys = new K[__items.Count];
        KeyBody<T, K> body = new KeyBody<T, K>(__items, key, keys);
        Delegate<Void, Int32> run = body.Run;

        Par.For(0, __items.Count, run, __options);

        List<Int32> order = new List<Int32>();
        for (Int32 i = 0; i < keys.Length; i++)
            order.Add(i);

        KeyOrder<K> compare = new KeyOrder<K>(keys, descending);
        Comparison<Int32> comparison = compare.Compare;
        order.StableSort(comparison);

        List<T> sorted = new List<T>();
        for (Int32 i = 0; i < order.Count; i++)
            sorted.Add(__items[order[i]]);

        return new LoomQuery<T>(sorted, __options);
    }

    public LoomQuery<T> SortBy<K>(Delegate<K, T> key)
    {
        return SortBy<K>(key, false);
    }

    public LoomQuery<T> SortByDescending<K>(Delegate<K, T> key)
    {
        return SortBy<K>(key, true);
    }

    public LoomQuery<T> Distinct()
    {
        HashSet<T> seen = new HashSet<T>();
        List<T> kept = new List<T>();

        for (Int32 i = 0; i < __items.Count; i++)
        {
            if (seen.Add(__items[i]))
                kept.Add(__items[i]);
        }

        return new LoomQuery<T>(kept, __options);
    }

    // The prefix scan: the item i of the result is op(...op(identity, x0)..., xi).
    public LoomQuery<T> Scan(Delegate<T, T, T> op, T identity)
    {
        T[] scanned = Par.Scan<T>(ToArray(), op, identity, __options);
        return new LoomQuery<T>(ListOf<T>(scanned), __options);
    }

    ////////// ////////// ////////// ////////// //////////
    // Results

    public T Reduce(Delegate<T, T, T> op, T identity)
    {
        return Par.Reduce<T>(__items, op, identity, __options);
    }

    // The items, in the order of the input.
    public T[] ToArray()
    {
        T[] result = new T[__items.Count];
        for (Int32 i = 0; i < result.Length; i++)
            result[i] = __items[i];

        return result;
    }

    public T[] Collect()
    {
        return ToArray();
    }

    public List<T> ToList()
    {
        return ListOf<T>(ToArray());
    }

    public Void ForEach(Delegate<Void, T> f)
    {
        Par.ForEach<T>(__items, f, __options);
    }

    public Boolean Any(Delegate<Boolean, T> predicate)
    {
        return Matches(predicate, true);
    }

    public Boolean All(Delegate<Boolean, T> predicate)
    {
        return !Matches(predicate, false);
    }

    // Whether an item gives `wanted` (the work stops when one does).
    private Boolean Matches(Delegate<Boolean, T> predicate, Boolean wanted)
    {
        MatchBody<T> body = new MatchBody<T>(__items, predicate, wanted);
        Delegate<Void, Int32, LoomState> run = body.Run;

        Par.For(0, __items.Count, run, __options);
        return body.Found;
    }

    public T Min()
    {
        return Pick(-1);
    }

    public T Max()
    {
        return Pick(1);
    }

    // The least (sign -1) or the greatest (sign 1) item.
    private T Pick(Int32 sign)
    {
        if (__items.Count == 0)
            throw new InvalidOperationException("the query has no item");

        PickOp<T> op = new PickOp<T>(sign);
        Delegate<T, T, T> pick = op.Pick;

        return Par.Reduce<T>(__items, pick, __items[0], __options);
    }

    internal static List<U> ListOf<U>(U[] items)
    {
        List<U> list = new List<U>();
        for (Int32 i = 0; i < items.Length; i++)
            list.Add(items[i]);

        return list;
    }
}

////////// ////////// ////////// ////////// //////////

// GroupBy is an extension and not a member of LoomQuery<T>: a member that gives LoomQuery<Grouping<K, T>> makes the instances
// LoomQuery<Grouping<K2, Grouping<K, T>>>, ... without end (the compiler makes all the members of an instance: it runs out of memory).
public static class LoomQueryGroups
{
    // The groups of the items that have the same key, in the order in which the keys appear.
    public static LoomQuery<Grouping<K, T>> GroupBy<T, K>(this LoomQuery<T> query, Delegate<K, T> key)
    {
        List<T> items = query.ToList();
        K[] keys = new K[items.Count];
        KeyBody<T, K> body = new KeyBody<T, K>(items, key, keys);
        Delegate<Void, Int32> run = body.Run;

        Par.For(0, items.Count, run, query.Options);

        Dictionary<K, Grouping<K, T>> index = new Dictionary<K, Grouping<K, T>>();
        List<Grouping<K, T>> groups = new List<Grouping<K, T>>();

        for (Int32 i = 0; i < keys.Length; i++)
        {
            Grouping<K, T> group;

            if (!index.TryGetValue(keys[i], out group))
            {
                group = new Grouping<K, T>(keys[i]);
                index[keys[i]] = group;
                groups.Add(group);
            }

            group.Add(items[i]);
        }

        return new LoomQuery<Grouping<K, T>>(groups, query.Options);
    }
}

////////// ////////// ////////// ////////// //////////

// The calls of the numbers: Sum, Average.
public static class LoomQueryNumbers
{
    public static T Sum<T>(this LoomQuery<T> query) where T : INumber<T>
    {
        AddOp<T> op = new AddOp<T>();
        Delegate<T, T, T> add = op.Add;
        return query.Reduce(add, T.Zero);
    }

    public static Double Average(this LoomQuery<Double> query)
    {
        if (query.Count == 0)
            throw new InvalidOperationException("the query has no item");

        return query.Sum<Double>() / query.Count;
    }

    public static Double Average(this LoomQuery<Int32> query)
    {
        if (query.Count == 0)
            throw new InvalidOperationException("the query has no item");

        return (Double)query.Sum<Int32>() / query.Count;
    }

    public static Double Average(this LoomQuery<Int64> query)
    {
        if (query.Count == 0)
            throw new InvalidOperationException("the query has no item");

        return (Double)query.Sum<Int64>() / query.Count;
    }
}

////////// ////////// ////////// ////////// //////////

internal sealed class AddOp<T> where T : INumber<T>
{
    internal T Add(T a, T b)
    {
        return a + b;
    }
}

internal sealed class MapBody<T, U>
{
    private List<T> __items;
    private Delegate<U, T> __f;
    private U[] __result;

    internal MapBody(List<T> items, Delegate<U, T> f, U[] result)
    {
        __items = items;
        __f = f;
        __result = result;
    }

    internal Void Run(Int32 index)
    {
        __result[index] = __f(__items[index]);
    }
}

internal sealed class FilterBody<T>
{
    private List<T> __items;
    private Delegate<Boolean, T> __predicate;
    private Boolean[] __keep;

    internal FilterBody(List<T> items, Delegate<Boolean, T> predicate, Boolean[] keep)
    {
        __items = items;
        __predicate = predicate;
        __keep = keep;
    }

    internal Void Run(Int32 index)
    {
        __keep[index] = __predicate(__items[index]);
    }
}

internal sealed class FlatBody<T, U>
{
    private List<T> __items;
    private Delegate<IEnumerable<U>, T> __f;
    private List<U>[] __parts;

    internal FlatBody(List<T> items, Delegate<IEnumerable<U>, T> f, List<U>[] parts)
    {
        __items = items;
        __f = f;
        __parts = parts;
    }

    internal Void Run(Int32 index)
    {
        __parts[index] = Par.Items<U>(__f(__items[index]));
    }
}

internal sealed class KeyBody<T, K>
{
    private List<T> __items;
    private Delegate<K, T> __key;
    private K[] __keys;

    internal KeyBody(List<T> items, Delegate<K, T> key, K[] keys)
    {
        __items = items;
        __key = key;
        __keys = keys;
    }

    internal Void Run(Int32 index)
    {
        __keys[index] = __key(__items[index]);
    }
}

internal sealed class KeyOrder<K>
{
    private K[] __keys;
    private Boolean __descending;

    internal KeyOrder(K[] keys, Boolean descending)
    {
        __keys = keys;
        __descending = descending;
    }

    internal Int32 Compare(Int32 a, Int32 b)
    {
        Int32 result = Comparer<K>.Default.Compare(__keys[a], __keys[b]);
        return __descending? -result : result;
    }
}

internal sealed class MatchBody<T>
{
    private List<T> __items;
    private Delegate<Boolean, T> __predicate;
    private Boolean __wanted;

    internal Boolean Found;

    internal MatchBody(List<T> items, Delegate<Boolean, T> predicate, Boolean wanted)
    {
        __items = items;
        __predicate = predicate;
        __wanted = wanted;
    }

    internal Void Run(Int32 index, LoomState state)
    {
        if (__predicate(__items[index]) == __wanted)
        {
            lock (this)
                Found = true;

            state.Stop();
        }
    }
}

internal sealed class PickOp<T>
{
    private Int32 __sign;

    internal PickOp(Int32 sign)
    {
        __sign = sign;
    }

    // The item that is before (sign -1) or after (sign 1) the other; the first one when they are equal.
    internal T Pick(T a, T b)
    {
        Int32 order = Comparer<T>.Default.Compare(b, a);
        return order * __sign > 0? b : a;
    }
}
