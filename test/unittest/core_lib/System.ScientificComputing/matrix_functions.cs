// The norms and the condition numbers, the Kronecker product, the matrix power, expm / sqrtm / logm, the triangular, the tridiagonal and the banded solvers.

/* EXPECT

True True True
True True True
True True True True
True True True
True True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    static NDArray<Double> Random(Int32 n, Double seed)
    {
        NDArray<Double> a = new NDArray<Double>(n, n);
        for (Int32 i = 0; i < n; i++)
            for (Int32 j = 0; j < n; j++)
                a[i, j] = Math.Sin(seed + i * 7 + j * 3 + 1) * 0.5;

        return a;
    }

    static Double Distance(NDArray<Double> a, NDArray<Double> b)
    {
        Double worst = 0;
        for (Int32 i = 0; i < a.Dimension(0); i++)
            for (Int32 j = 0; j < a.Dimension(1); j++)
                worst = Math.Max(worst, Math.Abs(a[i, j] - b[i, j]));

        return worst;
    }

    static NDArray<Double> M(Double[] data, Int32 n) => NDArray<Double>.FromArray(data, n, n);

    [EntryPoint]
    public static void Main()
    {
        // The norms; the Kronecker product.
        NDArray<Double> a = M(new Double[] { 1, -2, 3, -4 }, 2);
        Boolean norms = Linalg.Norm1(a) == 6 && Linalg.NormInf(a) == 7;

        NDArray<Double> k = Linalg.Kron(M(new Double[] { 1, 2, 3, 4 }, 2), M(new Double[] { 0, 1, 1, 0 }, 2));
        Boolean kron = k.Dimension(0) == 4 && k[0, 1] == 1 && k[1, 0] == 1 && k[0, 3] == 2 && k[3, 2] == 4 && k[2, 0] == 0 && k[2, 1] == 3;

        NDArray<Double> r = Random(4, 1);
        NDArray<Double> pw = r + NDArray<Double>.Identity(4) * 3.0;
        Boolean power = Distance(Linalg.MatrixPower(pw, 3), Linalg.MatMul(Linalg.MatMul(pw, pw), pw)) < 1e-12
            && Distance(Linalg.MatrixPower(pw, -2), Linalg.Inverse(Linalg.MatMul(pw, pw))) < 1e-10 && Distance(Linalg.MatrixPower(pw, 0), NDArray<Double>.Identity(4)) == 0;
        Console.WriteLine(norms + " " + kron + " " + power);

        // The condition numbers: the exact one for the 1-norm, the estimate (a lower bound that is near), the singular matrix.
        NDArray<Double> hilbert = new NDArray<Double>(6, 6);
        for (Int32 i = 0; i < 6; i++)
            for (Int32 j = 0; j < 6; j++)
                hilbert[i, j] = 1.0 / (i + j + 1);

        Double exact = Linalg.Condition1(hilbert), estimate = Linalg.ConditionEstimate1(hilbert);
        Boolean condition = exact > 1e7 && estimate <= exact * (1 + 1e-9) && estimate >= exact / 3;
        Boolean singular = Double.IsInfinity(Linalg.Condition1(M(new Double[] { 1, 2, 2, 4 }, 2))) && Double.IsInfinity(Linalg.ConditionEstimate1(M(new Double[] { 1, 2, 2, 4 }, 2)));
        Boolean identity = Math.Abs(Linalg.Condition1(NDArray<Double>.Identity(5)) - 1) < 1e-14 && Math.Abs(Linalg.ConditionInf(NDArray<Double>.Identity(5)) - 1) < 1e-14;
        Console.WriteLine(condition + " " + singular + " " + identity);

        // expm: a diagonal matrix, a nilpotent one (exp = 1 + N), a rotation generator, a matrix of a large norm (the scaling), exp(A) exp(-A) = I.
        NDArray<Double> diagonal = M(new Double[] { 1, 0, 0, -2 }, 2);
        NDArray<Double> expDiagonal = Linalg.Expm(diagonal);
        Boolean e1 = Math.Abs(expDiagonal[0, 0] - Math.E) < 1e-13 && Math.Abs(expDiagonal[1, 1] - Math.Exp(-2)) < 1e-14 && expDiagonal[0, 1] == 0;

        NDArray<Double> nilpotent = Linalg.Expm(M(new Double[] { 0, 1, 0, 0 }, 2));
        Boolean e2 = Distance(nilpotent, M(new Double[] { 1, 1, 0, 1 }, 2)) < 1e-14;

        Double t = 2.5;
        NDArray<Double> rotation = Linalg.Expm(M(new Double[] { 0, -t, t, 0 }, 2));
        Boolean e3 = Distance(rotation, M(new Double[] { Math.Cos(t), -Math.Sin(t), Math.Sin(t), Math.Cos(t) }, 2)) < 1e-13;

        NDArray<Double> big = Random(5, 2) * 40.0;
        Boolean e4 = Distance(Linalg.MatMul(Linalg.Expm(big), Linalg.Expm(-big)), NDArray<Double>.Identity(5)) < 1e-6 * Linalg.Norm1(Linalg.Expm(big)) * Linalg.Norm1(Linalg.Expm(-big)) * 1e-6 + 1e-6;
        Console.WriteLine(e1 + " " + e2 + " " + e3 + " " + e4);

        // sqrtm and logm: sqrt(A)^2 = A, exp(log(A)) = A, log(exp(A)) = A for a small A.
        NDArray<Double> spd = Linalg.MatMul(r, r.Transpose()) + NDArray<Double>.Identity(4);
        NDArray<Double> root = Linalg.Sqrtm(spd);
        Boolean s1 = Distance(Linalg.MatMul(root, root), spd) < 1e-12;

        NDArray<Double> logarithm = Linalg.Logm(spd);
        Boolean s2 = Distance(Linalg.Expm(logarithm), spd) < 1e-11;

        NDArray<Double> small = Random(4, 3) * 0.3;
        Boolean s3 = Distance(Linalg.Logm(Linalg.Expm(small)), small) < 1e-12;
        Console.WriteLine(s1 + " " + s2 + " " + s3);

        // The triangular solver; the tridiagonal solver; the banded solver that needs the exchange of the rows (a 0 on the diagonal); a right side that has several columns.
        NDArray<Double> lower = M(new Double[] { 2, 0, 0, 1, 3, 0, 4, 5, 6 }, 3);
        NDArray<Double> b = NDArray<Double>.FromArray(new Double[] { 2, 7, 32 }, 3);
        NDArray<Double> x = Linalg.SolveTriangular(lower, b, true);
        Boolean t1 = Math.Abs(x[0] - 1) < 1e-14 && Math.Abs(x[1] - 2) < 1e-14 && Math.Abs(x[2] - 3) < 1e-14 && Math.Abs(Linalg.SolveTriangular(lower.Transpose().Copy(), b, false)[2] - 32.0 / 6) < 1e-14;

        Int32 n = 40;
        NDArray<Double> lo = new NDArray<Double>(n - 1), di = new NDArray<Double>(n), up = new NDArray<Double>(n - 1), rhs = new NDArray<Double>(n);
        NDArray<Double> dense = new NDArray<Double>(n, n);
        for (Int32 i = 0; i < n; i++)
        {
            di[i] = 2 + Math.Sin(i);
            rhs[i] = Math.Cos(i * 0.7);
            dense[i, i] = di[i];
            if (i < n - 1)
            {
                lo[i] = -1 + 0.1 * Math.Cos(i);
                up[i] = -1 + 0.1 * Math.Sin(i * 3);
                dense[i + 1, i] = lo[i];
                dense[i, i + 1] = up[i];
            }
        }

        NDArray<Double> tri = Linalg.SolveTridiagonal(lo, di, up, rhs);
        Boolean t2 = Distance(tri.Reshape(n, 1), Linalg.Solve(dense, rhs).Reshape(n, 1)) < 1e-11;

        NDArray<Double> band = new NDArray<Double>(8, 8);
        for (Int32 i = 0; i < 8; i++)
            for (Int32 j = 0; j < 8; j++)
                if (j - i <= 2 && i - j <= 3)
                    band[i, j] = Math.Sin(i * 5 + j * 2 + 1) + (i == j? 0.0 : 0.3);

        band[0, 0] = 0;
        band[3, 3] = 0;
        NDArray<Double> bb = new NDArray<Double>(8, 2);
        for (Int32 i = 0; i < 8; i++)
        {
            bb[i, 0] = i + 1;
            bb[i, 1] = Math.Cos(i);
        }

        Boolean t3 = Distance(Linalg.SolveBanded(band, 3, 2, bb), Linalg.Solve(band, bb)) < 1e-10;

        Boolean singularBand = false;
        try
        {
            Linalg.SolveBanded(M(new Double[] { 1, 1, 1, 1 }, 2), 1, 1, NDArray<Double>.FromArray(new Double[] { 1, 2 }, 2));
        }
        catch (ArgumentException)
        {
            singularBand = true;
        }

        Console.WriteLine(t1 + " " + t2 + " " + t3 + " " + singularBand);
    }
}
