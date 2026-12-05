/*
 *  System.ScientificComputing.dll
 *
 *  Describe: the descriptive statistics of the values of an array (of any shape: the values are taken as one list) of Single or Double: the mean, the variance (the algorithm of
 *  Welford: no loss of the digits for the numbers that are large and near), the quantiles, the moments (skewness, kurtosis), the covariance and the correlation (Pearson and
 *  Spearman), the ranks, the histogram, and the matrices of covariance and of correlation of the columns of a table (a row is an observation).
 */

import System;

namespace Statistics;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

// The counts of the values in the bins of a histogram: bin k is [Edges[k], Edges[k + 1][ (the last one includes its upper edge).
public sealed class Histogram<T> where T : IFloatingPointIeee754<T>
{
    internal Histogram(Int32[] counts, NDArray<T> edges)
    {
        Counts = counts;
        Edges = edges;
    }

    public Int32[] Counts { get; private set; }

    // bins + 1 numbers.
    public NDArray<T> Edges { get; private set; }

    public Int32 Bins => Counts.Length;
}

////////// ////////// ////////// ////////// //////////

public static class Describe
{
    private static T[] __Values<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        if (a.Length == 0)
            throw new ArgumentException("the array has no values");

        return a.ToArray();
    }

    // The whole part of a number that is not negative, from 0 to max: the largest k with k <= value. (A cast of T to Int32, (Int32)T.Floor(x), has no meaning for a
    // generic T: it takes the first bytes of the value, and gives 0 for 7.0.)
    private static Int32 __Floor<T>(T value, Int32 max) where T : IFloatingPointIeee754<T>
    {
        Int32 low = 0, high = max;
        while (low < high)
        {
            Int32 middle = low + (high - low + 1) / 2;
            if (T.CreateChecked(middle) <= value)
                low = middle;
            else
                high = middle - 1;
        }

        return low;
    }

    public static T Sum<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => a.Sum();

    public static T Mean<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);

        // The mean is corrected once (the sum of the differences to the first estimate is the error of the sum).
        T first = Kernels.Sum(v, 0, v.Length) / T.CreateChecked(v.Length);
        T correction = T.Zero;
        for (Int32 k = 0; k < v.Length; k++)
            correction = correction + (v[k] - first);

        return first + correction / T.CreateChecked(v.Length);
    }

    // The variance: the sum of the squares of the differences to the mean divided by n - ddof (the degrees of freedom that are not used: 1 for a sample, 0 for the whole population).
    public static T Variance<T>(NDArray<T> a, Int32 ddof) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);

        T mean = T.Zero, m2 = T.Zero;
        for (Int32 k = 0; k < v.Length; k++)
        {
            T delta = v[k] - mean;
            mean = mean + delta / T.CreateChecked(k + 1);
            m2 = m2 + delta * (v[k] - mean);
        }

        Int32 divisor = v.Length - ddof;
        return divisor > 0? m2 / T.CreateChecked(divisor) : T.CreateChecked(Double.NaN);
    }

    public static T Variance<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => Variance(a, 1);

    public static T StdDev<T>(NDArray<T> a, Int32 ddof) where T : IFloatingPointIeee754<T> => T.Sqrt(Variance(a, ddof));

    public static T StdDev<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => T.Sqrt(Variance(a, 1));

    // The error of the mean: the deviation divided by the square root of n.
    public static T StandardError<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => StdDev(a, 1) / T.Sqrt(T.CreateChecked(a.Length));

    public static T Min<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        T best = v[0];
        for (Int32 k = 1; k < v.Length; k++)
            best = v[k] < best? v[k] : best;

        return best;
    }

    public static T Max<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        T best = v[0];
        for (Int32 k = 1; k < v.Length; k++)
            best = v[k] > best? v[k] : best;

        return best;
    }

    public static T Range<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => Max(a) - Min(a);

    // The values in ascending order (a new array).
    public static NDArray<T> Sorted<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        Array.Sort<T>(v);
        return NDArray<T>.FromArray(v, v.Length);
    }

    // The quantile q (from 0 to 1): the values are in order, and between two of them the line is used (the method 7 of R, of NumPy).
    public static T Quantile<T>(NDArray<T> a, T q) where T : IFloatingPointIeee754<T>
    {
        if (q < T.Zero || q > T.One)
            throw new ArgumentException("the quantile is from 0 to 1");

        T[] v = __Values(a);
        Array.Sort<T>(v);

        T position = q * T.CreateChecked(v.Length - 1);
        Int32 low = __Floor(position, v.Length - 1);
        Int32 high = Math.Min(low + 1, v.Length - 1);
        T fraction = position - T.CreateChecked(low);

        return v[low] + fraction * (v[high] - v[low]);
    }

    public static T Median<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => Quantile(a, T.CreateChecked(0.5));

    // The percentile p (from 0 to 100).
    public static T Percentile<T>(NDArray<T> a, T p) where T : IFloatingPointIeee754<T> => Quantile(a, p / T.CreateChecked(100));

    // The median of the absolute differences to the median (it does not depend on the extreme values).
    public static T MedianAbsoluteDeviation<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T median = Median(a);
        T[] v = __Values(a);

        for (Int32 k = 0; k < v.Length; k++)
            v[k] = T.Abs(v[k] - median);

        return Median(NDArray<T>.FromArray(v, v.Length));
    }

    // The value that is the most frequent (the smallest one when many are).
    public static T Mode<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        Array.Sort<T>(v);

        T best = v[0];
        Int32 bestCount = 0, run = 0;

        for (Int32 k = 0; k < v.Length; k++)
        {
            run = k > 0 && v[k] == v[k - 1]? run + 1 : 1;

            if (run > bestCount)
            {
                bestCount = run;
                best = v[k];
            }
        }

        return best;
    }

    // The skewness (the third moment divided by the cube of the deviation of the population): 0 for a symmetric distribution.
    public static T Skewness<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        T mean = Mean(a), m2 = T.Zero, m3 = T.Zero;

        for (Int32 k = 0; k < v.Length; k++)
        {
            T d = v[k] - mean;
            m2 = m2 + d * d;
            m3 = m3 + d * d * d;
        }

        T n = T.CreateChecked(v.Length);
        m2 = m2 / n;
        m3 = m3 / n;

        return m3 / (m2 * T.Sqrt(m2));
    }

    // The excess kurtosis (the fourth moment divided by the square of the variance of the population, minus 3): 0 for the normal distribution.
    public static T Kurtosis<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        T mean = Mean(a), m2 = T.Zero, m4 = T.Zero;

        for (Int32 k = 0; k < v.Length; k++)
        {
            T d = v[k] - mean, d2 = d * d;
            m2 = m2 + d2;
            m4 = m4 + d2 * d2;
        }

        T n = T.CreateChecked(v.Length);
        m2 = m2 / n;
        m4 = m4 / n;

        return m4 / (m2 * m2) - T.CreateChecked(3);
    }

    // The covariance of two lists of values of the same length.
    public static T Covariance<T>(NDArray<T> x, NDArray<T> y, Int32 ddof) where T : IFloatingPointIeee754<T>
    {
        if (x.Length != y.Length)
            throw new ArgumentException("the two lists have not the same length");

        T[] a = __Values(x), b = __Values(y);
        T meanA = Mean(x), meanB = Mean(y), sum = T.Zero;

        for (Int32 k = 0; k < a.Length; k++)
            sum = sum + (a[k] - meanA) * (b[k] - meanB);

        return sum / T.CreateChecked(a.Length - ddof);
    }

    public static T Covariance<T>(NDArray<T> x, NDArray<T> y) where T : IFloatingPointIeee754<T> => Covariance(x, y, 1);

    // The coefficient of correlation of Pearson: from -1 to 1.
    public static T Correlation<T>(NDArray<T> x, NDArray<T> y) where T : IFloatingPointIeee754<T>
    {
        return Covariance(x, y, 1) / (StdDev(x, 1) * StdDev(y, 1));
    }

    // The ranks of the values (1 for the smallest): the values that are the same have the mean of their ranks.
    public static NDArray<T> Ranks<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = __Values(a);
        Int32 n = v.Length;
        T[] sortedValues = new T[n];
        for (Int32 k = 0; k < n; k++)
            sortedValues[k] = v[k];

        Array.Sort<T>(sortedValues);

        T[] ranks = new T[n];
        for (Int32 k = 0; k < n; k++)
        {
            Int32 low = __LowerBound(sortedValues, v[k]), high = __UpperBound(sortedValues, v[k]);
            ranks[k] = T.CreateChecked(low + high + 1) / (T.One + T.One);
        }

        return NDArray<T>.FromArray(ranks, n);
    }

    private static Int32 __LowerBound<T>(T[] sorted, T value) where T : IFloatingPointIeee754<T>
    {
        Int32 low = 0, high = sorted.Length;
        while (low < high)
        {
            Int32 mid = (low + high) / 2;
            if (sorted[mid] < value)
                low = mid + 1;
            else
                high = mid;
        }

        return low;
    }

    private static Int32 __UpperBound<T>(T[] sorted, T value) where T : IFloatingPointIeee754<T>
    {
        Int32 low = 0, high = sorted.Length;
        while (low < high)
        {
            Int32 mid = (low + high) / 2;
            if (sorted[mid] <= value)
                low = mid + 1;
            else
                high = mid;
        }

        return low;
    }

    // The correlation of the ranks (of Spearman): it is 1 when one list goes up with the other, whatever the curve.
    public static T SpearmanCorrelation<T>(NDArray<T> x, NDArray<T> y) where T : IFloatingPointIeee754<T> => Correlation(Ranks(x), Ranks(y));

    // The values minus the mean, divided by the deviation.
    public static NDArray<T> ZScores<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => (a - Mean(a)) / StdDev(a, 1);

    // The sums of the first values, the first two, the first three...
    public static NDArray<T> CumulativeSum<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        T[] v = a.ToArray();
        T total = T.Zero;

        for (Int32 k = 0; k < v.Length; k++)
        {
            total = total + v[k];
            v[k] = total;
        }

        return NDArray<T>.FromArray(v, v.Length);
    }

    // The histogram of the values in the bins of the same width, from the minimum to the maximum.
    public static Histogram<T> CountBins<T>(NDArray<T> a, Int32 bins) where T : IFloatingPointIeee754<T>
    {
        T low = Min(a), high = Max(a);
        if (high == low)
            high = low + T.One;

        return CountBins(a, bins, low, high);
    }

    // The histogram in the bins of the same width between the limits (the values out of them are not counted).
    public static Histogram<T> CountBins<T>(NDArray<T> a, Int32 bins, T low, T high) where T : IFloatingPointIeee754<T>
    {
        if (bins < 1 || !(high > low))
            throw new ArgumentException("the histogram needs a bin at least, and limits that are in order");

        T[] v = __Values(a);
        Int32[] counts = new Int32[bins];
        T width = (high - low) / T.CreateChecked(bins);

        for (Int32 k = 0; k < v.Length; k++)
        {
            if (v[k] < low || v[k] > high)
                continue;

            Int32 bin = __Floor((v[k] - low) / width, bins - 1);
            counts[bin >= bins? bins - 1 : bin]++;
        }

        NDArray<T> edges = new NDArray<T>(bins + 1);
        for (Int32 k = 0; k <= bins; k++)
            edges[k] = low + width * T.CreateChecked(k);

        return new Histogram<T>(counts, edges);
    }

    // The matrix of the covariances of the columns of a table (a row is an observation, a column is a variable).
    public static NDArray<T> CovarianceMatrix<T>(NDArray<T> data) where T : IFloatingPointIeee754<T>
    {
        if (data.Rank != 2 || data.Dimension(0) < 2)
            throw new ArgumentException("the table needs two observations at least");

        Int32 n = data.Dimension(0), p = data.Dimension(1);
        NDArray<T> centered = data.Copy();

        for (Int32 j = 0; j < p; j++)
        {
            T mean = Mean(data.Column(j));
            for (Int32 i = 0; i < n; i++)
                centered[i, j] = centered[i, j] - mean;
        }

        return LinearAlgebra.Linalg.MatMul(centered.Transpose(), centered) / T.CreateChecked(n - 1);
    }

    // The matrix of the correlations of the columns.
    public static NDArray<T> CorrelationMatrix<T>(NDArray<T> data) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> covariance = CovarianceMatrix(data);
        Int32 p = covariance.Dimension(0);
        NDArray<T> result = new NDArray<T>(p, p);

        for (Int32 i = 0; i < p; i++)
            for (Int32 j = 0; j < p; j++)
                result[i, j] = covariance[i, j] / T.Sqrt(covariance[i, i] * covariance[j, j]);

        return result;
    }
}
