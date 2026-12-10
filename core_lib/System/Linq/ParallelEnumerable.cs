/*
 *  System.dll
 *
 *  PLINQ: AsParallel() and the operators of ParallelQuery<T> (Select, Where, ForAll, Any, All, Count...), that work on all the
 *  items in parallel (they are made by the Loom queries, see Threading/Loom/LoomQuery.cs). The order of the items is the one of the
 *  source. A ParallelQuery<T> is not an IEnumerable<T> (the operators of LINQ would be ambiguous): AsSequential() gives the items as one.
 */

namespace Linq;

using Collections;
using Threading.Loom;

////////// ////////// ////////// ////////// //////////

// A query that is made in parallel.
public sealed class ParallelQuery<T>
{
    internal ParallelQuery(LoomQuery<T> query)
    {
        __query = query;
    }

    internal LoomQuery<T> Query => __query;

    // The items, for foreach.
    public IEnumerator<T> GetEnumerator() => new ArrayEnumerator<T>(__query.ToArray());

    private LoomQuery<T> __query;
}

////////// ////////// ////////// ////////// //////////

public static partial class Enumerable
{
    // The items of the collection, that the next operators work on in parallel.
    public static ParallelQuery<T> AsParallel<T>(this IEnumerable<T> source)
        => new ParallelQuery<T>(Par.From<T>(source));

    // The items one after the other (the other operators of LINQ).
    public static IEnumerable<T> AsSequential<T>(this ParallelQuery<T> source) => source.Query.ToList();

    // The order of the items is always the one of the source.
    public static ParallelQuery<T> AsOrdered<T>(this ParallelQuery<T> source) => source;

    public static ParallelQuery<T> AsUnordered<T>(this ParallelQuery<T> source) => source;

    // The count of the workers is that of the processors.
    public static ParallelQuery<T> WithDegreeOfParallelism<T>(this ParallelQuery<T> source, Int32 degree) => source;

    public static ParallelQuery<U> Select<T, U>(this ParallelQuery<T> source, Delegate<U, T> selector)
        => new ParallelQuery<U>(source.Query.Map<U>(selector));

    public static ParallelQuery<T> Where<T>(this ParallelQuery<T> source, Delegate<Boolean, T> predicate)
        => new ParallelQuery<T>(source.Query.Filter(predicate));

    public static ParallelQuery<U> SelectMany<T, U>(this ParallelQuery<T> source, Delegate<IEnumerable<U>, T> selector)
        => new ParallelQuery<U>(source.Query.Flat<U>(selector));

    public static ParallelQuery<T> Take<T>(this ParallelQuery<T> source, Int32 count)
        => new ParallelQuery<T>(source.Query.Take(count));

    public static ParallelQuery<T> Skip<T>(this ParallelQuery<T> source, Int32 count)
        => new ParallelQuery<T>(source.Query.Skip(count));

    public static ParallelQuery<T> Distinct<T>(this ParallelQuery<T> source)
        => new ParallelQuery<T>(source.Query.Distinct());

    public static ParallelQuery<T> OrderBy<T, K>(this ParallelQuery<T> source, Delegate<K, T> key)
        => new ParallelQuery<T>(source.Query.SortBy<K>(key));

    public static ParallelQuery<T> OrderByDescending<T, K>(this ParallelQuery<T> source, Delegate<K, T> key)
        => new ParallelQuery<T>(source.Query.SortByDescending<K>(key));

    // Calls the action for each item, in parallel.
    public static Void ForAll<T>(this ParallelQuery<T> source, Delegate<Void, T> action)
    {
        source.Query.ForEach(action);
    }

    public static Boolean Any<T>(this ParallelQuery<T> source, Delegate<Boolean, T> predicate)
        => source.Query.Any(predicate);

    public static Boolean All<T>(this ParallelQuery<T> source, Delegate<Boolean, T> predicate)
        => source.Query.All(predicate);

    public static Int32 Count<T>(this ParallelQuery<T> source) => source.Query.Count;

    public static T Sum<T>(this ParallelQuery<T> source) where T : Numerics.INumber<T> => source.Query.Sum();

    public static T Min<T>(this ParallelQuery<T> source) => source.Query.Min();

    public static T Max<T>(this ParallelQuery<T> source) => source.Query.Max();

    public static T[] ToArray<T>(this ParallelQuery<T> source) => source.Query.ToArray();

    public static List<T> ToList<T>(this ParallelQuery<T> source) => source.Query.ToList();

    // The result of the operation on all the items (it is associative: the groups of items are reduced in parallel).
    public static T Aggregate<T>(this ParallelQuery<T> source, T seed, Delegate<T, T, T> func)
        => source.Query.Reduce(func, seed);
}
