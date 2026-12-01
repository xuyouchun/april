// Fft: the transform of a signal of any length (powers of 2: Cooley-Tukey; the others: Bluestein), the inverse, two dimensions, the convolution.

/* EXPECT

True True True
True True True True
True True
0 1 2 3 -4 -3 -2 -1
True True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.Signal;

class Program
{
    static NDArray<Double> Random(Int32 n, Int64 seed)
    {
        NDArray<Double> a = new NDArray<Double>(n);
        for (Int32 i = 0; i < n; i++)
        {
            seed = seed * 6364136223846793005 + 1442695040888963407;
            a[i] = (Double)((seed >> 33) & 1048575) / 1048576.0 - 0.5;
        }

        return a;
    }

    // The definition: n^2 products.
    static Double NaiveDifference(NDArray<Double> re, NDArray<Double> im, Spectrum<Double> s)
    {
        Int32 n = re.Length;
        Double worst = 0;

        for (Int32 k = 0; k < n; k++)
        {
            Double sr = 0, si = 0;
            for (Int32 j = 0; j < n; j++)
            {
                Double angle = -2 * Math.PI * ((Int64)j * k % n) / n;
                sr += re[j] * Math.Cos(angle) - im[j] * Math.Sin(angle);
                si += re[j] * Math.Sin(angle) + im[j] * Math.Cos(angle);
            }

            worst = Math.Max(worst, Math.Abs(sr - s.Real[k]) + Math.Abs(si - s.Imaginary[k]));
        }

        return worst;
    }

    static Double MaxDifference(NDArray<Double> a, NDArray<Double> b)
    {
        NDArray<Double> d = a - b;
        Double worst = 0;
        NDArray<Double> flat = d.Reshape(d.Length);
        for (Int32 i = 0; i < flat.Length; i++)
            worst = Math.Max(worst, Math.Abs(flat[i]));

        return worst;
    }

    [EntryPoint]
    public static void Main()
    {
        // The lengths that are powers of 2, and the others (a prime, a product of primes): the transform is the definition; the inverse gives the signal back.
        Boolean powers = true, others = true, inverse = true;
        Int32[] lengths = new Int32[] { 1, 2, 3, 4, 5, 7, 8, 12, 16, 17, 30, 64, 100, 127 };

        foreach (Int32 n in lengths)
        {
            NDArray<Double> re = Random(n, n), im = Random(n, n + 100);
            Spectrum<Double> s = Fft.Forward(re, im);
            Boolean ok = NaiveDifference(re, im, s) < 1e-9;
            Spectrum<Double> back = Fft.Inverse(s);
            inverse = inverse && MaxDifference(back.Real, re) < 1e-12 && MaxDifference(back.Imaginary, im) < 1e-12;

            if ((n & (n - 1)) == 0)
                powers = powers && ok;
            else
                others = others && ok;
        }

        // A signal that has real values: the spectrum has the symmetry X[n - k] = conj X[k].
        NDArray<Double> real = Random(20, 7);
        Spectrum<Double> rs = Fft.ForwardReal(real);
        Boolean symmetric = true;
        for (Int32 k = 1; k < 20; k++)
            symmetric = symmetric && Math.Abs(rs.Real[k] - rs.Real[20 - k]) < 1e-12 && Math.Abs(rs.Imaginary[k] + rs.Imaginary[20 - k]) < 1e-12;

        Console.WriteLine(powers + " " + others + " " + inverse);

        // The frequency of a cosine: 3 periods in 32 values: the spectrum has its peaks at 3 and 29; the energy is the same in the two domains (Parseval).
        NDArray<Double> wave = new NDArray<Double>(32);
        for (Int32 i = 0; i < 32; i++)
            wave[i] = Math.Cos(2 * Math.PI * 3 * i / 32);

        Spectrum<Double> ws = Fft.ForwardReal(wave);
        NDArray<Double> magnitude = ws.Magnitude;
        Double energy = 0, spectral = 0;
        for (Int32 i = 0; i < 32; i++)
        {
            energy += wave[i] * wave[i];
            spectral += magnitude[i] * magnitude[i] / 32;
        }

        Console.WriteLine(symmetric + " " + (Math.Abs(magnitude[3] - 16) < 1e-10 && Math.Abs(magnitude[29] - 16) < 1e-10 && magnitude[4] < 1e-10) + " "
                + (Math.Abs(energy - spectral) < 1e-10) + " " + (Math.Abs(ws.Phase[3]) < 1e-10));

        // The convolution (by the transforms) is the one of the definition; two dimensions.
        NDArray<Double> a = Random(13, 21), b = Random(9, 22);
        NDArray<Double> convolution = Fft.Convolve(a, b);
        NDArray<Double> naive = new NDArray<Double>(13 + 9 - 1);
        for (Int32 i = 0; i < 13; i++)
            for (Int32 j = 0; j < 9; j++)
                naive[i + j] = naive[i + j] + a[i] * b[j];

        NDArray<Double> m = Random(24, 5).Reshape(4, 6), zero = new NDArray<Double>(4, 6);
        Spectrum<Double> m2 = Fft.Forward2D(m, zero);
        Spectrum<Double> m3 = Fft.Inverse2D(m2.Real, m2.Imaginary);
        Console.WriteLine((MaxDifference(convolution, naive) < 1e-12 && convolution.Length == 21) + " " + (MaxDifference(m3.Real, m) < 1e-12 && Math.Abs(m2.Real[0, 0] - m.Sum()) < 1e-12));

        NDArray<Double> f = Fft.Frequencies(8, 1.0) * 8.0;
        Console.WriteLine(f.ToArray()[0] + " " + f.ToArray()[1] + " " + f.ToArray()[2] + " " + f.ToArray()[3] + " " + f.ToArray()[4] + " " + f.ToArray()[5] + " "
                + f.ToArray()[6] + " " + f.ToArray()[7]);

        // Single.
        NDArray<Single> sg = NDArray<Single>.FromArray(new Single[] { 1, 2, 3, 4, 5 }, 5);
        Spectrum<Single> ss = Fft.ForwardReal(sg);
        Spectrum<Single> sb = Fft.Inverse(ss);
        Console.WriteLine((Math.Abs((Double)ss.Real[0] - 15) < 1e-4) + " " + (Math.Abs((Double)sb.Real[4] - 5) < 1e-4));
    }
}
