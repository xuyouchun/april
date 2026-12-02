// Statistics: random generators, descriptive statistics, distributions, hypothesis tests, regression.

/* EXPECT

3499211612 581869302 3890346734 3586334585
2707161783 2068313097 3122475824
True True
True True True True
5 4 2 9 4 2 9 5.5
True True True [1, 3, 3, 3, 5.5, 5.5, 7, 8]
True True True True True True
True True True True True True
True True True True 3 3
True True True True True True
True True True
True True True
True True True
True True
1.5 True
True True True True True True
True True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.Statistics;

class Program
{
    static Boolean Near(Double a, Double b, Double tolerance)
    {
        return Math.Abs(a - b) <= tolerance * Math.Max(1.0, Math.Abs(b));
    }

    static NDArray<Double> V(params Double[] items)
    {
        return NDArray<Double>.FromArray(items, items.Length);
    }

    // The mean of integers (Describe.Mean needs a floating point type).
    static Double IntMean(NDArray<Int32> sample)
    {
        Double sum = 0;
        for (Int32 k = 0; k < sample.Length; k++)
            sum += sample[k];

        return sum / sample.Length;
    }

    static Double PoissonMean(RandomGenerator rng)
    {
        NDArray<Int32> sample = new Poisson(3).Sample(rng, 5000);
        Double sum = 0;
        for (Int32 k = 0; k < sample.Length; k++)
            sum += sample[k];

        return sum / sample.Length;
    }

    [EntryPoint]
    public static void Main()
    {
        // The generators: the vectors of the references.
        MersenneTwister mt = new MersenneTwister(5489);
        Console.WriteLine(mt.Next32() + " " + mt.Next32() + " " + mt.Next32() + " " + mt.Next32());

        Pcg32 pcg = new Pcg32(42, 54);
        Console.WriteLine(pcg.Next32() + " " + pcg.Next32() + " " + pcg.Next32());

        // The same seed, the same numbers; the moments of the samples.
        Xoshiro256 a = new Xoshiro256(7), b = new Xoshiro256(7);
        Console.WriteLine((a.NextUInt64() == b.NextUInt64()) + " " + (a.NextDouble() == b.NextDouble()));

        Xoshiro256 rng = new Xoshiro256(12345);
        NDArray<Double> normal = rng.Normal(20000), uniform = rng.Uniform(20000);
        Console.WriteLine(Near(Describe.Mean(normal), 0, 0.03) + " " + Near(Describe.StdDev(normal), 1, 0.03) + " " + Near(Describe.Mean(uniform), 0.5, 0.01)
            + " " + Near(Describe.Variance(uniform), 1.0 / 12, 0.01));

        // The descriptive statistics.
        NDArray<Double> x = V(2, 4, 4, 4, 5, 5, 7, 9), y = V(1, 3, 2, 5, 4, 6, 8, 7);
        Console.WriteLine(Describe.Mean(x) + " " + Describe.Variance(x, 0) + " " + Describe.StdDev(x, 0) + " " + Describe.Median(x) + " " + Describe.Mode(x)
            + " " + Describe.Min(x) + " " + Describe.Max(x) + " " + Describe.Quantile(x, 0.25));
        Console.WriteLine(Near(Describe.Correlation(x, y), 0.8455943246644705, 1e-9) + " " + Near(Describe.SpearmanCorrelation(x, y), 0.8838515090524254, 1e-9) + " "
            + Near(Describe.Skewness(x), 0.65625, 1e-9) + " " + Describe.Ranks(x));

        // The distributions.
        Normal n = new Normal();
        StudentT t10 = new StudentT(10);
        ChiSquared c3 = new ChiSquared(3);
        FisherF f = new FisherF(5, 10);
        Console.WriteLine(Near(n.Cdf(1.96), 0.9750021048517795, 1e-12) + " " + Near(n.Quantile(0.975), 1.959963984540054, 1e-10) + " "
            + Near(t10.Quantile(0.975), 2.2281388519649385, 1e-9) + " " + Near(c3.Survival(7.814727903251179), 0.05, 1e-9) + " "
            + Near(f.Survival(3.325834530413), 0.05, 1e-9) + " " + Near(c3.Quantile(0.95), 7.814727903251179, 1e-8));
        Console.WriteLine(Near(new Gamma(2, 1).Cdf(1), 0.2642411176571153, 1e-12) + " " + Near(new Beta(2, 3).Cdf(0.5), 0.6875, 1e-12) + " "
            + Near(new Exponential(2).Cdf(1), 0.8646647167633873, 1e-12) + " " + Near(new Weibull(2, 1).Cdf(1), 0.6321205588285577, 1e-12) + " "
            + Near(new Uniform(0, 4).Quantile(0.25), 1, 1e-12) + " " + Near(new Cauchy(0, 1).Cdf(1), 0.75, 1e-12));
        Console.WriteLine(Near(new Binomial(10, 0.3).Pmf(3), 0.266827932, 1e-9) + " " + Near(new Binomial(10, 0.3).Cdf(3), 0.6496107184, 1e-9) + " "
            + Near(new Poisson(4).Pmf(2), 0.14652511110987343, 1e-12) + " " + Near(new Poisson(4).Cdf(2), 0.2381033055535443, 1e-12) + " "
            + new Binomial(10, 0.3).Quantile(0.5) + " " + new Geometric(0.25).Quantile(0.5));

        // The samples have the moments of the distributions.
        Console.WriteLine(Near(Describe.Mean(new Gamma(3, 2).Sample(rng, 20000)), 1.5, 0.03) + " " + Near(Describe.Mean(new Beta(2, 5).Sample(rng, 20000)), 2.0 / 7, 0.02) + " "
            + Near(IntMean(new Binomial(100, 0.4).Sample(rng, 5000)), 40, 0.02) + " " + Near(IntMean(new Poisson(50).Sample(rng, 5000)), 50, 0.02) + " "
            + Near(PoissonMean(rng), 3, 0.05) + " " + Near(Describe.Mean(new StudentT(8).Sample(rng, 20000)), 0, 0.05));

        // The tests.
        NDArray<Double> s1 = V(5.1, 4.9, 5.6, 5.8, 6.0, 5.2, 4.7, 5.5), s2 = V(6.2, 6.8, 5.9, 7.1, 6.5, 6.0, 7.3, 6.4);
        TestResult tt = HypothesisTests.TTest(s1, s2);
        Console.WriteLine(Near(tt.Statistic, -4.903897583407885, 1e-9) + " " + Near(tt.PValue, 0.00024182318684438825, 1e-6) + " " + Near(tt.DegreesOfFreedom, 13.812085693696101, 1e-9));
        TestResult one = HypothesisTests.TTest(s1, 5.0);
        Console.WriteLine(Near(one.Statistic, 2.1979503896796557, 1e-9) + " " + Near(one.PValue, 0.06392412293886503, 1e-6) + " " + (one.DegreesOfFreedom == 7));
        TestResult chi = HypothesisTests.ChiSquaredFit(V(16, 18, 16, 14, 12, 12), V(88.0 / 6, 88.0 / 6, 88.0 / 6, 88.0 / 6, 88.0 / 6, 88.0 / 6));
        Console.WriteLine(Near(chi.Statistic, 2, 1e-9) + " " + Near(chi.PValue, 0.8491450360846099, 1e-6) + " " + (chi.DegreesOfFreedom == 5));
        TestResult ks = HypothesisTests.KolmogorovSmirnov(normal, new Normal());
        Console.WriteLine((ks.PValue > 0.01) + " " + (HypothesisTests.KolmogorovSmirnov(uniform, new Normal()).PValue < 0.001));
        TestResult mw = HypothesisTests.MannWhitney(s1, s2, Alternative.TwoSided);
        Console.WriteLine(mw.Statistic + " " + Near(mw.PValue, 0.0016162982798706164, 1e-6));

        // The regression: y = 1 + 2 x with a small noise.
        NDArray<Double> rx = new NDArray<Double>(50), ry = new NDArray<Double>(50);
        for (Int32 k = 0; k < 50; k++)
        {
            rx[k] = k * 0.1;
            ry[k] = 1 + 2 * rx[k] + 0.1 * rng.NextNormal();
        }

        LinearRegression lr = new LinearRegression(rx, ry);
        Console.WriteLine(Near(lr.Coefficients[0], 1, 0.1) + " " + Near(lr.Coefficients[1], 2, 0.02) + " " + (lr.RSquared > 0.99) + " " + (lr.PValues[1] < 1e-10) + " "
            + (lr.FPValue < 1e-10) + " " + Near(lr.Predict(V(10.0))[0], 21, 0.05));

        NDArray<Double> lx = new NDArray<Double>(400), ly = new NDArray<Double>(400);
        for (Int32 k = 0; k < 400; k++)
        {
            lx[k] = rng.NextNormal();
            Double p = 1 / (1 + Math.Exp(-(0.5 + 1.5 * lx[k])));
            ly[k] = rng.NextDouble() < p? 1 : 0;
        }

        LogisticRegression lg = new LogisticRegression(lx, ly);
        Console.WriteLine(Near(lg.Coefficients[0], 0.5, 0.4) + " " + Near(lg.Coefficients[1], 1.5, 0.4) + " " + (lg.PValues[1] < 1e-6) + " " + (lg.Iterations < 15));
    }
}
