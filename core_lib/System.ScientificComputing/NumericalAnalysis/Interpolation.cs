/*
 *  System.ScientificComputing.dll
 *
 *  Interpolator<T>: a function that goes through the points (x, y), made of one polynomial of the third degree (or of the first) for each interval between two points:
 *  Linear, the natural cubic spline (the second derivative is 0 at the ends), the clamped cubic spline (the slopes at the ends are given: C2, the smoothest), and Pchip (the
 *  cubic of Hermite with the slopes of Fritsch and Carlson: it keeps the shape of the data, no overshoot between the points that go up or down). Outside of the points
 *  the polynomial of the first or of the last interval goes on.
 */

import System;

namespace NumericalAnalysis;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class Interpolator<T> where T : IFloatingPointIeee754<T>
{
    private Interpolator(T[] x, T[] a, T[] b, T[] c, T[] d)
    {
        __x = x;
        __a = a;
        __b = b;
        __c = c;
        __d = d;
    }

    // The interval k is the polynomial a[k] + b[k] u + c[k] u^2 + d[k] u^3, u = x - x[k].

    private static Void __Check(NDArray<T> x, NDArray<T> y)
    {
        if (x.Rank != 1 || y.Rank != 1 || x.Length != y.Length)
            throw new ArgumentException("the points and the values are vectors of the same length");

        if (x.Length < 2)
            throw new ArgumentException("an interpolation needs two points at least");

        for (Int32 k = 1; k < x.Length; k++)
        {
            if (!(x[k] > x[k - 1]))
                throw new ArgumentException("the points must be in ascending order, without a repeat");
        }
    }

    // The straight lines between the points.
    public static Interpolator<T> Linear(NDArray<T> x, NDArray<T> y)
    {
        __Check(x, y);

        Int32 n = x.Length - 1;
        T[] px = x.ToArray(), a = new T[n], b = new T[n], c = new T[n], d = new T[n];

        for (Int32 k = 0; k < n; k++)
        {
            a[k] = y[k];
            b[k] = (y[k + 1] - y[k]) / (px[k + 1] - px[k]);
        }

        return new Interpolator<T>(px, a, b, c, d);
    }

    // The cubic spline with the second derivative that is 0 at the two ends.
    public static Interpolator<T> NaturalSpline(NDArray<T> x, NDArray<T> y) => __Spline(x, y, false, T.Zero, T.Zero);

    // The cubic spline with the slopes of the ends that are given.
    public static Interpolator<T> ClampedSpline(NDArray<T> x, NDArray<T> y, T leftSlope, T rightSlope) => __Spline(x, y, true, leftSlope, rightSlope);

    private static Interpolator<T> __Spline(NDArray<T> x, NDArray<T> y, Boolean clamped, T leftSlope, T rightSlope)
    {
        __Check(x, y);

        Int32 points = x.Length, n = points - 1;
        T[] px = x.ToArray(), py = y.ToArray();
        T[] h = new T[n], delta = new T[n];
        T two = T.One + T.One, three = two + T.One, six = three * two;

        for (Int32 k = 0; k < n; k++)
        {
            h[k] = px[k + 1] - px[k];
            delta[k] = (py[k + 1] - py[k]) / h[k];
        }

        // The second derivatives m: a tridiagonal system (the algorithm of Thomas).
        T[] lower = new T[points], diagonal = new T[points], upper = new T[points], rhs = new T[points];

        for (Int32 k = 1; k < n; k++)
        {
            lower[k] = h[k - 1];
            diagonal[k] = two * (h[k - 1] + h[k]);
            upper[k] = h[k];
            rhs[k] = six * (delta[k] - delta[k - 1]);
        }

        if (clamped)
        {
            diagonal[0] = two * h[0];
            upper[0] = h[0];
            rhs[0] = six * (delta[0] - leftSlope);
            lower[n] = h[n - 1];
            diagonal[n] = two * h[n - 1];
            rhs[n] = six * (rightSlope - delta[n - 1]);
        }
        else
        {
            diagonal[0] = T.One;
            diagonal[n] = T.One;
        }

        for (Int32 k = 1; k < points; k++)
        {
            T factor = lower[k] / diagonal[k - 1];
            diagonal[k] = diagonal[k] - factor * upper[k - 1];
            rhs[k] = rhs[k] - factor * rhs[k - 1];
        }

        T[] m = new T[points];
        m[n] = rhs[n] / diagonal[n];
        for (Int32 k = n - 1; k >= 0; k--)
            m[k] = (rhs[k] - upper[k] * m[k + 1]) / diagonal[k];

        T[] a = new T[n], b = new T[n], c = new T[n], d = new T[n];
        for (Int32 k = 0; k < n; k++)
        {
            a[k] = py[k];
            b[k] = delta[k] - h[k] * (two * m[k] + m[k + 1]) / six;
            c[k] = m[k] / two;
            d[k] = (m[k + 1] - m[k]) / (six * h[k]);
        }

        return new Interpolator<T>(px, a, b, c, d);
    }

    // The cubic of Hermite that keeps the shape of the data: it is monotone between the points where the data is, and it has no oscillation.
    public static Interpolator<T> Pchip(NDArray<T> x, NDArray<T> y)
    {
        __Check(x, y);

        Int32 points = x.Length, n = points - 1;
        T[] px = x.ToArray(), py = y.ToArray();
        T[] h = new T[n], delta = new T[n], slope = new T[points];
        T two = T.One + T.One, three = two + T.One;

        for (Int32 k = 0; k < n; k++)
        {
            h[k] = px[k + 1] - px[k];
            delta[k] = (py[k + 1] - py[k]) / h[k];
        }

        if (n == 1)
        {
            slope[0] = delta[0];
            slope[1] = delta[0];
        }
        else
        {
            for (Int32 k = 1; k < n; k++)
            {
                if (delta[k - 1] * delta[k] <= T.Zero)
                {
                    slope[k] = T.Zero;
                }
                else
                {
                    T w1 = two * h[k] + h[k - 1], w2 = h[k] + two * h[k - 1];
                    slope[k] = (w1 + w2) / (w1 / delta[k - 1] + w2 / delta[k]);
                }
            }

            slope[0] = __EndSlope(h[0], h[1], delta[0], delta[1]);
            slope[n] = __EndSlope(h[n - 1], h[n - 2], delta[n - 1], delta[n - 2]);
        }

        T[] a = new T[n], b = new T[n], c = new T[n], d = new T[n];
        for (Int32 k = 0; k < n; k++)
        {
            a[k] = py[k];
            b[k] = slope[k];
            c[k] = (three * delta[k] - two * slope[k] - slope[k + 1]) / h[k];
            d[k] = (slope[k] + slope[k + 1] - two * delta[k]) / (h[k] * h[k]);
        }

        return new Interpolator<T>(px, a, b, c, d);
    }

    // The slope at an end, with the three points (the formula of the second order that keeps the shape).
    private static T __EndSlope(T h0, T h1, T delta0, T delta1)
    {
        T two = T.One + T.One, three = two + T.One;
        T slope = ((two * h0 + h1) * delta0 - h0 * delta1) / (h0 + h1);

        if ((slope > T.Zero) != (delta0 > T.Zero) || slope == T.Zero)
            return T.Zero;

        if ((delta0 > T.Zero) != (delta1 > T.Zero) && T.Abs(slope) > three * T.Abs(delta0))
            return three * delta0;

        return slope;
    }

    ////////// ////////// ////////// ////////// //////////

    // The number of the points.
    public Int32 Count => __x.Length;

    // The interval that has the value (the first or the last one outside of the points).
    private Int32 __Find(T value)
    {
        Int32 low = 0, high = __x.Length - 2;

        while (low < high)
        {
            Int32 mid = (low + high + 1) / 2;
            if (__x[mid] <= value)
                low = mid;
            else
                high = mid - 1;
        }

        return low;
    }

    public T Evaluate(T x)
    {
        Int32 k = __Find(x);
        T u = x - __x[k];
        return __a[k] + u * (__b[k] + u * (__c[k] + u * __d[k]));
    }

    public NDArray<T> Evaluate(NDArray<T> x)
    {
        NDArray<T> result = new NDArray<T>(x.Shape);
        NDArray<T> flat = x.Copy().Reshape(x.Length);
        NDArray<T> target = result.Reshape(result.Length);

        for (Int32 k = 0; k < flat.Length; k++)
            target[k] = Evaluate(flat[k]);

        return result;
    }

    public T Derivative(T x)
    {
        Int32 k = __Find(x);
        T u = x - __x[k];
        T two = T.One + T.One, three = two + T.One;

        return __b[k] + u * (two * __c[k] + three * u * __d[k]);
    }

    public T SecondDerivative(T x)
    {
        Int32 k = __Find(x);
        T u = x - __x[k];
        T two = T.One + T.One, six = two * (two + T.One);

        return two * __c[k] + six * u * __d[k];
    }

    // The integral from a to b (exact for the polynomials of the pieces).
    public T Integrate(T a, T b)
    {
        if (b < a)
            return -Integrate(b, a);

        T total = T.Zero;
        Int32 first = __Find(a), last = __Find(b);

        for (Int32 k = first; k <= last; k++)
        {
            T low = k == first? a : __x[k];
            T high = k == last? b : __x[k + 1];
            total = total + __Antiderivative(k, high - __x[k]) - __Antiderivative(k, low - __x[k]);
        }

        return total;
    }

    private T __Antiderivative(Int32 k, T u)
    {
        T two = T.One + T.One, three = two + T.One, four = two + two;
        return u * (__a[k] + u * (__b[k] / two + u * (__c[k] / three + u * __d[k] / four)));
    }

    private T[] __x;
    private T[] __a;
    private T[] __b;
    private T[] __c;
    private T[] __d;
}
