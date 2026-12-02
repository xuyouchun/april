// The Bessel functions of a fractional order, the Airy functions, the Gamma function of a complex argument.

/* EXPECT

True True True True
True True True
True True True True True
True True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.SpecialFunctions;

class Program
{
    static Boolean Near(Double a, Double b, Double tolerance) => Math.Abs(a - b) <= tolerance * (1 + Math.Abs(b));

    static Boolean NearC(Complex a, Complex b, Double tolerance) => (a - b).Magnitude <= tolerance * (1 + b.Magnitude);

    [EntryPoint]
    public static void Main()
    {
        // The orders 1/2 and 3/2 are made of the elementary functions: x < 2 (the series of Temme) and x >= 2 (the continued fraction).
        Boolean half = true, threeHalves = true;
        foreach (Double x in new Double[] { 0.1, 0.7, 1.9, 2.0, 3.5, 12.0, 40.0 })
        {
            Double s = Math.Sqrt(2 / (Math.PI * x)), k = Math.Sqrt(Math.PI / (2 * x));
            half = half && Near(Bessel.J(0.5, x), s * Math.Sin(x), 1e-13) && Near(Bessel.Y(0.5, x), -s * Math.Cos(x), 1e-13)
                && Near(Bessel.I(0.5, x), s * Math.Sinh(x), 1e-13) && Near(Bessel.K(0.5, x), k * Math.Exp(-x), 1e-13);

            threeHalves = threeHalves && Near(Bessel.J(1.5, x), s * (Math.Sin(x) / x - Math.Cos(x)), 1e-12) && Near(Bessel.Y(1.5, x), -s * (Math.Cos(x) / x + Math.Sin(x)), 1e-12)
                && Near(Bessel.I(1.5, x), s * (Math.Cosh(x) - Math.Sinh(x) / x), 1e-12) && Near(Bessel.K(1.5, x), k * Math.Exp(-x) * (1 + 1 / x), 1e-12);
        }

        // The whole orders given as Double are the ones of the integrals.
        Boolean whole = true;
        foreach (Double x in new Double[] { 0.5, 3.0, 9.0 })
        {
            foreach (Int32 n in new Int32[] { 0, 1, 2, 5 })
            {
                Double nu = n;
                whole = whole && Near(Bessel.J(nu, x), Bessel.J(n, x), 1e-12) && Near(Bessel.Y(nu, x), Bessel.Y(n, x), 1e-12)
                    && Near(Bessel.I(nu, x), Bessel.I(n, x), 1e-12) && Near(Bessel.K(nu, x), Bessel.K(n, x), 1e-12);
            }
        }

        // The recurrence J(nu - 1) + J(nu + 1) = 2 nu / x J(nu) for orders that are not whole, large ones; the Wronskian J(nu) Y(nu + 1) - J(nu + 1) Y(nu) = -2 / (pi x).
        Boolean recurrence = true, wronskian = true;
        foreach (Double nu in new Double[] { 1.3, 4.7, 9.25, 20.5 })
        {
            foreach (Double x in new Double[] { 0.8, 5.0, 25.0 })
            {
                Double j0 = Bessel.J(nu - 1, x), j1 = Bessel.J(nu, x), j2 = Bessel.J(nu + 1, x);
                recurrence = recurrence && Math.Abs(j0 + j2 - 2 * nu / x * j1) <= 1e-11 * (1 + Math.Abs(2 * nu / x * j1));

                Double w = j1 * Bessel.Y(nu + 1, x) - j2 * Bessel.Y(nu, x);
                wronskian = wronskian && Math.Abs(w + 2 / (Math.PI * x)) <= 1e-11 * (2 / (Math.PI * x)) * 10;
            }
        }

        Boolean edges = Bessel.J(0.0, 0.0) == 1 && Bessel.J(2.5, 0.0) == 0 && Double.IsNegativeInfinity(Bessel.Y(1.5, 0.0)) && Double.IsNaN(Bessel.J(-1.5, 2.0)) && Double.IsNaN(Bessel.K(0.5, -1.0));
        Console.WriteLine(half + " " + threeHalves + " " + whole + " " + (recurrence && wronskian && edges));

        // Airy: values from the tables, the equation y'' = x y by the differences.
        Boolean ai = Near(Airy.Ai(0), 0.3550280538878172, 1e-14) && Near(Airy.Ai(1), 0.13529241631288141, 1e-13) && Near(Airy.Ai(-1), 0.5355608832923521, 1e-13)
            && Near(Airy.Ai(2), 0.03492413042327438, 1e-13) && Near(Airy.Ai(-5), 0.3507610090241142, 1e-12);
        Boolean bi = Near(Airy.Bi(0), 0.6149266274460007, 1e-14) && Near(Airy.Bi(1), 1.2074235949528713, 1e-13) && Near(Airy.Bi(-1), 0.10399738949694461, 1e-12)
            && Near(Airy.Bi(2), 3.298094999977402, 1e-12) && Near(Airy.Bi(-5), -0.1383691349016005, 1e-12);

        Boolean equation = true;
        foreach (Double x in new Double[] { -6.0, -2.5, -0.3, 0.4, 1.7, 4.0 })
        {
            Double h = 1e-3;
            Double second = (Airy.Ai(x + h) - 2 * Airy.Ai(x) + Airy.Ai(x - h)) / (h * h);
            equation = equation && Math.Abs(second - x * Airy.Ai(x)) < 1e-5 * (1 + Math.Abs(x * Airy.Ai(x)));
        }

        Console.WriteLine(ai + " " + bi + " " + equation);

        // Gamma of a complex argument: a real one, the table, the recurrence, the reflection, the logarithm, a pole.
        Boolean real = NearC(ComplexSpecial.Gamma(5), 24, 1e-13) && NearC(ComplexSpecial.Gamma(0.5), Math.Sqrt(Math.PI), 1e-13) && NearC(ComplexSpecial.Gamma(-1.5), Special.Gamma(-1.5), 1e-12);
        Boolean table = NearC(ComplexSpecial.Gamma(new Complex(1, 1)), new Complex(0.49801566811835604, -0.15494982830181069), 1e-13);

        Boolean recurrenceC = true, reflection = true, logarithm = true;
        foreach (Complex z in new Complex[] { new Complex(0.3, 2), new Complex(-2.5, 1.5), new Complex(4, -3), new Complex(0.8, 0.1), new Complex(-0.2, -7) })
        {
            recurrenceC = recurrenceC && NearC(ComplexSpecial.Gamma(z + 1), z * ComplexSpecial.Gamma(z), 1e-12);
            reflection = reflection && NearC(ComplexSpecial.Gamma(z) * ComplexSpecial.Gamma(1 - z), Math.PI / Complex.Sin(Math.PI * z), 1e-11);
            logarithm = logarithm && NearC(Complex.Exp(ComplexSpecial.LogGamma(z)), ComplexSpecial.Gamma(z), 1e-11);
        }

        Boolean pole = Double.IsNaN(ComplexSpecial.Gamma(-3).Real) && Double.IsNaN(ComplexSpecial.Gamma(0).Real);
        Console.WriteLine(real + " " + table + " " + recurrenceC + " " + reflection + " " + (logarithm && pole));

        // Digamma: psi(1) = -gamma, the recurrence, the real one, the reflection.
        Boolean d1 = NearC(ComplexSpecial.Digamma(1), -0.5772156649015329, 1e-13) && NearC(ComplexSpecial.Digamma(3.7), Special.Digamma(3.7), 1e-12) && NearC(ComplexSpecial.Digamma(-1.3), Special.Digamma(-1.3), 1e-11);
        Complex w1 = new Complex(1.5, -2), w2 = new Complex(-3.2, 0.7);
        Boolean d2 = NearC(ComplexSpecial.Digamma(w1 + 1), ComplexSpecial.Digamma(w1) + 1 / w1, 1e-12) && NearC(ComplexSpecial.Digamma(w2 + 1), ComplexSpecial.Digamma(w2) + 1 / w2, 1e-11);
        Boolean d3 = NearC(ComplexSpecial.Digamma(1 - w1) - ComplexSpecial.Digamma(w1), Math.PI * Complex.Cos(Math.PI * w1) / Complex.Sin(Math.PI * w1), 1e-11);
        Complex step = ComplexSpecial.LogGamma(w1 + 1e-6) - ComplexSpecial.LogGamma(w1 - 1e-6);
        Boolean d4 = NearC(step / 2e-6, ComplexSpecial.Digamma(w1), 1e-7);
        Console.WriteLine(d1 + " " + d2 + " " + d3 + " " + d4);
    }
}
