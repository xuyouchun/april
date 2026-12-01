/*
 *  System.ScientificComputing.dll
 *
 *  Roots: the zeros of a function of one variable (bisection, Brent, Newton, secant) and Differentiation: the derivative, the gradient and the Jacobian by
 *  finite differences. The functions are delegates (Func<T, T>), T is Single or Double.
 */

import System;

namespace NumericalAnalysis;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public static class Roots
{
    private static T __Tolerance<T>() where T : IFloatingPointIeee754<T> => Kernels.Epsilon<T>() * T.CreateChecked(4);

    // The zero of the function between a and b, where it has opposite signs: the interval is cut in two until it is not more than the tolerance (slow, sure).
    public static T Bisect<T>(Func<T, T> f, T a, T b, T tolerance) where T : IFloatingPointIeee754<T>
    {
        T fa = f(a), fb = f(b);

        if (fa == T.Zero)
            return a;

        if (fb == T.Zero)
            return b;

        if ((fa < T.Zero) == (fb < T.Zero))
            throw new ArgumentException("the function has the same sign at the two ends");

        T two = T.One + T.One;

        for (Int32 k = 0; k < 2000; k++)
        {
            T mid = (a + b) / two;
            T fm = f(mid);

            if (fm == T.Zero || T.Abs(b - a) / two <= tolerance)
                return mid;

            if ((fa < T.Zero) != (fm < T.Zero))
            {
                b = mid;
                fb = fm;
            }
            else
            {
                a = mid;
                fa = fm;
            }
        }

        return (a + b) / two;
    }

    public static T Bisect<T>(Func<T, T> f, T a, T b) where T : IFloatingPointIeee754<T> => Bisect(f, a, b, __Tolerance<T>());

    // The zero of the function between a and b, where it has opposite signs: the method of Brent (the bisection, the secant and the inverse quadratic
    // interpolation): it is as sure as the bisection and as fast as the secant, the zero found is within the tolerance.
    public static T Brent<T>(Func<T, T> f, T a, T b, T tolerance) where T : IFloatingPointIeee754<T>
    {
        T eps = Kernels.Epsilon<T>();
        T two = T.One + T.One, three = two + T.One;

        T fa = f(a), fb = f(b);

        if (fa == T.Zero)
            return a;

        if (fb == T.Zero)
            return b;

        if ((fa < T.Zero) == (fb < T.Zero))
            throw new ArgumentException("the function has the same sign at the two ends");

        T c = b, fc = fb;
        T d = T.Zero, e = T.Zero;

        for (Int32 iteration = 0; iteration < 500; iteration++)
        {
            if ((fb > T.Zero && fc > T.Zero) || (fb < T.Zero && fc < T.Zero))
            {
                c = a;
                fc = fa;
                d = b - a;
                e = d;
            }

            if (T.Abs(fc) < T.Abs(fb))
            {
                a = b;
                b = c;
                c = a;
                fa = fb;
                fb = fc;
                fc = fa;
            }

            T tol1 = two * eps * T.Abs(b) + tolerance / two;
            T xm = (c - b) / two;

            if (T.Abs(xm) <= tol1 || fb == T.Zero)
                return b;

            if (T.Abs(e) >= tol1 && T.Abs(fa) > T.Abs(fb))
            {
                T s = fb / fa;
                T p, q;

                if (a == c)
                {
                    p = two * xm * s;
                    q = T.One - s;
                }
                else
                {
                    q = fa / fc;
                    T r = fb / fc;
                    p = s * (two * xm * q * (q - r) - (b - a) * (r - T.One));
                    q = (q - T.One) * (r - T.One) * (s - T.One);
                }

                if (p > T.Zero)
                    q = -q;

                p = T.Abs(p);

                T min1 = three * xm * q - T.Abs(tol1 * q);
                T min2 = T.Abs(e * q);

                if (two * p < (min1 < min2? min1 : min2))
                {
                    e = d;
                    d = p / q;
                }
                else
                {
                    d = xm;
                    e = d;
                }
            }
            else
            {
                d = xm;
                e = d;
            }

            a = b;
            fa = fb;

            if (T.Abs(d) > tol1)
                b = b + d;
            else
                b = b + (xm >= T.Zero? tol1 : -tol1);

            fb = f(b);
        }

        throw new InvalidOperationException("the method of Brent does not converge");
    }

    public static T Brent<T>(Func<T, T> f, T a, T b) where T : IFloatingPointIeee754<T> => Brent(f, a, b, __Tolerance<T>());

    // The zero near x0 by the method of Newton: the derivative is given.
    public static T Newton<T>(Func<T, T> f, Func<T, T> derivative, T x0, T tolerance, Int32 maxIterations) where T : IFloatingPointIeee754<T>
    {
        T x = x0;

        for (Int32 k = 0; k < maxIterations; k++)
        {
            T fx = f(x);
            if (fx == T.Zero)
                return x;

            T slope = derivative(x);
            if (slope == T.Zero)
                throw new InvalidOperationException("the derivative is 0");

            T step = fx / slope;
            x = x - step;

            if (T.Abs(step) <= tolerance * (T.One + T.Abs(x)))
                return x;
        }

        throw new InvalidOperationException("the method of Newton does not converge");
    }

    public static T Newton<T>(Func<T, T> f, Func<T, T> derivative, T x0) where T : IFloatingPointIeee754<T> => Newton(f, derivative, x0, __Tolerance<T>(), 100);

    // The derivative is made by finite differences.
    public static T Newton<T>(Func<T, T> f, T x0) where T : IFloatingPointIeee754<T>
    {
        NumericDerivative<T> derivative = new NumericDerivative<T>(f);
        return Newton(f, derivative.At, x0, __Tolerance<T>() * T.CreateChecked(100), 100);
    }

    // The zero near x0 and x1 by the secant method: no derivative.
    public static T Secant<T>(Func<T, T> f, T x0, T x1, T tolerance, Int32 maxIterations) where T : IFloatingPointIeee754<T>
    {
        T f0 = f(x0), f1 = f(x1);

        for (Int32 k = 0; k < maxIterations; k++)
        {
            if (f1 == T.Zero)
                return x1;

            if (f1 == f0)
                throw new InvalidOperationException("the secant is horizontal");

            T x2 = x1 - f1 * (x1 - x0) / (f1 - f0);
            x0 = x1;
            f0 = f1;
            x1 = x2;
            f1 = f(x1);

            if (T.Abs(x1 - x0) <= tolerance * (T.One + T.Abs(x1)))
                return x1;
        }

        throw new InvalidOperationException("the secant method does not converge");
    }

    public static T Secant<T>(Func<T, T> f, T x0, T x1) where T : IFloatingPointIeee754<T> => Secant(f, x0, x1, __Tolerance<T>(), 100);
}

////////// ////////// ////////// ////////// //////////

// The derivative of a function by the finite differences, as a function (a method of an object: the lambdas of generic methods are not made yet).
internal sealed class NumericDerivative<T> where T : IFloatingPointIeee754<T>
{
    public NumericDerivative(Func<T, T> f)
    {
        __f = f;
    }

    public T At(T x) => Differentiation.Derivative(__f, x);

    private Func<T, T> __f;
}

////////// ////////// ////////// ////////// //////////

public static class Differentiation
{
    // The derivative at x by the central difference: the step is the cube root of the epsilon of the type times the size of x, which keeps the sum of the error of the
    // formula and of the error of the rounding the smallest.
    public static T Derivative<T>(Func<T, T> f, T x) where T : IFloatingPointIeee754<T>
    {
        T h = T.Cbrt(Kernels.Epsilon<T>()) * (T.Abs(x) > T.One? T.Abs(x) : T.One);
        T two = T.One + T.One;

        return (f(x + h) - f(x - h)) / (two * h);
    }

    // The second derivative by the central difference.
    public static T SecondDerivative<T>(Func<T, T> f, T x) where T : IFloatingPointIeee754<T>
    {
        T h = T.Pow(Kernels.Epsilon<T>(), T.One / (T.One + T.One + T.One + T.One)) * (T.Abs(x) > T.One? T.Abs(x) : T.One);
        T two = T.One + T.One;

        return (f(x + h) - two * f(x) + f(x - h)) / (h * h);
    }

    // The partial derivatives of a function of many variables at x (an array of the variables), by the central differences.
    public static NDArray<T> Gradient<T>(Func<T, NDArray<T>> f, NDArray<T> x) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> point = x.Copy();
        NDArray<T> result = new NDArray<T>(x.Length);
        T cbrt = T.Cbrt(Kernels.Epsilon<T>());
        T two = T.One + T.One;

        for (Int32 k = 0; k < x.Length; k++)
        {
            T original = point[k];
            T h = cbrt * (T.Abs(original) > T.One? T.Abs(original) : T.One);

            point[k] = original + h;
            T up = f(point);
            point[k] = original - h;
            T down = f(point);
            point[k] = original;

            result[k] = (up - down) / (two * h);
        }

        return result;
    }

    // The matrix of the partial derivatives of a function of many variables that has many values (m x n): column j is the derivative by the variable j.
    public static NDArray<T> Jacobian<T>(Func<NDArray<T>, NDArray<T>> f, NDArray<T> x) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> point = x.Copy();
        NDArray<T> first = f(point);
        NDArray<T> result = new NDArray<T>(first.Length, x.Length);
        T sqrtEps = T.Sqrt(Kernels.Epsilon<T>());

        for (Int32 j = 0; j < x.Length; j++)
        {
            T original = point[j];
            T h = sqrtEps * (T.Abs(original) > T.One? T.Abs(original) : T.One);

            point[j] = original + h;
            NDArray<T> moved = f(point);
            point[j] = original;

            for (Int32 i = 0; i < first.Length; i++)
                result[i, j] = (moved.Get(i) - first.Get(i)) / h;
        }

        return result;
    }
}
