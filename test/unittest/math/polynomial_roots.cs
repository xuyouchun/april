// The roots of the equations of the first, second, third and fourth degree: a x + b = 0, a x^2 + b x + c = 0, ... with real
// coefficients, all the roots, real or complex, with their multiplicity. The coefficients are given from the highest power.
//
//   * first degree:   x = -b / a.
//   * second degree:  the roots are q / a and c / q, with q = -(b + sign(b) sqrt(b^2 - 4ac)) / 2 (no subtraction of numbers that are
//                     almost the same, so a root that is very small keeps its digits); a negative discriminant gives the pair
//                     -b / 2a +- i sqrt(-disc) / 2a.
//   * third degree:   the equation is made monic and depressed (x = t - A/3, t^3 + p t + q = 0). With the discriminant
//                     D = (q/2)^2 + (p/3)^3: D > 0 one real root by Cardano (u = cbrt(-q/2 - sign(q) sqrt(D)), v = -p / 3u, t = u + v)
//                     and the pair -(u + v)/2 +- i (u - v) sqrt(3)/2; D < 0 three real roots by the trigonometric form
//                     t = 2 sqrt(-p/3) cos(acos(3q / (p m)) / 3 - 2 pi k / 3); D = 0 a double root.
//   * fourth degree:  the method of Ferrari: x = y - A/4, y^4 + p y^2 + q y + r = 0 is (y^2 + s y + t)(y^2 - s y + u) with
//                     s^2 = m, a positive root of the cubic m^3 + 2p m^2 + (p^2 - 4r) m - q^2 = 0, t = (p + m - q/s)/2,
//                     u = (p + m + q/s)/2; two quadratic equations give the roots. When q is 0 it is a quadratic in y^2.
//
// The roots are made better by a few steps of the method of Newton on the equation (complex numbers), a root that is 0 is taken out
// of the equation first (the constant that is 0), the roots whose imaginary part is only the error of a multiple root (less
// than 1e-6 of the root) are real, and the roots are sorted by the real part, then by the imaginary part. The output is made with six
// digits. The program checks its results: the roots of equations that are made from known roots (a lot of them, by a generator
// of numbers that does not change) are found again, and what the equations give for the roots is almost 0.

/* EXPECT

linear 2x - 6: 3.000000
linear 0x + 5: none
linear 0x + 0: all
linear x: 0.000000
leading zeros 0x^3 + 0x^2 + 2x - 6: 3.000000
quadratic x^2 - 5x + 6: 2.000000 | 3.000000
quadratic x^2 + 2x + 5: -1.000000-2.000000i | -1.000000+2.000000i
quadratic x^2 - 2x + 1: 1.000000 | 1.000000
quadratic 2x^2 + 4x: -2.000000 | 0.000000
quadratic x^2 + 4: 0.000000-2.000000i | 0.000000+2.000000i
quadratic x^2 - 2: -1.414214 | 1.414214
quadratic -x^2 + 3x - 2: 1.000000 | 2.000000
quadratic 0.5x^2 - 1.5x + 1: 1.000000 | 2.000000
quadratic 4x^2 + 4x + 5: -0.500000-1.000000i | -0.500000+1.000000i
quadratic x^2 + 100000000x + 1: -100000000.000000 | 0.000000
quadratic small root True
cubic x^3 - 6x^2 + 11x - 6: 1.000000 | 2.000000 | 3.000000
cubic x^3 - 1: -0.500000-0.866025i | -0.500000+0.866025i | 1.000000
cubic x^3 - 3x + 2: -2.000000 | 1.000000 | 1.000000
cubic x^3 + x + 1: -0.682328 | 0.341164-1.161541i | 0.341164+1.161541i
cubic x^3: 0.000000 | 0.000000 | 0.000000
cubic x^3 - 3x^2 + 3x - 1: 1.000000 | 1.000000 | 1.000000
cubic 2x^3 - 4x^2 - 22x + 24: -3.000000 | 1.000000 | 4.000000
cubic x^3 + 6x^2 + 12x + 8: -2.000000 | -2.000000 | -2.000000
cubic x^3 - 7x + 6: -3.000000 | 1.000000 | 2.000000
cubic x^3 + 3x^2 + 4x + 2: -1.000000-1.000000i | -1.000000 | -1.000000+1.000000i
cubic x^3 - 2: -0.629961-1.091124i | -0.629961+1.091124i | 1.259921
cubic x^3 - x^2: 0.000000 | 0.000000 | 1.000000
cubic x^3 + 2x^2 - 5x - 6: -3.000000 | -1.000000 | 2.000000
cubic x^3 - 15x - 4: -3.732051 | -0.267949 | 4.000000
quartic x^4 - 10x^3 + 35x^2 - 50x + 24: 1.000000 | 2.000000 | 3.000000 | 4.000000
quartic x^4 - 1: -1.000000 | 0.000000-1.000000i | 0.000000+1.000000i | 1.000000
quartic x^4 + 4: -1.000000-1.000000i | -1.000000+1.000000i | 1.000000-1.000000i | 1.000000+1.000000i
quartic x^4 - 5x^2 + 4: -2.000000 | -1.000000 | 1.000000 | 2.000000
quartic x^4 + 5x^2 + 4: 0.000000-2.000000i | 0.000000-1.000000i | 0.000000+1.000000i | 0.000000+2.000000i
quartic x^4 + x + 1: -0.727136-0.430014i | -0.727136+0.430014i | 0.727136-0.934099i | 0.727136+0.934099i
quartic x^4 - 2x^3 - 3x^2 + 4x + 4: -1.000000 | -1.000000 | 2.000000 | 2.000000
quartic x^4: 0.000000 | 0.000000 | 0.000000 | 0.000000
quartic x^4 - 4x^3 + 6x^2 - 4x + 1: 1.000000 | 1.000000 | 1.000000 | 1.000000
quartic x^4 + 4x^3 + 6x^2 + 4x + 1: -1.000000 | -1.000000 | -1.000000 | -1.000000
quartic x^4 - x^3: 0.000000 | 0.000000 | 0.000000 | 1.000000
quartic x^4 + 10x^3 + 35x^2 + 50x + 24: -4.000000 | -3.000000 | -2.000000 | -1.000000
quartic 3x^4 + 2x^3 - x^2 + 5x - 7: -1.785738 | 0.113023-1.204324i | 0.113023+1.204324i | 0.893026
quartic x^4 + 2x^2 + 1: 0.000000-1.000000i | 0.000000-1.000000i | 0.000000+1.000000i | 0.000000+1.000000i
quartic x^4 - 8x^3 + 24x^2 - 32x + 17: 1.292893-0.707107i | 1.292893+0.707107i | 2.707107-0.707107i | 2.707107+0.707107i
quartic 2x^4 - 3x^3 - 3x^2 + 6x - 2: -1.414214 | 0.500000 | 1.000000 | 1.414214
quartic x^4 - 16x^3 + 86x^2 - 176x + 105: 1.000000 | 3.000000 | 5.000000 | 7.000000
quartic x^4 + 6x^2 + 25: -1.000000-2.000000i | -1.000000+2.000000i | 1.000000-2.000000i | 1.000000+2.000000i
quartic 4x^4 - 4x^3 + 13x^2 - 12x + 9: -0.100760-1.621616i | -0.100760+1.621616i | 0.600760-0.701019i | 0.600760+0.701019i
round trip degree 1: roots found again 300 of 300, small residuals 300 of 300
round trip degree 2: roots found again 300 of 300, small residuals 300 of 300
round trip degree 3: roots found again 300 of 300, small residuals 300 of 300
round trip degree 4: roots found again 300 of 300, small residuals 300 of 300

*/

import System;

using System;

// A complex number.
struct Complex
{
    public Double Re;
    public Double Im;

    public Complex(Double re, Double im)
    {
        Re = re;
        Im = im;
    }

    public static Complex operator +(Complex a, Complex b) => new Complex(a.Re + b.Re, a.Im + b.Im);

    public static Complex operator -(Complex a, Complex b) => new Complex(a.Re - b.Re, a.Im - b.Im);

    public static Complex operator *(Complex a, Complex b) => new Complex(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);

    public static Complex operator *(Complex a, Double k) => new Complex(a.Re * k, a.Im * k);

    // The division of Smith: no overflow when the parts are large.
    public static Complex operator /(Complex a, Complex b)
    {
        if (Math.Abs(b.Re) >= Math.Abs(b.Im))
        {
            Double ratio = b.Im / b.Re;
            Double denominator = b.Re + b.Im * ratio;
            return new Complex((a.Re + a.Im * ratio) / denominator, (a.Im - a.Re * ratio) / denominator);
        }
        else
        {
            Double ratio = b.Re / b.Im;
            Double denominator = b.Re * ratio + b.Im;
            return new Complex((a.Re * ratio + a.Im) / denominator, (a.Im * ratio - a.Re) / denominator);
        }
    }

    // The modulus, scaled so that the squares do not overflow.
    public Double Abs()
    {
        Double x = Math.Abs(Re), y = Math.Abs(Im);
        Double m = x > y ? x : y;
        if (m == 0)
            return 0;

        Double u = x / m, v = y / m;
        return m * Math.Sqrt(u * u + v * v);
    }

    // The square root that has a real part that is not negative.
    public static Complex Sqrt(Complex z)
    {
        Double r = z.Abs();
        if (r == 0)
            return new Complex(0, 0);

        if (z.Re >= 0)
        {
            Double re = Math.Sqrt((r + z.Re) / 2);
            return new Complex(re, z.Im / (2 * re));
        }

        Double im = Math.Sqrt((r - z.Re) / 2);
        if (z.Im < 0)
            im = -im;

        return new Complex(z.Im / (2 * im), im);
    }
}

class Equations
{
    private const Double Pi = 3.14159265358979323846;

    // The real cube root.
    private static Double Cbrt(Double x)
    {
        if (x == 0)
            return 0;

        Double a = Math.Abs(x);
        Double y = Math.Pow(a, 1.0 / 3.0);

        // Two steps of Newton: y = y - (y^3 - a) / (3 y^2).
        y = y - (y * y * y - a) / (3 * y * y);
        y = y - (y * y * y - a) / (3 * y * y);

        return x < 0 ? -y : y;
    }

    // a x + b = 0, a is not 0.
    private static Complex[] Linear(Double a, Double b)
    {
        return new Complex[] { new Complex(-b / a, 0) };
    }

    // a x^2 + b x + c = 0, a is not 0.
    private static Complex[] Quadratic(Double a, Double b, Double c)
    {
        Double disc = b * b - 4 * a * c;

        if (disc >= 0)
        {
            Double root = Math.Sqrt(disc);
            Double q = -0.5 * (b >= 0 ? b + root : b - root);

            Double x1 = q / a;
            Double x2 = q != 0 ? c / q : x1;

            return new Complex[] { new Complex(x1, 0), new Complex(x2, 0) };
        }

        Double re = -b / (2 * a);
        Double im = Math.Sqrt(-disc) / (2 * Math.Abs(a));

        return new Complex[] { new Complex(re, im), new Complex(re, -im) };
    }

    // a x^3 + b x^2 + c x + d = 0, a is not 0.
    private static Complex[] Cubic(Double a, Double b, Double c, Double d)
    {
        Double A = b / a, B = c / a, C = d / a;

        // x = t - A / 3: t^3 + p t + q = 0.
        Double shift = -A / 3;
        Double p = B - A * A / 3;
        Double q = 2 * A * A * A / 27 - A * B / 3 + C;

        Double half = q / 2, third = p / 3;
        Double disc = half * half + third * third * third;
        Double size = half * half + Math.Abs(third * third * third);

        Complex[] roots = new Complex[3];

        if (size == 0)
        {
            // p = q = 0: a triple root.
            roots[0] = roots[1] = roots[2] = new Complex(shift, 0);
        }
        else if (Math.Abs(disc) <= 1e-13 * size)
        {
            // A double root (-3q / 2p) and a simple one (3q / p).
            Double simple = 3 * q / p, twice = -3 * q / (2 * p);
            roots[0] = new Complex(simple + shift, 0);
            roots[1] = roots[2] = new Complex(twice + shift, 0);
        }
        else if (disc > 0)
        {
            // One real root and a pair.
            Double root = Math.Sqrt(disc);
            Double w = q >= 0 ? -half - root : -half + root;
            Double u = Cbrt(w);
            Double v = -third / u;

            roots[0] = new Complex(u + v + shift, 0);
            roots[1] = new Complex(-(u + v) / 2 + shift, (u - v) * Math.Sqrt(3.0) / 2);
            roots[2] = new Complex(-(u + v) / 2 + shift, -(u - v) * Math.Sqrt(3.0) / 2);
        }
        else
        {
            // Three real roots, p < 0.
            Double m = 2 * Math.Sqrt(-third);
            Double cosine = 3 * q / (p * m);
            if (cosine > 1)
                cosine = 1;
            else if (cosine < -1)
                cosine = -1;

            Double phi = Math.Acos(cosine) / 3;

            for (Int32 k = 0; k < 3; k++)
                roots[k] = new Complex(m * Math.Cos(phi - 2 * Pi * k / 3) + shift, 0);
        }

        return roots;
    }

    // a x^4 + b x^3 + c x^2 + d x + e = 0, a is not 0.
    private static Complex[] Quartic(Double a, Double b, Double c, Double d, Double e)
    {
        Double A = b / a, B = c / a, C = d / a, D = e / a;

        // x = y - A / 4: y^4 + p y^2 + q y + r = 0.
        Double shift = -A / 4;
        Double p = B - 3 * A * A / 8;
        Double q = C - A * B / 2 + A * A * A / 8;
        Double r = D - A * C / 4 + A * A * B / 16 - 3 * A * A * A * A / 256;

        // The size of the roots, to tell whether q is 0 (its unit is the cube of the one of y).
        Double length = Math.Sqrt(Math.Abs(p));
        Double l2 = Math.Sqrt(Math.Sqrt(Math.Abs(r)));
        if (l2 > length)
            length = l2;

        Complex[] y = new Complex[4];

        if (Math.Abs(q) <= 1e-12 * length * length * length)
        {
            // A quadratic equation in y^2.
            Complex[] z = Quadratic(1, p, r);

            for (Int32 k = 0; k < 2; k++)
            {
                Complex s = Complex.Sqrt(z[k]);
                y[2 * k] = s;
                y[2 * k + 1] = new Complex(-s.Re, -s.Im);
            }
        }
        else
        {
            // The resolvent: m^3 + 2p m^2 + (p^2 - 4r) m - q^2 = 0 has a real root that is positive (it is -q^2 at 0).
            Complex[] resolvent = Cubic(1, 2 * p, p * p - 4 * r, -q * q);

            Double m = 0;
            for (Int32 k = 0; k < 3; k++)
            {
                Double mod = resolvent[k].Abs();
                if (Math.Abs(resolvent[k].Im) <= 1e-9 * (mod > 1 ? mod : 1) && resolvent[k].Re > m)
                    m = resolvent[k].Re;
            }

            // Two steps of Newton on the resolvent.
            for (Int32 k = 0; k < 2; k++)
            {
                Double f = ((m + 2 * p) * m + (p * p - 4 * r)) * m - q * q;
                Double df = (3 * m + 4 * p) * m + (p * p - 4 * r);
                if (df != 0)
                    m = m - f / df;
            }

            Double s = Math.Sqrt(m);
            Double t = (p + m - q / s) / 2;
            Double u = (p + m + q / s) / 2;

            Complex[] first = Quadratic(1, s, t);
            Complex[] second = Quadratic(1, -s, u);

            y[0] = first[0];
            y[1] = first[1];
            y[2] = second[0];
            y[3] = second[1];
        }

        Complex[] roots = new Complex[4];
        for (Int32 k = 0; k < 4; k++)
            roots[k] = new Complex(y[k].Re + shift, y[k].Im);

        return roots;
    }

    // The value of the polynomial (the coefficients from the highest power) and of its derivative at x, by the scheme of Horner.
    private static Complex Horner(Double[] c, Int32 count, Complex x, out Complex derivative)
    {
        Complex value = new Complex(c[0], 0);
        Complex slope = new Complex(0, 0);

        for (Int32 k = 1; k < count; k++)
        {
            slope = slope * x + value;
            value = value * x + new Complex(c[k], 0);
        }

        derivative = slope;
        return value;
    }

    // The value of the polynomial.
    public static Complex Eval(Double[] c, Complex x)
    {
        Complex derivative;
        return Horner(c, c.Length, x, out derivative);
    }

    // A few steps of Newton, a step is taken only when the value goes down.
    private static Complex Polish(Double[] c, Int32 count, Complex x)
    {
        for (Int32 step = 0; step < 4; step++)
        {
            Complex slope;
            Complex value = Horner(c, count, x, out slope);

            if (slope.Abs() == 0 || value.Abs() == 0)
                break;

            Complex next = x - value / slope;
            Complex slope2;
            Complex value2 = Horner(c, count, next, out slope2);

            if (value2.Abs() >= value.Abs())
                break;

            x = next;
        }

        return x;
    }

    // The key of a number to sort and to compare: millionths.
    private static Int64 Key(Double v)
    {
        Int64 n = (Int64)(Math.Abs(v) * 1000000.0 + 0.5);
        return v < 0 ? -n : n;
    }

    // All the roots of the equation c[0] x^n + c[1] x^(n-1) + ... + c[n] = 0, n is at most 4. null when every coefficient is 0 (every
    // number is a root), an array that has no root when the equation is a constant that is not 0.
    public static Complex[] Solve(Double[] c)
    {
        Int32 first = 0;
        while (first < c.Length && c[first] == 0)
            first++;

        if (first == c.Length)
            return null;

        Int32 degree = c.Length - 1 - first;
        if (degree > 4)
            throw new OutOfRangeException();

        // The coefficients without the zeros at the beginning, and the roots that are 0 (the zeros at the end).
        Int32 zeros = 0;
        while (zeros < degree && c[c.Length - 1 - zeros] == 0)
            zeros++;

        Int32 count = degree - zeros + 1;
        Double[] p = new Double[count];
        for (Int32 k = 0; k < count; k++)
            p[k] = c[first + k];

        Complex[] found;
        switch (count - 1)
        {
            case 0:
                found = new Complex[0];
                break;

            case 1:
                found = Linear(p[0], p[1]);
                break;

            case 2:
                found = Quadratic(p[0], p[1], p[2]);
                break;

            case 3:
                found = Cubic(p[0], p[1], p[2], p[3]);
                break;

            default:
                found = Quartic(p[0], p[1], p[2], p[3], p[4]);
                break;
        }

        Complex[] roots = new Complex[degree];
        for (Int32 k = 0; k < found.Length; k++)
        {
            Complex x = Polish(p, count, found[k]);

            // The imaginary part of a multiple root that is only the error of the calculation.
            Double size = x.Abs();
            if (Math.Abs(x.Im) <= 1e-6 * (size > 1 ? size : 1))
                x = new Complex(x.Re, 0);

            roots[k] = x;
        }

        for (Int32 k = found.Length; k < degree; k++)
            roots[k] = new Complex(0, 0);

        // Sorted by the real part, then by the imaginary part (insertion sort, the keys are millionths).
        for (Int32 i = 1; i < roots.Length; i++)
        {
            Complex x = roots[i];
            Int32 j = i - 1;

            while (j >= 0 && (Key(roots[j].Re) > Key(x.Re) || (Key(roots[j].Re) == Key(x.Re) && Key(roots[j].Im) > Key(x.Im))))
            {
                roots[j + 1] = roots[j];
                j--;
            }

            roots[j + 1] = x;
        }

        return roots;
    }
}

class Program
{
    // A number with six digits after the point.
    private static String Digits(Double v)
    {
        Int64 n = (Int64)(Math.Abs(v) * 1000000.0 + 0.5);

        Int64 whole = n / 1000000, fraction = n % 1000000;
        String f = fraction.ToString();
        while (f.Length < 6)
            f = "0" + f;

        return (v < 0 && n != 0 ? "-" : "") + whole + "." + f;
    }

    private static String Show(Complex x)
    {
        if (x.Im == 0)
            return Digits(x.Re);

        return Digits(x.Re) + (x.Im < 0 ? "-" : "+") + Digits(Math.Abs(x.Im)) + "i";
    }

    // The roots of the equation, in a line.
    private static void Print(String equation, Double[] c)
    {
        Complex[] roots = Equations.Solve(c);

        String result;
        if (roots == null)
        {
            result = "all";
        }
        else if (roots.Length == 0)
        {
            result = "none";
        }
        else
        {
            result = "";
            for (Int32 k = 0; k < roots.Length; k++)
                result = result + (k > 0 ? " | " : "") + Show(roots[k]);
        }

        Console.WriteLine(equation + ": " + result);
    }

    // A generator of numbers that does not change: [0, 1).
    private static Int64 __state = 20231127;

    private static Double Next()
    {
        __state = (__state * 1103515245 + 12345) % 2147483648;
        return (Double)__state / 2147483648.0;
    }

    // The coefficients of a * (x - r0)(x - r1)...: the product, made one factor after the other.
    private static Double[] FromRoots(Double a, Complex[] roots)
    {
        Complex[] c = new Complex[roots.Length + 1];
        c[0] = new Complex(1, 0);

        for (Int32 i = 0; i < roots.Length; i++)
        {
            for (Int32 k = i + 1; k >= 1; k--)
                c[k] = c[k] - roots[i] * c[k - 1];
        }

        Double[] result = new Double[roots.Length + 1];
        for (Int32 k = 0; k < result.Length; k++)
            result[k] = a * c[k].Re;

        return result;
    }

    // Whether every root that was given is in the roots that were found (each found root is used once).
    private static Boolean Same(Complex[] expected, Complex[] found)
    {
        if (found == null || found.Length != expected.Length)
            return false;

        Boolean[] used = new Boolean[found.Length];

        for (Int32 i = 0; i < expected.Length; i++)
        {
            Int32 best = -1;
            Double distance = 0;

            for (Int32 j = 0; j < found.Length; j++)
            {
                if (used[j])
                    continue;

                Double d = (expected[i] - found[j]).Abs();
                if (best < 0 || d < distance)
                {
                    best = j;
                    distance = d;
                }
            }

            if (best < 0 || distance > 1e-6 * (1 + expected[i].Abs()))
                return false;

            used[best] = true;
        }

        return true;
    }

    // The value of the equation at a root, in the size of its terms: it is about the error of the arithmetic.
    private static Double Residual(Double[] c, Complex root)
    {
        Double terms = 0;
        Double power = 1;
        Double modulus = root.Abs();

        for (Int32 k = c.Length - 1; k >= 0; k--)
        {
            terms = terms + Math.Abs(c[k]) * power;
            power = power * modulus;
        }

        return Equations.Eval(c, root).Abs() / terms;
    }

    // Equations that are made of random roots (real and pairs), with a leading coefficient that is not 1: the roots are found again.
    private static void RoundTrip(Int32 degree, Int32 count)
    {
        Int32 passed = 0, small = 0;

        for (Int32 test = 0; test < count; test++)
        {
            Complex[] roots = new Complex[degree];
            Int32 made = 0;

            // The roots are not closer than 0.3 to each other (the equations that are almost multiple are not for this test).
            while (made < degree)
            {
                Boolean pair = degree - made >= 2 && Next() < 0.5;
                Double re = Next() * 10 - 5;
                Double im = pair ? 0.2 + Next() * 4.8 : 0;

                Complex a = new Complex(re, im), b = new Complex(re, -im);
                Boolean apart = true;

                for (Int32 k = 0; k < made; k++)
                {
                    if ((roots[k] - a).Abs() < 0.3 || (roots[k] - b).Abs() < 0.3)
                        apart = false;
                }

                if (pair && 2 * im < 0.3)
                    apart = false;

                if (!apart)
                    continue;

                roots[made++] = a;
                if (pair)
                    roots[made++] = b;
            }

            Double lead = (Next() < 0.5 ? -1 : 1) * (0.5 + Next() * 2.5);
            Double[] c = FromRoots(lead, roots);

            Complex[] found = Equations.Solve(c);
            if (Same(roots, found))
                passed++;

            Boolean ok = found != null;
            for (Int32 k = 0; ok && k < found.Length; k++)
                ok = Residual(c, found[k]) < 1e-9;

            if (ok)
                small++;
        }

        Console.WriteLine("round trip degree " + degree + ": roots found again " + passed + " of " + count + ", small residuals " + small + " of " + count);
    }

    [EntryPoint]
    public static void Main()
    {
        // The first degree.
        Print("linear 2x - 6", new Double[] { 2, -6 });
        Print("linear 0x + 5", new Double[] { 0, 5 });
        Print("linear 0x + 0", new Double[] { 0, 0 });
        Print("linear x", new Double[] { 1, 0 });
        Print("leading zeros 0x^3 + 0x^2 + 2x - 6", new Double[] { 0, 0, 2, -6 });

        // The second degree.
        Print("quadratic x^2 - 5x + 6", new Double[] { 1, -5, 6 });
        Print("quadratic x^2 + 2x + 5", new Double[] { 1, 2, 5 });
        Print("quadratic x^2 - 2x + 1", new Double[] { 1, -2, 1 });
        Print("quadratic 2x^2 + 4x", new Double[] { 2, 4, 0 });
        Print("quadratic x^2 + 4", new Double[] { 1, 0, 4 });
        Print("quadratic x^2 - 2", new Double[] { 1, 0, -2 });
        Print("quadratic -x^2 + 3x - 2", new Double[] { -1, 3, -2 });
        Print("quadratic 0.5x^2 - 1.5x + 1", new Double[] { 0.5, -1.5, 1 });
        Print("quadratic 4x^2 + 4x + 5", new Double[] { 4, 4, 5 });

        // A root that is very small keeps its digits (q / a and c / q: no subtraction of numbers that are almost the same).
        Complex[] stable = Equations.Solve(new Double[] { 1, 100000000, 1 });
        Print("quadratic x^2 + 100000000x + 1", new Double[] { 1, 100000000, 1 });
        Console.WriteLine("quadratic small root " + (Math.Abs(stable[1].Re + 1e-8) < 1e-8 * 1e-9));

        // The third degree.
        Print("cubic x^3 - 6x^2 + 11x - 6", new Double[] { 1, -6, 11, -6 });
        Print("cubic x^3 - 1", new Double[] { 1, 0, 0, -1 });
        Print("cubic x^3 - 3x + 2", new Double[] { 1, 0, -3, 2 });
        Print("cubic x^3 + x + 1", new Double[] { 1, 0, 1, 1 });
        Print("cubic x^3", new Double[] { 1, 0, 0, 0 });
        Print("cubic x^3 - 3x^2 + 3x - 1", new Double[] { 1, -3, 3, -1 });
        Print("cubic 2x^3 - 4x^2 - 22x + 24", new Double[] { 2, -4, -22, 24 });
        Print("cubic x^3 + 6x^2 + 12x + 8", new Double[] { 1, 6, 12, 8 });
        Print("cubic x^3 - 7x + 6", new Double[] { 1, 0, -7, 6 });
        Print("cubic x^3 + 3x^2 + 4x + 2", new Double[] { 1, 3, 4, 2 });
        Print("cubic x^3 - 2", new Double[] { 1, 0, 0, -2 });
        Print("cubic x^3 - x^2", new Double[] { 1, -1, 0, 0 });
        Print("cubic x^3 + 2x^2 - 5x - 6", new Double[] { 1, 2, -5, -6 });
        Print("cubic x^3 - 15x - 4", new Double[] { 1, 0, -15, -4 });

        // The fourth degree.
        Print("quartic x^4 - 10x^3 + 35x^2 - 50x + 24", new Double[] { 1, -10, 35, -50, 24 });
        Print("quartic x^4 - 1", new Double[] { 1, 0, 0, 0, -1 });
        Print("quartic x^4 + 4", new Double[] { 1, 0, 0, 0, 4 });
        Print("quartic x^4 - 5x^2 + 4", new Double[] { 1, 0, -5, 0, 4 });
        Print("quartic x^4 + 5x^2 + 4", new Double[] { 1, 0, 5, 0, 4 });
        Print("quartic x^4 + x + 1", new Double[] { 1, 0, 0, 1, 1 });
        Print("quartic x^4 - 2x^3 - 3x^2 + 4x + 4", new Double[] { 1, -2, -3, 4, 4 });
        Print("quartic x^4", new Double[] { 1, 0, 0, 0, 0 });
        Print("quartic x^4 - 4x^3 + 6x^2 - 4x + 1", new Double[] { 1, -4, 6, -4, 1 });
        Print("quartic x^4 + 4x^3 + 6x^2 + 4x + 1", new Double[] { 1, 4, 6, 4, 1 });
        Print("quartic x^4 - x^3", new Double[] { 1, -1, 0, 0, 0 });
        Print("quartic x^4 + 10x^3 + 35x^2 + 50x + 24", new Double[] { 1, 10, 35, 50, 24 });
        Print("quartic 3x^4 + 2x^3 - x^2 + 5x - 7", new Double[] { 3, 2, -1, 5, -7 });
        Print("quartic x^4 + 2x^2 + 1", new Double[] { 1, 0, 2, 0, 1 });
        Print("quartic x^4 - 8x^3 + 24x^2 - 32x + 17", new Double[] { 1, -8, 24, -32, 17 });
        Print("quartic 2x^4 - 3x^3 - 3x^2 + 6x - 2", new Double[] { 2, -3, -3, 6, -2 });
        Print("quartic x^4 - 16x^3 + 86x^2 - 176x + 105", new Double[] { 1, -16, 86, -176, 105 });
        Print("quartic x^4 + 6x^2 + 25", new Double[] { 1, 0, 6, 0, 25 });
        Print("quartic 4x^4 - 4x^3 + 13x^2 - 12x + 9", new Double[] { 4, -4, 13, -12, 9 });

        // Equations of random roots, found again.
        RoundTrip(1, 300);
        RoundTrip(2, 300);
        RoundTrip(3, 300);
        RoundTrip(4, 300);
    }
}
