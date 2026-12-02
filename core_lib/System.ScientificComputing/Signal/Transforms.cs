/*
 *  System.ScientificComputing.dll
 *
 *  The transforms of the signals that come from the Fourier transform: the transform of any number of axes (Fft.ForwardND), the discrete cosine transform (Dct: the type II and its inverse,
 *  the type III, orthonormal; of a vector and of a matrix), and the windows (Window: Hann, Hamming, Blackman, Blackman-Harris, Bartlett, Kaiser, Gaussian, Tukey).
 */

import System;

namespace Signal;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public static partial class Fft
{
    // The transform of an array that has any number of axes: the transform of the vectors along each axis, one axis after the other.
    public static Spectrum<T> ForwardND<T>(NDArray<T> real, NDArray<T> imaginary) where T : IFloatingPointIeee754<T> => __MakeND(real, imaginary, false);

    public static Spectrum<T> InverseND<T>(NDArray<T> real, NDArray<T> imaginary) where T : IFloatingPointIeee754<T> => __MakeND(real, imaginary, true);

    private static Spectrum<T> __MakeND<T>(NDArray<T> real, NDArray<T> imaginary, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        if (!ShapeHelper.Equal(real.Shape, imaginary.Shape))
            throw new ArgumentException("the transform takes arrays of the same shape");

        Int32[] shape = real.Shape;
        T[] re = real.ToArray(), im = imaginary.ToArray();

        for (Int32 axis = 0; axis < shape.Length; axis++)
            __TransformAxis(re, im, shape, axis, inverse);

        return new Spectrum<T>(NDArray<T>.FromArray(re, shape), NDArray<T>.FromArray(im, shape));
    }

    // The transform of an array of Complex numbers that has any number of axes.
    public static NDArray<Complex> ForwardND(NDArray<Complex> values) => __MakeComplexND(values, false);

    public static NDArray<Complex> InverseND(NDArray<Complex> values) => __MakeComplexND(values, true);

    private static NDArray<Complex> __MakeComplexND(NDArray<Complex> values, Boolean inverse)
    {
        Int32[] shape = values.Shape;
        Complex[] items = values.ToArray();
        Double[] re = new Double[items.Length], im = new Double[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            re[k] = items[k].Real;
            im[k] = items[k].Imaginary;
        }

        for (Int32 axis = 0; axis < shape.Length; axis++)
            __TransformAxis(re, im, shape, axis, inverse);

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = new Complex(re[k], im[k]);

        return NDArray<Complex>.FromArray(items, shape);
    }

    // The transform of all the vectors along an axis of the array (the items are in the order of the rows).
    private static Void __TransformAxis<T>(T[] re, T[] im, Int32[] shape, Int32 axis, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        Int32 n = shape[axis];
        if (n <= 1)
            return;

        Int32 outer = 1, inner = 1;
        for (Int32 k = 0; k < axis; k++)
            outer *= shape[k];

        for (Int32 k = axis + 1; k < shape.Length; k++)
            inner *= shape[k];

        T[] lineRe = new T[n], lineIm = new T[n];
        for (Int32 o = 0; o < outer; o++)
        {
            for (Int32 i = 0; i < inner; i++)
            {
                Int32 start = o * n * inner + i;
                for (Int32 k = 0; k < n; k++)
                {
                    lineRe[k] = re[start + k * inner];
                    lineIm[k] = im[start + k * inner];
                }

                Transform(lineRe, lineIm, inverse);

                for (Int32 k = 0; k < n; k++)
                {
                    re[start + k * inner] = lineRe[k];
                    im[start + k * inner] = lineIm[k];
                }
            }
        }
    }
}

////////// ////////// ////////// ////////// //////////

// The discrete cosine transform, orthonormal: X[k] = s(k) sum x[j] cos(pi (2 j + 1) k / (2 n)), with s(0) = sqrt(1 / n) and s(k) = sqrt(2 / n) for the others (the type II). It keeps
// the energy of a signal (the sum of the squares), and its inverse is the transpose: the type III. It is calculated with a transform of Fourier of n values.
public static class Dct
{
    public static NDArray<T> Forward<T>(NDArray<T> signal) where T : IFloatingPointIeee754<T>
    {
        if (signal.Rank != 1)
            throw new ArgumentException("the transform takes a vector (Forward2D is for the matrices)");

        return NDArray<T>.FromArray(__Forward(signal.ToArray()), signal.Length);
    }

    public static NDArray<T> Inverse<T>(NDArray<T> spectrum) where T : IFloatingPointIeee754<T>
    {
        if (spectrum.Rank != 1)
            throw new ArgumentException("the transform takes a vector (Inverse2D is for the matrices)");

        return NDArray<T>.FromArray(__Inverse(spectrum.ToArray()), spectrum.Length);
    }

    // The transform of a matrix: the rows, and then the columns (the one of the blocks of the images).
    public static NDArray<T> Forward2D<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => __Make2D(a, false);

    public static NDArray<T> Inverse2D<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => __Make2D(a, true);

    private static NDArray<T> __Make2D<T>(NDArray<T> a, Boolean inverse) where T : IFloatingPointIeee754<T>
    {
        if (a.Rank != 2)
            throw new ArgumentException("the transform takes a matrix");

        Int32 rows = a.Dimension(0), columns = a.Dimension(1);
        NDArray<T> result = a.Copy();

        for (Int32 i = 0; i < rows; i++)
        {
            T[] line = inverse? __Inverse(result.Row(i).ToArray()) : __Forward(result.Row(i).ToArray());
            for (Int32 j = 0; j < columns; j++)
                result[i, j] = line[j];
        }

        for (Int32 j = 0; j < columns; j++)
        {
            T[] line = inverse? __Inverse(result.Column(j).ToArray()) : __Forward(result.Column(j).ToArray());
            for (Int32 i = 0; i < rows; i++)
                result[i, j] = line[i];
        }

        return result;
    }

    private static T[] __Forward<T>(T[] x) where T : IFloatingPointIeee754<T>
    {
        Int32 n = x.Length;
        T[] result = new T[n];
        if (n == 0)
            return result;

        // The even items in order, then the odd ones in the reverse order: the cosine transform is the real part of the Fourier transform of it, turned by exp(-i pi k / 2n).
        T[] re = new T[n], im = new T[n];
        for (Int32 m = 0; 2 * m < n; m++)
            re[m] = x[2 * m];

        for (Int32 m = 0; 2 * m + 1 < n; m++)
            re[n - 1 - m] = x[2 * m + 1];

        Fft.Transform(re, im, false);

        T quarter = T.Pi / T.CreateChecked(2 * n);
        T first = T.Sqrt(T.One / T.CreateChecked(4 * n)), other = T.Sqrt(T.One / T.CreateChecked(2 * n));

        for (Int32 k = 0; k < n; k++)
        {
            T angle = quarter * T.CreateChecked(k);
            T value = (re[k] * T.Cos(angle) + im[k] * T.Sin(angle)) * (T.One + T.One);
            result[k] = value * (k == 0? first : other);
        }

        return result;
    }

    private static T[] __Inverse<T>(T[] spectrum) where T : IFloatingPointIeee754<T>
    {
        Int32 n = spectrum.Length;
        T[] result = new T[n];
        if (n == 0)
            return result;

        // The values of the unnormalized transform; V[k] = (C[k] - i C[n - k]) exp(i pi k / 2n) / 2 is the Fourier transform of the reordered signal.
        T[] c = new T[n + 1];
        T first = T.Sqrt(T.CreateChecked(4 * n)), other = T.Sqrt(T.CreateChecked(2 * n));
        for (Int32 k = 0; k < n; k++)
            c[k] = spectrum[k] * (k == 0? first : other);

        T[] re = new T[n], im = new T[n];
        T quarter = T.Pi / T.CreateChecked(2 * n);
        T half = T.One / (T.One + T.One);

        for (Int32 k = 0; k < n; k++)
        {
            T a = c[k], b = -c[n - k];
            if (k == 0)
                b = T.Zero;

            T cosine = T.Cos(quarter * T.CreateChecked(k)), sine = T.Sin(quarter * T.CreateChecked(k));
            re[k] = (a * cosine - b * sine) * half;
            im[k] = (a * sine + b * cosine) * half;
        }

        Fft.Transform(re, im, true);

        for (Int32 m = 0; 2 * m < n; m++)
            result[2 * m] = re[m];

        for (Int32 m = 0; 2 * m + 1 < n; m++)
            result[2 * m + 1] = re[n - 1 - m];

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

// The windows: the weights that are multiplied by a signal before its transform, to lower the leaks of the spectrum. A window of n values is symmetric (the first and the last values are
// equal: the one of the filters); with periodic = true it is the one of n + 1 values without the last one (the one of the analysis of the spectrum).
public static class Window
{
    public static NDArray<T> Rectangular<T>(Int32 n) where T : IFloatingPointIeee754<T> => NDArray<T>.Ones(n);

    // The triangle that is 0 at the ends (the window of Bartlett).
    public static NDArray<T> Bartlett<T>(Int32 n, Boolean periodic = false) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> w = new NDArray<T>(n);
        T m = __Span<T>(n, periodic);
        T half = m / (T.One + T.One);

        for (Int32 k = 0; k < n; k++)
        {
            T x = T.CreateChecked(k);
            w[k] = x <= half? x / half : (T.One + T.One) - x / half;
        }

        return w;
    }

    // 0.5 - 0.5 cos(2 pi k / m).
    public static NDArray<T> Hann<T>(Int32 n, Boolean periodic = false) where T : IFloatingPointIeee754<T> => __Cosines<T>(n, periodic, 0.5, 0.5, 0.0, 0.0);

    // 0.54 - 0.46 cos(2 pi k / m).
    public static NDArray<T> Hamming<T>(Int32 n, Boolean periodic = false) where T : IFloatingPointIeee754<T> => __Cosines<T>(n, periodic, 0.54, 0.46, 0.0, 0.0);

    // 0.42 - 0.5 cos(2 pi k / m) + 0.08 cos(4 pi k / m).
    public static NDArray<T> Blackman<T>(Int32 n, Boolean periodic = false) where T : IFloatingPointIeee754<T> => __Cosines<T>(n, periodic, 0.42, 0.5, 0.08, 0.0);

    // The window of four terms: the sides are lower than -92 dB.
    public static NDArray<T> BlackmanHarris<T>(Int32 n, Boolean periodic = false) where T : IFloatingPointIeee754<T> => __Cosines<T>(n, periodic, 0.35875, 0.48829, 0.14128, 0.01168);

    // The window of Kaiser: I0(beta sqrt(1 - (2 k / m - 1)^2)) / I0(beta); beta tells the lobe (5 is near the window of Hamming, 8.6 near the one of Blackman).
    public static NDArray<T> Kaiser<T>(Int32 n, T beta, Boolean periodic = false) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> w = new NDArray<T>(n);
        T m = __Span<T>(n, periodic);
        T denominator = __I0(beta);

        for (Int32 k = 0; k < n; k++)
        {
            T r = (T.One + T.One) * T.CreateChecked(k) / m - T.One;
            T inside = T.One - r * r;
            if (inside < T.Zero)
                inside = T.Zero;

            w[k] = __I0(beta * T.Sqrt(inside)) / denominator;
        }

        return w;
    }

    // exp(-0.5 ((k - m / 2) / sigma)^2).
    public static NDArray<T> Gaussian<T>(Int32 n, T sigma, Boolean periodic = false) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> w = new NDArray<T>(n);
        T m = __Span<T>(n, periodic);
        T center = m / (T.One + T.One);

        for (Int32 k = 0; k < n; k++)
        {
            T x = (T.CreateChecked(k) - center) / sigma;
            w[k] = T.Exp(-(x * x) / (T.One + T.One));
        }

        return w;
    }

    // The window of Tukey (a Hann window at the ends of a fraction alpha of the length, 1 in the middle): alpha = 0 is the rectangle, 1 is the Hann window.
    public static NDArray<T> Tukey<T>(Int32 n, T alpha, Boolean periodic = false) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> w = new NDArray<T>(n);
        if (alpha <= T.Zero)
            return NDArray<T>.Ones(n);

        T m = __Span<T>(n, periodic);
        T width = alpha * m / (T.One + T.One);
        T two = T.One + T.One;

        for (Int32 k = 0; k < n; k++)
        {
            T x = T.CreateChecked(k);
            if (x < width)
                w[k] = (T.One - T.Cos(T.Pi * x / width)) / two;
            else if (x <= m - width)
                w[k] = T.One;
            else
                w[k] = (T.One - T.Cos(T.Pi * (m - x) / width)) / two;
        }

        return w;
    }

    // The sum of a signal that is multiplied by a window (the signal and the window have the same length).
    public static NDArray<T> Apply<T>(NDArray<T> signal, NDArray<T> window) where T : IFloatingPointIeee754<T>
    {
        if (signal.Rank != 1 || window.Rank != 1 || signal.Length != window.Length)
            throw new ArgumentException("the signal and the window must be vectors of the same length");

        return signal * window;
    }

    // The span of the window: n - 1 for a symmetric one, n for a periodic one (a window of one value is 1).
    private static T __Span<T>(Int32 n, Boolean periodic) where T : IFloatingPointIeee754<T>
    {
        if (n < 1)
            throw new ArgumentException("the length of a window is at least 1");

        Int32 m = periodic? n : n - 1;
        return T.CreateChecked(m < 1? 1 : m);
    }

    // a0 - a1 cos(2 pi k / m) + a2 cos(4 pi k / m) - a3 cos(6 pi k / m).
    private static NDArray<T> __Cosines<T>(Int32 n, Boolean periodic, Double a0, Double a1, Double a2, Double a3) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> w = new NDArray<T>(n);
        T m = __Span<T>(n, periodic);
        T c0 = T.CreateChecked(a0), c1 = T.CreateChecked(a1), c2 = T.CreateChecked(a2), c3 = T.CreateChecked(a3);
        T turn = (T.Pi + T.Pi) / m;

        for (Int32 k = 0; k < n; k++)
        {
            T angle = turn * T.CreateChecked(k);
            w[k] = n == 1? T.One : c0 - c1 * T.Cos(angle) + c2 * T.Cos(angle * T.CreateChecked(2)) - c3 * T.Cos(angle * T.CreateChecked(3));
        }

        return w;
    }

    // The modified Bessel function of the order 0: its series, sum ((x / 2)^k / k!)^2.
    private static T __I0<T>(T x) where T : IFloatingPointIeee754<T>
    {
        T quarter = x * x / T.CreateChecked(4);
        T term = T.One, sum = T.One;

        for (Int32 k = 1; k < 500; k++)
        {
            term = term * quarter / T.CreateChecked(k * k);
            sum += term;

            if (term < sum * Kernels.Epsilon<T>() * T.CreateChecked(0.1))
                break;
        }

        return sum;
    }
}
