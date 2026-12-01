/*
 *  System.ScientificComputing.dll
 *
 *  Ode: the solution of the differential equations y' = f(t, y) of an initial value, with a step that is chosen by the error. Solve is the method of Dormand and Prince
 *  (Runge-Kutta of order 5 with the error of the order 4: the best for the equations that are not stiff); SolveStiff is the method of Rosenbrock of order 2 (the one of
 *  ode23s: it solves a linear system by step, and it is stable for the equations that are stiff). The function f takes the time and the state (an NDArray<T>) and gives
 *  the derivatives: Func<NDArray<T>, T, NDArray<T>> (the type of the result is the first param of Func).
 */

import System;

namespace NumericalAnalysis;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class OdeSolution<T> where T : IFloatingPointIeee754<T>
{
    internal OdeSolution(T[] times, NDArray<T> values, Int32 steps, Int32 rejected, Int32 evaluations, Boolean success)
    {
        Times = times;
        Values = values;
        Steps = steps;
        Rejected = rejected;
        Evaluations = evaluations;
        Success = success;
    }

    // The times of the solution: all the steps, or the times that were asked.
    public T[] Times { get; private set; }

    // The state at the times: a row for each time, a column for each variable.
    public NDArray<T> Values { get; private set; }

    // The steps that were taken, the steps that were not accepted (the error was too large), the values of the function that were calculated.
    public Int32 Steps { get; private set; }

    public Int32 Rejected { get; private set; }

    public Int32 Evaluations { get; private set; }

    // False when the steps became too small, or too many.
    public Boolean Success { get; private set; }

    // The state at the end.
    public NDArray<T> Last => Values.Row(Values.Dimension(0) - 1).Copy();
}

////////// ////////// ////////// ////////// //////////

// The function y' = f(t, y) at a time, as a function of y (for the Jacobian by finite differences).
internal sealed class OdeAtTime<T> where T : IFloatingPointIeee754<T>
{
    public OdeAtTime(Func<NDArray<T>, T, NDArray<T>> f, T t)
    {
        __f = f;
        __t = t;
    }

    public NDArray<T> At(NDArray<T> y) => __f(__t, y);

    private Func<NDArray<T>, T, NDArray<T>> __f;
    private T __t;
}

////////// ////////// ////////// ////////// //////////

public static class Ode
{
    // The solution from t0 to t1 (all the steps are in the result).
    public static OdeSolution<T> Solve<T>(Func<NDArray<T>, T, NDArray<T>> f, T t0, T t1, NDArray<T> y0, T relativeTolerance, T absoluteTolerance)
        where T : IFloatingPointIeee754<T>
    {
        return __Integrate<T>(f, y0, t0, t1, (T[])null, relativeTolerance, absoluteTolerance, false);
    }

    public static OdeSolution<T> Solve<T>(Func<NDArray<T>, T, NDArray<T>> f, T t0, T t1, NDArray<T> y0) where T : IFloatingPointIeee754<T>
        => Solve(f, t0, t1, y0, T.CreateChecked(1e-6), T.CreateChecked(1e-9));

    // The solution at the times (they are in ascending order, the first one is the start): the steps are made shorter to end at them.
    public static OdeSolution<T> SolveAt<T>(Func<NDArray<T>, T, NDArray<T>> f, NDArray<T> times, NDArray<T> y0, T relativeTolerance, T absoluteTolerance)
        where T : IFloatingPointIeee754<T>
    {
        return __Integrate(f, y0, times[0], times[times.Length - 1], times.ToArray(), relativeTolerance, absoluteTolerance, false);
    }

    public static OdeSolution<T> SolveAt<T>(Func<NDArray<T>, T, NDArray<T>> f, NDArray<T> times, NDArray<T> y0) where T : IFloatingPointIeee754<T>
        => SolveAt(f, times, y0, T.CreateChecked(1e-6), T.CreateChecked(1e-9));

    // The same for the stiff equations (the method of Rosenbrock).
    public static OdeSolution<T> SolveStiff<T>(Func<NDArray<T>, T, NDArray<T>> f, T t0, T t1, NDArray<T> y0, T relativeTolerance, T absoluteTolerance)
        where T : IFloatingPointIeee754<T>
    {
        return __Integrate<T>(f, y0, t0, t1, (T[])null, relativeTolerance, absoluteTolerance, true);
    }

    public static OdeSolution<T> SolveStiff<T>(Func<NDArray<T>, T, NDArray<T>> f, T t0, T t1, NDArray<T> y0) where T : IFloatingPointIeee754<T>
        => SolveStiff(f, t0, t1, y0, T.CreateChecked(1e-4), T.CreateChecked(1e-7));

    public static OdeSolution<T> SolveStiffAt<T>(Func<NDArray<T>, T, NDArray<T>> f, NDArray<T> times, NDArray<T> y0, T relativeTolerance, T absoluteTolerance)
        where T : IFloatingPointIeee754<T>
    {
        return __Integrate(f, y0, times[0], times[times.Length - 1], times.ToArray(), relativeTolerance, absoluteTolerance, true);
    }

    ////////// ////////// ////////// ////////// //////////

    private static T[] __Call<T>(Func<NDArray<T>, T, NDArray<T>> f, T t, T[] y) where T : IFloatingPointIeee754<T>
    {
        T[] copy = new T[y.Length];
        for (Int32 k = 0; k < y.Length; k++)
            copy[k] = y[k];

        return f(t, NDArray<T>.FromArray(copy, y.Length)).ToArray();
    }

    // The norm of the error that is scaled by the tolerances: a step is good when it is not more than 1.
    private static T __Norm<T>(T[] error, T[] y, T[] next, T rtol, T atol) where T : IFloatingPointIeee754<T>
    {
        T sum = T.Zero;

        for (Int32 k = 0; k < error.Length; k++)
        {
            T scale = atol + rtol * (T.Abs(y[k]) > T.Abs(next[k])? T.Abs(y[k]) : T.Abs(next[k]));
            T ratio = error[k] / scale;
            sum = sum + ratio * ratio;
        }

        return T.Sqrt(sum / T.CreateChecked(error.Length));
    }

    private static T __RmsNorm<T>(T[] v, T[] y, T rtol, T atol) where T : IFloatingPointIeee754<T>
    {
        T sum = T.Zero;

        for (Int32 k = 0; k < v.Length; k++)
        {
            T ratio = v[k] / (atol + rtol * T.Abs(y[k]));
            sum = sum + ratio * ratio;
        }

        return T.Sqrt(sum / T.CreateChecked(v.Length));
    }

    // The first step (Hairer, Norsett, Wanner): the size that the state and its derivative give.
    private static T __FirstStep<T>(Func<NDArray<T>, T, NDArray<T>> f, T t0, T[] y0, T[] f0, T rtol, T atol, T tEnd) where T : IFloatingPointIeee754<T>
    {
        T d0 = __RmsNorm(y0, y0, rtol, atol), d1 = __RmsNorm(f0, y0, rtol, atol);
        T small = T.CreateChecked(1e-5);
        T h0 = d0 < small || d1 < small? T.CreateChecked(1e-6) : T.CreateChecked(0.01) * d0 / d1;

        T[] y1 = new T[y0.Length];
        for (Int32 k = 0; k < y0.Length; k++)
            y1[k] = y0[k] + h0 * f0[k];

        T[] f1 = __Call(f, t0 + h0, y1);
        T[] difference = new T[y0.Length];
        for (Int32 k = 0; k < y0.Length; k++)
            difference[k] = f1[k] - f0[k];

        T d2 = __RmsNorm(difference, y0, rtol, atol) / h0;
        T h1 = d1 <= T.CreateChecked(1e-15) && d2 <= T.CreateChecked(1e-15)? T.Max(T.CreateChecked(1e-6), h0 * T.CreateChecked(1e-3))
                : T.Pow(T.CreateChecked(0.01) / T.Max(d1, d2), T.CreateChecked(0.2));

        T h = T.Min(T.CreateChecked(100) * h0, h1);
        return T.Min(h, tEnd - t0);
    }

    private static OdeSolution<T> __Integrate<T>(Func<NDArray<T>, T, NDArray<T>> f, NDArray<T> start, T t0, T t1, T[] targets, T rtol, T atol, Boolean stiff)
        where T : IFloatingPointIeee754<T>
    {
        if (!(t1 > t0))
            throw new ArgumentException("the end time must be after the start time");

        Int32 n = start.Length;
        T[] y = start.ToArray();
        T t = t0;
        Int32 evaluations = 0, steps = 0, rejected = 0;

        Collections.List<T> times = new Collections.List<T>();
        Collections.List<T[]> states = new Collections.List<T[]>();
        times.Add(t0);
        states.Add(y);

        T[] derivative = __Call(f, t, y);
        evaluations++;

        T h = __FirstStep(f, t, y, derivative, rtol, atol, t1);
        evaluations++;

        Int32 nextTarget = targets == null? -1 : 1;
        T safety = T.CreateChecked(0.9), minFactor = T.CreateChecked(0.2), maxFactor = T.CreateChecked(5);
        T order = stiff? T.CreateChecked(1.0 / 3.0) : T.CreateChecked(0.2);
        T tiny = Kernels.Epsilon<T>() * T.CreateChecked(16);
        Boolean success = true;

        while (t < t1)
        {
            if (steps + rejected > 300000)
            {
                success = false;
                break;
            }

            // The step does not pass the next time that is asked, nor the end.
            T limit = nextTarget >= 0 && nextTarget < targets.Length? targets[nextTarget] : t1;
            Boolean lands = false;

            if (t + h >= limit)
            {
                h = limit - t;
                lands = true;
            }

            if (h <= tiny * (T.One + T.Abs(t)))
            {
                success = false;
                break;
            }

            T[] next, error, nextDerivative;
            if (stiff)
                __StepRosenbrock(f, t, y, derivative, h, out next, out error, out nextDerivative, ref evaluations);
            else
                __StepDormandPrince(f, t, y, derivative, h, out next, out error, out nextDerivative, ref evaluations);

            T norm = __Norm(error, y, next, rtol, atol);

            if (T.IsNaN(norm))
            {
                // The values are not numbers: the step is made smaller.
                h = h * minFactor;
                rejected++;
                continue;
            }

            if (norm <= T.One)
            {
                t = lands? limit : t + h;
                y = next;
                derivative = nextDerivative;
                steps++;

                if (targets == null)
                {
                    times.Add(t);
                    states.Add(y);
                }
                else if (lands && nextTarget < targets.Length && t == targets[nextTarget])
                {
                    times.Add(t);
                    states.Add(y);
                    nextTarget++;

                    // The times that are the same as this one.
                    while (nextTarget < targets.Length && targets[nextTarget] <= t)
                    {
                        times.Add(targets[nextTarget]);
                        states.Add(y);
                        nextTarget++;
                    }
                }

                T factor = norm == T.Zero? maxFactor : safety * T.Pow(norm, -order);
                factor = factor < minFactor? minFactor : (factor > maxFactor? maxFactor : factor);

                // A step that was cut to land on a time gives its length back.
                if (!lands || factor < T.One)
                    h = h * factor;
            }
            else
            {
                T factor = safety * T.Pow(norm, -order);
                h = h * (factor < minFactor? minFactor : factor);
                rejected++;
            }
        }

        T[] timeArray = times.ToArray();
        NDArray<T> values = new NDArray<T>(timeArray.Length, n);
        for (Int32 i = 0; i < timeArray.Length; i++)
            for (Int32 j = 0; j < n; j++)
                values[i, j] = states[i][j];

        return new OdeSolution<T>(timeArray, values, steps, rejected, evaluations, success && t >= t1);
    }

    // The step of Dormand and Prince: the state at t + h, the error (the difference of the orders 5 and 4) and the derivative there (it is the one of the next step).
    private static Void __StepDormandPrince<T>(Func<NDArray<T>, T, NDArray<T>> f, T t, T[] y, T[] k1, T h, out T[] next, out T[] error, out T[] nextDerivative,
                                                ref Int32 evaluations) where T : IFloatingPointIeee754<T>
    {
        Int32 n = y.Length;
        T[] stage = new T[n];

        T[] k2 = __Stage(f, t + h * T.CreateChecked(0.2), y, h, n, stage, k1, T.CreateChecked(0.2));

        T[] k3 = __Stage2(f, t + h * T.CreateChecked(0.3), y, h, n, k1, T.CreateChecked(3.0 / 40), k2, T.CreateChecked(9.0 / 40));

        T[] k4 = __Stage3(f, t + h * T.CreateChecked(0.8), y, h, n, k1, T.CreateChecked(44.0 / 45), k2, T.CreateChecked(-56.0 / 15), k3, T.CreateChecked(32.0 / 9));

        T[] k5 = __Stage4(f, t + h * T.CreateChecked(8.0 / 9), y, h, n,
                k1, T.CreateChecked(19372.0 / 6561), k2, T.CreateChecked(-25360.0 / 2187), k3, T.CreateChecked(64448.0 / 6561), k4, T.CreateChecked(-212.0 / 729));

        T[] k6 = new T[n];
        T[] x6 = new T[n];
        for (Int32 i = 0; i < n; i++)
        {
            x6[i] = y[i] + h * (T.CreateChecked(9017.0 / 3168) * k1[i] + T.CreateChecked(-355.0 / 33) * k2[i] + T.CreateChecked(46732.0 / 5247) * k3[i]
                    + T.CreateChecked(49.0 / 176) * k4[i] + T.CreateChecked(-5103.0 / 18656) * k5[i]);
        }

        k6 = __Call(f, t + h, x6);

        next = new T[n];
        for (Int32 i = 0; i < n; i++)
        {
            next[i] = y[i] + h * (T.CreateChecked(35.0 / 384) * k1[i] + T.CreateChecked(500.0 / 1113) * k3[i] + T.CreateChecked(125.0 / 192) * k4[i]
                    + T.CreateChecked(-2187.0 / 6784) * k5[i] + T.CreateChecked(11.0 / 84) * k6[i]);
        }

        T[] k7 = __Call(f, t + h, next);
        evaluations += 6;

        error = new T[n];
        for (Int32 i = 0; i < n; i++)
        {
            error[i] = h * (T.CreateChecked(71.0 / 57600) * k1[i] + T.CreateChecked(-71.0 / 16695) * k3[i] + T.CreateChecked(71.0 / 1920) * k4[i]
                    + T.CreateChecked(-17253.0 / 339200) * k5[i] + T.CreateChecked(22.0 / 525) * k6[i] + T.CreateChecked(-1.0 / 40) * k7[i]);
        }

        nextDerivative = k7;
    }

    private static T[] __Stage<T>(Func<NDArray<T>, T, NDArray<T>> f, T time, T[] y, T h, Int32 n, T[] work, T[] k1, T a1) where T : IFloatingPointIeee754<T>
    {
        for (Int32 i = 0; i < n; i++)
            work[i] = y[i] + h * a1 * k1[i];

        return __Call(f, time, work);
    }

    private static T[] __Stage2<T>(Func<NDArray<T>, T, NDArray<T>> f, T time, T[] y, T h, Int32 n, T[] k1, T a1, T[] k2, T a2) where T : IFloatingPointIeee754<T>
    {
        T[] work = new T[n];
        for (Int32 i = 0; i < n; i++)
            work[i] = y[i] + h * (a1 * k1[i] + a2 * k2[i]);

        return __Call(f, time, work);
    }

    private static T[] __Stage3<T>(Func<NDArray<T>, T, NDArray<T>> f, T time, T[] y, T h, Int32 n, T[] k1, T a1, T[] k2, T a2, T[] k3, T a3)
        where T : IFloatingPointIeee754<T>
    {
        T[] work = new T[n];
        for (Int32 i = 0; i < n; i++)
            work[i] = y[i] + h * (a1 * k1[i] + a2 * k2[i] + a3 * k3[i]);

        return __Call(f, time, work);
    }

    private static T[] __Stage4<T>(Func<NDArray<T>, T, NDArray<T>> f, T time, T[] y, T h, Int32 n, T[] k1, T a1, T[] k2, T a2, T[] k3, T a3, T[] k4, T a4)
        where T : IFloatingPointIeee754<T>
    {
        T[] work = new T[n];
        for (Int32 i = 0; i < n; i++)
            work[i] = y[i] + h * (a1 * k1[i] + a2 * k2[i] + a3 * k3[i] + a4 * k4[i]);

        return __Call(f, time, work);
    }

    // The step of Rosenbrock of order 2 (ode23s): W = I - h d J is solved three times (J is the Jacobian of f, by finite differences).
    private static Void __StepRosenbrock<T>(Func<NDArray<T>, T, NDArray<T>> f, T t, T[] y, T[] f0, T h, out T[] next, out T[] error, out T[] nextDerivative,
                                             ref Int32 evaluations) where T : IFloatingPointIeee754<T>
    {
        Int32 n = y.Length;
        T two = T.One + T.One;
        T d = T.One / (two + T.Sqrt(two));
        T e32 = T.CreateChecked(6) + T.Sqrt(two);

        OdeAtTime<T> atTime = new OdeAtTime<T>(f, t);
        NDArray<T> yArray = NDArray<T>.FromArray(__Copy(y), n);
        NDArray<T> jacobian = Differentiation.Jacobian<T>(atTime.At, yArray);
        evaluations += n;

        // The derivative of f by the time.
        T delta = T.Sqrt(Kernels.Epsilon<T>()) * (T.Abs(t) > T.One? T.Abs(t) : T.One);
        T[] shifted = __Call(f, t + delta, y);
        evaluations++;

        T[] dt = new T[n];
        for (Int32 i = 0; i < n; i++)
            dt[i] = (shifted[i] - f0[i]) / delta;

        NDArray<T> w = NDArray<T>.Identity(n) - jacobian * (h * d);
        LinearAlgebra.LU<T> lu = new LinearAlgebra.LU<T>(w);

        T[] rhs = new T[n];
        for (Int32 i = 0; i < n; i++)
            rhs[i] = f0[i] + h * d * dt[i];

        T[] k1 = lu.Solve(NDArray<T>.FromArray(rhs, n)).ToArray();

        T[] mid = new T[n];
        for (Int32 i = 0; i < n; i++)
            mid[i] = y[i] + h * k1[i] / two;

        T[] f1 = __Call(f, t + h / two, mid);

        for (Int32 i = 0; i < n; i++)
            rhs[i] = f1[i] - k1[i];

        T[] k2 = lu.Solve(NDArray<T>.FromArray(__Copy(rhs), n)).ToArray();
        for (Int32 i = 0; i < n; i++)
            k2[i] = k2[i] + k1[i];

        next = new T[n];
        for (Int32 i = 0; i < n; i++)
            next[i] = y[i] + h * k2[i];

        T[] f2 = __Call(f, t + h, next);
        evaluations += 2;

        for (Int32 i = 0; i < n; i++)
            rhs[i] = f2[i] - e32 * (k2[i] - f1[i]) - two * (k1[i] - f0[i]) + h * d * dt[i];

        T[] k3 = lu.Solve(NDArray<T>.FromArray(__Copy(rhs), n)).ToArray();

        error = new T[n];
        for (Int32 i = 0; i < n; i++)
            error[i] = h * (k1[i] - two * k2[i] + k3[i]) / T.CreateChecked(6);

        nextDerivative = f2;
    }

    private static T[] __Copy<T>(T[] values) where T : IFloatingPointIeee754<T>
    {
        T[] copy = new T[values.Length];
        for (Int32 k = 0; k < copy.Length; k++)
            copy[k] = values[k];

        return copy;
    }
}
