// QR, Cholesky, the eigenvalues of a symmetric matrix, the SVD, and what is made of them (least squares, rank, condition, pseudo inverse).

/* EXPECT

True True True True
True True False
True True True 1 3 True
True True True True True
4 True True True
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

    static Double Diff(NDArray<Double> a, NDArray<Double> b)
    {
        Double worst = 0;
        NDArray<Double> d = a - b;
        for (Int32 i = 0; i < d.Length; i++)
        {
            Double x = d.Reshape(d.Length)[i];
            worst = Math.Max(worst, x < 0? -x : x);
        }

        return worst;
    }

    static NDArray<Double> Diagonal(NDArray<Double> values)
    {
        NDArray<Double> d = new NDArray<Double>(values.Length, values.Length);
        for (Int32 k = 0; k < values.Length; k++)
            d[k, k] = values[k];

        return d;
    }

    [EntryPoint]
    public static void Main()
    {
        // QR: A = Q R, the columns of Q are orthogonal; the least squares of a system that has a solution gives it.
        NDArray<Double> a = Random(8, 5, 1);
        QR<Double> qr = new QR<Double>(a);
        Boolean q1 = Diff(Linalg.MatMul(qr.Q, qr.R), a) < 1e-12;
        Boolean q2 = Diff(Linalg.MatMul(qr.Q.Transpose(), qr.Q), NDArray<Double>.Identity(5)) < 1e-12;
        NDArray<Double> x0 = Random(5, 1, 2).Reshape(5);
        NDArray<Double> exact = Linalg.LeastSquares(a, Linalg.MatMul(a, x0));
        Boolean q3 = Diff(exact.Reshape(5, 1), x0.Reshape(5, 1)) < 1e-12;

        // A system that has no solution: the residual is orthogonal to the columns of A.
        NDArray<Double> noisy = Random(8, 1, 3).Reshape(8);
        NDArray<Double> fit = Linalg.LeastSquares(a, noisy);
        NDArray<Double> residual = Linalg.MatMul(a, fit) - noisy;
        Boolean q4 = Linalg.Norm(Linalg.MatMul(a.Transpose(), residual)) < 1e-12;
        Console.WriteLine(q1 + " " + q2 + " " + q3 + " " + q4);

        // Cholesky of B^T B + I.
        NDArray<Double> b = Random(6, 6, 4);
        NDArray<Double> spd = Linalg.MatMul(b.Transpose(), b) + NDArray<Double>.Identity(6);
        Cholesky<Double> chol = new Cholesky<Double>(spd);
        Boolean c1 = chol.IsPositiveDefinite && Diff(Linalg.MatMul(chol.L, chol.L.Transpose()), spd) < 1e-12;
        NDArray<Double> rhs = Random(6, 2, 5);
        Boolean c2 = Diff(Linalg.MatMul(spd, chol.Solve(rhs)), rhs) < 1e-11 && Math.Abs(chol.Determinant - Linalg.Determinant(spd)) < 1e-9;
        Cholesky<Double> bad = new Cholesky<Double>(NDArray<Double>.FromArray(new Double[] { 1, 2, 2, 1 }, 2, 2));
        Console.WriteLine(c1 + " " + c2 + " " + bad.IsPositiveDefinite);

        // The eigenvalues of a symmetric matrix.
        NDArray<Double> r = Random(12, 12, 6);
        NDArray<Double> sym = r + r.Transpose();
        SymmetricEigen<Double> eigen = new SymmetricEigen<Double>(sym);
        NDArray<Double> values = eigen.Values, vectors = eigen.Vectors;
        Boolean e1 = Diff(Linalg.MatMul(sym, vectors), Linalg.MatMul(vectors, Diagonal(values))) < 1e-11;
        Boolean e2 = Diff(Linalg.MatMul(vectors.Transpose(), vectors), NDArray<Double>.Identity(12)) < 1e-12;
        Boolean sorted = true;
        for (Int32 k = 1; k < 12; k++)
            sorted = sorted && values[k - 1] <= values[k];

        SymmetricEigen<Double> small = new SymmetricEigen<Double>(NDArray<Double>.FromArray(new Double[] { 2, 1, 1, 2 }, 2, 2));
        Boolean e3 = Math.Abs(Linalg.Trace(sym) - values.Sum()) < 1e-11 && sorted;
        Console.WriteLine(e1 + " " + e2 + " " + e3 + " " + Math.Round(small.Values[0]) + " " + Math.Round(small.Values[1]) + " "
                + (Math.Abs(small.Values[0] - 1) < 1e-14 && Math.Abs(small.Values[1] - 3) < 1e-14));

        // The SVD of a matrix that has more rows, and of one that has more columns.
        NDArray<Double> tall = Random(9, 5, 7), wide = Random(4, 7, 8);
        SVD<Double> s1 = new SVD<Double>(tall), s2 = new SVD<Double>(wide);
        Boolean v1 = Diff(Linalg.MatMul(Linalg.MatMul(s1.U, Diagonal(s1.Values)), s1.V.Transpose()), tall) < 1e-12;
        Boolean v2 = Diff(Linalg.MatMul(Linalg.MatMul(s2.U, Diagonal(s2.Values)), s2.V.Transpose()), wide) < 1e-12;
        Boolean v3 = Diff(Linalg.MatMul(s1.V.Transpose(), s1.V), NDArray<Double>.Identity(5)) < 1e-12;
        Boolean descending = true;
        for (Int32 k = 1; k < 5; k++)
            descending = descending && s1.Values[k - 1] >= s1.Values[k] && s1.Values[k] >= 0;

        Boolean v4 = Linalg.Rank(tall) == 5 && Linalg.Rank(wide) == 4 && Math.Abs(s1.Norm2 - s1.Values[0]) == 0;
        Console.WriteLine(v1 + " " + v2 + " " + v3 + " " + descending + " " + v4);

        // A matrix of a rank 4 (the last column is the sum of two): the rank, the pseudo inverse, the least squares of the smallest length.
        NDArray<Double> deficient = Random(7, 5, 9);
        for (Int32 i = 0; i < 7; i++)
            deficient[i, 4] = deficient[i, 0] + deficient[i, 1];

        SVD<Double> sd = new SVD<Double>(deficient);
        NDArray<Double> pinv = Linalg.PseudoInverse(deficient);
        Boolean p1 = Diff(Linalg.MatMul(Linalg.MatMul(deficient, pinv), deficient), deficient) < 1e-11;
        NDArray<Double> target = Linalg.MatMul(deficient, Random(5, 1, 10).Reshape(5));
        NDArray<Double> found = Linalg.LeastSquares(deficient, target);
        Boolean p2 = Linalg.Norm(Linalg.MatMul(deficient, found) - target) < 1e-11;
        Console.WriteLine(Linalg.Rank(deficient) + " " + p1 + " " + p2 + " " + (sd.Condition > 1e12 || sd.Rank() < 5));

        // The condition number, and Single.
        NDArray<Double> ill = NDArray<Double>.FromArray(new Double[] { 1, 0, 0, 1e-8 }, 2, 2);
        Boolean k1 = Math.Abs(Linalg.Condition(ill) / 1e8 - 1) < 1e-9;

        NDArray<Single> fs = NDArray<Single>.FromArray(new Single[] { 3, 0, 0, 4, 0, 5 }, 3, 2);
        SVD<Single> svs = new SVD<Single>(fs);
        Boolean k2 = Math.Abs((Double)svs.Values[0] - Math.Sqrt(41.0)) < 1e-4 && Math.Abs((Double)svs.Values[1] - 3.0) < 1e-4;
        Console.WriteLine(k1 + " " + k2);

        // The eigenvalues of a matrix of the 1 x 1 and a diagonal one.
        SymmetricEigen<Double> one = new SymmetricEigen<Double>(NDArray<Double>.FromArray(new Double[] { 7 }, 1, 1));
        Console.WriteLine(one.Values[0] == 7 && one.Vectors[0, 0] == 1);
    }
}
