// The fast paths of the kernels (pointers, blocks): they give the results of the plain loops, on sizes that are not round numbers.

/* EXPECT

True
True True True True
True 50 True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.Signal;
using System.ScientificComputing.Statistics;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Xoshiro256 g = new Xoshiro256(3);

        // The product of matrices of odd sizes against the sum of the products.
        Int32 m = 37, p = 131, q = 133;
        NDArray<Double> x = g.Uniform(m, p), y = g.Uniform(p, q);
        NDArray<Double> z = Linalg.MatMul(x, y);
        Double worst = 0;
        for (Int32 i = 0; i < m; i++)
        {
            for (Int32 j = 0; j < q; j++)
            {
                Double sum = 0;
                for (Int32 k = 0; k < p; k++)
                    sum = sum + x[i, k] * y[k, j];

                worst = Math.Max(worst, Math.Abs(sum - z[i, j]));
            }
        }

        Console.WriteLine(worst < 1e-12);

        // The eigenvalues of a symmetric matrix of 60 x 60: A v = w v, the vectors are orthonormal, the values go up.
        Int32 n = 60;
        NDArray<Double> r = g.Uniform(n, n);
        NDArray<Double> a = Linalg.MatMul(r, r.Transpose());
        SymmetricEigen<Double> e = new SymmetricEigen<Double>(a);
        NDArray<Double> v = e.Vectors, w = e.Values;
        NDArray<Double> av = Linalg.MatMul(a, v);
        Double err = 0, orth = 0;
        Boolean ascending = true;

        for (Int32 i = 0; i < n; i++)
        {
            if (i > 0 && w[i] < w[i - 1])
                ascending = false;

            for (Int32 j = 0; j < n; j++)
                err = Math.Max(err, Math.Abs(av[i, j] - v[i, j] * w[j]));
        }

        NDArray<Double> vtv = Linalg.MatMul(v.Transpose(), v);
        for (Int32 i = 0; i < n; i++)
            for (Int32 j = 0; j < n; j++)
                orth = Math.Max(orth, Math.Abs(vtv[i, j] - (i == j? 1.0 : 0.0)));

        Console.WriteLine((err < 1e-10) + " " + (orth < 1e-12) + " " + ascending + " " + (Math.Abs(w.Sum() - Linalg.Trace(a)) < 1e-9));

        // The transform of 2^14 values and of 5 * 1000 values: the inverse gives the signal back, and a sine has its peak at its frequency.
        NDArray<Double> signal = g.Uniform(1 << 14);
        Spectrum<Double> sp = Fft.ForwardReal(signal);
        Spectrum<Double> back = Fft.Inverse(sp);
        Double diff = 0;
        for (Int32 k = 0; k < signal.Length; k++)
            diff = Math.Max(diff, Math.Abs(back.Real[k] - signal[k]));

        NDArray<Double> sine = new NDArray<Double>(1024);
        for (Int32 k = 0; k < 1024; k++)
            sine[k] = Math.Sin(2 * Math.PI * 50 * k / 1024);

        NDArray<Double> mag = Fft.ForwardReal(sine).Magnitude;
        Int32 peak = 0;
        for (Int32 k = 1; k < 512; k++)
            if (mag[k] > mag[peak])
                peak = k;

        NDArray<Double> odd = g.Uniform(5000);
        Spectrum<Double> oddBack = Fft.Inverse(Fft.ForwardReal(odd));
        Double oddDiff = 0;
        for (Int32 k = 0; k < odd.Length; k++)
            oddDiff = Math.Max(oddDiff, Math.Abs(oddBack.Real[k] - odd[k]));

        Console.WriteLine((diff < 1e-12) + " " + peak + " " + (oddDiff < 1e-11));
    }
}
