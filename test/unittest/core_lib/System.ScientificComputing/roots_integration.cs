// Roots (bisection, Brent, Newton, secant), the derivatives, and the integrals (adaptive Gauss-Kronrod, infinite limits, Romberg, Simpson, samples).

/* EXPECT

True True True True True
True True caught
True True True
True True True True
True True True
True True True
True True
True 0 True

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
        Double sqrt2 = Math.Sqrt(2.0);
        Func<Double, Double> square = x => x * x - 2;
        Func<Double, Double> derivative = x => 2 * x;

        Console.WriteLine(Near(Roots.Bisect(square, 0.0, 2.0), sqrt2, 1e-12) + " " + Near(Roots.Brent(square, 0.0, 2.0), sqrt2, 1e-14) + " "
                + Near(Roots.Newton(square, derivative, 1.0), sqrt2, 1e-14) + " " + Near(Roots.Newton(square, 1.0), sqrt2, 1e-9) + " "
                + Near(Roots.Secant(square, 1.0, 2.0), sqrt2, 1e-13));

        // The fixed point of the cosine; a function that has a flat zone; the same sign at the ends.
        Func<Double, Double> fixedPoint = x => Math.Cos(x) - x;
        Func<Double, Double> flat = x => Math.Pow(x - 1, 3);
        Boolean noBracket;
        try
        {
            Roots.Brent(square, 2.0, 3.0);
            noBracket = false;
        }
        catch (ArgumentException)
        {
            noBracket = true;
        }

        Console.WriteLine(Near(Roots.Brent(fixedPoint, 0.0, 1.0), 0.7390851332151607, 1e-14) + " " + Near(Roots.Brent(flat, 0.0, 3.0), 1.0, 1e-4) + " "
                + (noBracket? "caught" : "not caught"));

        // The derivatives.
        Console.WriteLine(Near(Differentiation.Derivative<Double>(x => Math.Sin(x), 1.0), Math.Cos(1.0), 1e-9) + " "
                + Near(Differentiation.SecondDerivative<Double>(x => Math.Sin(x), 1.0), -Math.Sin(1.0), 1e-5) + " "
                + Near(Differentiation.Derivative<Double>(x => x * x * x, 2.0), 12.0, 1e-8));

        // The integrals.
        Console.WriteLine(Near(Integration.Integral<Double>(x => Math.Sin(x), 0.0, Math.PI), 2.0, 1e-12) + " "
                + Near(Integration.Integral<Double>(x => x * x, 0.0, 1.0), 1.0 / 3, 1e-14) + " "
                + Near(Integration.Integral<Double>(x => Math.Sqrt(x), 0.0, 1.0), 2.0 / 3, 1e-10) + " "
                + Near(Integration.Integral<Double>(x => Math.Sin(x), Math.PI, 0.0), -2.0, 1e-12));

        QuadResult<Double> gauss = Integration.Quad<Double>(x => Math.Exp(-x * x), Double.NegativeInfinity, Double.PositiveInfinity);
        Console.WriteLine(Near(Integration.Integral<Double>(x => Math.Exp(-x), 0.0, Double.PositiveInfinity), 1.0, 1e-10) + " "
                + Near(gauss.Value, Math.Sqrt(Math.PI), 1e-10) + " " + (gauss.Converged && gauss.Error < 1e-9));
        Console.WriteLine(Near(Integration.Integral<Double>(x => 1 / (1 + x * x), Double.NegativeInfinity, 0.0), Math.PI / 2, 1e-10) + " "
                + Near(Integration.Romberg<Double>(x => Math.Exp(x), 0.0, 1.0), Math.E - 1, 1e-12) + " "
                + Near(Integration.Simpson<Double>(x => x * x * x, 0.0, 2.0, 10), 4.0, 1e-12));

        // The samples.
        NDArray<Double> xs = NDArray<Double>.Range(11) / 10.0;
        NDArray<Double> ys = xs * xs;
        Console.WriteLine(Near(Integration.Trapezoid(ys, xs), 0.335, 1e-12) + " " + Near(Integration.Trapezoid(ys, 0.1), 0.335, 1e-12));

        // Single.
        Single s = Integration.Integral<Single>(x => x * x, 0.0f, 3.0f);
        Console.WriteLine(Near(s, 9.0, 1e-4) + " " + 0.0 + " " + Near(Roots.Brent<Single>(x => x * x - 2.0f, 0.0f, 2.0f), 1.4142135, 1e-6));
    }
}
