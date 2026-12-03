/*
 *  System.ScientificComputing.dll
 *
 *  Fft: the discrete Fourier transform of a signal of any length: the algorithm of Cooley and Tukey (radix 2) when the length is a power of 2, the algorithm of Bluestein
 *  (a convolution of a length that is a power of 2) for the other lengths. A signal is the real parts and the imaginary parts apart (T[] or NDArray<T>); the result is
 *  a Spectrum<T>. The forward transform is X[k] = sum x[j] exp(-2 pi i j k / n), the inverse one has the opposite sign and divides by n.
 */

import System;

namespace Signal;

using System;
using System.Numerics;
using System.Threading.Loom;

////////// ////////// ////////// ////////// //////////

// The real parts and the imaginary parts of the values of a spectrum (or of a signal that has complex values).
public sealed class Spectrum<T> where T : IFloatingPointIeee754<T>
{
    public Spectrum(NDArray<T> real, NDArray<T> imaginary)
    {
        if (!ShapeHelper.Equal(real.Shape, imaginary.Shape))
            throw new ArgumentException("the real parts and the imaginary parts have not the same shape");

        Real = real;
        Imaginary = imaginary;
    }

    public NDArray<T> Real { get; private set; }

    public NDArray<T> Imaginary { get; private set; }

    public Int32 Length => Real.Length;

    // The modulus of each value: sqrt(re^2 + im^2).
    public NDArray<T> Magnitude
    {
        get
        {
            NDArray<T> result = new NDArray<T>(Real.Shape);
            NDArray<T> re = Real.Copy().Reshape(Real.Length), im = Imaginary.Copy().Reshape(Real.Length), target = result.Reshape(Real.Length);

            for (Int32 k = 0; k < re.Length; k++)
                target[k] = T.Sqrt(re[k] * re[k] + im[k] * im[k]);

            return result;
        }
    }

    // The argument of each value, in ]-pi, pi].
    public NDArray<T> Phase
    {
        get
        {
            NDArray<T> result = new NDArray<T>(Real.Shape);
            NDArray<T> re = Real.Copy().Reshape(Real.Length), im = Imaginary.Copy().Reshape(Real.Length), target = result.Reshape(Real.Length);

            for (Int32 k = 0; k < re.Length; k++)
                target[k] = T.Atan2(im[k], re[k]);

            return result;
        }
    }
}

////////// ////////// ////////// ////////// //////////

public static partial class Fft
{
    // The transform of the signal (re, im) of n values, in place. The inverse one is divided by n.
    public static Void Transform<T>(T[] re, T[] im, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        Int32 n = re.Length;
        if (im.Length != n)
            throw new ArgumentException("the real parts and the imaginary parts have not the same length");

        if (n <= 1)
            return;

        // The inverse transform is the forward one of the conjugate, conjugated: the code is made of one sign.
        if (inverse)
        {
            for (Int32 k = 0; k < n; k++)
                im[k] = -im[k];
        }

        if ((n & (n - 1)) == 0)
            __Radix2(re, im, n);
        else
            __Bluestein(re, im, n);

        if (inverse)
        {
            T scale = T.One / T.CreateChecked(n);
            for (Int32 k = 0; k < n; k++)
            {
                re[k] = re[k] * scale;
                im[k] = -im[k] * scale;
            }
        }
    }

    // The forward transform of the values (the imaginary parts can be the same shape of zeros).
    public static Spectrum<T> Forward<T>(NDArray<T> real, NDArray<T> imaginary) where T : IFloatingPointIeee754<T> => __Make(real, imaginary, false);

    public static Spectrum<T> Inverse<T>(NDArray<T> real, NDArray<T> imaginary) where T : IFloatingPointIeee754<T> => __Make(real, imaginary, true);

    public static Spectrum<T> Inverse<T>(Spectrum<T> spectrum) where T : IFloatingPointIeee754<T> => __Make(spectrum.Real, spectrum.Imaginary, true);

    // The transform of a vector of Complex numbers (the result is a vector of Complex numbers).
    public static NDArray<Complex> Forward(NDArray<Complex> signal) => __MakeComplex(signal, false);

    public static NDArray<Complex> Inverse(NDArray<Complex> spectrum) => __MakeComplex(spectrum, true);

    private static NDArray<Complex> __MakeComplex(NDArray<Complex> values, Boolean inverse)
    {
        if (values.Rank != 1)
            throw new ArgumentException("the transform takes a vector");

        Int32 n = values.Length;
        Double[] re = new Double[n], im = new Double[n];

        for (Int32 k = 0; k < n; k++)
        {
            Complex c = values[k];
            re[k] = c.Real;
            im[k] = c.Imaginary;
        }

        Transform(re, im, inverse);

        NDArray<Complex> result = new NDArray<Complex>(n);
        for (Int32 k = 0; k < n; k++)
            result[k] = new Complex(re[k], im[k]);

        return result;
    }

    // The spectrum of a signal that has real values.
    public static Spectrum<T> ForwardReal<T>(NDArray<T> signal) where T : IFloatingPointIeee754<T> => __Make(signal, new NDArray<T>(signal.Shape), false);

    private static Spectrum<T> __Make<T>(NDArray<T> real, NDArray<T> imaginary, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        if (real.Rank != 1 || imaginary.Rank != 1 || real.Length != imaginary.Length)
            throw new ArgumentException("the transform takes vectors of the same length (Forward2D is for the matrices)");

        T[] re = real.ToArray(), im = imaginary.ToArray();
        Transform(re, im, inverse);

        return new Spectrum<T>(NDArray<T>.FromArray(re, re.Length), NDArray<T>.FromArray(im, im.Length));
    }

    // The transform of a matrix: the rows, and then the columns.
    public static Spectrum<T> Forward2D<T>(NDArray<T> real, NDArray<T> imaginary) where T : IFloatingPointIeee754<T> => __Make2D(real, imaginary, false);

    public static Spectrum<T> Inverse2D<T>(NDArray<T> real, NDArray<T> imaginary) where T : IFloatingPointIeee754<T> => __Make2D(real, imaginary, true);

    private static Spectrum<T> __Make2D<T>(NDArray<T> real, NDArray<T> imaginary, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        if (real.Rank != 2 || imaginary.Rank != 2 || !ShapeHelper.Equal(real.Shape, imaginary.Shape))
            throw new ArgumentException("the transform takes matrices of the same shape");

        Int32 rows = real.Dimension(0), columns = real.Dimension(1);
        NDArray<T> re = real.Copy(), im = imaginary.Copy();

        // The rows are transformed one by one, then the columns. The transforms of the rows (and of the columns) do not depend on
        // each other: they are a parallel loop when the matrix is big.
        if (__Parallel2D(rows, columns))
        {
            <%lm for i in 0 .. rows par { __TransformRow(re, im, i, columns, inverse); } %>;
            <%lm for j in 0 .. columns par { __TransformColumn(re, im, j, rows, inverse); } %>;
        }
        else
        {
            for (Int32 i = 0; i < rows; i++)
                __TransformRow(re, im, i, columns, inverse);

            for (Int32 j = 0; j < columns; j++)
                __TransformColumn(re, im, j, rows, inverse);
        }

        return new Spectrum<T>(re, im);
    }

    // The items that a matrix has at least for its transform to be a parallel loop.
    private const Int32 __ItemsFor2D = 16384;

    private static Boolean __Parallel2D(Int32 rows, Int32 columns)
    {
        return (Int64)rows * columns >= __ItemsFor2D && Environment.ProcessorCount > 1;
    }

    private static Void __TransformRow<T>(NDArray<T> re, NDArray<T> im, Int32 i, Int32 columns, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        T[] r = re.Row(i).ToArray(), m = im.Row(i).ToArray();
        Transform(r, m, inverse);

        for (Int32 j = 0; j < columns; j++)
        {
            re[i, j] = r[j];
            im[i, j] = m[j];
        }
    }

    private static Void __TransformColumn<T>(NDArray<T> re, NDArray<T> im, Int32 j, Int32 rows, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        T[] r = re.Column(j).ToArray(), m = im.Column(j).ToArray();
        Transform(r, m, inverse);

        for (Int32 i = 0; i < rows; i++)
        {
            re[i, j] = r[i];
            im[i, j] = m[i];
        }
    }

    // The transform of a matrix of Complex numbers.
    public static NDArray<Complex> Forward2D(NDArray<Complex> values) => __MakeComplex2D(values, false);

    public static NDArray<Complex> Inverse2D(NDArray<Complex> values) => __MakeComplex2D(values, true);

    private static NDArray<Complex> __MakeComplex2D(NDArray<Complex> values, Boolean inverse)
    {
        if (values.Rank != 2)
            throw new ArgumentException("the transform takes a matrix");

        Int32 rows = values.Dimension(0), columns = values.Dimension(1);
        NDArray<Complex> result = values.Copy();

        if (__Parallel2D(rows, columns))
        {
            <%lm for i in 0 .. rows par { __TransformComplexRow(result, i, columns, inverse); } %>;
            <%lm for j in 0 .. columns par { __TransformComplexColumn(result, j, rows, inverse); } %>;
        }
        else
        {
            for (Int32 i = 0; i < rows; i++)
                __TransformComplexRow(result, i, columns, inverse);

            for (Int32 j = 0; j < columns; j++)
                __TransformComplexColumn(result, j, rows, inverse);
        }

        return result;
    }

    private static Void __TransformComplexRow(NDArray<Complex> result, Int32 i, Int32 columns, Boolean inverse)
    {
        Double[] re = new Double[columns], im = new Double[columns];
        for (Int32 j = 0; j < columns; j++)
        {
            re[j] = result[i, j].Real;
            im[j] = result[i, j].Imaginary;
        }

        Transform(re, im, inverse);
        for (Int32 j = 0; j < columns; j++)
            result[i, j] = new Complex(re[j], im[j]);
    }

    private static Void __TransformComplexColumn(NDArray<Complex> result, Int32 j, Int32 rows, Boolean inverse)
    {
        Double[] re = new Double[rows], im = new Double[rows];
        for (Int32 i = 0; i < rows; i++)
        {
            re[i] = result[i, j].Real;
            im[i] = result[i, j].Imaginary;
        }

        Transform(re, im, inverse);
        for (Int32 i = 0; i < rows; i++)
            result[i, j] = new Complex(re[i], im[i]);
    }

    // The linear convolution of two signals of real values: the length is the sum of the lengths minus 1.
    public static NDArray<T> Convolve<T>(NDArray<T> a, NDArray<T> b) where T : IFloatingPointIeee754<T>
    {
        if (a.Rank != 1 || b.Rank != 1 || a.Length == 0 || b.Length == 0)
            throw new ArgumentException("the convolution takes two vectors that have items");

        Int32 length = a.Length + b.Length - 1;
        Int32 size = 1;
        while (size < length)
            size <<= 1;

        T[] ar = new T[size], ai = new T[size], br = new T[size], bi = new T[size];
        for (Int32 k = 0; k < a.Length; k++)
            ar[k] = a[k];

        for (Int32 k = 0; k < b.Length; k++)
            br[k] = b[k];

        Transform(ar, ai, false);
        Transform(br, bi, false);

        for (Int32 k = 0; k < size; k++)
        {
            T re = ar[k] * br[k] - ai[k] * bi[k];
            T im = ar[k] * bi[k] + ai[k] * br[k];
            ar[k] = re;
            ai[k] = im;
        }

        Transform(ar, ai, true);

        T[] result = new T[length];
        for (Int32 k = 0; k < length; k++)
            result[k] = ar[k];

        return NDArray<T>.FromArray(result, length);
    }

    // The frequencies of the values of a transform of n values of a signal that has a sample every d: 0, 1, ... n/2 - 1, -n/2, ... -1 (divided by n d).
    public static NDArray<T> Frequencies<T>(Int32 n, T d) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> result = new NDArray<T>(n);
        T scale = T.One / (T.CreateChecked(n) * d);

        for (Int32 k = 0; k < n; k++)
            result[k] = T.CreateChecked(k < (n + 1) / 2? k : k - n) * scale;

        return result;
    }

    ////////// ////////// ////////// ////////// //////////

    // The forward transform of a length that is a power of 2: the values are put in the order of the reversed bits, and the butterflies go from the pairs.
    private static Void __Radix2<T>(T[] re, T[] im, Int32 n) where T : IFloatingPointIeee754<T>
    {
        if (typeof(T) == typeof(Double))
        {
            __Radix2Double(Ptr.AddressOfAny(ref re[0]).As<Double>(), Ptr.AddressOfAny(ref im[0]).As<Double>(), n);
            return;
        }

        // The order of the reversed bits.
        for (Int32 i = 1, j = 0; i < n; i++)
        {
            Int32 bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
                j ^= bit;

            j ^= bit;

            if (i < j)
            {
                T swap = re[i];
                re[i] = re[j];
                re[j] = swap;
                swap = im[i];
                im[i] = im[j];
                im[j] = swap;
            }
        }

        // The twiddle factors exp(-2 pi i k / n).
        Int32 half = n / 2;
        T[] cosines = new T[half], sines = new T[half];
        T angle = -(T.Pi + T.Pi) / T.CreateChecked(n);

        for (Int32 k = 0; k < half; k++)
        {
            cosines[k] = T.Cos(angle * T.CreateChecked(k));
            sines[k] = T.Sin(angle * T.CreateChecked(k));
        }

        for (Int32 length = 2; length <= n; length <<= 1)
        {
            Int32 step = n / length, size = length / 2;

            for (Int32 start = 0; start < n; start += length)
            {
                for (Int32 k = 0; k < size; k++)
                {
                    T wr = cosines[k * step], wi = sines[k * step];
                    Int32 a = start + k, b = a + size;

                    T tr = re[b] * wr - im[b] * wi;
                    T ti = re[b] * wi + im[b] * wr;

                    re[b] = re[a] - tr;
                    im[b] = im[a] - ti;
                    re[a] = re[a] + tr;
                    im[a] = im[a] + ti;
                }
            }
        }
    }

    // The same transform for Double, with pointers (no check of the indexes, no generic arithmetic).
    private static Void __Radix2Double(Ptr<Double> re, Ptr<Double> im, Int32 n)
    {
        for (Int32 i = 1, j = 0; i < n; i++)
        {
            Int32 bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
                j ^= bit;

            j ^= bit;

            if (i < j)
            {
                Double swap = re[i];
                re[i] = re[j];
                re[j] = swap;
                swap = im[i];
                im[i] = im[j];
                im[j] = swap;
            }
        }

        // The twiddle factors exp(-2 pi i k / n).
        Int32 half = n / 2;
        Double[] cosines = new Double[half], sines = new Double[half];
        Double angle = -2 * Math.PI / n;

        for (Int32 k = 0; k < half; k++)
        {
            cosines[k] = Math.Cos(angle * k);
            sines[k] = Math.Sin(angle * k);
        }

        Ptr<Double> pc = Ptr.AddressOfAny(ref cosines[0]).As<Double>(), ps = Ptr.AddressOfAny(ref sines[0]).As<Double>();

        // The first stage has the twiddle factor 1: additions only.
        for (Int32 start = 0; start < n; start += 2)
        {
            Double ar = re[start], ai = im[start], br = re[start + 1], bi = im[start + 1];
            re[start] = ar + br;
            im[start] = ai + bi;
            re[start + 1] = ar - br;
            im[start + 1] = ai - bi;
        }

        for (Int32 length = 4; length <= n; length <<= 1)
        {
            Int32 step = n / length, size = length / 2;

            for (Int32 start = 0; start < n; start += length)
            {
                for (Int32 k = 0; k < size; k++)
                {
                    Double wr = pc[k * step], wi = ps[k * step];
                    Int32 a = start + k, b = a + size;

                    Double tr = re[b] * wr - im[b] * wi;
                    Double ti = re[b] * wi + im[b] * wr;
                    Double xr = re[a], xi = im[a];

                    re[b] = xr - tr;
                    im[b] = xi - ti;
                    re[a] = xr + tr;
                    im[a] = xi + ti;
                }
            }
        }
    }

    // The forward transform of any length: X[k] = w[k] sum (x[j] w[j]) conj(w[k - j]) with w[k] = exp(-i pi k^2 / n): a convolution, made with the transforms of a length
    // that is a power of 2.
    private static Void __Bluestein<T>(T[] re, T[] im, Int32 n) where T : IFloatingPointIeee754<T>
    {
        Int32 size = 1;
        while (size < 2 * n - 1)
            size <<= 1;

        // k^2 is taken modulo 2 n: the angle stays small, so the sines keep their precision.
        T[] wr = new T[n], wi = new T[n];
        T pi = T.Pi / T.CreateChecked(n);
        Int64 twice = 2L * n;

        for (Int32 k = 0; k < n; k++)
        {
            Int64 square = ((Int64)k * k) % twice;
            wr[k] = T.Cos(pi * T.CreateChecked(square));
            wi[k] = -T.Sin(pi * T.CreateChecked(square));
        }

        T[] ar = new T[size], ai = new T[size], br = new T[size], bi = new T[size];

        for (Int32 k = 0; k < n; k++)
        {
            ar[k] = re[k] * wr[k] - im[k] * wi[k];
            ai[k] = re[k] * wi[k] + im[k] * wr[k];
        }

        // The chirp that is convolved: conj(w[k]) for k and for -k.
        br[0] = wr[0];
        bi[0] = -wi[0];

        for (Int32 k = 1; k < n; k++)
        {
            br[k] = wr[k];
            bi[k] = -wi[k];
            br[size - k] = wr[k];
            bi[size - k] = -wi[k];
        }

        __Radix2(ar, ai, size);
        __Radix2(br, bi, size);

        for (Int32 k = 0; k < size; k++)
        {
            T r = ar[k] * br[k] - ai[k] * bi[k];
            T i = ar[k] * bi[k] + ai[k] * br[k];
            ar[k] = r;
            ai[k] = -i;
        }

        // The inverse of the transform of the product: conjugate, forward, conjugate, divide.
        __Radix2(ar, ai, size);
        T scale = T.One / T.CreateChecked(size);

        for (Int32 k = 0; k < n; k++)
        {
            T cr = ar[k] * scale, ci = -ai[k] * scale;
            re[k] = cr * wr[k] - ci * wi[k];
            im[k] = cr * wi[k] + ci * wr[k];
        }
    }
}
