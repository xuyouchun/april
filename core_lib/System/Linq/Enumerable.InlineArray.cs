/*
 *  System.dll
 *
 *  System.Linq.Enumerable for the inline arrays (Int32[4], Int32 buf[4]): the operations that are done at once (the count, the sums, the extremes, the first item...)
 *  read the items where they are: nothing is copied and nothing is allocated. The operations that are done later (Where, Select, OrderBy...) are those of
 *  IEnumerable<T>: the inline array is in the frame of the method, the query that is kept would point to a place that is gone, so they read a copy of the items.
 *
 *  The methods take the array by `ref` (this ref InlineArray<T, N>), the compiler passes a variable so.
 */

namespace Linq;

using Collections;

////////// ////////// ////////// ////////// //////////

public static partial class Enumerable
{
    // The number of the items.
    public static Int32 Count<T, Int32 N>(this ref InlineArray<T, N> source) where Constraints.InlineArrayLength<N>
    {
        return N;
    }

    // The number of the items that the predicate is true for.
    public static Int32 Count<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<Boolean, T> predicate) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        Int32 count = 0;
        for (Int32 k = 0; k < items.Length; k++)
        {
            if (predicate(items[k]))
                count++;
        }

        return count;
    }

    public static Boolean Any<T, Int32 N>(this ref InlineArray<T, N> source) where Constraints.InlineArrayLength<N>
    {
        return N > 0;
    }

    public static Boolean Any<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<Boolean, T> predicate) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        for (Int32 k = 0; k < items.Length; k++)
        {
            if (predicate(items[k]))
                return true;
        }

        return false;
    }

    public static Boolean All<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<Boolean, T> predicate) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        for (Int32 k = 0; k < items.Length; k++)
        {
            if (!predicate(items[k]))
                return false;
        }

        return true;
    }

    public static Int32 Sum<Int32 N>(this ref InlineArray<Int32, N> source) where Constraints.InlineArrayLength<N>
    {
        Span<Int32> items = source.AsSpan();
        Int32 sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum;
    }

    public static Int64 Sum<Int32 N>(this ref InlineArray<Int64, N> source) where Constraints.InlineArrayLength<N>
    {
        Span<Int64> items = source.AsSpan();
        Int64 sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum;
    }

    public static Double Sum<Int32 N>(this ref InlineArray<Double, N> source) where Constraints.InlineArrayLength<N>
    {
        Span<Double> items = source.AsSpan();
        Double sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum;
    }

    public static Int32 Sum<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<Int32, T> selector) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        Int32 sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += selector(items[k]);

        return sum;
    }

    public static Int64 SumInt64<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<Int64, T> selector) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        Int64 sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += selector(items[k]);

        return sum;
    }

    public static Double SumDouble<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<Double, T> selector) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        Double sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += selector(items[k]);

        return sum;
    }

    public static Double Average<Int32 N>(this ref InlineArray<Int32, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Int32> items = source.AsSpan();
        Double sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum / N;
    }

    public static Double Average<Int32 N>(this ref InlineArray<Int64, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Int64> items = source.AsSpan();
        Double sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum / N;
    }

    public static Double Average<Int32 N>(this ref InlineArray<Double, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Double> items = source.AsSpan();
        Double sum = 0;
        for (Int32 k = 0; k < items.Length; k++)
            sum += items[k];

        return sum / N;
    }

    public static Int32 Min<Int32 N>(this ref InlineArray<Int32, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Int32> items = source.AsSpan();
        Int32 result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (items[k] < result)
                result = items[k];
        }

        return result;
    }

    public static Int32 Max<Int32 N>(this ref InlineArray<Int32, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Int32> items = source.AsSpan();
        Int32 result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (items[k] > result)
                result = items[k];
        }

        return result;
    }

    public static Int64 Min<Int32 N>(this ref InlineArray<Int64, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Int64> items = source.AsSpan();
        Int64 result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (items[k] < result)
                result = items[k];
        }

        return result;
    }

    public static Int64 Max<Int32 N>(this ref InlineArray<Int64, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Int64> items = source.AsSpan();
        Int64 result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (items[k] > result)
                result = items[k];
        }

        return result;
    }

    public static Double Min<Int32 N>(this ref InlineArray<Double, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Double> items = source.AsSpan();
        Double result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (items[k] < result)
                result = items[k];
        }

        return result;
    }

    public static Double Max<Int32 N>(this ref InlineArray<Double, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<Double> items = source.AsSpan();
        Double result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (items[k] > result)
                result = items[k];
        }

        return result;
    }

    public static T First<T, Int32 N>(this ref InlineArray<T, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        return source[0];
    }

    public static T FirstOrDefault<T, Int32 N>(this ref InlineArray<T, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            return default(T);

        return source[0];
    }

    public static T Last<T, Int32 N>(this ref InlineArray<T, N> source) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        return source[N - 1];
    }

    public static Boolean Contains<T, Int32 N>(this ref InlineArray<T, N> source, T value) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        IEqualityComparer<T> comparer = EqualityComparer<T>.Default;
        for (Int32 k = 0; k < items.Length; k++)
        {
            if (comparer.Equals(items[k], value))
                return true;
        }

        return false;
    }

    public static T Aggregate<T, Int32 N>(this ref InlineArray<T, N> source, Delegate<T, T, T> func) where Constraints.InlineArrayLength<N>
    {
        if (N == 0)
            throw new InvalidOperationException("The sequence has no items.");

        Span<T> items = source.AsSpan();
        T result = items[0];
        for (Int32 k = 1; k < items.Length; k++)
            result = func(result, items[k]);

        return result;
    }

    public static TAccumulate Aggregate<T, TAccumulate, Int32 N>(this ref InlineArray<T, N> source, TAccumulate seed, Delegate<TAccumulate, TAccumulate, T> func) where Constraints.InlineArrayLength<N>
    {
        Span<T> items = source.AsSpan();
        TAccumulate result = seed;
        for (Int32 k = 0; k < items.Length; k++)
            result = func(result, items[k]);

        return result;
    }

    public static List<T> ToList<T, Int32 N>(this ref InlineArray<T, N> source) where Constraints.InlineArrayLength<N>
    {
        List<T> list = new List<T>();
        Span<T> items = source.AsSpan();
        for (Int32 k = 0; k < items.Length; k++)
            list.Add(items[k]);

        return list;
    }

}
