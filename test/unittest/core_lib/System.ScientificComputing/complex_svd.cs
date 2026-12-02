// The singular value decomposition of a matrix of Complex numbers.

/* EXPECT

True True True True
True True True
2 True
True True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    static NDArray<Complex> Random(Int32 m, Int32 n, Double seed)
    {
        NDArray<Complex> a = new NDArray<Complex>(m, n);
        for (Int32 i = 0; i < m; i++)
            for (Int32 j = 0; j < n; j++)
                a[i, j] = new Complex(Math.Sin(seed + i * 7 + j * 3 + 1), Math.Cos(seed + i * 2 - j * 5 + 2));

        return a;
    }

    static NDArray<Complex> ConjugateTranspose(NDArray<Complex> a)
    {
        Int32 m = a.Dimension(0), n = a.Dimension(1);
        NDArray<Complex> h = new NDArray<Complex>(n, m);
        for (Int32 i = 0; i < m; i++)
            for (Int32 j = 0; j < n; j++)
                h[j, i] = Complex.Conjugate(a[i, j]);

        return h;
    }

    static Double Distance(NDArray<Complex> a, NDArray<Complex> b)
    {
        Double worst = 0;
        for (Int32 i = 0; i < a.Dimension(0); i++)
            for (Int32 j = 0; j < a.Dimension(1); j++)
                worst = Math.Max(worst, (a[i, j] - b[i, j]).Magnitude);

        return worst;
    }

    // U diag(S) V^H against the matrix, the columns of U and V against the identity, the order of S.
    static Boolean Check(NDArray<Complex> a)
    {
        ComplexSVD svd = new ComplexSVD(a);
        Int32 k = Math.Min(a.Dimension(0), a.Dimension(1));
        NDArray<Complex> d = new NDArray<Complex>(k, k);
        for (Int32 i = 0; i < k; i++)
            d[i, i] = svd.Values[i];

        Boolean product = Distance(Linalg.MatMul(Linalg.MatMul(svd.U, d), ConjugateTranspose(svd.V)), a) < 1e-12;
        Boolean orthonormalU = Distance(Linalg.MatMul(ConjugateTranspose(svd.U), svd.U), NDArray<Complex>.Identity(k)) < 1e-12;
        Boolean orthonormalV = Distance(Linalg.MatMul(ConjugateTranspose(svd.V), svd.V), NDArray<Complex>.Identity(k)) < 1e-12;

        Boolean descending = true;
        for (Int32 i = 1; i < k; i++)
            descending = descending && svd.Values[i - 1] >= svd.Values[i] && svd.Values[i] >= 0;

        return product && orthonormalU && orthonormalV && descending;
    }

    [EntryPoint]
    public static void Main()
    {
        // Tall, wide, square.
        Console.WriteLine(Check(Random(8, 5, 1)) + " " + Check(Random(4, 9, 2)) + " " + Check(Random(6, 6, 3)) + " " + Check(Random(1, 1, 4)));

        // A unitary matrix has all the singular values 1; a matrix that is scaled by a complex number has the singular values scaled by its modulus.
        Complex i = new Complex(0, 1);
        NDArray<Complex> unitary = NDArray<Complex>.FromArray(new Complex[] { 0, i, 1, 0 }, 2, 2);
        ComplexSVD u = new ComplexSVD(unitary);
        Boolean ones = Math.Abs(u.Values[0] - 1) < 1e-14 && Math.Abs(u.Values[1] - 1) < 1e-14;

        NDArray<Complex> a = Random(5, 5, 5);
        Double scale = new ComplexSVD(a).Values[0];
        Double scaled = new ComplexSVD(a * new Complex(3, 4)).Values[0];
        Boolean scaling = Math.Abs(scaled - 5 * scale) < 1e-11 * scale;
        Console.WriteLine(ones + " " + scaling + " " + (Math.Abs(new ComplexSVD(a).Norm2 - scale) < 1e-15));

        // The rank of a matrix of 2 independent columns that are repeated.
        NDArray<Complex> base2 = Random(6, 2, 6);
        NDArray<Complex> repeated = new NDArray<Complex>(6, 4);
        for (Int32 r = 0; r < 6; r++)
        {
            repeated[r, 0] = base2[r, 0];
            repeated[r, 1] = base2[r, 1];
            repeated[r, 2] = base2[r, 0] + base2[r, 1] * i;
            repeated[r, 3] = base2[r, 0] * 2.0;
        }

        Console.WriteLine(Linalg.Rank(repeated) + " " + (Linalg.Rank(Random(7, 4, 7)) == 4));

        // The pseudo inverse: A P A = A, and the least squares of a full rank matrix is the solution of the normal equations.
        NDArray<Complex> tall = Random(7, 3, 8);
        NDArray<Complex> p = Linalg.PseudoInverse(tall);
        Boolean penrose = Distance(Linalg.MatMul(Linalg.MatMul(tall, p), tall), tall) < 1e-12;

        NDArray<Complex> x0 = NDArray<Complex>.FromArray(new Complex[] { 1, i, new Complex(2, -1) }, 3);
        NDArray<Complex> b = Linalg.MatMul(tall, x0.Reshape(3, 1)).Reshape(7);
        NDArray<Complex> x = new ComplexSVD(tall).Solve(b);
        Double error = 0;
        for (Int32 k = 0; k < 3; k++)
            error = Math.Max(error, (x[k] - x0[k]).Magnitude);

        Console.WriteLine(penrose + " " + (error < 1e-11));
    }
}
