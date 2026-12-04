/*
 *  System.ScientificComputing.dll
 *
 *  Sci (the part for sparse matrices): a value of the language `sci` can be a SparseMatrix<Double> too (sparse(A), speye(n), sparse(i, j, v, rows, columns)). The operators that
 *  make sense for it are here: S * x (the product with a vector or a number), S + T, S - T, -S, S', S[i, j], and S \ b (a system, by the decomposition LU of the sparse matrix).
 *  The functions that make or use one are in SciNumerics (below).
 */

import System;

using System;
using System.ScientificComputing.Sparse;

public static partial class Sci
{
    ////////// The operators of a sparse matrix

    public static NDArray<Double> Times(SparseMatrix<Double> s, NDArray<Double> x) => s.MatVec(x);

    public static SparseMatrix<Double> Times(SparseMatrix<Double> s, Double factor) => s.Scale(factor);

    public static SparseMatrix<Double> Times(Double factor, SparseMatrix<Double> s) => s.Scale(factor);

    public static SparseMatrix<Double> Divide(SparseMatrix<Double> s, Double divisor) => s.Scale(1.0 / divisor);

    public static SparseMatrix<Double> Add(SparseMatrix<Double> a, SparseMatrix<Double> b) => a + b;

    public static SparseMatrix<Double> Sub(SparseMatrix<Double> a, SparseMatrix<Double> b) => a - b;

    public static SparseMatrix<Double> Neg(SparseMatrix<Double> s) => s.Scale(-1.0);

    public static SparseMatrix<Double> T(SparseMatrix<Double> s) => s.Transpose();

    public static SparseMatrix<Double> Tp(SparseMatrix<Double> s) => s.Transpose();

    // S \ b: the solution of S x = b.
    public static NDArray<Double> LDiv(SparseMatrix<Double> s, NDArray<Double> b) => Solve(s, b);

    public static NDArray<Double> Solve(SparseMatrix<Double> s, NDArray<Double> b)
    {
        SparseLU<Double> lu = new SparseLU<Double>(s);
        if (lu.IsSingular)
            throw new ArgumentException("the matrix is singular");

        return lu.Solve(b);
    }

    // S[i, j] is an item (a number); the matrix has no other index.
    public static Double Index(SparseMatrix<Double> s, Double i, Double j) => s[__Int(i), __Int(j)];

    public static Double Dim(SparseMatrix<Double> s, Double k, Double count) => k == 0.0? s.Rows : s.Columns;

    public static Double Rows(SparseMatrix<Double> s) => s.Rows;

    public static Double Cols(SparseMatrix<Double> s) => s.Columns;

    public static NDArray<Double> Diag(SparseMatrix<Double> s) => s.Diagonal();

    public static Void Print(SparseMatrix<Double> s) => Console.WriteLine(s.ToDense());
}

////////// ////////// ////////// ////////// //////////

public static partial class SciNumerics
{
    // The sparse matrix of a matrix (only the items that are not 0 are kept); or of the triplets: sparse(i, j, v, rows, columns) puts v[k] at the place (i[k], j[k]) (the
    // values of the same place are added).
    public static SparseMatrix<Double> Sparse(NDArray<Double> a) => SparseMatrix<Double>.FromDense(a);

    public static SparseMatrix<Double> Sparse(NDArray<Double> i, NDArray<Double> j, NDArray<Double> v, Double rows, Double columns)
    {
        Double[] x = i.ToArray();
        Double[] y = j.ToArray();
        Int32[] r = new Int32[x.Length];
        Int32[] c = new Int32[y.Length];

        for (Int32 k = 0; k < r.Length; k++)
            r[k] = Sci.__Int(x[k]);

        for (Int32 k = 0; k < c.Length; k++)
            c[k] = Sci.__Int(y[k]);

        return SparseMatrix<Double>.FromTriplets(Sci.__Int(rows), Sci.__Int(columns), r, c, v.ToArray());
    }

    // The identity matrix of the size n.
    public static SparseMatrix<Double> SpEye(Double n) => SparseMatrix<Double>.Identity(Sci.__Int(n));

    // The dense matrix of a sparse one, and the number of the items that are kept.
    public static NDArray<Double> Full(SparseMatrix<Double> s) => s.ToDense();

    public static Double Nnz(SparseMatrix<Double> s) => s.Count;

    // The solution of S x = b by the method of the conjugate gradient (S is symmetric and positive), and by BiCGSTAB (any S): they are iterative, so they have the count of
    // the iterations: [x, n] = cg(S, b);.
    public static NDArray<Double> Cg(SparseMatrix<Double> s, NDArray<Double> b) => s.ConjugateGradient(b).X;

    public static (NDArray<Double> X, Double Iterations) Cg2(SparseMatrix<Double> s, NDArray<Double> b)
    {
        SolveResult<Double> r = s.ConjugateGradient(b);
        return (r.X, r.Iterations);
    }

    public static NDArray<Double> BiCgStab(SparseMatrix<Double> s, NDArray<Double> b) => s.BiCgStab(b).X;

    public static (NDArray<Double> X, Double Iterations) BiCgStab2(SparseMatrix<Double> s, NDArray<Double> b)
    {
        SolveResult<Double> r = s.BiCgStab(b);
        return (r.X, r.Iterations);
    }
}
