// The eigenvalues of any square matrix: the real ones, and the pairs of complex conjugates.

/* EXPECT

True True True
0 1 -1 True
True True True
True True
True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    static NDArray<Double> Random(Int32 m, Int32 n, Int64 seed)
    {
        NDArray<Double> a = new NDArray<Double>(m, n);
        for (Int32 i = 0; i < m; i++)
            for (Int32 j = 0; j < n; j++)
            {
                seed = seed * 6364136223846793005 + 1442695040888963407;
                a[i, j] = (Double)((seed >> 33) & 1048575) / 1048576.0 - 0.5;
            }

        return a;
    }

    static Double[] Sorted(NDArray<Double> values)
    {
        Double[] items = values.ToArray();
        for (Int32 i = 0; i < items.Length - 1; i++)
            for (Int32 j = i + 1; j < items.Length; j++)
                if (items[j] < items[i])
                {
                    Double swap = items[i];
                    items[i] = items[j];
                    items[j] = swap;
                }

        return items;
    }

    [EntryPoint]
    public static void Main()
    {
        // The companion matrix of (x - 1)(x - 2)(x - 3).
        NDArray<Double> companion = NDArray<Double>.FromArray(new Double[] { 0, 0, 6, 1, 0, -11, 0, 1, 6 }, 3, 3);
        Eigenvalues<Double> roots = Linalg.Eigen(companion);
        Double[] r = Sorted(roots.Real);
        Console.WriteLine((Math.Abs(r[0] - 1) < 1e-10 && Math.Abs(r[1] - 2) < 1e-10 && Math.Abs(r[2] - 3) < 1e-10) + " " + roots.AllReal + " "
                + (Math.Abs(roots.Imaginary.Sum()) < 1e-12));

        // A rotation of 90 degrees: i and -i.
        Eigenvalues<Double> rotation = Linalg.Eigen(NDArray<Double>.FromArray(new Double[] { 0, -1, 1, 0 }, 2, 2));
        Double im0 = rotation.Imaginary[0], im1 = rotation.Imaginary[1];
        Console.WriteLine(Math.Round(Math.Abs(rotation.Real[0])) + " " + Math.Round(Math.Abs(im0)) + " " + Math.Round(im0 + im1 - 1) + " " + (!rotation.AllReal && Math.Abs(im0 + im1) < 1e-14));

        // A matrix of 10 x 10: the sum of the eigenvalues is the trace, the product is the determinant.
        NDArray<Double> a = Random(10, 10, 11);
        Eigenvalues<Double> e = Linalg.Eigen(a);
        Double sumRe = e.Real.Sum();
        Double re = 1, im = 0;
        for (Int32 k = 0; k < 10; k++)
        {
            Double x = e.Real[k], y = e.Imaginary[k];
            Double nr = re * x - im * y, ni = re * y + im * x;
            re = nr;
            im = ni;
        }

        Double det = Linalg.Determinant(a);
        Boolean trace = Math.Abs(sumRe - Linalg.Trace(a)) < 1e-11;
        Boolean product = Math.Abs(re - det) < 1e-10 * (1 + Math.Abs(det)) && Math.Abs(im) < 1e-10;

        // Each real eigenvalue makes A - lambda I singular.
        Boolean singular = true;
        for (Int32 k = 0; k < 10; k++)
        {
            if (e.Imaginary[k] != 0)
                continue;

            NDArray<Double> shifted = a - NDArray<Double>.Identity(10) * e.Real[k];
            Double smallest = new SVD<Double>(shifted).Values[9];
            singular = singular && smallest < 1e-9;
        }

        Console.WriteLine(trace + " " + product + " " + singular);

        // A triangular matrix: the eigenvalues are the diagonal. A symmetric one has the ones of the Jacobi method.
        Eigenvalues<Double> tri = Linalg.Eigen(NDArray<Double>.FromArray(new Double[] { 4, 1, 2, 0, 5, 3, 0, 0, 6 }, 3, 3));
        Double[] t = Sorted(tri.Real);
        Boolean ok1 = Math.Abs(t[0] - 4) < 1e-12 && Math.Abs(t[1] - 5) < 1e-12 && Math.Abs(t[2] - 6) < 1e-12;

        NDArray<Double> s = Random(9, 9, 12);
        s = s + s.Transpose();
        Double[] viaQr = Sorted(Linalg.Eigen(s).Real);
        Double[] viaJacobi = new SymmetricEigen<Double>(s).Values.ToArray();
        Boolean ok2 = true;
        for (Int32 k = 0; k < 9; k++)
            ok2 = ok2 && Math.Abs(viaQr[k] - viaJacobi[k]) < 1e-10;

        Console.WriteLine(ok1 + " " + ok2);

        // Single.
        Eigenvalues<Single> f = Linalg.Eigen(NDArray<Single>.FromArray(new Single[] { 2, 0, 0, 3 }, 2, 2));
        Double a0 = f.Real[0], a1 = f.Real[1];
        Console.WriteLine(Math.Abs(a0 + a1 - 5) < 1e-5 && Math.Abs(a0 * a1 - 6) < 1e-5);
    }
}
