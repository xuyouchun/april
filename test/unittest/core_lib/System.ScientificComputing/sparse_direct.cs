// The direct solvers of the sparse systems (LU, Cholesky), the ordering, the incomplete factorizations as preconditioners, the sparse matrix of Complex numbers.

/* EXPECT

True True True True
True True True
True True True True
True True True

*/

import System;
import System.ScientificComputing;

using System;
using System.Numerics;
using System.ScientificComputing;
using System.ScientificComputing.Sparse;
using System.ScientificComputing.LinearAlgebra;

class Program
{
    // The Laplacian of a grid of m x m (5 points): symmetric, positive definite.
    static SparseMatrix<Double> Laplacian(Int32 m)
    {
        Int32 n = m * m;
        Int32[] rows = new Int32[n * 5], columns = new Int32[n * 5];
        Double[] values = new Double[n * 5];
        Int32 at = 0;

        for (Int32 i = 0; i < m; i++)
        {
            for (Int32 j = 0; j < m; j++)
            {
                Int32 k = i * m + j;
                rows[at] = k; columns[at] = k; values[at] = 4; at++;
                if (i > 0) { rows[at] = k; columns[at] = k - m; values[at] = -1; at++; }
                if (i < m - 1) { rows[at] = k; columns[at] = k + m; values[at] = -1; at++; }
                if (j > 0) { rows[at] = k; columns[at] = k - 1; values[at] = -1; at++; }
                if (j < m - 1) { rows[at] = k; columns[at] = k + 1; values[at] = -1; at++; }
            }
        }

        Int32[] r = new Int32[at], c = new Int32[at];
        Double[] v = new Double[at];
        for (Int32 k = 0; k < at; k++)
        {
            r[k] = rows[k];
            c[k] = columns[k];
            v[k] = values[k];
        }

        return SparseMatrix<Double>.FromTriplets(n, n, r, c, v);
    }

    static NDArray<Double> Vector(Int32 n, Double seed)
    {
        NDArray<Double> b = new NDArray<Double>(n);
        for (Int32 k = 0; k < n; k++)
            b[k] = Math.Sin(seed + k * 0.37) + 1;

        return b;
    }

    static Double Residual(SparseMatrix<Double> a, NDArray<Double> x, NDArray<Double> b)
    {
        NDArray<Double> r = a.MatVec(x) - b;
        Double worst = 0;
        for (Int32 k = 0; k < r.Length; k++)
            worst = Math.Max(worst, Math.Abs(r[k]));

        return worst;
    }

    // A matrix that is not symmetric and has zeros on the diagonal (the rows must be exchanged).
    static SparseMatrix<Double> Convection(Int32 n)
    {
        Int32[] r = new Int32[n * 3], c = new Int32[n * 3];
        Double[] v = new Double[n * 3];
        Int32 at = 0;
        for (Int32 i = 0; i < n; i++)
        {
            r[at] = i; c[at] = (i + 1) % n; v[at] = 3 + Math.Sin(i); at++;
            r[at] = i; c[at] = (i + 7) % n; v[at] = 1 + Math.Cos(i * 2.0); at++;
            r[at] = i; c[at] = (i * 5 + 2) % n; v[at] = 0.5; at++;
        }

        return SparseMatrix<Double>.FromTriplets(n, n, r, c, v);
    }

    [EntryPoint]
    public static void Main()
    {
        // LU of the Laplacian, with and without the ordering: the same solution; the determinant against the dense one.
        SparseMatrix<Double> a = Laplacian(12);
        NDArray<Double> b = Vector(144, 1);
        SparseLU<Double> lu = new SparseLU<Double>(a), luOrdered = new SparseLU<Double>(a, true);
        Boolean lu1 = Residual(a, lu.Solve(b), b) < 1e-11 && Residual(a, luOrdered.Solve(b), b) < 1e-11;

        // The ordering makes the factors smaller for a matrix that is shuffled.
        Int32 n = 144;
        Int32[] shuffle = new Int32[n];
        for (Int32 k = 0; k < n; k++)
            shuffle[k] = (k * 53) % n;

        Int32[] rowIndex = new Int32[a.Count], columnIndex = new Int32[a.Count];
        Double[] values = new Double[a.Count];
        Int32 at = 0;
        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 p = a.RowStart[i]; p < a.RowStart[i + 1]; p++)
            {
                rowIndex[at] = shuffle[i];
                columnIndex[at] = shuffle[a.ColumnIndex[p]];
                values[at] = a.Values[p];
                at++;
            }
        }

        SparseMatrix<Double> shuffled = SparseMatrix<Double>.FromTriplets(n, n, rowIndex, columnIndex, values);
        SparseLU<Double> plain = new SparseLU<Double>(shuffled), ordered = new SparseLU<Double>(shuffled, true);
        Boolean lu2 = ordered.FactorCount < plain.FactorCount && Residual(shuffled, ordered.Solve(b), b) < 1e-10 && Residual(shuffled, plain.Solve(b), b) < 1e-10;

        SparseMatrix<Double> small = Laplacian(4);
        Boolean lu3 = Math.Abs(new SparseLU<Double>(small).Determinant / Linalg.Determinant(small.ToDense()) - 1) < 1e-10;

        // A matrix that is not symmetric (pivots), with a right side of several columns; the singular matrix.
        SparseMatrix<Double> conv = Convection(60);
        SparseLU<Double> clu = new SparseLU<Double>(conv, true);
        NDArray<Double> bb = new NDArray<Double>(60, 2);
        for (Int32 i = 0; i < 60; i++)
        {
            bb[i, 0] = i + 1;
            bb[i, 1] = Math.Cos(i);
        }

        NDArray<Double> xx = clu.Solve(bb);
        Boolean lu4 = !clu.IsSingular && Residual(conv, xx.Column(0).Copy(), bb.Column(0).Copy()) < 1e-9 && Residual(conv, xx.Column(1).Copy(), bb.Column(1).Copy()) < 1e-9
            && Math.Abs(clu.Determinant / Linalg.Determinant(conv.ToDense()) - 1) < 1e-8;
        Console.WriteLine(lu1 + " " + lu2 + " " + lu3 + " " + lu4);

        // Cholesky of the Laplacian (with and without the ordering); a matrix that is not positive definite.
        SparseCholesky<Double> ch = new SparseCholesky<Double>(a), chOrdered = new SparseCholesky<Double>(a, true);
        Boolean c1 = ch.IsPositiveDefinite && Residual(a, ch.Solve(b), b) < 1e-11 && Residual(a, chOrdered.Solve(b), b) < 1e-11;
        Boolean c2 = Math.Abs(new SparseCholesky<Double>(small).Determinant / Linalg.Determinant(small.ToDense()) - 1) < 1e-10
            && new SparseCholesky<Double>(shuffled, true).FactorCount < new SparseCholesky<Double>(shuffled).FactorCount;
        SparseMatrix<Double> indefinite = SparseMatrix<Double>.FromDense(NDArray<Double>.FromArray(new Double[] { 1, 2, 2, 1 }, 2, 2));
        Boolean c3 = !new SparseCholesky<Double>(indefinite).IsPositiveDefinite;
        Console.WriteLine(c1 + " " + c2 + " " + c3);

        // The preconditioners: fewer iterations with IC(0) for the conjugate gradients, with ILU(0) for the biconjugate ones; the same solutions.
        SparseMatrix<Double> big = Laplacian(30);
        NDArray<Double> bigRight = Vector(900, 2);
        SolveResult<Double> plainCg = big.ConjugateGradient(bigRight, 1e-10, 2000);
        SolveResult<Double> icCg = big.ConjugateGradient(bigRight, 1e-10, 2000, new IncompleteCholesky<Double>(big));
        Boolean p1 = plainCg.Converged && icCg.Converged && icCg.Iterations < plainCg.Iterations && Residual(big, icCg.X, bigRight) < 1e-8;

        SolveResult<Double> plainBi = big.BiCgStab(bigRight, 1e-10, 2000);
        SolveResult<Double> iluBi = big.BiCgStab(bigRight, 1e-10, 2000, new IncompleteLU<Double>(big));
        Boolean p2 = plainBi.Converged && iluBi.Converged && iluBi.Iterations < plainBi.Iterations && Residual(big, iluBi.X, bigRight) < 1e-8;

        Boolean p3 = false;
        try
        {
            new IncompleteLU<Double>(SparseMatrix<Double>.FromDense(NDArray<Double>.FromArray(new Double[] { 0, 1, 1, 0 }, 2, 2)));
        }
        catch (ArgumentException)
        {
            p3 = true;
        }

        Console.WriteLine(p1 + " " + p2 + " " + p3 + " " + (big.ReverseCuthillMcKee().Length == 900));

        // The matrix of Complex numbers: the product, the transposes, the direct solution, the iterations.
        Int32 m = 40;
        Int32[] cr = new Int32[m * 3], cc = new Int32[m * 3];
        Complex[] cv = new Complex[m * 3];
        Int32 ca = 0;
        for (Int32 i = 0; i < m; i++)
        {
            cr[ca] = i; cc[ca] = i; cv[ca] = new Complex(4, 1 + Math.Sin(i)); ca++;
            if (i > 0) { cr[ca] = i; cc[ca] = i - 1; cv[ca] = new Complex(-1, 0.5); ca++; }
            if (i < m - 1) { cr[ca] = i; cc[ca] = i + 1; cv[ca] = new Complex(-1, -0.25); ca++; }
        }

        Int32[] r2 = new Int32[ca], c2i = new Int32[ca];
        Complex[] v2 = new Complex[ca];
        for (Int32 k = 0; k < ca; k++)
        {
            r2[k] = cr[k];
            c2i[k] = cc[k];
            v2[k] = cv[k];
        }

        ComplexSparseMatrix s = ComplexSparseMatrix.FromTriplets(m, m, r2, c2i, v2);
        NDArray<Complex> dense = s.ToDense();
        NDArray<Complex> rhs = new NDArray<Complex>(m);
        for (Int32 i = 0; i < m; i++)
            rhs[i] = new Complex(Math.Cos(i), Math.Sin(i * 2) + 1);

        Boolean z1 = s.Count == ca && s[0, 0] == new Complex(4, 1) && s[1, 0] == new Complex(-1, 0.5) && s[0, 5] == Complex.Zero && ComplexSparseMatrix.FromDense(dense).Count == ca;

        NDArray<Complex> product = s.MatVec(rhs), productDense = Linalg.MatMul(dense, rhs.Reshape(m, 1)).Reshape(m);
        Double worst = 0;
        for (Int32 i = 0; i < m; i++)
            worst = Math.Max(worst, (product[i] - productDense[i]).Magnitude);

        ComplexSparseMatrix adjoint = s.ConjugateTranspose();
        Boolean z2 = worst < 1e-13 && adjoint[0, 1] == Complex.Conjugate(s[1, 0]) && s.Transpose()[0, 1] == s[1, 0] && s.Rows == m;

        NDArray<Complex> x = s.Solve(rhs);
        NDArray<Complex> back = s.MatVec(x);
        Double error = 0;
        for (Int32 i = 0; i < m; i++)
            error = Math.Max(error, (back[i] - rhs[i]).Magnitude);

        NDArray<Complex> iterative;
        SolveResult<Double> run = s.SolveIterative(rhs, 1e-12, 500, out iterative);
        Double error2 = 0;
        for (Int32 i = 0; i < m; i++)
            error2 = Math.Max(error2, (iterative[i] - x[i]).Magnitude);

        Console.WriteLine(z1 + " " + z2 + " " + (error < 1e-12 && run.Converged && error2 < 1e-9));
    }
}
