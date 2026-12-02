// The transform of any number of axes, the discrete cosine transform, the windows.

/* EXPECT

True True True
True True True True
True True True True
True True True True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.Signal;

class Program
{
    static NDArray<Double> Signal(Int32 n, Double seed)
    {
        NDArray<Double> a = new NDArray<Double>(n);
        for (Int32 k = 0; k < n; k++)
            a[k] = Math.Sin(seed + k * 1.7) + 0.3 * Math.Cos(k * 0.4 + seed);

        return a;
    }

    static Double Distance(NDArray<Double> a, NDArray<Double> b)
    {
        Double worst = 0;
        NDArray<Double> x = a.Copy().Reshape(a.Length), y = b.Copy().Reshape(b.Length);
        for (Int32 k = 0; k < x.Length; k++)
            worst = Math.Max(worst, Math.Abs(x[k] - y[k]));

        return worst;
    }

    // The type II, orthonormal, by its definition.
    static NDArray<Double> Direct(NDArray<Double> x)
    {
        Int32 n = x.Length;
        NDArray<Double> r = new NDArray<Double>(n);
        for (Int32 k = 0; k < n; k++)
        {
            Double sum = 0;
            for (Int32 j = 0; j < n; j++)
                sum += x[j] * Math.Cos(Math.PI * (2 * j + 1) * k / (2.0 * n));

            r[k] = sum * (k == 0? Math.Sqrt(1.0 / n) : Math.Sqrt(2.0 / n));
        }

        return r;
    }

    static Boolean Near(Double a, Double b) => Math.Abs(a - b) < 1e-12;

    [EntryPoint]
    public static void Main()
    {
        // The transform of 2 axes is the one of Forward2D; of 3 axes: the roundtrip, the transform of a delta (all ones), the one of a sine along one axis (two peaks).
        NDArray<Double> m = new NDArray<Double>(4, 6), zero = new NDArray<Double>(4, 6);
        for (Int32 i = 0; i < 4; i++)
            for (Int32 j = 0; j < 6; j++)
                m[i, j] = Math.Sin(i * 3 + j * 2 + 1);

        Spectrum<Double> two = Fft.ForwardND(m, zero), reference = Fft.Forward2D(m, zero);
        Boolean same = Distance(two.Real, reference.Real) < 1e-12 && Distance(two.Imaginary, reference.Imaginary) < 1e-12;

        NDArray<Double> cube = new NDArray<Double>(3, 4, 5), cubeZero = new NDArray<Double>(3, 4, 5);
        for (Int32 i = 0; i < 3; i++)
            for (Int32 j = 0; j < 4; j++)
                for (Int32 k = 0; k < 5; k++)
                    cube[i, j, k] = Math.Cos(i * 2 + j * 5 + k * 3);

        Spectrum<Double> spectrum = Fft.ForwardND(cube, cubeZero);
        Spectrum<Double> back = Fft.InverseND(spectrum.Real, spectrum.Imaginary);
        Boolean roundtrip = Distance(back.Real, cube) < 1e-12 && Distance(back.Imaginary, cubeZero) < 1e-12;

        NDArray<Complex> delta = new NDArray<Complex>(2, 3, 4);
        delta[0, 0, 0] = 1;
        NDArray<Complex> flat = Fft.ForwardND(delta);
        Boolean ones = true;
        for (Int32 i = 0; i < 2; i++)
            for (Int32 j = 0; j < 3; j++)
                for (Int32 k = 0; k < 4; k++)
                    ones = ones && (flat[i, j, k] - 1).Magnitude < 1e-14;

        Console.WriteLine(same + " " + roundtrip + " " + ones);

        // The cosine transform: its definition (even, odd, one value), the energy, the roundtrip.
        Boolean definition = true, energy = true, inverse = true;
        foreach (Int32 n in new Int32[] { 1, 2, 7, 8, 13, 16 })
        {
            NDArray<Double> x = Signal(n, n);
            NDArray<Double> c = Dct.Forward(x);
            definition = definition && Distance(c, Direct(x)) < 1e-12;

            Double e1 = 0, e2 = 0;
            for (Int32 k = 0; k < n; k++)
            {
                e1 += x[k] * x[k];
                e2 += c[k] * c[k];
            }

            energy = energy && Math.Abs(e1 - e2) < 1e-11;
            inverse = inverse && Distance(Dct.Inverse(c), x) < 1e-12;
        }

        NDArray<Double> block = new NDArray<Double>(5, 8);
        for (Int32 i = 0; i < 5; i++)
            for (Int32 j = 0; j < 8; j++)
                block[i, j] = Math.Sin(i * 2 + j) * 10;

        Boolean block2D = Distance(Dct.Inverse2D(Dct.Forward2D(block)), block) < 1e-11 && Near(Dct.Forward2D(NDArray<Double>.Ones(8, 8))[0, 0], 8);
        Console.WriteLine(definition + " " + energy + " " + inverse + " " + block2D);

        // The windows of 5 values (symmetric), of 4 values (periodic).
        NDArray<Double> hann = Window.Hann<Double>(5), hannP = Window.Hann<Double>(4, true), bartlett = Window.Bartlett<Double>(5);
        Boolean w1 = Near(hann[0], 0) && Near(hann[1], 0.5) && Near(hann[2], 1) && Near(hann[4], 0) && Near(hannP[0], 0) && Near(hannP[1], 0.5) && Near(hannP[2], 1) && Near(hannP[3], 0.5);
        Boolean w2 = Near(bartlett[0], 0) && Near(bartlett[1], 0.5) && Near(bartlett[2], 1) && Near(bartlett[3], 0.5) && Near(bartlett[4], 0);
        Boolean w3 = Near(Window.Hamming<Double>(7)[0], 0.08) && Near(Window.Hamming<Double>(7)[3], 1) && Near(Window.Blackman<Double>(9)[0], 0) && Near(Window.Blackman<Double>(9)[4], 1);
        Boolean w4 = Near(Window.BlackmanHarris<Double>(9)[4], 1) && Window.BlackmanHarris<Double>(9)[0] < 1e-4 && Near(Window.Hann<Double>(1)[0], 1);
        Console.WriteLine(w1 + " " + w2 + " " + w3 + " " + w4);

        // Kaiser: beta 0 is the rectangle, a symmetric window; Gaussian: 1 at the center, symmetric; Tukey: 0 is the rectangle, 1 is the Hann window; the product with a signal.
        NDArray<Double> kaiser = Window.Kaiser<Double>(9, 8.6);
        NDArray<Double> gaussian = Window.Gaussian<Double>(9, 1.5);
        Boolean k1 = Distance(Window.Kaiser<Double>(6, 0.0), NDArray<Double>.Ones(6)) < 1e-14;
        Boolean k2 = Near(kaiser[4], 1) && Math.Abs(kaiser[1] - kaiser[7]) < 1e-14 && kaiser[0] < 0.01 && kaiser[0] > 0;
        Boolean g1 = Near(gaussian[4], 1) && Math.Abs(gaussian[2] - gaussian[6]) < 1e-14 && Near(gaussian[5], Math.Exp(-0.5 / (1.5 * 1.5)));
        Boolean t1 = Distance(Window.Tukey<Double>(11, 1.0), Window.Hann<Double>(11)) < 1e-12 && Distance(Window.Tukey<Double>(11, 0.0), NDArray<Double>.Ones(11)) == 0;
        NDArray<Double> half = Window.Tukey<Double>(11, 0.5);
        Boolean t2 = Near(half[0], 0) && Near(half[5], 1) && Near(half[3], 1) && half[1] > 0 && half[1] < 1 && Near(half[1], half[9]);
        Boolean a1 = Near(Window.Apply(NDArray<Double>.Ones(5), hann)[1], 0.5);
        Console.WriteLine(k1 + " " + k2 + " " + g1 + " " + t1 + " " + t2 + " " + a1);
    }
}
