/*
 *  System.ScientificComputing.dll
 *
 *  Optimization: the minimum of a function. Of one variable: the golden section and the method of Brent (the parabolas); of many variables: Nelder-Mead (no derivative),
 *  BFGS (the gradient is given, or found by finite differences) and Levenberg-Marquardt for the least squares of residuals (the fit of a model to data). A function of many
 *  variables takes an NDArray<T> of the variables and gives a number: Func<T, NDArray<T>> (the type of the result is the first param of Func).
 */

import System;

namespace NumericalAnalysis;

using System;
using System.Numerics;
using System.ScientificComputing.LinearAlgebra;


////////// ////////// ////////// ////////// //////////

public sealed class OptimizeResult<T> where T : IFloatingPointIeee754<T>
{
    internal OptimizeResult(NDArray<T> x, T value, Int32 iterations, Int32 evaluations, Boolean converged)
    {
        X = x;
        Value = value;
        Iterations = iterations;
        Evaluations = evaluations;
        Converged = converged;
    }

    // The point where the minimum is.
    public NDArray<T> X { get; private set; }

    // The value of the function there.
    public T Value { get; private set; }

    public Int32 Iterations { get; private set; }

    // The number of the values of the function that were calculated.
    public Int32 Evaluations { get; private set; }

    // Whether the method stopped because the tolerances were reached (not because of the most iterations).
    public Boolean Converged { get; private set; }
}

////////// ////////// ////////// ////////// //////////

public static class Optimization
{
    // The minimum of a function that has one minimum on [a, b]: the interval is cut by the golden ratio (it is slow, and it never fails).
    public static T GoldenSection<T>(Func<T, T> f, T a, T b, T tolerance) where T : IFloatingPointIeee754<T>
    {
        T ratio = (T.Sqrt(T.CreateChecked(5)) - T.One) / (T.One + T.One);
        T c = b - ratio * (b - a), d = a + ratio * (b - a);
        T fc = f(c), fd = f(d);

        for (Int32 k = 0; k < 500 && T.Abs(b - a) > tolerance; k++)
        {
            if (fc < fd)
            {
                b = d;
                d = c;
                fd = fc;
                c = b - ratio * (b - a);
                fc = f(c);
            }
            else
            {
                a = c;
                c = d;
                fc = fd;
                d = a + ratio * (b - a);
                fd = f(d);
            }
        }

        return (a + b) / (T.One + T.One);
    }

    // The minimum of a function on [a, b] by the method of Brent (the parabola through the three best points, and the golden section when it is not good): fast for a function that
    // is smooth near the minimum. The precision is about the square root of the epsilon of the type (the function is flat there).
    public static T Brent<T>(Func<T, T> f, T a, T b, T tolerance) where T : IFloatingPointIeee754<T>
    {
        T golden = (T.Sqrt(T.CreateChecked(5)) - T.One) / (T.One + T.One);
        golden = T.One - golden;

        T two = T.One + T.One;
        T eps = Kernels.Epsilon<T>();
        T zeps = eps * T.CreateChecked(1e-3);

        T x = a + golden * (b - a), w = x, v = x;
        T fx = f(x), fw = fx, fv = fx;
        T d = T.Zero, e = T.Zero;

        for (Int32 iteration = 0; iteration < 500; iteration++)
        {
            T xm = (a + b) / two;
            T tol1 = tolerance * T.Abs(x) + zeps, tol2 = two * tol1;

            if (T.Abs(x - xm) <= tol2 - (b - a) / two)
                return x;

            Boolean goldenStep = true;

            if (T.Abs(e) > tol1)
            {
                T r = (x - w) * (fx - fv);
                T q = (x - v) * (fx - fw);
                T p = (x - v) * q - (x - w) * r;
                q = two * (q - r);

                if (q > T.Zero)
                    p = -p;

                q = T.Abs(q);
                T etemp = e;
                e = d;

                if (!(T.Abs(p) >= T.Abs(q * etemp / two) || p <= q * (a - x) || p >= q * (b - x)))
                {
                    d = p / q;
                    T u = x + d;

                    if (u - a < tol2 || b - u < tol2)
                        d = xm - x >= T.Zero? tol1 : -tol1;

                    goldenStep = false;
                }
            }

            if (goldenStep)
            {
                e = x >= xm? a - x : b - x;
                d = golden * e;
            }

            T point = T.Abs(d) >= tol1? x + d : x + (d >= T.Zero? tol1 : -tol1);
            T fu = f(point);

            if (fu <= fx)
            {
                if (point >= x)
                    a = x;
                else
                    b = x;

                v = w;
                w = x;
                x = point;
                fv = fw;
                fw = fx;
                fx = fu;
            }
            else
            {
                if (point < x)
                    a = point;
                else
                    b = point;

                if (fu <= fw || w == x)
                {
                    v = w;
                    w = point;
                    fv = fw;
                    fw = fu;
                }
                else if (fu <= fv || v == x || v == w)
                {
                    v = point;
                    fv = fu;
                }
            }
        }

        throw new InvalidOperationException("the method of Brent does not converge");
    }

    public static T Brent<T>(Func<T, T> f, T a, T b) where T : IFloatingPointIeee754<T> => Brent(f, a, b, T.Sqrt(Kernels.Epsilon<T>()));

    ////////// ////////// ////////// ////////// //////////
    // Many variables

    // The minimum by the method of Nelder and Mead: a simplex (n + 1 points) that is moved and made smaller; it needs no derivative and it is slow for many variables.
    public static OptimizeResult<T> NelderMead<T>(Func<T, NDArray<T>> f, NDArray<T> start, T xTolerance, T fTolerance, Int32 maxIterations)
        where T : IFloatingPointIeee754<T>
    {
        Int32 n = start.Length;
        T half = T.CreateChecked(0.5), two = T.One + T.One;

        // The simplex: the start and the points that have one variable changed by 5% (or by a small number when it is 0).
        T[][] simplex = new T[n + 1][];
        T[] values = new T[n + 1];
        Int32 evaluations = 0;

        for (Int32 i = 0; i <= n; i++)
        {
            simplex[i] = start.ToArray();

            if (i > 0)
            {
                T original = simplex[i][i - 1];
                simplex[i][i - 1] = original != T.Zero? original * T.CreateChecked(1.05) : T.CreateChecked(0.00025);
            }

            values[i] = f(NDArray<T>.FromArray(simplex[i], n));
            evaluations++;
        }

        Int32 iteration = 0;
        Boolean converged = false;

        for (; iteration < maxIterations; iteration++)
        {
            // In order of the values (the insertion sort: the simplex is small, and nearly in order).
            for (Int32 i = 1; i <= n; i++)
            {
                T[] point = simplex[i];
                T value = values[i];
                Int32 j = i - 1;

                while (j >= 0 && values[j] > value)
                {
                    simplex[j + 1] = simplex[j];
                    values[j + 1] = values[j];
                    j--;
                }

                simplex[j + 1] = point;
                values[j + 1] = value;
            }

            T fSpread = T.Zero, xSpread = T.Zero;
            for (Int32 i = 1; i <= n; i++)
            {
                T df = T.Abs(values[i] - values[0]);
                fSpread = df > fSpread? df : fSpread;

                for (Int32 j = 0; j < n; j++)
                {
                    T dx = T.Abs(simplex[i][j] - simplex[0][j]);
                    xSpread = dx > xSpread? dx : xSpread;
                }
            }

            if (fSpread <= fTolerance && xSpread <= xTolerance)
            {
                converged = true;
                break;
            }

            // The centroid of the points but the worst.
            T[] centroid = new T[n];
            for (Int32 i = 0; i < n; i++)
                for (Int32 j = 0; j < n; j++)
                    centroid[j] = centroid[j] + simplex[i][j] / T.CreateChecked(n);

            T[] worst = simplex[n];
            T[] reflected = __Move(centroid, worst, T.One);
            T fr = f(NDArray<T>.FromArray(reflected, n));
            evaluations++;

            Boolean shrink = false;

            if (fr < values[0])
            {
                T[] expanded = __Move(centroid, worst, two);
                T fe = f(NDArray<T>.FromArray(expanded, n));
                evaluations++;

                if (fe < fr)
                {
                    simplex[n] = expanded;
                    values[n] = fe;
                }
                else
                {
                    simplex[n] = reflected;
                    values[n] = fr;
                }
            }
            else if (fr < values[n - 1])
            {
                simplex[n] = reflected;
                values[n] = fr;
            }
            else if (fr < values[n])
            {
                // Outside contraction.
                T[] contracted = __Move(centroid, worst, half);
                T fc = f(NDArray<T>.FromArray(contracted, n));
                evaluations++;

                if (fc <= fr)
                {
                    simplex[n] = contracted;
                    values[n] = fc;
                }
                else
                {
                    shrink = true;
                }
            }
            else
            {
                // Inside contraction.
                T[] contracted = __Move(centroid, worst, -half);
                T fc = f(NDArray<T>.FromArray(contracted, n));
                evaluations++;

                if (fc < values[n])
                {
                    simplex[n] = contracted;
                    values[n] = fc;
                }
                else
                {
                    shrink = true;
                }
            }

            if (shrink)
            {
                for (Int32 i = 1; i <= n; i++)
                {
                    for (Int32 j = 0; j < n; j++)
                        simplex[i][j] = simplex[0][j] + half * (simplex[i][j] - simplex[0][j]);

                    values[i] = f(NDArray<T>.FromArray(simplex[i], n));
                    evaluations++;
                }
            }
        }

        Int32 best = 0;
        for (Int32 i = 1; i <= n; i++)
        {
            if (values[i] < values[best])
                best = i;
        }

        return new OptimizeResult<T>(NDArray<T>.FromArray(simplex[best], n), values[best], iteration, evaluations, converged);
    }

    // centroid + factor (centroid - point): the reflection (1), the expansion (2), the outside contraction (0.5), the inside one (-0.5).
    private static T[] __Move<T>(T[] centroid, T[] point, T factor) where T : IFloatingPointIeee754<T>
    {
        T[] result = new T[centroid.Length];
        for (Int32 j = 0; j < result.Length; j++)
            result[j] = centroid[j] + factor * (centroid[j] - point[j]);

        return result;
    }

    public static OptimizeResult<T> NelderMead<T>(Func<T, NDArray<T>> f, NDArray<T> start) where T : IFloatingPointIeee754<T>
    {
        T tolerance = T.Sqrt(Kernels.Epsilon<T>());
        return NelderMead(f, start, tolerance, tolerance, 2000 * start.Length);
    }

    // The minimum by the BFGS method: the directions are made by an approximation of the inverse of the Hessian that is made better after each step from the changes of the point
    // and of the gradient; the step is shortened until the function is lower enough (a line search by backtracking). Without the gradient it is made by finite
    // differences (then the tolerance cannot be very small).
    public static OptimizeResult<T> BFGS<T>(Func<T, NDArray<T>> f, Func<NDArray<T>, NDArray<T>> gradient, NDArray<T> start, T gradientTolerance, Int32 maxIterations)
        where T : IFloatingPointIeee754<T>
    {
        Int32 n = start.Length;
        NDArray<T> x = start.Copy();
        Int32 evaluations = 0;

        T fx = f(x);
        NDArray<T> g = gradient(x);
        evaluations++;

        T[] inverse = new T[n * n];
        for (Int32 i = 0; i < n; i++)
            inverse[i * n + i] = T.One;

        Boolean scaled = false;
        Int32 iteration = 0;
        Boolean converged = false;
        T half = T.CreateChecked(0.5), c1 = T.CreateChecked(1e-4);

        for (; iteration < maxIterations; iteration++)
        {
            T gMax = T.Zero;
            for (Int32 i = 0; i < n; i++)
                gMax = T.Abs(g[i]) > gMax? T.Abs(g[i]) : gMax;

            if (gMax <= gradientTolerance)
            {
                converged = true;
                break;
            }

            // The direction: - H g (the steepest descent when H is not good).
            T[] p = new T[n];
            T slope = T.Zero;
            for (Int32 i = 0; i < n; i++)
            {
                T s = T.Zero;
                for (Int32 j = 0; j < n; j++)
                    s = s - inverse[i * n + j] * g[j];

                p[i] = s;
                slope = slope + s * g[i];
            }

            if (!(slope < T.Zero))
            {
                for (Int32 i = 0; i < n; i++)
                {
                    for (Int32 j = 0; j < n; j++)
                        inverse[i * n + j] = i == j? T.One : T.Zero;

                    p[i] = -g[i];
                }

                slope = T.Zero;
                for (Int32 i = 0; i < n; i++)
                    slope = slope - g[i] * g[i];
            }

            // The line search: the step that is cut in two until the function goes down enough.
            T alpha = T.One;
            NDArray<T> next = x;
            T fNext = fx;
            Boolean found = false;

            for (Int32 trial = 0; trial < 60; trial++)
            {
                next = x.Copy();
                for (Int32 i = 0; i < n; i++)
                    next[i] = x[i] + alpha * p[i];

                fNext = f(next);
                evaluations++;

                if (fNext <= fx + c1 * alpha * slope)
                {
                    found = true;
                    break;
                }

                alpha = alpha * half;
            }

            if (!found)
                break;

            NDArray<T> gNext = gradient(next);
            evaluations++;

            T[] s2 = new T[n];
            T[] y = new T[n];
            T sy = T.Zero, yy = T.Zero;

            for (Int32 i = 0; i < n; i++)
            {
                s2[i] = next[i] - x[i];
                y[i] = gNext[i] - g[i];
                sy = sy + s2[i] * y[i];
                yy = yy + y[i] * y[i];
            }

            x = next;
            fx = fNext;
            g = gNext;

            if (sy > T.Zero)
            {
                // The first update: H is scaled to the size of the curvature.
                if (!scaled)
                {
                    T scale = sy / yy;
                    for (Int32 i = 0; i < n; i++)
                        inverse[i * n + i] = scale;

                    scaled = true;
                }

                T rho = T.One / sy;

                // H = (I - rho s y^T) H (I - rho y s^T) + rho s s^T
                T[] hy = new T[n];
                T yhy = T.Zero;
                for (Int32 i = 0; i < n; i++)
                {
                    T s = T.Zero;
                    for (Int32 j = 0; j < n; j++)
                        s = s + inverse[i * n + j] * y[j];

                    hy[i] = s;
                    yhy = yhy + y[i] * s;
                }

                for (Int32 i = 0; i < n; i++)
                {
                    for (Int32 j = 0; j < n; j++)
                    {
                        inverse[i * n + j] = inverse[i * n + j] - rho * (s2[i] * hy[j] + hy[i] * s2[j])
                                + rho * (T.One + rho * yhy) * s2[i] * s2[j];
                    }
                }
            }
        }

        return new OptimizeResult<T>(x, fx, iteration, evaluations, converged);
    }

    // The gradient is made by finite differences.
    public static OptimizeResult<T> BFGS<T>(Func<T, NDArray<T>> f, NDArray<T> start, T gradientTolerance, Int32 maxIterations) where T : IFloatingPointIeee754<T>
    {
        NumericGradient<T> numeric = new NumericGradient<T>(f);
        return BFGS<T>(f, numeric.At, start, gradientTolerance, maxIterations);
    }

    public static OptimizeResult<T> BFGS<T>(Func<T, NDArray<T>> f, NDArray<T> start) where T : IFloatingPointIeee754<T>
        => BFGS<T>(f, start, T.Pow(Kernels.Epsilon<T>(), T.CreateChecked(0.4)), 500);

    public static OptimizeResult<T> BFGS<T>(Func<T, NDArray<T>> f, Func<NDArray<T>, NDArray<T>> gradient, NDArray<T> start) where T : IFloatingPointIeee754<T>
        => BFGS<T>(f, gradient, start, T.Pow(Kernels.Epsilon<T>(), T.CreateChecked(0.6)), 500);

    // The point that makes the sum of the squares of the residuals the smallest (the fit of a model to data: the residuals are the model minus the data): the method of
    // Levenberg and Marquardt, between the step of Gauss-Newton (fast near the minimum) and the steepest descent (sure). The Jacobian of the residuals is made by
    // finite differences. Value is half the sum of the squares.
    public static OptimizeResult<T> LevenbergMarquardt<T>(Func<NDArray<T>, NDArray<T>> residuals, NDArray<T> start, T tolerance, Int32 maxIterations)
        where T : IFloatingPointIeee754<T>
    {
        Int32 n = start.Length;
        NDArray<T> x = start.Copy();
        NDArray<T> r = residuals(x);
        T cost = __HalfSquares(r);
        Int32 evaluations = 1;

        T lambda = T.CreateChecked(1e-3), ten = T.CreateChecked(10);
        Int32 iteration = 0;
        Boolean converged = false;

        for (; iteration < maxIterations; iteration++)
        {
            NDArray<T> jacobian = Differentiation.Jacobian(residuals, x);
            evaluations += n;

            NDArray<T> jt = jacobian.Transpose();
            NDArray<T> normal = Linalg.MatMul(jt, jacobian);
            NDArray<T> g = Linalg.MatMul(jt, r);

            T gMax = T.Zero;
            for (Int32 i = 0; i < n; i++)
                gMax = T.Abs(g[i]) > gMax? T.Abs(g[i]) : gMax;

            if (gMax <= tolerance)
            {
                converged = true;
                break;
            }

            Boolean improved = false;

            for (Int32 attempt = 0; attempt < 40; attempt++)
            {
                // (J^T J + lambda diag(J^T J)) step = - J^T r
                NDArray<T> damped = normal.Copy();
                for (Int32 i = 0; i < n; i++)
                {
                    T d = normal[i, i];
                    damped[i, i] = normal[i, i] + lambda * (d > T.Zero? d : T.One);
                }

                NDArray<T> step;
                LU<T> lu = new LU<T>(damped);
                if (lu.IsSingular)
                {
                    lambda = lambda * ten;
                    continue;
                }

                step = lu.Solve(-g);
                NDArray<T> candidate = x + step;
                NDArray<T> rc = residuals(candidate);
                evaluations++;
                T costCandidate = __HalfSquares(rc);

                if (costCandidate < cost)
                {
                    T stepSize = T.Zero, size = T.Zero;
                    for (Int32 i = 0; i < n; i++)
                    {
                        stepSize = stepSize + step[i] * step[i];
                        size = size + x[i] * x[i];
                    }

                    T change = cost - costCandidate;
                    x = candidate;
                    r = rc;
                    cost = costCandidate;
                    lambda = lambda / ten;
                    improved = true;

                    if (T.Sqrt(stepSize) <= tolerance * (tolerance + T.Sqrt(size)) || change <= tolerance * tolerance * (T.One + cost))
                        converged = true;

                    break;
                }

                lambda = lambda * ten;
            }

            if (converged || !improved)
            {
                converged = converged || !improved;
                break;
            }
        }

        return new OptimizeResult<T>(x, cost, iteration, evaluations, converged);
    }

    public static OptimizeResult<T> LevenbergMarquardt<T>(Func<NDArray<T>, NDArray<T>> residuals, NDArray<T> start) where T : IFloatingPointIeee754<T>
        => LevenbergMarquardt(residuals, start, T.Pow(Kernels.Epsilon<T>(), T.CreateChecked(0.6)), 200);

    private static T __HalfSquares<T>(NDArray<T> r) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> flat = r.IsContiguous? r : r.Copy();
        return Kernels.Dot(flat.Data, flat.Offset, flat.Data, flat.Offset, flat.Length) / (T.One + T.One);
    }
}

////////// ////////// ////////// ////////// //////////

// The gradient of a function of many variables by finite differences, as a function (a method of an object).
internal sealed class NumericGradient<T> where T : IFloatingPointIeee754<T>
{
    public NumericGradient(Func<T, NDArray<T>> f)
    {
        __f = f;
    }

    public NDArray<T> At(NDArray<T> x) => Differentiation.Gradient(__f, x);

    private Func<T, NDArray<T>> __f;
}
