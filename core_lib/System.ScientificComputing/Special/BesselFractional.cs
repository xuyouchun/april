/*
 *  System.ScientificComputing.dll
 *
 *  The Bessel functions of any real order nu >= 0 (J, Y, I, K) for x > 0, by the method of Steed and of Temme: the continued fractions give the ratio of the derivative to the function,
 *  the series of Temme (x < 2) or the continued fraction CF2 (x >= 2) give the functions of the order that is the fractional part of nu (between -1/2 and 1/2), and the recurrence
 *  goes up to the order that is wanted. The Airy functions Ai and Bi are made of them (the orders 1/3 and 2/3). The functions of a complex argument: Gamma, LogGamma (the
 *  approximation of Lanczos), Digamma (the series of Stirling, with the recurrence).
 */

import System;

namespace SpecialFunctions;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public static partial class Bessel
{
    // The functions of the order nu (a real number, nu >= 0) for x > 0. For a whole order the functions of the whole order (the integrals) are used.
    public static Double J(Double nu, Double x)
    {
        if (nu < 0 || Double.IsNaN(nu) || Double.IsNaN(x))
            return Double.NaN;

        if (x < 0)
            return Double.NaN;

        if (x == 0)
            return nu == 0? 1 : 0;

        Double j, y;
        __JY(nu, x, out j, out y);
        return j;
    }

    public static Double Y(Double nu, Double x)
    {
        if (nu < 0 || Double.IsNaN(nu) || Double.IsNaN(x) || x < 0)
            return Double.NaN;

        if (x == 0)
            return Double.NegativeInfinity;

        Double j, y;
        __JY(nu, x, out j, out y);
        return y;
    }

    public static Double I(Double nu, Double x)
    {
        if (nu < 0 || Double.IsNaN(nu) || Double.IsNaN(x) || x < 0)
            return Double.NaN;

        if (x == 0)
            return nu == 0? 1 : 0;

        Double i, k;
        __IK(nu, x, out i, out k);
        return i;
    }

    public static Double K(Double nu, Double x)
    {
        if (nu < 0 || Double.IsNaN(nu) || Double.IsNaN(x) || x < 0)
            return Double.NaN;

        if (x == 0)
            return Double.PositiveInfinity;

        Double i, k;
        __IK(nu, x, out i, out k);
        return k;
    }

    // The coefficients of the series of 1 / Gamma(z) = sum c[k] z^k (Abramowitz and Stegun 6.1.34).
    private static Double[] __Reciprocal()
    {
        return new Double[] {
            0, 1.0, 0.5772156649015329, -0.6558780715202538, -0.0420026350340952, 0.1665386113822915, -0.0421977345555443, -0.0096219715278770, 0.0072189432466630,
            -0.0011651675918591, -0.0002152416741149, 0.0001280502823882, -0.0000201348547807, -0.0000012504934821, 0.0000011330272020, -0.0000002056338417,
            0.0000000061160950, 0.0000000050020075, -0.0000000011812746, 0.0000000001043427, 0.0000000000077823, -0.0000000000036968, 0.0000000000005100,
            -0.0000000000000206, -0.0000000000000054, 0.0000000000000014, 0.0000000000000001 };
    }

    // gam1 = (1 / Gamma(1 - mu) - 1 / Gamma(1 + mu)) / (2 mu), gam2 = (1 / Gamma(1 - mu) + 1 / Gamma(1 + mu)) / 2, gampl = 1 / Gamma(1 + mu), gammi = 1 / Gamma(1 - mu), for |mu| <= 1/2.
    private static Void __Gammas(Double mu, out Double gam1, out Double gam2, out Double gampl, out Double gammi)
    {
        Double[] c = __Reciprocal();
                // 1 / Gamma(1 + mu) = sum c[k] mu^(k - 1).
        Double odd = 0, even = 0;
        Double mu2 = mu * mu;
        Double p = 1;
        for (Int32 k = 1; k < c.Length; k += 2)
        {
            odd += c[k] * p;
            p *= mu2;
        }

        p = 1;
        for (Int32 k = 2; k < c.Length; k += 2)
        {
            even += c[k] * p;
            p *= mu2;
        }

        gam1 = -even;
        gam2 = odd;
        gampl = odd + even * mu;
        gammi = odd - even * mu;
    }

    private static Void __JY(Double xnu, Double x, out Double rj, out Double ry)
    {
        Int32 maxit = 100000;
        Double eps = 1e-16, fpmin = 1e-300, xmin = 2.0;

        Int32 nl = x < xmin? (Int32)(xnu + 0.5) : Math.Max(0, (Int32)(xnu - x + 1.5));
        Double xmu = xnu - nl, xmu2 = xmu * xmu;
        Double xi = 1.0 / x, xi2 = 2.0 * xi, w = xi2 / Math.PI;
        Int32 isign = 1;
        Double h = xnu * xi;
        if (h < fpmin)
            h = fpmin;

        Double b = xi2 * xnu, d = 0.0, c = h;
        for (Int32 i = 1; i <= maxit; i++)
        {
            b += xi2;
            d = b - d;
            if (Math.Abs(d) < fpmin)
                d = fpmin;

            c = b - 1.0 / c;
            if (Math.Abs(c) < fpmin)
                c = fpmin;

            d = 1.0 / d;
            Double del = c * d;
            h = del * h;
            if (d < 0.0)
                isign = -isign;

            if (Math.Abs(del - 1.0) < eps)
                break;
        }

        Double rjl = isign * fpmin, rjpl = h * rjl, rjl1 = rjl, rjp1 = rjpl;
        Double fact = xnu * xi;
        for (Int32 l = nl; l >= 1; l--)
        {
            Double rjtemp = fact * rjl + rjpl;
            fact -= xi;
            rjpl = fact * rjtemp - rjl;
            rjl = rjtemp;
        }

        if (rjl == 0.0)
            rjl = eps;

        Double f = rjpl / rjl;
        Double rjmu, rymu, rymup, ry1;

        if (x < xmin)
        {
            Double x2 = 0.5 * x, pimu = Math.PI * xmu;
            fact = Math.Abs(pimu) < eps? 1.0 : pimu / Math.Sin(pimu);
            d = -Math.Log(x2);
            Double e = xmu * d;
            Double fact2 = Math.Abs(e) < eps? 1.0 : Math.Sinh(e) / e;

            Double gam1, gam2, gampl, gammi;
            __Gammas(xmu, out gam1, out gam2, out gampl, out gammi);

            Double ff = 2.0 / Math.PI * fact * (gam1 * Math.Cosh(e) + gam2 * fact2 * d);
            e = Math.Exp(e);
            Double p = e / (gampl * Math.PI);
            Double q = 1.0 / (e * Math.PI * gammi);
            Double pimu2 = 0.5 * pimu;
            Double fact3 = Math.Abs(pimu2) < eps? 1.0 : Math.Sin(pimu2) / pimu2;
            Double r = Math.PI * pimu2 * fact3 * fact3;
            c = 1.0;
            d = -x2 * x2;
            Double sum = ff + r * q, sum1 = p;

            for (Int32 i = 1; i <= maxit; i++)
            {
                ff = (i * ff + p + q) / (i * i - xmu2);
                c *= d / i;
                p /= i - xmu;
                q /= i + xmu;
                Double del = c * (ff + r * q);
                sum += del;
                Double del1 = c * p - i * del;
                sum1 += del1;
                if (Math.Abs(del) < (1.0 + Math.Abs(sum)) * eps)
                    break;
            }

            rymu = -sum;
            ry1 = -sum1 * xi2;
            rymup = xmu * xi * rymu - ry1;
            rjmu = w / (rymup - f * rymu);
        }
        else
        {
            Double a = 0.25 - xmu2, p = -0.5 * xi, q = 1.0;
            Double br = 2.0 * x, bi = 2.0;
            fact = a * xi / (p * p + q * q);
            Double cr = br + q * fact, ci = bi + p * fact;
            Double den = br * br + bi * bi;
            Double dr = br / den, di = -bi / den;
            Double dlr = cr * dr - ci * di, dli = cr * di + ci * dr;
            Double temp = p * dlr - q * dli;
            q = p * dli + q * dlr;
            p = temp;

            for (Int32 i = 2; i <= maxit; i++)
            {
                a += 2 * (i - 1);
                bi += 2.0;
                dr = a * dr + br;
                di = a * di + bi;
                if (Math.Abs(dr) + Math.Abs(di) < fpmin)
                    dr = fpmin;

                fact = a / (cr * cr + ci * ci);
                cr = br + cr * fact;
                ci = bi - ci * fact;
                if (Math.Abs(cr) + Math.Abs(ci) < fpmin)
                    cr = fpmin;

                den = dr * dr + di * di;
                dr /= den;
                di /= -den;
                dlr = cr * dr - ci * di;
                dli = cr * di + ci * dr;
                temp = p * dlr - q * dli;
                q = p * dli + q * dlr;
                p = temp;

                if (Math.Abs(dlr - 1.0) + Math.Abs(dli) < eps)
                    break;
            }

            Double gam = (p - f) / q;
            rjmu = Math.Sqrt(w / ((p - f) * gam + q));
            if (rjl < 0)
                rjmu = -rjmu;

            rymu = rjmu * gam;
            rymup = rymu * (p + q / gam);
            ry1 = xmu * xi * rymu - rymup;
        }

        fact = rjmu / rjl;
        rj = rjl1 * fact;

        for (Int32 i = 1; i <= nl; i++)
        {
            Double rytemp = (xmu + i) * xi2 * ry1 - rymu;
            rymu = ry1;
            ry1 = rytemp;
        }

        ry = rymu;
    }

    private static Void __IK(Double xnu, Double x, out Double ri, out Double rk)
    {
        Int32 maxit = 100000;
        Double eps = 1e-16, fpmin = 1e-300, xmin = 2.0;

        Int32 nl = (Int32)(xnu + 0.5);
        Double xmu = xnu - nl, xmu2 = xmu * xmu;
        Double xi = 1.0 / x, xi2 = 2.0 * xi;
        Double h = xnu * xi;
        if (h < fpmin)
            h = fpmin;

        Double b = xi2 * xnu, d = 0.0, c = h;
        for (Int32 i = 1; i <= maxit; i++)
        {
            b += xi2;
            d = 1.0 / (b + d);
            c = b + 1.0 / c;
            Double del = c * d;
            h = del * h;
            if (Math.Abs(del - 1.0) < eps)
                break;
        }

        Double ril = fpmin, ripl = h * ril, ril1 = ril;
        Double fact = xnu * xi;
        for (Int32 l = nl; l >= 1; l--)
        {
            Double ritemp = fact * ril + ripl;
            fact -= xi;
            ripl = fact * ritemp + ril;
            ril = ritemp;
        }

        Double f = ripl / ril;
        Double rkmu, rk1;

        if (x < xmin)
        {
            Double x2 = 0.5 * x, pimu = Math.PI * xmu;
            fact = Math.Abs(pimu) < eps? 1.0 : pimu / Math.Sin(pimu);
            d = -Math.Log(x2);
            Double e = xmu * d;
            Double fact2 = Math.Abs(e) < eps? 1.0 : Math.Sinh(e) / e;

            Double gam1, gam2, gampl, gammi;
            __Gammas(xmu, out gam1, out gam2, out gampl, out gammi);

            Double ff = fact * (gam1 * Math.Cosh(e) + gam2 * fact2 * d);
            Double sum = ff;
            e = Math.Exp(e);
            Double p = 0.5 * e / gampl, q = 0.5 / (e * gammi);
            c = 1.0;
            d = x2 * x2;
            Double sum1 = p;

            for (Int32 i = 1; i <= maxit; i++)
            {
                ff = (i * ff + p + q) / (i * i - xmu2);
                c *= d / i;
                p /= i - xmu;
                q /= i + xmu;
                Double del = c * ff;
                sum += del;
                Double del1 = c * (p - i * ff);
                sum1 += del1;
                if (Math.Abs(del) < Math.Abs(sum) * eps)
                    break;
            }

            rkmu = sum;
            rk1 = sum1 * xi2;
        }
        else
        {
            b = 2.0 * (1.0 + x);
            d = 1.0 / b;
            h = d;
            Double delh = d, q1 = 0.0, q2 = 1.0, a1 = 0.25 - xmu2;
            Double q = a1;
            c = a1;
            Double a = -a1, s = 1.0 + q * delh;

            for (Int32 i = 2; i <= maxit; i++)
            {
                a -= 2 * (i - 1);
                c = -a * c / i;
                Double qnew = (q1 - b * q2) / a;
                q1 = q2;
                q2 = qnew;
                q += c * qnew;
                b += 2.0;
                d = 1.0 / (b + a * d);
                delh = (b * d - 1.0) * delh;
                h += delh;
                Double dels = q * delh;
                s += dels;
                if (Math.Abs(dels / s) < eps)
                    break;
            }

            h = a1 * h;
            rkmu = Math.Sqrt(Math.PI / (2.0 * x)) * Math.Exp(-x) / s;
            rk1 = rkmu * (xmu + x + 0.5 - h) * xi;
        }

        Double rkmup = xmu * xi * rkmu - rk1;
        Double rimu = xi / (f * rkmu - rkmup);
        ri = rimu * ril1 / ril;

        for (Int32 i = 1; i <= nl; i++)
        {
            Double rktemp = (xmu + i) * xi2 * rk1 + rkmu;
            rkmu = rk1;
            rk1 = rktemp;
        }

        rk = rkmu;
    }
}

////////// ////////// ////////// ////////// //////////

// The functions of Airy: the solutions of y'' = x y; Ai falls when x goes up, Bi grows.
public static class Airy
{
    public static Double Ai(Double x)
    {
        if (Double.IsNaN(x))
            return x;

        if (x == 0)
            return 0.3550280538878172;

        Double zeta = 2.0 / 3.0 * Math.Pow(Math.Abs(x), 1.5);

        if (x > 0)
            return Math.Sqrt(x / 3.0) / Math.PI * Bessel.K(1.0 / 3.0, zeta);

        // Ai(-t) = sqrt(t) / 3 (J_1/3 + J_-1/3), with J_-nu = cos(nu pi) J_nu - sin(nu pi) Y_nu.
        Double t = -x;
        Double j = Bessel.J(1.0 / 3.0, zeta), y = Bessel.Y(1.0 / 3.0, zeta);
        Double jm = Math.Cos(Math.PI / 3.0) * j - Math.Sin(Math.PI / 3.0) * y;

        return Math.Sqrt(t) / 3.0 * (j + jm);
    }

    public static Double Bi(Double x)
    {
        if (Double.IsNaN(x))
            return x;

        if (x == 0)
            return 0.6149266274460007;

        Double zeta = 2.0 / 3.0 * Math.Pow(Math.Abs(x), 1.5);

        if (x > 0)
        {
            // I_-nu = I_nu + 2 / pi sin(nu pi) K_nu.
            Double i = Bessel.I(1.0 / 3.0, zeta), k = Bessel.K(1.0 / 3.0, zeta);
            Double im = i + 2.0 / Math.PI * Math.Sin(Math.PI / 3.0) * k;
            return Math.Sqrt(x / 3.0) * (im + i);
        }

        Double t = -x;
        Double j = Bessel.J(1.0 / 3.0, zeta), y = Bessel.Y(1.0 / 3.0, zeta);
        Double jm = Math.Cos(Math.PI / 3.0) * j - Math.Sin(Math.PI / 3.0) * y;

        return Math.Sqrt(t / 3.0) * (jm - j);
    }
}

////////// ////////// ////////// ////////// //////////

// The Gamma function, its logarithm, and the digamma function, of a complex argument.
public static class ComplexSpecial
{
    // log Gamma(z) for the numbers whose real part is positive (the approximation of Lanczos, g = 7, n = 9), and the reflection for the others; the imaginary part is the one of
    // the continuous branch for a real part that is positive.
    public static Complex LogGamma(Complex z)
    {
        if (z.Real < 0.5)
        {
            // Gamma(z) Gamma(1 - z) = pi / sin(pi z).
            return Complex.Log(Math.PI / Complex.Sin(Math.PI * z)) - LogGamma(1 - z);
        }

        Double[] g = new Double[] {
            0.99999999999980993, 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059, 12.507343278686905, -0.13857109526572012,
            9.9843695780195716e-6, 1.5056327351493116e-7 };

        Complex w = z - 1;
        Complex a = g[0];
        Complex t = w + 7.5;
        for (Int32 i = 1; i < 9; i++)
            a += g[i] / (w + i);

        return 0.5 * Math.Log(2 * Math.PI) + (w + 0.5) * Complex.Log(t) - t + Complex.Log(a);
    }

    public static Complex Gamma(Complex z)
    {
        // A whole number that is 0 or negative is a pole.
        if (z.Imaginary == 0 && z.Real <= 0 && z.Real == Math.Floor(z.Real))
            return Double.NaN;

        if (z.Real < 0.5)
            return Math.PI / (Complex.Sin(Math.PI * z) * Gamma(1 - z));

        return Complex.Exp(LogGamma(z));
    }

    // The derivative of log Gamma: the recurrence psi(z) = psi(z + 1) - 1 / z moves the argument to a real part that is more than 10, where the series of Stirling is used.
    public static Complex Digamma(Complex z)
    {
        if (z.Imaginary == 0 && z.Real <= 0 && z.Real == Math.Floor(z.Real))
            return Double.NaN;

        if (z.Real < 0.5)
        {
            // psi(1 - z) - psi(z) = pi cot(pi z).
            return Digamma(1 - z) - Math.PI * Complex.Cos(Math.PI * z) / Complex.Sin(Math.PI * z);
        }

        Complex sum = 0;
        while (z.Real < 10)
        {
            sum -= 1 / z;
            z += 1;
        }

        Complex inverse = 1 / z, inverse2 = inverse * inverse;
        Complex series = inverse2 * (1.0 / 12 - inverse2 * (1.0 / 120 - inverse2 * (1.0 / 252 - inverse2 * (1.0 / 240 - inverse2 * (1.0 / 132 - inverse2 * (691.0 / 32760 - inverse2 / 12))))));

        return sum + Complex.Log(z) - 0.5 * inverse - series;
    }
}
