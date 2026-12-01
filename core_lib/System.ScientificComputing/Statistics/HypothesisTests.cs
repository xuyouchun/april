/*
 *  System.ScientificComputing.dll
 *
 *  HypothesisTests: the tests of the statistics (Double). Each one gives a TestResult: the statistic, the p-value (the probability, if the null hypothesis is true, of a result that is
 *  as far as the one that is seen), the degrees of freedom. The tests: t (one sample, two samples with Welch or pooled variances, paired), z, chi squared (goodness of fit,
 *  independence), one-way ANOVA, Kolmogorov-Smirnov, Mann-Whitney U, the correlation of Pearson; and the confidence interval of the mean.
 */

import System;

namespace Statistics;

using System;

////////// ////////// ////////// ////////// //////////

// Which side of the null value is tested.
public enum Alternative
{
    TwoSided,
    Less,
    Greater,
}

public sealed class TestResult
{
    public TestResult(Double statistic, Double pValue, Double degreesOfFreedom)
    {
        Statistic = statistic;
        PValue = pValue;
        DegreesOfFreedom = degreesOfFreedom;
    }

    public Double Statistic { get; private set; }

    public Double PValue { get; private set; }

    // NaN for the tests that have not one.
    public Double DegreesOfFreedom { get; private set; }

    // True when the null hypothesis is rejected at the level (0.05 for example).
    public Boolean IsSignificant(Double level) => PValue < level;
}

public static class HypothesisTests
{
    private static Double __PValue(ContinuousDistribution distribution, Double statistic, Alternative alternative)
    {
        switch (alternative)
        {
            case Alternative.Less:
                return distribution.Cdf(statistic);

            case Alternative.Greater:
                return distribution.Survival(statistic);

            default:
                return Math.Min(1.0, 2 * Math.Min(distribution.Cdf(statistic), distribution.Survival(statistic)));
        }
    }

    // The test t of the mean of a sample against a value.
    public static TestResult TTest(NDArray<Double> sample, Double mean, Alternative alternative)
    {
        if (sample.Length < 2)
            throw new ArgumentException("the test needs two values or more");

        Double t = (Describe.Mean(sample) - mean) / Describe.StandardError(sample);
        Double df = sample.Length - 1;

        return new TestResult(t, __PValue(new StudentT(df), t, alternative), df);
    }

    public static TestResult TTest(NDArray<Double> sample, Double mean) => TTest(sample, mean, Alternative.TwoSided);

    // The test t of two samples that are independent: the variances are not supposed to be the same (Welch).
    public static TestResult TTest(NDArray<Double> a, NDArray<Double> b, Alternative alternative)
    {
        if (a.Length < 2 || b.Length < 2)
            throw new ArgumentException("each sample needs two values or more");

        Double va = Describe.Variance(a) / a.Length, vb = Describe.Variance(b) / b.Length;
        Double t = (Describe.Mean(a) - Describe.Mean(b)) / Math.Sqrt(va + vb);
        Double df = (va + vb) * (va + vb) / (va * va / (a.Length - 1) + vb * vb / (b.Length - 1));

        return new TestResult(t, __PValue(new StudentT(df), t, alternative), df);
    }

    public static TestResult TTest(NDArray<Double> a, NDArray<Double> b) => TTest(a, b, Alternative.TwoSided);

    // The test t of two samples with the same variance (the variances are pooled).
    public static TestResult TTestPooled(NDArray<Double> a, NDArray<Double> b, Alternative alternative)
    {
        if (a.Length < 2 || b.Length < 2)
            throw new ArgumentException("each sample needs two values or more");

        Double df = a.Length + b.Length - 2;
        Double pooled = ((a.Length - 1) * Describe.Variance(a) + (b.Length - 1) * Describe.Variance(b)) / df;
        Double t = (Describe.Mean(a) - Describe.Mean(b)) / Math.Sqrt(pooled * (1.0 / a.Length + 1.0 / b.Length));

        return new TestResult(t, __PValue(new StudentT(df), t, alternative), df);
    }

    // The test t of the pairs: the one-sample test of the differences against 0.
    public static TestResult TTestPaired(NDArray<Double> a, NDArray<Double> b, Alternative alternative)
    {
        if (a.Length != b.Length)
            throw new ArgumentException("the samples have not the same length");

        return TTest(a - b, 0, alternative);
    }

    // The test z of a mean when the deviation of the population is known.
    public static TestResult ZTest(NDArray<Double> sample, Double mean, Double deviation, Alternative alternative)
    {
        Double z = (Describe.Mean(sample) - mean) / (deviation / Math.Sqrt(sample.Length));
        return new TestResult(z, __PValue(new Normal(), z, alternative), Double.NaN);
    }

    // The confidence interval of the mean (level 0.95 for example): [low, high].
    public static NDArray<Double> MeanInterval(NDArray<Double> sample, Double level)
    {
        Double df = sample.Length - 1;
        Double t = new StudentT(df).Quantile(0.5 + level / 2);
        Double mean = Describe.Mean(sample), margin = t * Describe.StandardError(sample);

        return NDArray<Double>.FromArray(new Double[] { mean - margin, mean + margin }, 2);
    }

    ////////// ////////// ////////// ////////// //////////

    // The test chi squared of the goodness of fit: the counts that are seen against the counts that are expected (the same total).
    public static TestResult ChiSquaredFit(NDArray<Double> observed, NDArray<Double> expected, Int32 estimated)
    {
        if (observed.Length != expected.Length || observed.Length < 2)
            throw new ArgumentException("the counts must be of the same length, two or more");

        Double chi = 0;
        for (Int32 k = 0; k < observed.Length; k++)
        {
            Double d = observed[k] - expected[k];
            chi += d * d / expected[k];
        }

        Double df = observed.Length - 1 - estimated;
        return new TestResult(chi, new ChiSquared(df).Survival(chi), df);
    }

    public static TestResult ChiSquaredFit(NDArray<Double> observed, NDArray<Double> expected) => ChiSquaredFit(observed, expected, 0);

    // The test chi squared of the independence of the rows and the columns of a table of counts.
    public static TestResult ChiSquaredIndependence(NDArray<Double> table)
    {
        if (table.Rank != 2)
            throw new ArgumentException("the table must be a matrix");

        Int32 rows = table.Dimension(0), columns = table.Dimension(1);
        Double[] rowSums = new Double[rows], columnSums = new Double[columns];
        Double total = 0;

        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                rowSums[i] += table[i, j];
                columnSums[j] += table[i, j];
                total += table[i, j];
            }
        }

        Double chi = 0;
        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                Double e = rowSums[i] * columnSums[j] / total, d = table[i, j] - e;
                chi += d * d / e;
            }
        }

        Double df = (rows - 1) * (columns - 1);
        return new TestResult(chi, new ChiSquared(df).Survival(chi), df);
    }

    // The analysis of the variance of one factor: do the groups have the same mean?
    public static TestResult OneWayAnova(NDArray<Double>[] groups)
    {
        if (groups.Length < 2)
            throw new ArgumentException("the test needs two groups or more");

        Int32 count = 0;
        Double total = 0;

        for (Int32 g = 0; g < groups.Length; g++)
        {
            count += groups[g].Length;
            total += Describe.Sum(groups[g]);
        }

        Double grand = total / count, between = 0, within = 0;

        for (Int32 g = 0; g < groups.Length; g++)
        {
            Double mean = Describe.Mean(groups[g]);
            between += groups[g].Length * (mean - grand) * (mean - grand);

            for (Int32 k = 0; k < groups[g].Length; k++)
                within += (groups[g][k] - mean) * (groups[g][k] - mean);
        }

        Double df1 = groups.Length - 1, df2 = count - groups.Length;
        Double f = (between / df1) / (within / df2);

        return new TestResult(f, new FisherF(df1, df2).Survival(f), df1);
    }

    ////////// ////////// ////////// ////////// //////////

    // The test of Kolmogorov and Smirnov: is the sample taken from the distribution? The statistic is the largest gap between the cumulative function of the sample and
    // the one of the distribution; the p-value is the asymptotic one.
    public static TestResult KolmogorovSmirnov(NDArray<Double> sample, ContinuousDistribution distribution)
    {
        NDArray<Double> sorted = Describe.Sorted(sample);
        Int32 n = sorted.Length;
        Double d = 0;

        for (Int32 k = 0; k < n; k++)
        {
            Double f = distribution.Cdf(sorted[k]);
            d = Math.Max(d, Math.Max(f - (Double)k / n, (Double)(k + 1) / n - f));
        }

        return new TestResult(d, __KolmogorovP(d * (Math.Sqrt(n) + 0.12 + 0.11 / Math.Sqrt(n))), Double.NaN);
    }

    // The test of Kolmogorov and Smirnov of two samples: do they have the same distribution?
    public static TestResult KolmogorovSmirnov(NDArray<Double> a, NDArray<Double> b)
    {
        NDArray<Double> sa = Describe.Sorted(a), sb = Describe.Sorted(b);
        Int32 i = 0, j = 0;
        Double d = 0;

        while (i < sa.Length && j < sb.Length)
        {
            Double x = Math.Min(sa[i], sb[j]);

            while (i < sa.Length && sa[i] <= x)
                i++;

            while (j < sb.Length && sb[j] <= x)
                j++;

            d = Math.Max(d, Math.Abs((Double)i / sa.Length - (Double)j / sb.Length));
        }

        Double ne = (Double)a.Length * b.Length / (a.Length + b.Length);
        return new TestResult(d, __KolmogorovP(d * (Math.Sqrt(ne) + 0.12 + 0.11 / Math.Sqrt(ne))), Double.NaN);
    }

    // The probability of the distribution of Kolmogorov: 2 sum (-1)^(k - 1) exp(-2 k^2 x^2).
    private static Double __KolmogorovP(Double x)
    {
        if (x < 0.2)
            return 1;

        Double sum = 0, sign = 1;
        for (Int32 k = 1; k <= 100; k++)
        {
            Double term = sign * Math.Exp(-2 * k * k * x * x);
            sum += term;

            if (Math.Abs(term) < 1e-16)
                break;

            sign = -sign;
        }

        return Math.Max(0.0, Math.Min(1.0, 2 * sum));
    }

    // The test U of Mann and Whitney (the sum of the ranks): the p-value is made with the normal distribution, with the correction of the ties and of the continuity.
    public static TestResult MannWhitney(NDArray<Double> a, NDArray<Double> b, Alternative alternative)
    {
        Int32 na = a.Length, nb = b.Length, n = na + nb;
        Double[] all = new Double[n];

        for (Int32 k = 0; k < na; k++)
            all[k] = a[k];

        for (Int32 k = 0; k < nb; k++)
            all[na + k] = b[k];

        NDArray<Double> ranks = Describe.Ranks(NDArray<Double>.FromArray(all, n));

        Double rankSum = 0;
        for (Int32 k = 0; k < na; k++)
            rankSum += ranks[k];

        Double u = rankSum - (Double)na * (na + 1) / 2;

        // The ties: the sum of t^3 - t for each group of equal values.
        Double[] sorted = new Double[n];
        for (Int32 k = 0; k < n; k++)
            sorted[k] = all[k];

        Array.Sort(sorted);
        Double tieTerm = 0;

        for (Int32 i = 0; i < n;)
        {
            Int32 j = i;
            while (j < n && sorted[j] == sorted[i])
                j++;

            Double t = j - i;
            tieTerm += t * t * t - t;
            i = j;
        }

        Double mean = (Double)na * nb / 2;
        Double variance = (Double)na * nb / 12 * ((n + 1) - tieTerm / ((Double)n * (n - 1)));
        Double sd = Math.Sqrt(variance);

        Double p;
        Normal normal = new Normal();

        switch (alternative)
        {
            case Alternative.Less:
                p = normal.Cdf((u - mean + 0.5) / sd);
                break;

            case Alternative.Greater:
                p = normal.Survival((u - mean - 0.5) / sd);
                break;

            default:
                Double z = (Math.Abs(u - mean) - 0.5) / sd;
                p = Math.Min(1.0, 2 * normal.Survival(z));
                break;
        }

        return new TestResult(u, p, Double.NaN);
    }

    // The test of the correlation of Pearson against 0: the statistic is the coefficient r, the p-value comes from the distribution t.
    public static TestResult CorrelationTest(NDArray<Double> x, NDArray<Double> y)
    {
        Int32 n = x.Length;
        if (n < 3)
            throw new ArgumentException("the test needs three pairs or more");

        Double r = Describe.Correlation(x, y);
        Double df = n - 2;
        Double t = r * Math.Sqrt(df / (1 - r * r));

        return new TestResult(r, new StudentT(df).Cdf(-Math.Abs(t)) * 2, df);
    }
}
