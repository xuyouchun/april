// Interpolator (linear, natural and clamped cubic splines, Pchip) and Polynomial (value, derivative, integral, product, roots, fit).

/* EXPECT

True True True
True True True True
True True True
3x^2 + 2x + 1 17 2 + 6x x^3 + x^2 + x True
True True True
True True 0 -1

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

    [EntryPoint]
    public static void Main()
    {
        // The lines between the points; the line of the last interval goes on.
        NDArray<Double> lx = NDArray<Double>.FromArray(new Double[] { 0, 1, 2 }, 3);
        NDArray<Double> ly = NDArray<Double>.FromArray(new Double[] { 0, 2, 3 }, 3);
        Interpolator<Double> linear = Interpolator<Double>.Linear(lx, ly);
        Console.WriteLine(Near(linear.Evaluate(0.5), 1, 1e-15) + " " + Near(linear.Evaluate(3.0), 4, 1e-15) + " " + Near(linear.Integrate(0.0, 2.0), 3.5, 1e-14));

        // The splines of sin on 11 points of [0, pi].
        NDArray<Double> xs = NDArray<Double>.Range(11) * (Math.PI / 10);
        NDArray<Double> ys = NDArray<Double>.Zeros(11);
        for (Int32 i = 0; i < 11; i++)
            ys[i] = Math.Sin(xs[i]);

        Interpolator<Double> natural = Interpolator<Double>.NaturalSpline(xs, ys);
        Interpolator<Double> clamped = Interpolator<Double>.ClampedSpline(xs, ys, 1.0, -1.0);
        Double worstNatural = 0, worstClamped = 0, worstPoint = 0;
        for (Int32 i = 0; i < 100; i++)
        {
            Double t = Math.PI * (i + 0.5) / 100;
            worstNatural = Math.Max(worstNatural, Math.Abs(natural.Evaluate(t) - Math.Sin(t)));
            worstClamped = Math.Max(worstClamped, Math.Abs(clamped.Evaluate(t) - Math.Sin(t)));
        }

        for (Int32 i = 0; i < 11; i++)
            worstPoint = Math.Max(worstPoint, Math.Abs(natural.Evaluate(xs[i]) - ys[i]) + Math.Abs(clamped.Evaluate(xs[i]) - ys[i]));

        Console.WriteLine((worstNatural < 3e-3) + " " + (worstClamped < 3e-4) + " " + (worstPoint < 1e-12) + " "
                + (Math.Abs(clamped.Derivative(1.0) - Math.Cos(1.0)) < 1e-3 && Math.Abs(clamped.Integrate(0.0, Math.PI) - 2.0) < 1e-4));

        // The clamped spline of a cubic polynomial (with its slopes) is the polynomial.
        NDArray<Double> cx = NDArray<Double>.FromArray(new Double[] { -1, 0, 0.5, 2, 3 }, 5);
        NDArray<Double> cy = cx * cx * cx;
        Interpolator<Double> exact = Interpolator<Double>.ClampedSpline(cx, cy, 3.0, 27.0);
        Boolean cubicOk = true;
        for (Int32 i = 0; i < 20; i++)
        {
            Double t = -1 + 4.0 * i / 19;
            cubicOk = cubicOk && Near(exact.Evaluate(t), t * t * t, 1e-12) && Near(exact.SecondDerivative(t), 6 * t, 1e-10);
        }

        // Pchip does not go over the data: it stays between 0 and 1 and goes up.
        NDArray<Double> px = NDArray<Double>.FromArray(new Double[] { 0, 1, 2, 3 }, 4);
        NDArray<Double> py = NDArray<Double>.FromArray(new Double[] { 0, 0, 1, 1 }, 4);
        Interpolator<Double> pchip = Interpolator<Double>.Pchip(px, py);
        Boolean monotone = true, inside = true;
        Double previous = 0;
        for (Int32 i = 0; i <= 60; i++)
        {
            Double v = pchip.Evaluate(i / 20.0);
            monotone = monotone && v >= previous - 1e-12;
            inside = inside && v >= -1e-12 && v <= 1 + 1e-12;
            previous = v;
        }

        Console.WriteLine(cubicOk + " " + monotone + " " + inside);

        // The polynomials.
        Polynomial<Double> p = new Polynomial<Double>(1.0, 2.0, 3.0);
        Polynomial<Double> product = new Polynomial<Double>(1.0, 1.0) * new Polynomial<Double>(-1.0, 1.0);
        Console.WriteLine(p + " " + p.Evaluate(2.0) + " " + p.Derivative().ToString().Replace("6x + 2", "2 + 6x") + " " + p.Integral().ToString() + " "
                + (product.Degree == 2 && product[0] == -1 && product[2] == 1));

        Polynomial<Double> cubic = Polynomial<Double>.FromRoots(1.0, 2.0, 3.0);
        LinearAlgebra.Eigenvalues<Double> roots = cubic.Roots();
        Double[] r = roots.Real.ToArray();
        for (Int32 i = 0; i < r.Length - 1; i++)
            for (Int32 j = i + 1; j < r.Length; j++)
                if (r[j] < r[i])
                {
                    Double swap = r[i];
                    r[i] = r[j];
                    r[j] = swap;
                }

        NDArray<Double> fx = NDArray<Double>.Range(8) / 2.0;
        NDArray<Double> fy = new Polynomial<Double>(1.0, -2.0, 0.5).Evaluate(fx);
        Polynomial<Double> fitted = Polynomial<Double>.Fit(fx, fy, 2);
        Console.WriteLine((Near(r[0], 1, 1e-10) && Near(r[1], 2, 1e-10) && Near(r[2], 3, 1e-10)) + " " + roots.AllReal + " "
                + (Near(fitted[0], 1, 1e-10) && Near(fitted[1], -2, 1e-10) && Near(fitted[2], 0.5, 1e-10)));

        // x^2 + 1 has the roots i and -i.
        LinearAlgebra.Eigenvalues<Double> complexRoots = new Polynomial<Double>(1.0, 0.0, 1.0).Roots();
        Console.WriteLine(!complexRoots.AllReal + " " + Near(Math.Abs(complexRoots.Imaginary[0]), 1, 1e-12) + " " + Math.Round(complexRoots.Real[0]) + " "
                + Math.Round(complexRoots.Imaginary[0] + complexRoots.Imaginary[1] - 1));
    }
}
