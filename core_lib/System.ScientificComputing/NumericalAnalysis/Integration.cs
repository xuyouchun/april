/*
 *  System.ScientificComputing.dll
 *
 *  Integration: the integral of a function of one variable. Quad is adaptive: the rule of Gauss-Kronrod of 15 points (it gives the value and an estimate of its error)
 *  on an interval, the interval that has the largest error is cut in two until the total error is small (the method of QUADPACK qags without the extrapolation); an
 *  infinite interval is brought to (0, 1) by a change of the variable. Romberg and Simpson are for the smooth functions, Trapezoid is for the samples.
 */

import System;

namespace NumericalAnalysis;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class QuadResult<T> where T : IFloatingPointIeee754<T>
{
    internal QuadResult(T value, T error, Int32 evaluations, Boolean converged)
    {
        Value = value;
        Error = error;
        Evaluations = evaluations;
        Converged = converged;
    }

    // The integral.
    public T Value { get; private set; }

    // The estimate of the error: the integral is within it (when the function is smooth enough).
    public T Error { get; private set; }

    // The number of the values of the function that were calculated.
    public Int32 Evaluations { get; private set; }

    // Whether the error is within the tolerances (not when the intervals were too many).
    public Boolean Converged { get; private set; }
}

////////// ////////// ////////// ////////// //////////

// x = t / (1 - t) from 0, or the opposite from the end: the half line (0, 1) that the function is changed to.
internal sealed class HalfLine<T> where T : IFloatingPointIeee754<T>
{
    public HalfLine(Func<T, T> f, T origin, Boolean towardsMinus)
    {
        __f = f;
        __origin = origin;
        __sign = towardsMinus? -T.One : T.One;
    }

    public T At(T t)
    {
        T u = T.One - t;
        return __f(__origin + __sign * t / u) / (u * u);
    }

    private Func<T, T> __f;
    private T __origin;
    private T __sign;
}

// x = t / (1 - t^2): the whole line becomes (-1, 1).
internal sealed class WholeLine<T> where T : IFloatingPointIeee754<T>
{
    public WholeLine(Func<T, T> f)
    {
        __f = f;
    }

    public T At(T t)
    {
        T u = T.One - t * t;
        return __f(t / u) * (T.One + t * t) / (u * u);
    }

    private Func<T, T> __f;
}

////////// ////////// ////////// ////////// //////////

public static class Integration
{
    // The nodes and the weights of the rule of Gauss-Kronrod of 15 points (7 of the Gauss rule), as QUADPACK has them.
    private static Double[] __NodesK = new Double[] {
        0.991455371120812639206854697526329, 0.949107912342758524526189684047851, 0.864864423359769072789712788640926,
        0.741531185599394439863864773280788, 0.586087235467691130294144838258730, 0.405845151377397166906606412076961,
        0.207784955007898467600689403773245, 0.000000000000000000000000000000000 };

    private static Double[] __WeightsK = new Double[] {
        0.022935322010529224963732008058970, 0.063092092629978553290700663189204, 0.104790010322250183839876322541518,
        0.140653259715525918745189590510238, 0.169004726639267902826583426598550, 0.190350578064785409913256402421014,
        0.204432940075298892414161999234649, 0.209482141084727828012999174891714 };

    private static Double[] __WeightsG = new Double[] {
        0.129484966168869693270611432679082, 0.279705391489276667901467771423780, 0.381830050505118944950369775488975, 0.417959183673469387755102040816327 };

    // The rule on [a, b]: the value and the estimate of the error.
    private static Void __Gk15<T>(Func<T, T> f, T a, T b, out T result, out T error) where T : IFloatingPointIeee754<T>
    {
        T center = (a + b) / (T.One + T.One);
        T half = (b - a) / (T.One + T.One);
        T halfAbs = T.Abs(half);

        T fc = f(center);
        T resg = fc * T.CreateChecked(__WeightsG[3]);
        T resk = fc * T.CreateChecked(__WeightsK[7]);
        T resabs = T.Abs(resk);

        T[] fv1 = new T[7];
        T[] fv2 = new T[7];

        for (Int32 j = 0; j < 3; j++)
        {
            Int32 jt = 2 * j + 1;
            T absc = half * T.CreateChecked(__NodesK[jt]);
            T f1 = f(center - absc), f2 = f(center + absc);

            fv1[jt] = f1;
            fv2[jt] = f2;

            T sum = f1 + f2;
            resg = resg + T.CreateChecked(__WeightsG[j]) * sum;
            resk = resk + T.CreateChecked(__WeightsK[jt]) * sum;
            resabs = resabs + T.CreateChecked(__WeightsK[jt]) * (T.Abs(f1) + T.Abs(f2));
        }

        for (Int32 j = 0; j < 4; j++)
        {
            Int32 jt = 2 * j;
            T absc = half * T.CreateChecked(__NodesK[jt]);
            T f1 = f(center - absc), f2 = f(center + absc);

            fv1[jt] = f1;
            fv2[jt] = f2;

            resk = resk + T.CreateChecked(__WeightsK[jt]) * (f1 + f2);
            resabs = resabs + T.CreateChecked(__WeightsK[jt]) * (T.Abs(f1) + T.Abs(f2));
        }

        T mean = resk / (T.One + T.One);
        T resasc = T.CreateChecked(__WeightsK[7]) * T.Abs(fc - mean);

        for (Int32 j = 0; j < 7; j++)
            resasc = resasc + T.CreateChecked(__WeightsK[j]) * (T.Abs(fv1[j] - mean) + T.Abs(fv2[j] - mean));

        result = resk * half;
        resabs = resabs * halfAbs;
        resasc = resasc * halfAbs;

        T abserr = T.Abs((resk - resg) * half);
        T epmach = Kernels.Epsilon<T>();

        if (resasc != T.Zero && abserr != T.Zero)
        {
            T scale = T.Pow(T.CreateChecked(200) * abserr / resasc, T.CreateChecked(1.5));
            abserr = resasc * (scale < T.One? scale : T.One);
        }

        if (resabs > T.CreateChecked(1e-290) / (T.CreateChecked(50) * epmach))
        {
            T floor = epmach * T.CreateChecked(50) * resabs;
            abserr = floor > abserr? floor : abserr;
        }

        error = abserr;
    }

    // The integral of the function from a to b (a and b can be infinite), with the tolerance of the absolute error and of the relative error (the work stops when the error
    // estimate is below one of them), and the most intervals that are made.
    public static QuadResult<T> Quad<T>(Func<T, T> f, T a, T b, T absoluteTolerance, T relativeTolerance, Int32 maxIntervals) where T : IFloatingPointIeee754<T>
    {
        if (T.IsNaN(a) || T.IsNaN(b))
            throw new ArgumentException("the limits are not numbers");

        if (a == b)
            return new QuadResult<T>(T.Zero, T.Zero, 0, true);

        // The limits are in order: the integral of the opposite way is the opposite.
        if (b < a)
        {
            QuadResult<T> reverse = Quad(f, b, a, absoluteTolerance, relativeTolerance, maxIntervals);
            return new QuadResult<T>(-reverse.Value, reverse.Error, reverse.Evaluations, reverse.Converged);
        }

        Boolean lowInfinite = T.IsInfinity(a), highInfinite = T.IsInfinity(b);

        if (lowInfinite && highInfinite)
        {
            WholeLine<T> whole = new WholeLine<T>(f);
            return Quad<T>(whole.At, -T.One, T.One, absoluteTolerance, relativeTolerance, maxIntervals);
        }

        if (highInfinite)
        {
            HalfLine<T> half = new HalfLine<T>(f, a, false);
            return Quad<T>(half.At, T.Zero, T.One, absoluteTolerance, relativeTolerance, maxIntervals);
        }

        if (lowInfinite)
        {
            HalfLine<T> half = new HalfLine<T>(f, b, true);
            return Quad<T>(half.At, T.Zero, T.One, absoluteTolerance, relativeTolerance, maxIntervals);
        }

        T[] lows = new T[maxIntervals + 1], highs = new T[maxIntervals + 1], values = new T[maxIntervals + 1], errors = new T[maxIntervals + 1];
        Int32 count = 1;
        lows[0] = a;
        highs[0] = b;
        __Gk15(f, a, b, out values[0], out errors[0]);

        T total = values[0], totalError = errors[0];
        Int32 evaluations = 15;
        T two = T.One + T.One;

        while (count <= maxIntervals)
        {
            T limit = absoluteTolerance > relativeTolerance * T.Abs(total)? absoluteTolerance : relativeTolerance * T.Abs(total);
            if (totalError <= limit)
                return new QuadResult<T>(total, totalError, evaluations, true);

            if (count == maxIntervals)
                break;

            // The interval that has the largest error is cut in two.
            Int32 worst = 0;
            for (Int32 k = 1; k < count; k++)
            {
                if (errors[k] > errors[worst])
                    worst = k;
            }

            T mid = (lows[worst] + highs[worst]) / two;

            // The interval is too small to be cut: no more precision is possible.
            if (!(lows[worst] < mid) || !(mid < highs[worst]))
                break;

            T lowValue, lowError, highValue, highError;
            __Gk15(f, lows[worst], mid, out lowValue, out lowError);
            __Gk15(f, mid, highs[worst], out highValue, out highError);
            evaluations += 30;

            total = total - values[worst] + lowValue + highValue;

            highs[count] = highs[worst];
            lows[count] = mid;
            values[count] = highValue;
            errors[count] = highError;

            highs[worst] = mid;
            values[worst] = lowValue;
            errors[worst] = lowError;
            count++;

            // The sums are made again from time to time: the rounding of the changes does not grow.
            T sum = T.Zero, sumError = T.Zero;
            for (Int32 k = 0; k < count; k++)
            {
                sum = sum + values[k];
                sumError = sumError + errors[k];
            }

            total = sum;
            totalError = sumError;
        }

        return new QuadResult<T>(total, totalError, evaluations, totalError <= (absoluteTolerance > relativeTolerance * T.Abs(total)? absoluteTolerance : relativeTolerance * T.Abs(total)));
    }

    // The tolerances are the ones that the epsilon of the type gives (a relative error of eps^0.75: 2e-12 for Double).
    public static QuadResult<T> Quad<T>(Func<T, T> f, T a, T b) where T : IFloatingPointIeee754<T>
    {
        T tolerance = T.Pow(Kernels.Epsilon<T>(), T.CreateChecked(0.75));
        return Quad(f, a, b, tolerance, tolerance, 800);
    }

    // The value of the integral (see Quad for the error).
    public static T Integral<T>(Func<T, T> f, T a, T b) where T : IFloatingPointIeee754<T> => Quad(f, a, b).Value;

    // The integral by the method of Romberg: the trapezoid rule with the steps that are cut in two, and the extrapolation of Richardson. It is very fast for a function that
    // is smooth (analytic) on [a, b], and wrong for one that is not (a corner, a singularity).
    public static T Romberg<T>(Func<T, T> f, T a, T b, T tolerance, Int32 maxLevels) where T : IFloatingPointIeee754<T>
    {
        T two = T.One + T.One;
        T[] previous = new T[maxLevels];
        T[] current = new T[maxLevels];

        T h = b - a;
        previous[0] = h * (f(a) + f(b)) / two;

        for (Int32 level = 1; level < maxLevels; level++)
        {
            h = h / two;
            Int32 points = 1 << (level - 1);

            T sum = T.Zero;
            for (Int32 k = 0; k < points; k++)
                sum = sum + f(a + h * T.CreateChecked(2 * k + 1));

            current[0] = previous[0] / two + h * sum;

            T factor = T.One;
            for (Int32 m = 1; m <= level; m++)
            {
                factor = factor * T.CreateChecked(4);
                current[m] = current[m - 1] + (current[m - 1] - previous[m - 1]) / (factor - T.One);
            }

            if (level > 2 && T.Abs(current[level] - previous[level - 1]) <= tolerance * T.Abs(current[level]) + tolerance)
                return current[level];

            T[] swap = previous;
            previous = current;
            current = swap;
        }

        throw new InvalidOperationException("the method of Romberg does not converge");
    }

    public static T Romberg<T>(Func<T, T> f, T a, T b) where T : IFloatingPointIeee754<T> => Romberg(f, a, b, T.Pow(Kernels.Epsilon<T>(), T.CreateChecked(0.75)), 22);

    // The composite rule of Simpson with n intervals (n is made even).
    public static T Simpson<T>(Func<T, T> f, T a, T b, Int32 n) where T : IFloatingPointIeee754<T>
    {
        if (n < 2)
            n = 2;

        if (n % 2 != 0)
            n++;

        T h = (b - a) / T.CreateChecked(n);
        T sum = f(a) + f(b);

        for (Int32 k = 1; k < n; k++)
            sum = sum + f(a + h * T.CreateChecked(k)) * (k % 2 == 1? T.CreateChecked(4) : T.CreateChecked(2));

        return sum * h / T.CreateChecked(3);
    }

    // The integral of samples y of the points x (the trapezoid rule; the points are in order).
    public static T Trapezoid<T>(NDArray<T> y, NDArray<T> x) where T : IFloatingPointIeee754<T>
    {
        if (y.Rank != 1 || x.Rank != 1 || y.Length != x.Length)
            throw new ArgumentException("the samples and the points are vectors of the same length");

        T two = T.One + T.One;
        T total = T.Zero;

        for (Int32 k = 1; k < y.Length; k++)
            total = total + (x[k] - x[k - 1]) * (y[k] + y[k - 1]) / two;

        return total;
    }

    // The integral of samples that are at the distance dx.
    public static T Trapezoid<T>(NDArray<T> y, T dx) where T : IFloatingPointIeee754<T>
    {
        if (y.Rank != 1)
            throw new ArgumentException("the samples are a vector");

        if (y.Length < 2)
            return T.Zero;

        T total = (y[0] + y[y.Length - 1]) / (T.One + T.One);
        for (Int32 k = 1; k < y.Length - 1; k++)
            total = total + y[k];

        return total * dx;
    }
}
