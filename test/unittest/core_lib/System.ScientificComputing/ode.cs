// Ode: Dormand-Prince (Solve, SolveAt) and Rosenbrock (SolveStiff).

/* EXPECT

True True True
True True True
True True True
True True True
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

    [EntryPoint]
    public static void Main()
    {
        // y' = -y: y(1) = exp(-1).
        Func<NDArray<Double>, Double, NDArray<Double>> decay = (t, y) => y * -1.0;
        OdeSolution<Double> a = Ode.Solve<Double>(decay, 0.0, 1.0, NDArray<Double>.FromArray(new Double[] { 1.0 }, 1), 1e-10, 1e-12);
        Console.WriteLine(Near(a.Last[0], Math.Exp(-1.0), 1e-9) + " " + a.Success + " " + (a.Times[0] == 0.0 && a.Times[a.Times.Length - 1] == 1.0));

        // The oscillator y'' = -y: after a period, the state is the one of the start.
        Func<NDArray<Double>, Double, NDArray<Double>> oscillator = (t, y) => NDArray<Double>.FromArray(new Double[] { y[1], -y[0] }, 2);
        OdeSolution<Double> b = Ode.Solve<Double>(oscillator, 0.0, 2 * Math.PI, NDArray<Double>.FromArray(new Double[] { 1.0, 0.0 }, 2), 1e-10, 1e-12);
        Console.WriteLine(Near(b.Last[0], 1.0, 1e-7) + " " + Near(b.Last[1], 0.0, 1e-7) + " " + (b.Steps > 10 && b.Steps < 400));

        // The times that are asked.
        NDArray<Double> times = NDArray<Double>.FromArray(new Double[] { 0.0, 0.25, 0.5, 1.0 }, 4);
        OdeSolution<Double> c = Ode.SolveAt<Double>(decay, times, NDArray<Double>.FromArray(new Double[] { 1.0 }, 1), 1e-10, 1e-12);
        Boolean atTimes = c.Times.Length == 4;
        for (Int32 i = 0; i < 4 && atTimes; i++)
            atTimes = Near(c.Times[i], times[i], 1e-15) && Near(c.Values[i, 0], Math.Exp(-times[i]), 1e-9);

        Console.WriteLine(atTimes + " " + Near(c.Values[3, 0], Math.Exp(-1.0), 1e-9) + " " + (c.Values.Dimension(1) == 1));

        // A stiff equation: y' = -20000 (y - cos t): the solution follows cos t + sin t / 20000.
        Func<NDArray<Double>, Double, NDArray<Double>> stiff = (t, y) => NDArray<Double>.FromArray(new Double[] { -20000.0 * (y[0] - Math.Cos(t)) }, 1);
        NDArray<Double> zero = NDArray<Double>.FromArray(new Double[] { 0.0 }, 1);
        OdeSolution<Double> explicitSolution = Ode.Solve<Double>(stiff, 0.0, 1.0, zero, 1e-5, 1e-8);
        OdeSolution<Double> stiffSolution = Ode.SolveStiff<Double>(stiff, 0.0, 1.0, zero, 1e-5, 1e-8);
        Double exact = Math.Cos(1.0) + Math.Sin(1.0) / 20000;
        Console.WriteLine(Near(stiffSolution.Last[0], exact, 1e-4) + " " + Near(explicitSolution.Last[0], exact, 1e-3) + " " + (stiffSolution.Steps < explicitSolution.Steps / 5));

        // A reversed time is an error.
        Boolean caught = false;
        try
        {
            Ode.Solve<Double>(decay, 1.0, 0.0, zero);
        }
        catch (ArgumentException)
        {
            caught = true;
        }

        Console.WriteLine(caught);
    }
}
