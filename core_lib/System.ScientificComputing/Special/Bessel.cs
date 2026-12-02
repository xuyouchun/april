/*
 *  System.ScientificComputing.dll
 *
 *  Bessel: the Bessel functions of a whole order n >= 0, for Double: J (first kind), Y (second kind), I and K (the modified ones). They are made of the integrals that have a
 *  form where the rule of the trapezoids converges as fast as it can (J and I: the integral of a periodic function over a period; K: the integrand falls as a double exponential),
 *  and Y of the adaptive quadrature. The error is about 1e-15 (absolute for J and Y, relative for I and K).
 */

import System;

namespace SpecialFunctions;

using System;
using NumericalAnalysis;

////////// ////////// ////////// ////////// //////////

// The integrand of the part of Y that is over [0, pi]: sin(x sin(t) - n t).
internal sealed class BesselYPart
{
    public BesselYPart(Int32 n, Double x)
    {
        __n = n;
        __x = x;
    }

    public Double First(Double t) => Math.Sin(__x * Math.Sin(t) - __n * t);

    // The part over [0, infinity[: (exp(n t) + (-1)^n exp(-n t)) exp(-x sinh(t)).
    public Double Second(Double t)
    {
        Double decay = -__x * Math.Sinh(t);
        Double sign = (__n & 1) == 0? 1 : -1;

        return Math.Exp(__n * t + decay) + sign * Math.Exp(-__n * t + decay);
    }

    private Int32 __n;
    private Double __x;
}

public static partial class Bessel
{
    // J_n(x) = (1 / 2 pi) the integral of cos(n t - x sin t) over a period.
    public static Double J(Int32 n, Double x)
    {
        if (n < 0)
            return ((n & 1) == 0? 1 : -1) * J(-n, x);

        if (Double.IsNaN(x))
            return x;

        if (x == 0)
            return n == 0? 1 : 0;

        Int32 count = 2 * (n + (Int32)Math.Abs(x)) + 64;
        Double sum = 0, step = 2 * Math.PI / count;

        for (Int32 k = 0; k < count; k++)
        {
            Double t = k * step;
            sum += Math.Cos(n * t - x * Math.Sin(t));
        }

        return sum / count;
    }

    // Y_n(x) for x > 0: (1 / pi) the integral of sin(x sin t - n t) over [0, pi], minus (1 / pi) the integral of (e^(n t) + (-1)^n e^(-n t)) e^(-x sinh t) over [0, infinity[.
    public static Double Y(Int32 n, Double x)
    {
        if (n < 0)
            return ((n & 1) == 0? 1 : -1) * Y(-n, x);

        if (!(x > 0))
            return x == 0? Double.NegativeInfinity : Double.NaN;

        BesselYPart part = new BesselYPart(n, x);
        Double first = Integration.Quad<Double>(part.First, 0, Math.PI, 1e-16, 1e-14, 2000).Value;

        // The integrand of the second part is negligible where n t - x sinh(t) < -750.
        Double limit = 1;
        while (n * limit - x * Math.Sinh(limit) > -750 && limit < 700)
            limit *= 1.5;

        Double second = Integration.Quad<Double>(part.Second, 0, limit, 1e-16, 1e-14, 4000).Value;

        return (first - second) / Math.PI;
    }

    // The modified function I_n(x) times exp(-|x|): it does not overflow for the large x.
    public static Double IScaled(Int32 n, Double x)
    {
        if (n < 0)
            n = -n;

        Double a = Math.Abs(x);
        Double sign = x < 0 && (n & 1) != 0? -1 : 1;

        if (a == 0)
            return n == 0? 1 : 0;

        Int32 count = 2 * (n + (Int32)a) + 64;
        Double sum = 0, step = 2 * Math.PI / count;

        for (Int32 k = 0; k < count; k++)
        {
            Double t = k * step;
            sum += Math.Exp(a * (Math.Cos(t) - 1)) * Math.Cos(n * t);
        }

        return sign * sum / count;
    }

    // I_n(x) = (1 / 2 pi) the integral of exp(x cos t) cos(n t) over a period.
    public static Double I(Int32 n, Double x) => IScaled(n, x) * Math.Exp(Math.Abs(x));

    // K_n(x) for x > 0: the integral of exp(-x cosh t) cosh(n t) over [0, infinity[ (the rule of the trapezoids; the integrand falls as a double exponential).
    public static Double K(Int32 n, Double x)
    {
        if (n < 0)
            n = -n;

        if (!(x > 0))
            return x == 0? Double.PositiveInfinity : Double.NaN;

        Double step = 0.02;
        Double sum = 0.5 * Math.Exp(-x);

        for (Int32 k = 1; k < 100000; k++)
        {
            Double t = k * step;
            Double exponent = -x * Math.Cosh(t) + n * t;

            if (exponent < -760)
                break;

            // cosh(n t) = (e^(n t) + e^(-n t)) / 2, with the first factor taken into the exponent.
            sum += 0.5 * (Math.Exp(exponent) + Math.Exp(-x * Math.Cosh(t) - n * t));
        }

        return sum * step;
    }
}
