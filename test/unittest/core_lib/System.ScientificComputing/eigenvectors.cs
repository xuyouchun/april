// The eigenvectors of any square matrix (real and complex eigenvalues): A v = lambda v.

/* EXPECT

True True
True True
True True 10
True True
True True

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

    // The largest |A v - lambda v| item over all the eigenvalues, the lengths of the vectors.
    static Double Residual(NDArray<Double> a, Eigenvalues<Double> e, out Double lengthError)
    {
        Int32 n = e.Count;
        Double worst = 0;
        lengthError = 0;

        for (Int32 k = 0; k < n; k++)
        {
            NDArray<Double> vr = e.VectorReal(k), vi = e.VectorImaginary(k);
            Double lr = e.Real[k], li = e.Imaginary[k];
            Double length = 0;

            for (Int32 i = 0; i < n; i++)
            {
                Double ar = 0, ai = 0;
                for (Int32 j = 0; j < n; j++)
                {
                    ar += a[i, j] * vr[j];
                    ai += a[i, j] * vi[j];
                }

                // lambda v = (lr + i li)(vr + i vi)
                Double er = ar - (lr * vr[i] - li * vi[i]);
                Double ei = ai - (lr * vi[i] + li * vr[i]);
                worst = Math.Max(worst, Math.Max(Math.Abs(er), Math.Abs(ei)));
                length += vr[i] * vr[i] + vi[i] * vi[i];
            }

            lengthError = Math.Max(lengthError, Math.Abs(length - 1));
        }

        return worst;
    }

    [EntryPoint]
    public static void Main()
    {
        // Distinct real eigenvalues 1, 2, 3.
        NDArray<Double> companion = NDArray<Double>.FromArray(new Double[] { 0, 0, 6, 1, 0, -11, 0, 1, 6 }, 3, 3);
        Eigenvalues<Double> roots = Linalg.Eigen(companion);
        Double lengthError;
        Double residual = Residual(companion, roots, out lengthError);
        Console.WriteLine((residual < 1e-9) + " " + (lengthError < 1e-12));

        // A rotation: the eigenvectors are complex.
        NDArray<Double> rotation = NDArray<Double>.FromArray(new Double[] { 0, -1, 1, 0 }, 2, 2);
        Eigenvalues<Double> turn = Linalg.Eigen(rotation);
        residual = Residual(rotation, turn, out lengthError);
        Console.WriteLine((residual < 1e-9) + " " + (lengthError < 1e-12));

        // A matrix of 10 x 10 (real and complex eigenvalues).
        NDArray<Double> a = Random(10, 10, 11);
        Eigenvalues<Double> e = Linalg.Eigen(a);
        residual = Residual(a, e, out lengthError);
        Console.WriteLine((residual < 1e-8) + " " + (lengthError < 1e-12) + " " + e.Count);

        // A repeated eigenvalue (2, 2, 7): the two vectors of the 2 are different, and orthogonal to each other.
        NDArray<Double> rep = NDArray<Double>.FromArray(new Double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, 3, 3) * 2.0;
        Double[] u = new Double[] { 1.0 / 3, 2.0 / 3, 2.0 / 3 };
        for (Int32 i = 0; i < 3; i++)
            for (Int32 j = 0; j < 3; j++)
                rep[i, j] = rep[i, j] + 5 * u[i] * u[j];

        Eigenvalues<Double> re = Linalg.Eigen(rep);
        Int32[] twos = new Int32[2];
        Int32 found = 0;
        for (Int32 k = 0; k < 3; k++)
        {
            if (Math.Abs(re.Real[k] - 2) < 1e-6 && found < 2)
                twos[found++] = k;
        }

        NDArray<Double> v1 = re.VectorReal(twos[0]), v2 = re.VectorReal(twos[1]);
        Double dot = v1[0] * v2[0] + v1[1] * v2[1] + v1[2] * v2[2];
        Console.WriteLine((found == 2 && Math.Abs(dot) < 1e-6) + " " + (Residual(rep, re, out lengthError) < 1e-9));

        // A matrix that has not two vectors for its repeated eigenvalue: the vector is still an eigenvector (the same one twice).
        NDArray<Double> defective = NDArray<Double>.FromArray(new Double[] { 2, 1, 0, 2 }, 2, 2);
        Eigenvalues<Double> de = Linalg.Eigen(defective);
        Console.WriteLine((Residual(defective, de, out lengthError) < 1e-6) + " " + (lengthError < 1e-9));
    }
}
