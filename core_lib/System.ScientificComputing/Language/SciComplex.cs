/*
 *  System.ScientificComputing.dll
 *
 *  Sci (the part for complex numbers): the values of the language `sci` are also Complex and NDArray<Complex> (1i, 3 + 2i, [1, 2i; 3, 4]). The operators and the functions
 *  of Sci.cs have the overloads of them: a Double is taken as a Complex where the other operand is one (the conversion of Complex), an NDArray<Double> by the overloads that
 *  make it an NDArray<Complex>. The result is Complex only when an operand is: 1 + 2 is a Double, as it was.
 *
 *  Made by tools/gen_sci_complex.py: change the script, not this file.
 */

import System;

using System;
using System.Numerics;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.Signal;

public static partial class Sci
{
    ////////// The values

    // 2i
    public static Complex ImaginaryNumber(Double x) => new Complex(0.0, x);

    public static NDArray<Complex> V(Complex x) => NDArray<Complex>.FromArray(new Complex[] { x }, 1);

    public static NDArray<Complex> V(NDArray<Complex> a) => a;

    // The items of a row of a literal when some are complex and some are real: all are complex.
    public static NDArray<Complex> HCat(params Object[] items) => __HCat<Complex>(__Complexes(items));

    public static NDArray<Complex> VCat(params Object[] rows) => __VCat<Complex>(__Complexes(rows));

    public static NDArray<Complex> HCat(params NDArray<Complex>[] items) => __HCat<Complex>(items);

    public static NDArray<Complex> VCat(params NDArray<Complex>[] rows) => __VCat<Complex>(rows);

    public static NDArray<Double> HCat(params NDArray<Double>[] items) => __HCat<Double>(items);

    public static NDArray<Double> VCat(params NDArray<Double>[] rows) => __VCat<Double>(rows);

    ////////// The operators: the ones of the library by the type of the operands (a Double is a Complex when the other is)

    public static Complex Add(Complex a, Complex b) => a + b;
    public static NDArray<Complex> Add(NDArray<Complex> a, Complex b) => a + b;
    public static NDArray<Complex> Add(Complex a, NDArray<Complex> b) => a + b;
    public static NDArray<Complex> Add(NDArray<Complex> a, NDArray<Complex> b) => a + b;
    public static NDArray<Complex> Add(NDArray<Complex> a, NDArray<Double> b) => Add(a, __C(b));
    public static NDArray<Complex> Add(NDArray<Double> a, NDArray<Complex> b) => Add(__C(a), b);
    public static NDArray<Complex> Add(NDArray<Double> a, Complex b) => Add(__C(a), b);
    public static NDArray<Complex> Add(Complex a, NDArray<Double> b) => Add(a, __C(b));

    public static Complex Sub(Complex a, Complex b) => a - b;
    public static NDArray<Complex> Sub(NDArray<Complex> a, Complex b) => a - b;
    public static NDArray<Complex> Sub(Complex a, NDArray<Complex> b) => a - b;
    public static NDArray<Complex> Sub(NDArray<Complex> a, NDArray<Complex> b) => a - b;
    public static NDArray<Complex> Sub(NDArray<Complex> a, NDArray<Double> b) => Sub(a, __C(b));
    public static NDArray<Complex> Sub(NDArray<Double> a, NDArray<Complex> b) => Sub(__C(a), b);
    public static NDArray<Complex> Sub(NDArray<Double> a, Complex b) => Sub(__C(a), b);
    public static NDArray<Complex> Sub(Complex a, NDArray<Double> b) => Sub(a, __C(b));

    public static Complex EMul(Complex a, Complex b) => a * b;
    public static NDArray<Complex> EMul(NDArray<Complex> a, Complex b) => a * b;
    public static NDArray<Complex> EMul(Complex a, NDArray<Complex> b) => a * b;
    public static NDArray<Complex> EMul(NDArray<Complex> a, NDArray<Complex> b) => a * b;
    public static NDArray<Complex> EMul(NDArray<Complex> a, NDArray<Double> b) => EMul(a, __C(b));
    public static NDArray<Complex> EMul(NDArray<Double> a, NDArray<Complex> b) => EMul(__C(a), b);
    public static NDArray<Complex> EMul(NDArray<Double> a, Complex b) => EMul(__C(a), b);
    public static NDArray<Complex> EMul(Complex a, NDArray<Double> b) => EMul(a, __C(b));

    public static Complex EDiv(Complex a, Complex b) => a / b;
    public static NDArray<Complex> EDiv(NDArray<Complex> a, Complex b) => a / b;
    public static NDArray<Complex> EDiv(Complex a, NDArray<Complex> b) => a / b;
    public static NDArray<Complex> EDiv(NDArray<Complex> a, NDArray<Complex> b) => a / b;
    public static NDArray<Complex> EDiv(NDArray<Complex> a, NDArray<Double> b) => EDiv(a, __C(b));
    public static NDArray<Complex> EDiv(NDArray<Double> a, NDArray<Complex> b) => EDiv(__C(a), b);
    public static NDArray<Complex> EDiv(NDArray<Double> a, Complex b) => EDiv(__C(a), b);
    public static NDArray<Complex> EDiv(Complex a, NDArray<Double> b) => EDiv(a, __C(b));

    public static Complex Neg(Complex a) => -a;
    public static NDArray<Complex> Neg(NDArray<Complex> a) => -a;

    public static Complex EPow(Complex a, Complex b) => __Pow(a, b);
    public static NDArray<Complex> EPow(NDArray<Complex> a, Complex b) => __Map(a, x => __Pow(x, b));
    public static NDArray<Complex> EPow(Complex a, NDArray<Complex> b) => __Map(b, x => __Pow(a, x));
    public static NDArray<Complex> EPow(NDArray<Complex> a, NDArray<Complex> b) => __Zip(a, b, (x, y) => __Pow(x, y), ".^");
    public static NDArray<Complex> EPow(NDArray<Complex> a, NDArray<Double> b) => EPow(a, __C(b));
    public static NDArray<Complex> EPow(NDArray<Double> a, NDArray<Complex> b) => EPow(__C(a), b);
    public static NDArray<Complex> EPow(NDArray<Double> a, Complex b) => EPow(__C(a), b);
    public static NDArray<Complex> EPow(Complex a, NDArray<Double> b) => EPow(a, __C(b));

    public static Complex Times(Complex a, Complex b) => a * b;
    public static NDArray<Complex> Times(NDArray<Complex> a, Complex b) => a * b;
    public static NDArray<Complex> Times(Complex a, NDArray<Complex> b) => a * b;

    public static NDArray<Complex> Times(NDArray<Complex> a, NDArray<Complex> b)
    {
        if (a.Rank == 1 && b.Rank == 1)
            throw new ArgumentException("the product of two vectors: use dot(a, b) for the dot product, or .* for the items");

        return Linalg.MatMul(a, b);
    }

    public static NDArray<Complex> Times(NDArray<Complex> a, NDArray<Double> b) => Times(a, __C(b));
    public static NDArray<Complex> Times(NDArray<Double> a, NDArray<Complex> b) => Times(__C(a), b);
    public static NDArray<Complex> Times(NDArray<Double> a, Complex b) => Times(__C(a), b);
    public static NDArray<Complex> Times(Complex a, NDArray<Double> b) => Times(a, __C(b));

    public static Complex Divide(Complex a, Complex b) => a / b;
    public static NDArray<Complex> Divide(NDArray<Complex> a, Complex b) => a / b;

    public static NDArray<Complex> Divide(Complex a, NDArray<Complex> b)
    {
        throw new ArgumentException("a number / an array: use ./ for the items");
    }

    public static NDArray<Complex> Divide(NDArray<Complex> a, NDArray<Complex> b)
    {
        throw new ArgumentException("an array / an array: use ./ for the items, or \\ to solve a system");
    }

    public static NDArray<Complex> Divide(NDArray<Complex> a, NDArray<Double> b) => Divide(a, __C(b));
    public static NDArray<Complex> Divide(NDArray<Double> a, NDArray<Complex> b) => Divide(__C(a), b);
    public static NDArray<Complex> Divide(NDArray<Double> a, Complex b) => Divide(__C(a), b);
    public static NDArray<Complex> Divide(Complex a, NDArray<Double> b) => Divide(a, __C(b));

    public static Complex LDiv(Complex a, Complex b) => b / a;
    public static NDArray<Complex> LDiv(Complex a, NDArray<Complex> b) => b / a;
    public static NDArray<Complex> LDiv(NDArray<Complex> a, NDArray<Complex> b) => Linalg.Solve(a, b);

    public static NDArray<Complex> LDiv(NDArray<Complex> a, Complex b)
    {
        throw new ArgumentException("an array \\ a number: the system needs an array on the right");
    }

    public static NDArray<Complex> LDiv(NDArray<Complex> a, NDArray<Double> b) => LDiv(a, __C(b));
    public static NDArray<Complex> LDiv(NDArray<Double> a, NDArray<Complex> b) => LDiv(__C(a), b);
    public static NDArray<Complex> LDiv(NDArray<Double> a, Complex b) => LDiv(__C(a), b);
    public static NDArray<Complex> LDiv(Complex a, NDArray<Double> b) => LDiv(a, __C(b));

    public static Complex Power(Complex a, Complex b) => __Pow(a, b);

    public static NDArray<Complex> Power(NDArray<Complex> a, Complex b)
    {
        if (b.Imaginary != 0.0)
            throw new ArgumentException("A ^ n needs a whole number: use .^ for the items");

        Int32 n = __Int(b.Real);

        if (n < 0 || a.Rank != 2 || a.Rows != a.Columns)
            throw new ArgumentException("A ^ n needs a square matrix and a whole number that is not negative: use .^ for the items");

        NDArray<Complex> result = NDArray<Complex>.Identity(a.Rows);
        NDArray<Complex> base_ = a;

        while (n > 0)
        {
            if ((n & 1) == 1)
                result = Linalg.MatMul(result, base_);

            n >>= 1;
            if (n > 0)
                base_ = Linalg.MatMul(base_, base_);
        }

        return result;
    }

    public static NDArray<Complex> Power(Complex a, NDArray<Complex> b)
    {
        throw new ArgumentException("a number ^ an array: use .^ for the items");
    }

    public static NDArray<Complex> Power(NDArray<Double> a, Complex b) => Power(__C(a), b);
    public static NDArray<Complex> Power(Complex a, NDArray<Double> b) => Power(a, __C(b));

    // A' is the conjugate transpose (the conjugate of a number), A.' the transpose.
    public static Complex T(Complex a) => __Conj(a);

    public static NDArray<Complex> T(NDArray<Complex> a) => __Map(a.Transpose(), x => __Conj(x));

    public static Double Tp(Double a) => a;

    public static NDArray<Double> Tp(NDArray<Double> a) => a.Transpose();

    public static Complex Tp(Complex a) => a;

    public static NDArray<Complex> Tp(NDArray<Complex> a) => a.Transpose();

    ////////// The comparisons: complex numbers are equal or not (they have no order)

    public static Boolean Eq(Complex a, Complex b) => a == b;
    public static Boolean Ne(Complex a, Complex b) => a != b;

    public static NDArray<Double> Eq(NDArray<Complex> a, NDArray<Complex> b) => __Same(false, a, b);
    public static NDArray<Double> Eq(NDArray<Complex> a, Complex b) => __Same(false, a, b, false);
    public static NDArray<Double> Eq(Complex a, NDArray<Complex> b) => __Same(false, b, a, true);
    public static NDArray<Double> Eq(NDArray<Complex> a, NDArray<Double> b) => Eq(a, __C(b));
    public static NDArray<Double> Eq(NDArray<Double> a, NDArray<Complex> b) => Eq(__C(a), b);
    public static NDArray<Double> Eq(NDArray<Double> a, Complex b) => Eq(__C(a), b);
    public static NDArray<Double> Eq(Complex a, NDArray<Double> b) => Eq(a, __C(b));

    public static NDArray<Double> Ne(NDArray<Complex> a, NDArray<Complex> b) => __Same(true, a, b);
    public static NDArray<Double> Ne(NDArray<Complex> a, Complex b) => __Same(true, a, b, false);
    public static NDArray<Double> Ne(Complex a, NDArray<Complex> b) => __Same(true, b, a, true);
    public static NDArray<Double> Ne(NDArray<Complex> a, NDArray<Double> b) => Ne(a, __C(b));
    public static NDArray<Double> Ne(NDArray<Double> a, NDArray<Complex> b) => Ne(__C(a), b);
    public static NDArray<Double> Ne(NDArray<Double> a, Complex b) => Ne(__C(a), b);
    public static NDArray<Double> Ne(Complex a, NDArray<Double> b) => Ne(a, __C(b));

    ////////// The order of complex numbers: the comparisons < <= > >= tell the real parts (as MATLAB does); min and max tell the magnitudes, then the arguments

    public static Boolean Lt(Complex a, Complex b) => Lt(a.Real, b.Real);
    public static NDArray<Double> Lt(NDArray<Complex> a, NDArray<Complex> b) => Lt(Real(a), Real(b));
    public static NDArray<Double> Lt(NDArray<Complex> a, Complex b) => Lt(Real(a), b.Real);
    public static NDArray<Double> Lt(Complex a, NDArray<Complex> b) => Lt(a.Real, Real(b));
    public static NDArray<Double> Lt(NDArray<Complex> a, NDArray<Double> b) => Lt(Real(a), b);
    public static NDArray<Double> Lt(NDArray<Double> a, NDArray<Complex> b) => Lt(a, Real(b));
    public static NDArray<Double> Lt(NDArray<Complex> a, Double b) => Lt(Real(a), b);
    public static NDArray<Double> Lt(Double a, NDArray<Complex> b) => Lt(a, Real(b));

    public static Boolean Le(Complex a, Complex b) => Le(a.Real, b.Real);
    public static NDArray<Double> Le(NDArray<Complex> a, NDArray<Complex> b) => Le(Real(a), Real(b));
    public static NDArray<Double> Le(NDArray<Complex> a, Complex b) => Le(Real(a), b.Real);
    public static NDArray<Double> Le(Complex a, NDArray<Complex> b) => Le(a.Real, Real(b));
    public static NDArray<Double> Le(NDArray<Complex> a, NDArray<Double> b) => Le(Real(a), b);
    public static NDArray<Double> Le(NDArray<Double> a, NDArray<Complex> b) => Le(a, Real(b));
    public static NDArray<Double> Le(NDArray<Complex> a, Double b) => Le(Real(a), b);
    public static NDArray<Double> Le(Double a, NDArray<Complex> b) => Le(a, Real(b));

    public static Boolean Gt(Complex a, Complex b) => Gt(a.Real, b.Real);
    public static NDArray<Double> Gt(NDArray<Complex> a, NDArray<Complex> b) => Gt(Real(a), Real(b));
    public static NDArray<Double> Gt(NDArray<Complex> a, Complex b) => Gt(Real(a), b.Real);
    public static NDArray<Double> Gt(Complex a, NDArray<Complex> b) => Gt(a.Real, Real(b));
    public static NDArray<Double> Gt(NDArray<Complex> a, NDArray<Double> b) => Gt(Real(a), b);
    public static NDArray<Double> Gt(NDArray<Double> a, NDArray<Complex> b) => Gt(a, Real(b));
    public static NDArray<Double> Gt(NDArray<Complex> a, Double b) => Gt(Real(a), b);
    public static NDArray<Double> Gt(Double a, NDArray<Complex> b) => Gt(a, Real(b));

    public static Boolean Ge(Complex a, Complex b) => Ge(a.Real, b.Real);
    public static NDArray<Double> Ge(NDArray<Complex> a, NDArray<Complex> b) => Ge(Real(a), Real(b));
    public static NDArray<Double> Ge(NDArray<Complex> a, Complex b) => Ge(Real(a), b.Real);
    public static NDArray<Double> Ge(Complex a, NDArray<Complex> b) => Ge(a.Real, Real(b));
    public static NDArray<Double> Ge(NDArray<Complex> a, NDArray<Double> b) => Ge(Real(a), b);
    public static NDArray<Double> Ge(NDArray<Double> a, NDArray<Complex> b) => Ge(a, Real(b));
    public static NDArray<Double> Ge(NDArray<Complex> a, Double b) => Ge(Real(a), b);
    public static NDArray<Double> Ge(Double a, NDArray<Complex> b) => Ge(a, Real(b));

    public static Complex Min(Complex a, Complex b) => __Before(b, a)? b : a;
    public static Complex Max(Complex a, Complex b) => __Before(a, b)? b : a;
    public static Complex Min(NDArray<Complex> a) => __Extreme(a, true);
    public static Complex Max(NDArray<Complex> a) => __Extreme(a, false);

    // floor, ceil, round of a complex number: its real part and its imaginary part.
    public static Complex Floor(Complex x) => new Complex(Math.Floor(x.Real), Math.Floor(x.Imaginary));
    public static NDArray<Complex> Floor(NDArray<Complex> a) => __Map(a, x => new Complex(Math.Floor(x.Real), Math.Floor(x.Imaginary)));
    public static Complex Ceil(Complex x) => new Complex(Math.Ceiling(x.Real), Math.Ceiling(x.Imaginary));
    public static NDArray<Complex> Ceil(NDArray<Complex> a) => __Map(a, x => new Complex(Math.Ceiling(x.Real), Math.Ceiling(x.Imaginary)));
    public static Complex Round(Complex x) => new Complex(Math.Round(x.Real), Math.Round(x.Imaginary));
    public static NDArray<Complex> Round(NDArray<Complex> a) => __Map(a, x => new Complex(Math.Round(x.Real), Math.Round(x.Imaginary)));

    // Whether a is before b in the order of min: the smaller magnitude, and for the same magnitude the smaller argument.
    private static Boolean __Before(Complex a, Complex b)
    {
        Double ma = a.Magnitude;
        Double mb = b.Magnitude;

        return ma < mb || (ma == mb && a.Phase < b.Phase);
    }

    private static Complex __Extreme(NDArray<Complex> a, Boolean least)
    {
        Complex[] items = a.ToArray();
        if (items.Length == 0)
            throw new ArgumentException("an empty array has no minimum or maximum");

        Complex best = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (least? __Before(items[k], best) : __Before(best, items[k]))
                best = items[k];
        }

        return best;
    }

    public static Boolean IsEqual(Complex a, Complex b) => a == b;

    public static Boolean IsEqual(NDArray<Complex> a, NDArray<Complex> b)
    {
        if (!__SameShape(a, b))
            return false;

        Complex[] x = a.ToArray();
        Complex[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] != y[k])
                return false;
        }

        return true;
    }

    public static Boolean IsEqual(NDArray<Complex> a, NDArray<Double> b) => IsEqual(a, __C(b));

    public static Boolean IsEqual(NDArray<Double> a, NDArray<Complex> b) => IsEqual(__C(a), b);

    ////////// The statements and the functions

    public static Void Print(Complex x) => Console.WriteLine(x);

    public static Complex[] Items(Complex a) => new Complex[] { a };

    ////////// The functions of numbers and arrays of Complex

    public static Complex Sin(Complex x) => Complex.Sin(x);
    public static NDArray<Complex> Sin(NDArray<Complex> a) => __Map(a, x => Complex.Sin(x));
    public static Complex Cos(Complex x) => Complex.Cos(x);
    public static NDArray<Complex> Cos(NDArray<Complex> a) => __Map(a, x => Complex.Cos(x));
    public static Complex Tan(Complex x) => Complex.Tan(x);
    public static NDArray<Complex> Tan(NDArray<Complex> a) => __Map(a, x => Complex.Tan(x));
    public static Complex Asin(Complex x) => Complex.Asin(x);
    public static NDArray<Complex> Asin(NDArray<Complex> a) => __Map(a, x => Complex.Asin(x));
    public static Complex Acos(Complex x) => Complex.Acos(x);
    public static NDArray<Complex> Acos(NDArray<Complex> a) => __Map(a, x => Complex.Acos(x));
    public static Complex Atan(Complex x) => Complex.Atan(x);
    public static NDArray<Complex> Atan(NDArray<Complex> a) => __Map(a, x => Complex.Atan(x));
    public static Complex Sinh(Complex x) => Complex.Sinh(x);
    public static NDArray<Complex> Sinh(NDArray<Complex> a) => __Map(a, x => Complex.Sinh(x));
    public static Complex Cosh(Complex x) => Complex.Cosh(x);
    public static NDArray<Complex> Cosh(NDArray<Complex> a) => __Map(a, x => Complex.Cosh(x));
    public static Complex Tanh(Complex x) => Complex.Tanh(x);
    public static NDArray<Complex> Tanh(NDArray<Complex> a) => __Map(a, x => Complex.Tanh(x));
    public static Complex Exp(Complex x) => Complex.Exp(x);
    public static NDArray<Complex> Exp(NDArray<Complex> a) => __Map(a, x => Complex.Exp(x));
    public static Complex Log(Complex x) => Complex.Log(x);
    public static NDArray<Complex> Log(NDArray<Complex> a) => __Map(a, x => Complex.Log(x));
    public static Complex Log2(Complex x) => Complex.Log(x) / Math.Log(2.0);
    public static NDArray<Complex> Log2(NDArray<Complex> a) => __Map(a, x => Complex.Log(x) / Math.Log(2.0));
    public static Complex Log10(Complex x) => Complex.Log10(x);
    public static NDArray<Complex> Log10(NDArray<Complex> a) => __Map(a, x => Complex.Log10(x));
    public static Complex Sqrt(Complex x) => Complex.Sqrt(x);
    public static NDArray<Complex> Sqrt(NDArray<Complex> a) => __Map(a, x => Complex.Sqrt(x));
    public static Complex Conj(Complex x) => __Conj(x);
    public static NDArray<Complex> Conj(NDArray<Complex> a) => __Map(a, x => __Conj(x));

    // abs, real, imag, arg: Double.
    public static Double Abs(Complex x) => x.Magnitude;
    public static NDArray<Double> Abs(NDArray<Complex> a) => __Part(a, 0);

    public static Double Real(Double x) => x;
    public static Double Real(Complex x) => x.Real;
    public static NDArray<Double> Real(NDArray<Double> a) => a;
    public static NDArray<Double> Real(NDArray<Complex> a) => __Part(a, 1);

    public static Double Imag(Double x) => 0.0;
    public static Double Imag(Complex x) => x.Imaginary;
    public static NDArray<Double> Imag(NDArray<Double> a) => NDArray<Double>.FromArray(new Double[a.Length], a.Shape);
    public static NDArray<Double> Imag(NDArray<Complex> a) => __Part(a, 2);

    public static Double Arg(Double x) => Math.Atan2(0.0, x);
    public static Double Arg(Complex x) => x.Phase;
    public static NDArray<Double> Arg(NDArray<Double> a) => __Part(__C(a), 3);
    public static NDArray<Double> Arg(NDArray<Complex> a) => __Part(a, 3);

    public static Double Conj(Double x) => x;
    public static NDArray<Double> Conj(NDArray<Double> a) => a;

    // complex(re, im)
    public static Complex MakeComplex(Double re, Double im) => new Complex(re, im);

    public static NDArray<Complex> MakeComplex(NDArray<Double> re, NDArray<Double> im)
    {
        Double[] x = __Same(re, im);
        Double[] y = im.ToArray();
        Complex[] items = new Complex[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            items[k] = new Complex(x[k], y[k]);

        return NDArray<Complex>.FromArray(items, re.Shape);
    }

    public static NDArray<Complex> MakeComplex(NDArray<Double> re, Double im) => MakeComplex(re, __Fill(re, im));

    public static NDArray<Complex> MakeComplex(Double re, NDArray<Double> im) => MakeComplex(__Fill(im, re), im);

    public static Complex Sum(NDArray<Complex> a) => a.Sum();

    public static NDArray<Complex> Sum(NDArray<Complex> a, Double axis) => a.Sum(__Int(axis));

    public static Complex Mean(NDArray<Complex> a) => a.Mean();

    // The length of a vector, of a matrix (the square root of the sum of the squares of the magnitudes of the items).
    public static Double Norm(NDArray<Complex> a)
    {
        Complex[] items = a.ToArray();
        Double total = 0.0;

        for (Int32 k = 0; k < items.Length; k++)
        {
            Double m = items[k].Magnitude;
            total += m * m;
        }

        return Math.Sqrt(total);
    }

    // The dot product conjugates its first vector.
    public static Complex Dot(NDArray<Complex> a, NDArray<Complex> b)
    {
        Complex[] x = __Same(a, b);
        Complex[] y = b.ToArray();
        Complex total = Complex.Zero;

        for (Int32 k = 0; k < x.Length; k++)
            total += __Conj(x[k]) * y[k];

        return total;
    }

    public static Complex Det(NDArray<Complex> a) => Linalg.Determinant(a);

    public static NDArray<Complex> Inv(NDArray<Complex> a) => Linalg.Inverse(a);

    public static Complex Trace(NDArray<Complex> a) => Linalg.Trace(a);

    public static NDArray<Complex> Solve(NDArray<Complex> a, NDArray<Complex> b) => Linalg.Solve(a, b);

    public static NDArray<Complex> Transpose(NDArray<Complex> a) => a.Transpose();

    // The discrete Fourier transform of a vector, and its inverse.
    public static NDArray<Complex> Fft(NDArray<Complex> a) => Fft.Forward(a);

    public static NDArray<Complex> Fft(NDArray<Double> a) => Fft.Forward(__C(a));

    public static NDArray<Complex> Ifft(NDArray<Complex> a) => Fft.Inverse(a);

    public static NDArray<Complex> Ifft(NDArray<Double> a) => Fft.Inverse(__C(a));

    ////////// What the methods use

    // The conjugate (the imaginary part of a real number stays 0, not -0).
    private static Complex __Conj(Complex x) => new Complex(x.Real, x.Imaginary == 0.0? 0.0 : -x.Imaginary);

    // A power: a whole number of a few multiplications (so that (3 + 4i) ^ 2 is -7 + 24i), the others by the polar form.
    private static Complex __Pow(Complex a, Complex b)
    {
        if (b.Imaginary == 0.0 && b.Real == Math.Floor(b.Real) && Math.Abs(b.Real) <= 64.0)
        {
            Int32 n = (Int32)Math.Abs(b.Real);
            Complex result = Complex.One;
            Complex factor = a;

            while (n > 0)
            {
                if ((n & 1) == 1)
                    result = result * factor;

                n >>= 1;
                if (n > 0)
                    factor = factor * factor;
            }

            return b.Real < 0.0? Complex.One / result : result;
        }

        return Complex.Pow(a, b);
    }

    // The array of Complex that has the items of an array of Double.
    internal static NDArray<Complex> __C(NDArray<Double> a)
    {
        Double[] x = a.ToArray();
        Complex[] items = new Complex[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            items[k] = new Complex(x[k], 0.0);

        return NDArray<Complex>.FromArray(items, a.Shape);
    }

    // An array of the shape of `a` that has `value` in all its items.
    private static NDArray<Double> __Fill(NDArray<Double> a, Double value)
    {
        Double[] items = new Double[a.Length];

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = value;

        return NDArray<Double>.FromArray(items, a.Shape);
    }

    // The items of a row of a literal, as arrays of Complex: real ones, complex ones, and numbers are the items.
    private static NDArray<Complex>[] __Complexes(Object[] items)
    {
        NDArray<Complex>[] result = new NDArray<Complex>[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            Object item = items[k];

            if (item is NDArray<Complex>)
                result[k] = (NDArray<Complex>)item;
            else if (item is NDArray<Double>)
                result[k] = __C((NDArray<Double>)item);
            else
                throw new ArgumentException("an item of a literal is a number, a vector or a matrix");
        }

        return result;
    }

    private static NDArray<Complex> __Map(NDArray<Complex> a, Func<Complex, Complex> f)
    {
        Complex[] items = a.ToArray();

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = f(items[k]);

        return NDArray<Complex>.FromArray(items, a.Shape);
    }

    private static NDArray<Complex> __Zip(NDArray<Complex> a, NDArray<Complex> b, Func<Complex, Complex, Complex> f, String op)
    {
        if (!__SameShape(a, b))
            throw new ArgumentException("the arrays of " + op + " have not the same shape");

        Complex[] x = a.ToArray();
        Complex[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = f(x[k], y[k]);

        return NDArray<Complex>.FromArray(x, a.Shape);
    }

    // A part of the items, as an array of Double: 0 the magnitude, 1 the real part, 2 the imaginary part, 3 the phase.
    private static NDArray<Double> __Part(NDArray<Complex> a, Int32 part)
    {
        Complex[] items = a.ToArray();
        Double[] result = new Double[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            switch (part)
            {
                case 0:     result[k] = items[k].Magnitude;     break;
                case 1:     result[k] = items[k].Real;          break;
                case 2:     result[k] = items[k].Imaginary;     break;
                default:    result[k] = items[k].Phase;         break;
            }
        }

        return NDArray<Double>.FromArray(result, a.Shape);
    }

    private static Boolean __SameShape(NDArray<Complex> a, NDArray<Complex> b)
    {
        Int32[] shape = a.Shape;
        Int32[] other = b.Shape;

        if (shape.Length != other.Length)
            return false;

        for (Int32 k = 0; k < shape.Length; k++)
        {
            if (shape[k] != other[k])
                return false;
        }

        return true;
    }

    // The array that has the shape that it and `other` give together (see the one of Double).
    private static NDArray<Complex> __Align(NDArray<Complex> a, NDArray<Complex> other)
    {
        if (__SameShape(a, other))
            return a;

        return a + new NDArray<Complex>(ShapeHelper.Broadcast(a.Shape, other.Shape));
    }

    private static Complex[] __Same(NDArray<Complex> a, NDArray<Complex> b)
    {
        if (!__SameShape(a, b))
            throw new ArgumentException("the arrays have not the same shape");

        return a.ToArray();
    }

    // The mask (1 and 0) of the items that are equal (or are not).
    private static NDArray<Double> __Same(Boolean not_equal, NDArray<Complex> a, NDArray<Complex> b)
    {
        a = __Align(a, b);
        b = __Align(b, a);
        Complex[] x = __Same(a, b);
        Complex[] y = b.ToArray();
        Double[] result = new Double[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            result[k] = ((x[k] == y[k]) != not_equal)? 1.0 : 0.0;

        return NDArray<Double>.FromArray(result, a.Shape);
    }

    private static NDArray<Double> __Same(Boolean not_equal, NDArray<Complex> a, Complex number, Boolean unused)
    {
        Complex[] x = a.ToArray();
        Double[] result = new Double[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            result[k] = ((x[k] == number) != not_equal)? 1.0 : 0.0;

        return NDArray<Double>.FromArray(result, a.Shape);
    }
}
