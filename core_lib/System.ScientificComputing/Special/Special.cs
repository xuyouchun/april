/*
 *  System.ScientificComputing.dll
 *
 *  Special: the special functions of the mathematics, for Double: the gamma function and its logarithm, the beta function, the digamma, the error function (and the
 *  complement, and the inverse), the regularized incomplete gamma and beta functions (what the distributions of the probability are made of), the factorial and the binomial
 *  coefficient. The relative error is about 1e-14 (1e-15 for most values).
 */

import System;

namespace SpecialFunctions;

using System;

////////// ////////// ////////// ////////// //////////

public static class Special
{
    // The coefficients of the approximation of Lanczos (g = 7, 9 terms).
    private static Double[] __Lanczos = new Double[] {
        0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059, 12.507343278686905,
        -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7 };

    private const Double __SqrtTwoPi = 2.5066282746310002;
    private const Double __SqrtPi = 1.7724538509055159;

    // The gamma function: the integral of t^(x - 1) exp(-t) for t from 0 to infinity (x - 1)! for a whole x. It is infinite for the whole numbers that are 0 or less, and
    // for x that is more than 171.6.
    public static Double Gamma(Double x)
    {
        if (Double.IsNaN(x))
            return x;

        if (x == Math.Floor(x))
        {
            if (x <= 0)
                return Double.PositiveInfinity;

            // The factorials are the products (exact up to 22!).
            if (x <= 23)
            {
                Double product = 1;
                for (Int32 k = 2; k < (Int32)x; k++)
                    product *= k;

                return product;
            }
        }

        if (x < 0.5)
            return Math.PI / (Math.Sin(Math.PI * x) * Gamma(1 - x));

        if (x > 171.7)
            return Double.PositiveInfinity;

        Double z = x - 1;
        Double a = __Lanczos[0];
        Double t = z + 7.5;

        for (Int32 k = 1; k < 9; k++)
            a += __Lanczos[k] / (z + k);

        // t^(z + 0.5) exp(-t) is made in two parts: it does not overflow for the large numbers.
        Double half = Math.Pow(t, (z + 0.5) / 2);
        return __SqrtTwoPi * half * Math.Exp(-t) * half * a;
    }

    // The natural logarithm of the absolute value of the gamma function (it does not overflow).
    public static Double LogGamma(Double x)
    {
        if (Double.IsNaN(x))
            return x;

        if (x <= 0 && x == Math.Floor(x))
            return Double.PositiveInfinity;

        if (x < 0.5)
            return Math.Log(Math.PI / Math.Abs(Math.Sin(Math.PI * x))) - LogGamma(1 - x);

        Double z = x - 1;
        Double a = __Lanczos[0];
        Double t = z + 7.5;

        for (Int32 k = 1; k < 9; k++)
            a += __Lanczos[k] / (z + k);

        return Math.Log(__SqrtTwoPi) + (z + 0.5) * Math.Log(t) - t + Math.Log(a);
    }

    // exp(x) - 1, without the loss of the digits for a small x.
    public static Double Expm1(Double x)
    {
        if (Math.Abs(x) > 0.5)
            return Math.Exp(x) - 1;

        // The series of Taylor: the terms fall fast for |x| <= 0.5.
        Double term = x, sum = x;
        for (Int32 n = 2; n < 30; n++)
        {
            term *= x / n;
            sum += term;

            if (Math.Abs(term) < Math.Abs(sum) * 1e-17)
                break;
        }

        return sum;
    }

    public static Double Beta(Double a, Double b) => Math.Exp(LogGamma(a) + LogGamma(b) - LogGamma(a + b));

    public static Double LogBeta(Double a, Double b) => LogGamma(a) + LogGamma(b) - LogGamma(a + b);

    // The derivative of the logarithm of the gamma function.
    public static Double Digamma(Double x)
    {
        if (Double.IsNaN(x) || (x <= 0 && x == Math.Floor(x)))
            return Double.NaN;

        // The reflection for the negative numbers.
        if (x < 0)
            return Digamma(1 - x) - Math.PI / Math.Tan(Math.PI * x);

        // psi(x) = psi(x + 1) - 1 / x, until x is large; then the asymptotic series.
        Double result = 0;
        while (x < 10)
        {
            result -= 1 / x;
            x += 1;
        }

        Double inverse = 1 / x, square = inverse * inverse;
        result += Math.Log(x) - 0.5 * inverse
                - square * (1.0 / 12 - square * (1.0 / 120 - square * (1.0 / 252 - square * (1.0 / 240 - square * (1.0 / 132 - square * (691.0 / 32760 - square / 12))))));

        return result;
    }

    // n! as a Double (exact up to 22).
    public static Double Factorial(Int32 n)
    {
        if (n < 0)
            throw new ArgumentException("the factorial of a negative number");

        if (n > 170)
            return Double.PositiveInfinity;

        Double result = 1;
        for (Int32 k = 2; k <= n; k++)
            result *= k;

        return result;
    }

    // The number of the ways to take k of n.
    public static Double Binomial(Int32 n, Int32 k)
    {
        if (k < 0 || k > n)
            return 0;

        if (k > n - k)
            k = n - k;

        Double result = 1;
        for (Int32 i = 1; i <= k; i++)
            result = result * (n - k + i) / i;

        return Math.Round(result);
    }

    ////////// ////////// ////////// ////////// //////////
    // The error function

    // 2 / sqrt(pi) the integral of exp(-t^2) from 0 to x.
    public static Double Erf(Double x)
    {
        if (Double.IsNaN(x))
            return x;

        Double a = Math.Abs(x);
        Double result = a < 1.5? __ErfSeries(a) : 1 - __ErfcFraction(a);

        return x < 0? -result : result;
    }

    // 1 - erf(x), without the loss of the precision for the large x.
    public static Double Erfc(Double x)
    {
        if (Double.IsNaN(x))
            return x;

        if (x < 0)
            return 2 - Erfc(-x);

        return x < 1.5? 1 - __ErfSeries(x) : __ErfcFraction(x);
    }

    // The series with the terms that are all positive: erf(x) = 2 / sqrt(pi) exp(-x^2) sum 2^n x^(2n + 1) / (1 3 5 ... (2n + 1)).
    private static Double __ErfSeries(Double x)
    {
        Double term = x, sum = x, square = x * x;

        for (Int32 n = 1; n < 200; n++)
        {
            term *= 2 * square / (2 * n + 1);
            sum += term;

            if (term < sum * 1e-17)
                break;
        }

        return 2 / __SqrtPi * Math.Exp(-square) * sum;
    }

    // The continued fraction of erfc for x >= 1.5: exp(-x^2) / sqrt(pi) / (x + (1/2) / (x + 1 / (x + (3/2) / (x + ...)))).
    private static Double __ErfcFraction(Double x)
    {
        if (x > 27)
            return 0;

        Double fraction = x;
        for (Int32 k = 150; k >= 1; k--)
            fraction = x + (k / 2.0) / fraction;

        return Math.Exp(-x * x) / __SqrtPi / fraction;
    }

    // The x that makes erf(x) = y, for y in ]-1, 1[.
    public static Double ErfInv(Double y)
    {
        if (Double.IsNaN(y) || y < -1 || y > 1)
            return Double.NaN;

        if (y == 1)
            return Double.PositiveInfinity;

        if (y == -1)
            return Double.NegativeInfinity;

        if (y == 0)
            return 0;

        // The approximation of Winitzki (an error of 2e-3), then the steps of Halley on erf(x) - y.
        Double c = 2 / (Math.PI * 0.147);
        Double ln = Math.Log((1 - y) * (1 + y));
        Double u = c + ln / 2;
        Double x = Math.Sqrt(Math.Sqrt(u * u - ln / 0.147) - u);

        if (y < 0)
            x = -x;

        // The refinement: the method of Halley (the second derivative of erf is -2 x times the first).
        for (Int32 k = 0; k < 4; k++)
        {
            Double error = (y > 0? Erf(x) - y : Erf(x) - y);

            // Near 1 the difference of erf and y would lose the digits: the complement is used.
            if (Math.Abs(y) > 0.9)
                error = y > 0? (1 - y) - Erfc(x) : -((1 + y) - Erfc(-x));

            Double slope = 2 / __SqrtPi * Math.Exp(-x * x);
            x -= error / (slope + x * error);
        }

        return x;
    }

    ////////// ////////// ////////// ////////// //////////
    // The incomplete functions

    // The regularized lower incomplete gamma function P(a, x): the integral of t^(a - 1) exp(-t) from 0 to x, divided by gamma(a); from 0 to 1.
    public static Double GammaP(Double a, Double x)
    {
        if (a <= 0 || x < 0 || Double.IsNaN(a) || Double.IsNaN(x))
            return Double.NaN;

        if (x == 0)
            return 0;

        return x < a + 1? __GammaSeries(a, x) : 1 - __GammaFraction(a, x);
    }

    // The regularized upper one: 1 - P(a, x), without the loss of the precision.
    public static Double GammaQ(Double a, Double x)
    {
        if (a <= 0 || x < 0 || Double.IsNaN(a) || Double.IsNaN(x))
            return Double.NaN;

        if (x == 0)
            return 1;

        return x < a + 1? 1 - __GammaSeries(a, x) : __GammaFraction(a, x);
    }

    private static Double __GammaSeries(Double a, Double x)
    {
        Double ap = a, sum = 1 / a, term = sum;

        for (Int32 n = 0; n < 1000; n++)
        {
            ap += 1;
            term *= x / ap;
            sum += term;

            if (Math.Abs(term) < Math.Abs(sum) * 1e-16)
                break;
        }

        return sum * Math.Exp(-x + a * Math.Log(x) - LogGamma(a));
    }

    // The continued fraction (the method of Lentz).
    private static Double __GammaFraction(Double a, Double x)
    {
        Double tiny = 1e-300;
        Double b = x + 1 - a, c = 1 / tiny, d = 1 / b, h = d;

        for (Int32 i = 1; i < 1000; i++)
        {
            Double an = -i * (i - a);
            b += 2;
            d = an * d + b;
            if (Math.Abs(d) < tiny)
                d = tiny;

            c = b + an / c;
            if (Math.Abs(c) < tiny)
                c = tiny;

            d = 1 / d;
            Double delta = d * c;
            h *= delta;

            if (Math.Abs(delta - 1) < 1e-16)
                break;
        }

        return Math.Exp(-x + a * Math.Log(x) - LogGamma(a)) * h;
    }

    // The regularized incomplete beta function I_x(a, b): from 0 to 1 for x in [0, 1].
    public static Double BetaI(Double a, Double b, Double x)
    {
        if (a <= 0 || b <= 0 || x < 0 || x > 1 || Double.IsNaN(x))
            return Double.NaN;

        if (x == 0 || x == 1)
            return x;

        Double front = Math.Exp(a * Math.Log(x) + b * Math.Log(1 - x) - LogBeta(a, b));

        // The fraction converges fast when x is less than (a + 1) / (a + b + 2); else the symmetry is used.
        if (x < (a + 1) / (a + b + 2))
            return front * __BetaFraction(a, b, x) / a;

        return 1 - front * __BetaFraction(b, a, 1 - x) / b;
    }

    private static Double __BetaFraction(Double a, Double b, Double x)
    {
        Double tiny = 1e-300;
        Double qab = a + b, qap = a + 1, qam = a - 1;
        Double c = 1, d = 1 - qab * x / qap;

        if (Math.Abs(d) < tiny)
            d = tiny;

        d = 1 / d;
        Double h = d;

        for (Int32 m = 1; m < 1000; m++)
        {
            Int32 m2 = 2 * m;
            Double aa = m * (b - m) * x / ((qam + m2) * (a + m2));

            d = 1 + aa * d;
            if (Math.Abs(d) < tiny)
                d = tiny;

            c = 1 + aa / c;
            if (Math.Abs(c) < tiny)
                c = tiny;

            d = 1 / d;
            h *= d * c;

            aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2));
            d = 1 + aa * d;
            if (Math.Abs(d) < tiny)
                d = tiny;

            c = 1 + aa / c;
            if (Math.Abs(c) < tiny)
                c = tiny;

            d = 1 / d;
            Double delta = d * c;
            h *= delta;

            if (Math.Abs(delta - 1) < 1e-16)
                break;
        }

        return h;
    }
}
