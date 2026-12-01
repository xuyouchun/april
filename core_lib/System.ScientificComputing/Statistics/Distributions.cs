/*
 *  System.ScientificComputing.dll
 *
 *  The distributions of the probability (Double). A continuous one has the density Pdf, the cumulative function Cdf, the survival function 1 - Cdf, the quantile (the inverse of Cdf),
 *  the mean, the variance and Sample (random numbers from a RandomGenerator); a discrete one has Pmf (the probability of a value) instead of the density. Continuous: Normal, Uniform,
 *  Exponential, Gamma, Beta, ChiSquared, StudentT, FisherF, LogNormal, Weibull, Cauchy. Discrete: Bernoulli, Binomial, Poisson, Geometric. The functions of the distributions are made
 *  of the special functions (the incomplete gamma and beta functions).
 */

import System;

namespace Statistics;

using System;
using SpecialFunctions;
using NumericalAnalysis;

////////// ////////// ////////// ////////// //////////

// The function Cdf(x) - p of a distribution, for the search of the quantile.
internal sealed class CdfShifted
{
    public CdfShifted(ContinuousDistribution distribution, Double p)
    {
        __distribution = distribution;
        __p = p;
    }

    public Double At(Double x) => __distribution.Cdf(x) - __p;

    private ContinuousDistribution __distribution;
    private Double __p;
}

public abstract class ContinuousDistribution
{
    // The density of the probability at x.
    public abstract Double Pdf(Double x);

    public virtual Double LogPdf(Double x) => Math.Log(Pdf(x));

    // The probability of a value that is not more than x.
    public abstract Double Cdf(Double x);

    // The probability of a value that is more than x (1 - Cdf, without the loss of digits where it is small).
    public virtual Double Survival(Double x) => 1 - Cdf(x);

    public abstract Double Mean { get; }

    public abstract Double Variance { get; }

    public Double StdDev => Math.Sqrt(Variance);

    // The lowest and the highest values (they can be infinite).
    public virtual Double Minimum => Double.NegativeInfinity;

    public virtual Double Maximum => Double.PositiveInfinity;

    // The value that has the probability p of being passed from below (from 0 to 1): the inverse of Cdf, found by the method of Brent when the distribution has not a formula.
    public virtual Double Quantile(Double p)
    {
        if (Double.IsNaN(p) || p < 0 || p > 1)
            return Double.NaN;

        if (p == 0)
            return Minimum;

        if (p == 1)
            return Maximum;

        Double low = Minimum, high = Maximum;

        if (Double.IsInfinity(low))
        {
            low = -1;
            for (Int32 k = 0; k < 1100 && Cdf(low) > p; k++)
                low *= 2;
        }

        if (Double.IsInfinity(high))
        {
            high = 1;
            for (Int32 k = 0; k < 1100 && Cdf(high) < p; k++)
                high *= 2;
        }

        CdfShifted shifted = new CdfShifted(this, p);
        return Roots.Brent<Double>(shifted.At, low, high, 1e-15 * (1 + Math.Abs(low) + Math.Abs(high)));
    }

    // A random value.
    public abstract Double Sample(RandomGenerator generator);

    public NDArray<Double> Sample(RandomGenerator generator, Int32 count)
    {
        NDArray<Double> result = new NDArray<Double>(count);
        for (Int32 k = 0; k < count; k++)
            result[k] = Sample(generator);

        return result;
    }

    // The density at each value of an array.
    public NDArray<Double> Pdf(NDArray<Double> x) => __Map(x, 0);

    public NDArray<Double> Cdf(NDArray<Double> x) => __Map(x, 1);

    private NDArray<Double> __Map(NDArray<Double> x, Int32 kind)
    {
        NDArray<Double> result = new NDArray<Double>(x.Shape);
        NDArray<Double> flat = x.Copy().Reshape(x.Length), target = result.Reshape(x.Length);

        for (Int32 k = 0; k < flat.Length; k++)
            target[k] = kind == 0? Pdf(flat[k]) : Cdf(flat[k]);

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

public sealed class Normal : ContinuousDistribution
{
    public Normal(Double mean, Double deviation)
    {
        if (!(deviation > 0))
            throw new ArgumentException("the deviation must be more than 0");

        __mean = mean;
        __deviation = deviation;
    }

    // The standard normal distribution: the mean 0 and the deviation 1.
    public Normal() : this(0, 1)
    {
    }

    public override Double Mean => __mean;

    public override Double Variance => __deviation * __deviation;

    public override Double Pdf(Double x)
    {
        Double z = (x - __mean) / __deviation;
        return Math.Exp(-0.5 * z * z) / (__deviation * 2.5066282746310002);
    }

    public override Double LogPdf(Double x)
    {
        Double z = (x - __mean) / __deviation;
        return -0.5 * z * z - Math.Log(__deviation) - 0.91893853320467274;
    }

    public override Double Cdf(Double x) => 0.5 * Special.Erfc(-(x - __mean) / (__deviation * 1.4142135623730951));

    public override Double Survival(Double x) => 0.5 * Special.Erfc((x - __mean) / (__deviation * 1.4142135623730951));

    public override Double Quantile(Double p)
    {
        if (Double.IsNaN(p) || p < 0 || p > 1)
            return Double.NaN;

        if (p == 0)
            return Double.NegativeInfinity;

        if (p == 1)
            return Double.PositiveInfinity;

        return __mean + __deviation * 1.4142135623730951 * Special.ErfInv(2 * p - 1);
    }

    public override Double Sample(RandomGenerator generator) => __mean + __deviation * generator.NextNormal();

    private Double __mean;
    private Double __deviation;
}

////////// ////////// ////////// ////////// //////////

public sealed class Uniform : ContinuousDistribution
{
    public Uniform(Double low, Double high)
    {
        if (!(high > low))
            throw new ArgumentException("the upper limit must be more than the lower one");

        __low = low;
        __high = high;
    }

    public override Double Mean => (__low + __high) / 2;

    public override Double Variance => (__high - __low) * (__high - __low) / 12;

    public override Double Minimum => __low;

    public override Double Maximum => __high;

    public override Double Pdf(Double x) => x < __low || x > __high? 0 : 1 / (__high - __low);

    public override Double Cdf(Double x) => x <= __low? 0 : (x >= __high? 1 : (x - __low) / (__high - __low));

    public override Double Quantile(Double p) => Double.IsNaN(p) || p < 0 || p > 1? Double.NaN : __low + p * (__high - __low);

    public override Double Sample(RandomGenerator generator) => __low + (__high - __low) * generator.NextDouble();

    private Double __low;
    private Double __high;
}

////////// ////////// ////////// ////////// //////////

public sealed class Exponential : ContinuousDistribution
{
    public Exponential(Double rate)
    {
        if (!(rate > 0))
            throw new ArgumentException("the rate must be more than 0");

        __rate = rate;
    }

    public override Double Mean => 1 / __rate;

    public override Double Variance => 1 / (__rate * __rate);

    public override Double Minimum => 0;

    public override Double Pdf(Double x) => x < 0? 0 : __rate * Math.Exp(-__rate * x);

    public override Double Cdf(Double x) => x <= 0? 0 : -Special.Expm1(-__rate * x);

    public override Double Survival(Double x) => x <= 0? 1 : Math.Exp(-__rate * x);

    public override Double Quantile(Double p) => Double.IsNaN(p) || p < 0 || p > 1? Double.NaN : -Math.Log(1 - p) / __rate;

    public override Double Sample(RandomGenerator generator) => generator.NextExponential() / __rate;

    private Double __rate;
}

////////// ////////// ////////// ////////// //////////

// The gamma distribution of a shape and a rate (the mean is shape / rate).
public class Gamma : ContinuousDistribution
{
    public Gamma(Double shape, Double rate)
    {
        if (!(shape > 0) || !(rate > 0))
            throw new ArgumentException("the shape and the rate must be more than 0");

        __shape = shape;
        __rate = rate;
    }

    public Double Shape => __shape;

    public Double Rate => __rate;

    public override Double Mean => __shape / __rate;

    public override Double Variance => __shape / (__rate * __rate);

    public override Double Minimum => 0;

    public override Double Pdf(Double x) => x < 0? 0 : (x == 0? (__shape < 1? Double.PositiveInfinity : (__shape == 1? __rate : 0)) : Math.Exp(LogPdf(x)));

    public override Double LogPdf(Double x)
    {
        if (x <= 0)
            return Double.NegativeInfinity;

        return __shape * Math.Log(__rate) + (__shape - 1) * Math.Log(x) - __rate * x - Special.LogGamma(__shape);
    }

    public override Double Cdf(Double x) => x <= 0? 0 : Special.GammaP(__shape, __rate * x);

    public override Double Survival(Double x) => x <= 0? 1 : Special.GammaQ(__shape, __rate * x);

    public override Double Sample(RandomGenerator generator) => SampleShape(generator, __shape) / __rate;

    // A value of the gamma distribution of the shape and the rate 1: the method of Marsaglia and Tsang (a shape that is less than 1 is made from the one that is 1 more).
    internal static Double SampleShape(RandomGenerator generator, Double shape)
    {
        if (shape < 1)
        {
            Double boosted = SampleShape(generator, shape + 1);
            return boosted * Math.Pow(generator.NextDoubleOpen(), 1 / shape);
        }

        Double d = shape - 1.0 / 3, c = 1 / Math.Sqrt(9 * d);

        while (true)
        {
            Double x = generator.NextNormal();
            Double v = 1 + c * x;

            if (v <= 0)
                continue;

            v = v * v * v;
            Double u = generator.NextDoubleOpen();

            if (u < 1 - 0.0331 * x * x * x * x || Math.Log(u) < 0.5 * x * x + d * (1 - v + Math.Log(v)))
                return d * v;
        }
    }

    private Double __shape;
    private Double __rate;
}

////////// ////////// ////////// ////////// //////////

public sealed class ChiSquared : Gamma
{
    public ChiSquared(Double degreesOfFreedom) : base(degreesOfFreedom / 2, 0.5)
    {
    }

    public Double DegreesOfFreedom => Shape * 2;
}

////////// ////////// ////////// ////////// //////////

public sealed class Beta : ContinuousDistribution
{
    public Beta(Double a, Double b)
    {
        if (!(a > 0) || !(b > 0))
            throw new ArgumentException("the parameters must be more than 0");

        __a = a;
        __b = b;
    }

    public override Double Mean => __a / (__a + __b);

    public override Double Variance => __a * __b / ((__a + __b) * (__a + __b) * (__a + __b + 1));

    public override Double Minimum => 0;

    public override Double Maximum => 1;

    public override Double Pdf(Double x) => x < 0 || x > 1? 0 : Math.Exp(LogPdf(x));

    public override Double LogPdf(Double x)
    {
        if (x <= 0 || x >= 1)
            return Double.NegativeInfinity;

        return (__a - 1) * Math.Log(x) + (__b - 1) * Math.Log(1 - x) - Special.LogBeta(__a, __b);
    }

    public override Double Cdf(Double x) => x <= 0? 0 : (x >= 1? 1 : Special.BetaI(__a, __b, x));

    public override Double Sample(RandomGenerator generator)
    {
        Double x = Gamma.SampleShape(generator, __a), y = Gamma.SampleShape(generator, __b);
        return x / (x + y);
    }

    private Double __a;
    private Double __b;
}

////////// ////////// ////////// ////////// //////////

// Student's t distribution of the degrees of freedom (centered at 0).
public sealed class StudentT : ContinuousDistribution
{
    public StudentT(Double degreesOfFreedom)
    {
        if (!(degreesOfFreedom > 0))
            throw new ArgumentException("the degrees of freedom must be more than 0");

        __nu = degreesOfFreedom;
    }

    public Double DegreesOfFreedom => __nu;

    public override Double Mean => __nu > 1? 0 : Double.NaN;

    public override Double Variance => __nu > 2? __nu / (__nu - 2) : (__nu > 1? Double.PositiveInfinity : Double.NaN);

    public override Double Pdf(Double x) => Math.Exp(LogPdf(x));

    public override Double LogPdf(Double x)
    {
        return Special.LogGamma((__nu + 1) / 2) - Special.LogGamma(__nu / 2) - 0.5 * Math.Log(__nu * Math.PI) - (__nu + 1) / 2 * Math.Log(1 + x * x / __nu);
    }

    public override Double Cdf(Double x)
    {
        if (x == 0)
            return 0.5;

        Double tail = 0.5 * Special.BetaI(__nu / 2, 0.5, __nu / (__nu + x * x));
        return x > 0? 1 - tail : tail;
    }

    public override Double Survival(Double x) => Cdf(-x);

    public override Double Sample(RandomGenerator generator)
    {
        Double z = generator.NextNormal();
        Double v = 2 * Gamma.SampleShape(generator, __nu / 2);

        return z / Math.Sqrt(v / __nu);
    }

    private Double __nu;
}

////////// ////////// ////////// ////////// //////////

// The distribution F of Fisher and Snedecor: the ratio of two chi squared variables divided by their degrees of freedom.
public sealed class FisherF : ContinuousDistribution
{
    public FisherF(Double numerator, Double denominator)
    {
        if (!(numerator > 0) || !(denominator > 0))
            throw new ArgumentException("the degrees of freedom must be more than 0");

        __d1 = numerator;
        __d2 = denominator;
    }

    public override Double Mean => __d2 > 2? __d2 / (__d2 - 2) : Double.NaN;

    public override Double Variance => __d2 > 4? 2 * __d2 * __d2 * (__d1 + __d2 - 2) / (__d1 * (__d2 - 2) * (__d2 - 2) * (__d2 - 4)) : Double.NaN;

    public override Double Minimum => 0;

    public override Double Pdf(Double x) => x < 0? 0 : Math.Exp(LogPdf(x));

    public override Double LogPdf(Double x)
    {
        if (x <= 0)
            return Double.NegativeInfinity;

        return 0.5 * (__d1 * Math.Log(__d1 * x) + __d2 * Math.Log(__d2) - (__d1 + __d2) * Math.Log(__d1 * x + __d2)) - Math.Log(x) - Special.LogBeta(__d1 / 2, __d2 / 2);
    }

    public override Double Cdf(Double x) => x <= 0? 0 : Special.BetaI(__d1 / 2, __d2 / 2, __d1 * x / (__d1 * x + __d2));

    public override Double Survival(Double x) => x <= 0? 1 : Special.BetaI(__d2 / 2, __d1 / 2, __d2 / (__d1 * x + __d2));

    public override Double Sample(RandomGenerator generator)
    {
        Double x = 2 * Gamma.SampleShape(generator, __d1 / 2) / __d1, y = 2 * Gamma.SampleShape(generator, __d2 / 2) / __d2;
        return x / y;
    }

    private Double __d1;
    private Double __d2;
}

////////// ////////// ////////// ////////// //////////

// The logarithm of the values is normal.
public sealed class LogNormal : ContinuousDistribution
{
    public LogNormal(Double mu, Double sigma)
    {
        if (!(sigma > 0))
            throw new ArgumentException("sigma must be more than 0");

        __normal = new Normal(mu, sigma);
        __mu = mu;
        __sigma = sigma;
    }

    public override Double Mean => Math.Exp(__mu + __sigma * __sigma / 2);

    public override Double Variance => (Math.Exp(__sigma * __sigma) - 1) * Math.Exp(2 * __mu + __sigma * __sigma);

    public override Double Minimum => 0;

    public override Double Pdf(Double x) => x <= 0? 0 : __normal.Pdf(Math.Log(x)) / x;

    public override Double Cdf(Double x) => x <= 0? 0 : __normal.Cdf(Math.Log(x));

    public override Double Survival(Double x) => x <= 0? 1 : __normal.Survival(Math.Log(x));

    public override Double Quantile(Double p) => p == 0? 0 : Math.Exp(__normal.Quantile(p));

    public override Double Sample(RandomGenerator generator) => Math.Exp(__normal.Sample(generator));

    private Normal __normal;
    private Double __mu;
    private Double __sigma;
}

////////// ////////// ////////// ////////// //////////

public sealed class Weibull : ContinuousDistribution
{
    public Weibull(Double shape, Double scale)
    {
        if (!(shape > 0) || !(scale > 0))
            throw new ArgumentException("the shape and the scale must be more than 0");

        __shape = shape;
        __scale = scale;
    }

    public override Double Mean => __scale * Special.Gamma(1 + 1 / __shape);

    public override Double Variance => __scale * __scale * (Special.Gamma(1 + 2 / __shape) - Special.Gamma(1 + 1 / __shape) * Special.Gamma(1 + 1 / __shape));

    public override Double Minimum => 0;

    public override Double Pdf(Double x)
    {
        if (x < 0)
            return 0;

        Double z = x / __scale;
        return __shape / __scale * Math.Pow(z, __shape - 1) * Math.Exp(-Math.Pow(z, __shape));
    }

    public override Double Cdf(Double x) => x <= 0? 0 : -Special.Expm1(-Math.Pow(x / __scale, __shape));

    public override Double Survival(Double x) => x <= 0? 1 : Math.Exp(-Math.Pow(x / __scale, __shape));

    public override Double Quantile(Double p) => Double.IsNaN(p) || p < 0 || p > 1? Double.NaN : __scale * Math.Pow(-Math.Log(1 - p), 1 / __shape);

    public override Double Sample(RandomGenerator generator) => __scale * Math.Pow(generator.NextExponential(), 1 / __shape);

    private Double __shape;
    private Double __scale;
}

////////// ////////// ////////// ////////// //////////

// The distribution of Cauchy: no mean, no variance.
public sealed class Cauchy : ContinuousDistribution
{
    public Cauchy(Double location, Double scale)
    {
        if (!(scale > 0))
            throw new ArgumentException("the scale must be more than 0");

        __location = location;
        __scale = scale;
    }

    public override Double Mean => Double.NaN;

    public override Double Variance => Double.NaN;

    public override Double Pdf(Double x)
    {
        Double z = (x - __location) / __scale;
        return 1 / (Math.PI * __scale * (1 + z * z));
    }

    public override Double Cdf(Double x) => 0.5 + Math.Atan((x - __location) / __scale) / Math.PI;

    public override Double Quantile(Double p) => Double.IsNaN(p) || p < 0 || p > 1? Double.NaN : __location + __scale * Math.Tan(Math.PI * (p - 0.5));

    public override Double Sample(RandomGenerator generator) => Quantile(generator.NextDoubleOpen());

    private Double __location;
    private Double __scale;
}

////////// ////////// ////////// ////////// //////////

// A distribution of the integers.
public abstract class DiscreteDistribution
{
    // The probability of the value k.
    public abstract Double Pmf(Int32 k);

    public virtual Double LogPmf(Int32 k) => Math.Log(Pmf(k));

    // The probability of a value that is not more than k.
    public abstract Double Cdf(Int32 k);

    public abstract Double Mean { get; }

    public abstract Double Variance { get; }

    public Double StdDev => Math.Sqrt(Variance);

    // The lowest value, and the highest one (Int32.MaxValue when there is not one).
    public virtual Int32 Minimum => 0;

    public virtual Int32 Maximum => Int32.MaxValue;

    // The smallest value k that has Cdf(k) >= p.
    public virtual Int32 Quantile(Double p)
    {
        if (Double.IsNaN(p) || p < 0 || p > 1)
            throw new ArgumentException("the probability is from 0 to 1");

        Int32 low = Minimum;
        if (p == 0)
            return low;

        Int32 high = low;
        Int32 step = 1;

        while (high < Maximum && Cdf(high) < p)
        {
            low = high;
            step = step > 1000000000? step : step * 2;
            high = Maximum - high < step? Maximum : high + step;
        }

        // Cdf(low) < p <= Cdf(high) (or low is the minimum).
        while (high - low > 1)
        {
            Int32 mid = low + (high - low) / 2;
            if (Cdf(mid) >= p)
                high = mid;
            else
                low = mid;
        }

        return Cdf(low) >= p? low : high;
    }

    public abstract Int32 Sample(RandomGenerator generator);

    public NDArray<Int32> Sample(RandomGenerator generator, Int32 count)
    {
        NDArray<Int32> result = new NDArray<Int32>(count);
        for (Int32 k = 0; k < count; k++)
            result[k] = Sample(generator);

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

public sealed class Bernoulli : DiscreteDistribution
{
    public Bernoulli(Double p)
    {
        if (p < 0 || p > 1)
            throw new ArgumentException("the probability is from 0 to 1");

        __p = p;
    }

    public override Double Mean => __p;

    public override Double Variance => __p * (1 - __p);

    public override Int32 Maximum => 1;

    public override Double Pmf(Int32 k) => k == 0? 1 - __p : (k == 1? __p : 0);

    public override Double Cdf(Int32 k) => k < 0? 0 : (k >= 1? 1 : 1 - __p);

    public override Int32 Sample(RandomGenerator generator) => generator.NextDouble() < __p? 1 : 0;

    private Double __p;
}

////////// ////////// ////////// ////////// //////////

public sealed class Binomial : DiscreteDistribution
{
    public Binomial(Int32 trials, Double p)
    {
        if (trials < 0 || p < 0 || p > 1)
            throw new ArgumentException("the trials are not negative, the probability is from 0 to 1");

        __n = trials;
        __p = p;
    }

    public override Double Mean => __n * __p;

    public override Double Variance => __n * __p * (1 - __p);

    public override Int32 Maximum => __n;

    public override Double Pmf(Int32 k)
    {
        if (k < 0 || k > __n)
            return 0;

        if (__p == 0)
            return k == 0? 1 : 0;

        if (__p == 1)
            return k == __n? 1 : 0;

        return Math.Exp(Special.LogGamma(__n + 1.0) - Special.LogGamma(k + 1.0) - Special.LogGamma(__n - k + 1.0) + k * Math.Log(__p) + (__n - k) * Math.Log(1 - __p));
    }

    public override Double Cdf(Int32 k)
    {
        if (k < 0)
            return 0;

        if (k >= __n)
            return 1;

        if (__p == 0)
            return 1;

        if (__p == 1)
            return 0;

        return Special.BetaI(__n - k, k + 1.0, 1 - __p);
    }

    public override Int32 Sample(RandomGenerator generator)
    {
        if (__p > 0.5)
            return __n - new Binomial(__n, 1 - __p).Sample(generator);

        if (__n * __p < 30)
        {
            // The inversion: the probabilities are added from 0 until the random number is passed.
            Double q = 1 - __p, ratio = __p / q;
            Double probability = Math.Pow(q, __n), cumulative = probability;
            Double u = generator.NextDouble();
            Int32 k = 0;

            while (u > cumulative && k < __n)
            {
                probability *= ratio * (__n - k) / (k + 1);
                k++;
                cumulative += probability;
            }

            return k;
        }

        // The transformed rejection of Hormann (BTRS).
        Double spq = Math.Sqrt(__n * __p * (1 - __p));
        Double b = 1.15 + 2.53 * spq;
        Double a = -0.0873 + 0.0248 * b + 0.01 * __p;
        Double c = __n * __p + 0.5;
        Double vr = 0.92 - 4.2 / b;
        Double alpha = (2.83 + 5.1 / b) * spq;
        Double lpq = Math.Log(__p / (1 - __p));
        Int32 m = (Int32)Math.Floor((__n + 1) * __p);
        Double h = Special.LogGamma(m + 1.0) + Special.LogGamma(__n - m + 1.0);

        while (true)
        {
            Double u = generator.NextDouble() - 0.5;
            Double v = generator.NextDouble();
            Double us = 0.5 - Math.Abs(u);
            Int32 k = (Int32)Math.Floor((2 * a / us + b) * u + c);

            if (k < 0 || k > __n)
                continue;

            if (us >= 0.07 && v <= vr)
                return k;

            v = Math.Log(v * alpha / (a / (us * us) + b));
            if (v <= h - Special.LogGamma(k + 1.0) - Special.LogGamma(__n - k + 1.0) + (k - m) * lpq)
                return k;
        }
    }

    private Int32 __n;
    private Double __p;
}

////////// ////////// ////////// ////////// //////////

public sealed class Poisson : DiscreteDistribution
{
    public Poisson(Double rate)
    {
        if (!(rate > 0))
            throw new ArgumentException("the rate must be more than 0");

        __rate = rate;
    }

    public override Double Mean => __rate;

    public override Double Variance => __rate;

    public override Double Pmf(Int32 k) => k < 0? 0 : Math.Exp(-__rate + k * Math.Log(__rate) - Special.LogGamma(k + 1.0));

    public override Double Cdf(Int32 k) => k < 0? 0 : Special.GammaQ(k + 1.0, __rate);

    public override Int32 Sample(RandomGenerator generator)
    {
        if (__rate < 30)
        {
            // The product of the uniform numbers goes under exp(-rate) after as many numbers as the value (the method of Knuth).
            Double limit = Math.Exp(-__rate), product = generator.NextDouble();
            Int32 k = 0;

            while (product > limit)
            {
                product *= generator.NextDouble();
                k++;
            }

            return k;
        }

        // The transformed rejection with squeeze of Hormann (PTRS).
        Double b = 0.931 + 2.53 * Math.Sqrt(__rate);
        Double a = -0.059 + 0.02483 * b;
        Double invAlpha = 1.1239 + 1.1328 / (b - 3.4);
        Double vr = 0.9277 - 3.6224 / (b - 2);
        Double logRate = Math.Log(__rate);

        while (true)
        {
            Double u = generator.NextDouble() - 0.5;
            Double v = generator.NextDouble();
            Double us = 0.5 - Math.Abs(u);
            Int32 k = (Int32)Math.Floor((2 * a / us + b) * u + __rate + 0.43);

            if (us >= 0.07 && v <= vr)
                return k;

            if (k < 0 || (us < 0.013 && v > us))
                continue;

            if (Math.Log(v) + Math.Log(invAlpha) - Math.Log(a / (us * us) + b) <= -__rate + k * logRate - Special.LogGamma(k + 1.0))
                return k;
        }
    }

    private Double __rate;
}

////////// ////////// ////////// ////////// //////////

// The number of the trials until the first success (1, 2, 3 ...).
public sealed class Geometric : DiscreteDistribution
{
    public Geometric(Double p)
    {
        if (!(p > 0) || p > 1)
            throw new ArgumentException("the probability is more than 0, and not more than 1");

        __p = p;
    }

    public override Double Mean => 1 / __p;

    public override Double Variance => (1 - __p) / (__p * __p);

    public override Int32 Minimum => 1;

    public override Double Pmf(Int32 k) => k < 1? 0 : __p * Math.Pow(1 - __p, k - 1);

    public override Double Cdf(Int32 k) => k < 1? 0 : -Special.Expm1(k * Math.Log(1 - __p));

    public override Int32 Sample(RandomGenerator generator)
    {
        if (__p == 1)
            return 1;

        return 1 + (Int32)Math.Floor(Math.Log(generator.NextDoubleOpen()) / Math.Log(1 - __p));
    }

    private Double __p;
}
