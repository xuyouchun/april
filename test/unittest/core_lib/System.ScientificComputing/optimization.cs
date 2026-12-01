// Optimization: one variable (golden section, Brent), many variables (Nelder-Mead, BFGS with and without the gradient), the least squares of the residuals (Levenberg-Marquardt).

/* EXPECT

True True True True
True True True
True True True
True True True True
True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.NumericalAnalysis;

class Program
{
    static Boolean Near(Double a, Double b, Double tolerance)
    {
        return Math.Abs(a - b) <= tolerance;
    }

    // The function of Rosenbrock: the valley, the minimum is at (1, 1).
    static Double Rosenbrock(NDArray<Double> p)
    {
        Double a = 1 - p[0], b = p[1] - p[0] * p[0];
        return a * a + 100 * b * b;
    }

    static NDArray<Double> RosenbrockGradient(NDArray<Double> p)
    {
        Double b = p[1] - p[0] * p[0];
        return NDArray<Double>.FromArray(new Double[] { -2 * (1 - p[0]) - 400 * p[0] * b, 200 * b }, 2);
    }

    static Double Sphere(NDArray<Double> p)
    {
        Double s = 0;
        for (Int32 i = 0; i < p.Length; i++)
            s += (p[i] - i) * (p[i] - i);

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Near(Optimization.GoldenSection<Double>(x => (x - 2) * (x - 2) + 1, -10.0, 10.0, 1e-9), 2.0, 1e-6) + " "
                + Near(Optimization.Brent<Double>(x => (x - 2) * (x - 2) + 1, -10.0, 10.0), 2.0, 1e-7) + " "
                + Near(Optimization.Brent<Double>(x => Math.Cos(x), 3.0, 4.0), Math.PI, 1e-6) + " "
                + Near(Optimization.Brent<Double>(x => x * x * x * x - 3 * x, 0.0, 2.0), Math.Pow(0.75, 1.0 / 3), 1e-6));

        NDArray<Double> start = NDArray<Double>.FromArray(new Double[] { -1.2, 1.0 }, 2);
        OptimizeResult<Double> nm = Optimization.NelderMead<Double>(Rosenbrock, start);
        Console.WriteLine(nm.Converged + " " + (Near(nm.X[0], 1, 1e-5) && Near(nm.X[1], 1, 1e-5)) + " " + (nm.Value < 1e-10));

        OptimizeResult<Double> exact = Optimization.BFGS<Double>(Rosenbrock, RosenbrockGradient, start);
        OptimizeResult<Double> numeric = Optimization.BFGS<Double>(Rosenbrock, start);
        Console.WriteLine((exact.Converged && Near(exact.X[0], 1, 1e-6) && Near(exact.X[1], 1, 1e-6)) + " "
                + (Near(numeric.X[0], 1, 1e-4) && Near(numeric.X[1], 1, 1e-4)) + " " + (exact.Evaluations < 200));

        // A sphere of five variables: the minimum is at (0, 1, 2, 3, 4).
        NDArray<Double> origin = NDArray<Double>.Zeros(5);
        OptimizeResult<Double> bs = Optimization.BFGS<Double>(Sphere, origin);
        OptimizeResult<Double> ns = Optimization.NelderMead<Double>(Sphere, origin);
        Boolean bfgsOk = true, nelderOk = true;
        for (Int32 i = 0; i < 5; i++)
        {
            bfgsOk = bfgsOk && Near(bs.X[i], i, 1e-5);
            nelderOk = nelderOk && Near(ns.X[i], i, 1e-4);
        }

        // The fit of y = a exp(b x) to the points that it gives.
        NDArray<Double> xs = NDArray<Double>.Range(8) / 4.0;
        NDArray<Double> ys = NDArray<Double>.Zeros(8);
        for (Int32 i = 0; i < 8; i++)
            ys[i] = 2.0 * Math.Exp(-0.5 * xs[i]);

        ModelResiduals model = new ModelResiduals(xs, ys);
        OptimizeResult<Double> fit = Optimization.LevenbergMarquardt<Double>(model.At, NDArray<Double>.FromArray(new Double[] { 1.0, 0.0 }, 2));
        Console.WriteLine(bfgsOk + " " + nelderOk + " " + (Near(fit.X[0], 2.0, 1e-6) && Near(fit.X[1], -0.5, 1e-6)) + " " + (fit.Value < 1e-12));

        // A straight line through noisy points: the result is the one of the least squares.
        NDArray<Double> lx = NDArray<Double>.FromArray(new Double[] { 0, 1, 2, 3 }, 4);
        NDArray<Double> ly = NDArray<Double>.FromArray(new Double[] { 1, 3, 4, 8 }, 4);
        LineResiduals line = new LineResiduals(lx, ly);
        OptimizeResult<Double> lf = Optimization.LevenbergMarquardt<Double>(line.At, NDArray<Double>.Zeros(2));
        Console.WriteLine(Near(lf.X[0], 2.2, 1e-6) && Near(lf.X[1], 0.7, 1e-6));
    }
}

class ModelResiduals
{
    public ModelResiduals(NDArray<Double> x, NDArray<Double> y)
    {
        __x = x;
        __y = y;
    }

    public NDArray<Double> At(NDArray<Double> p)
    {
        NDArray<Double> r = new NDArray<Double>(__x.Length);
        for (Int32 i = 0; i < __x.Length; i++)
            r[i] = p[0] * Math.Exp(p[1] * __x[i]) - __y[i];

        return r;
    }

    private NDArray<Double> __x;
    private NDArray<Double> __y;
}

class LineResiduals
{
    public LineResiduals(NDArray<Double> x, NDArray<Double> y)
    {
        __x = x;
        __y = y;
    }

    // y = p0 x + p1
    public NDArray<Double> At(NDArray<Double> p)
    {
        NDArray<Double> r = new NDArray<Double>(__x.Length);
        for (Int32 i = 0; i < __x.Length; i++)
            r[i] = p[0] * __x[i] + p[1] - __y[i];

        return r;
    }

    private NDArray<Double> __x;
    private NDArray<Double> __y;
}
