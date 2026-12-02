// The QR and the Cholesky decompositions of matrices of Complex numbers.

/* EXPECT

True True True True
True True
True False True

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

    // A^H.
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

    static Double DistanceVector(NDArray<Complex> a, NDArray<Complex> b)
    {
        Double worst = 0;
        for (Int32 i = 0; i < a.Length; i++)
            worst = Math.Max(worst, (a[i] - b[i]).Magnitude);

        return worst;
    }

    [EntryPoint]
    public static void Main()
    {
        // QR of a matrix of 7 x 4.
        NDArray<Complex> a = Random(7, 4, 1);
        ComplexQR qr = new ComplexQR(a);
        NDArray<Complex> q = qr.Q, r = qr.R;

        Boolean product = Distance(Linalg.MatMul(q, r), a) < 1e-12;
        Boolean unitary = Distance(Linalg.MatMul(ConjugateTranspose(q), q), NDArray<Complex>.Identity(4)) < 1e-12;

        Boolean upper = true;
        for (Int32 i = 1; i < 4; i++)
            for (Int32 j = 0; j < i; j++)
                upper = upper && r[i, j] == Complex.Zero;

        // The solution of the least squares: exact when b = A x, and the residual is orthogonal to the columns otherwise.
        NDArray<Complex> x0 = new NDArray<Complex>(4);
        for (Int32 k = 0; k < 4; k++)
            x0[k] = new Complex(k + 1, 2 - k);

        NDArray<Complex> b = Linalg.MatMul(a, x0.Reshape(4, 1)).Reshape(7);
        Boolean exact = DistanceVector(qr.Solve(b), x0) < 1e-10;
        Console.WriteLine(product + " " + unitary + " " + upper + " " + exact);

        NDArray<Complex> noisy = b.Copy();
        for (Int32 k = 0; k < 7; k++)
            noisy[k] = noisy[k] + new Complex(Math.Sin(k * 1.7), Math.Cos(k * 0.9));

        NDArray<Complex> x = Linalg.LeastSquares(a, noisy);
        NDArray<Complex> residual = noisy - Linalg.MatMul(a, x.Reshape(4, 1)).Reshape(7);
        NDArray<Complex> projection = Linalg.MatMul(ConjugateTranspose(a), residual.Reshape(7, 1)).Reshape(4);
        Double worst = 0;
        for (Int32 k = 0; k < 4; k++)
            worst = Math.Max(worst, projection[k].Magnitude);

        Console.WriteLine((worst < 1e-10) + " " + qr.IsFullRank);

        // Cholesky of a hermitian matrix that is positive definite: M^H M + I.
        NDArray<Complex> mm = Random(6, 5, 2);
        NDArray<Complex> m = Linalg.MatMul(ConjugateTranspose(mm), mm) + NDArray<Complex>.Identity(5);
        ComplexCholesky chol = new ComplexCholesky(m);
        NDArray<Complex> l = chol.L;
        Boolean factor = Distance(Linalg.MatMul(l, ConjugateTranspose(l)), m) < 1e-10;

        NDArray<Complex> y0 = new NDArray<Complex>(5);
        for (Int32 k = 0; k < 5; k++)
            y0[k] = new Complex(1 - k, k);

        NDArray<Complex> rhs = Linalg.MatMul(m, y0.Reshape(5, 1)).Reshape(5);
        Boolean solved = DistanceVector(chol.Solve(rhs), y0) < 1e-10 && chol.Determinant > 0;

        // A matrix that is not positive definite.
        NDArray<Complex> bad = NDArray<Complex>.FromArray(new Complex[] { 1, 2, 2, 1 }, 2, 2);
        Console.WriteLine(chol.IsPositiveDefinite + " " + new ComplexCholesky(bad).IsPositiveDefinite + " " + (factor && solved));
    }
}
