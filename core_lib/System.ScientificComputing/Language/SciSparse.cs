/*
 *  System.ScientificComputing.dll
 *
 *  Sci (the part for sparse matrices): a value of the language `sci` can be a SparseMatrix<Double> too (sparse(A), speye(n), sparse(i, j, v, rows, columns)). The operators that
 *  make sense for it are here: S * x (the product with a vector or a number), S + T, S - T, -S, S', S[i, j], and S \ b (a system, by the decomposition LU of the sparse matrix).
 *  The functions that make or use one are in SciNumerics (below).
 */

import System;

using System;
using System.Numerics;
using System.ScientificComputing.Sparse;

public static partial class Sci
{
    ////////// The operators of a sparse matrix

    public static NDArray<Double> Times(SparseMatrix<Double> s, NDArray<Double> x) => s.MatVec(x);

    public static SparseMatrix<Double> Times(SparseMatrix<Double> s, Double factor) => s.Scale(factor);

    public static SparseMatrix<Double> Times(Double factor, SparseMatrix<Double> s) => s.Scale(factor);

    // The product of two sparse matrices (a sparse matrix: the rows of the second are added).
    public static SparseMatrix<Double> Times(SparseMatrix<Double> a, SparseMatrix<Double> b) => a * b;

    public static ComplexSparseMatrix Times(ComplexSparseMatrix a, ComplexSparseMatrix b) => a * b;

    public static ComplexSparseMatrix Times(SparseMatrix<Double> a, ComplexSparseMatrix b) => __Complex(a) * b;

    public static ComplexSparseMatrix Times(ComplexSparseMatrix a, SparseMatrix<Double> b) => a * __Complex(b);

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

    // S[i, :] and S[:, j] are a row and a column, as vectors (like the ones of a dense matrix); S[:, :] is the matrix.
    public static NDArray<Double> Index(SparseMatrix<Double> s, Double i, SciAll j)
    {
        Int32 row = __At(i, s.Rows);
        NDArray<Double> result = new NDArray<Double>(s.Columns);

        for (Int32 p = s.RowStart[row]; p < s.RowStart[row + 1]; p++)
            result[s.ColumnIndex[p]] = s.Values[p];

        return result;
    }

    public static NDArray<Double> Index(SparseMatrix<Double> s, SciAll i, Double j)
    {
        Int32 column = __At(j, s.Columns);
        NDArray<Double> result = new NDArray<Double>(s.Rows);

        for (Int32 r = 0; r < s.Rows; r++)
            result[r] = s[r, column];

        return result;
    }

    public static SparseMatrix<Double> Index(SparseMatrix<Double> s, SciAll i, SciAll j) => s;

    // S[rows, :], S[:, columns], S[rows, columns] (the lists or the masks of the places) are the parts of the matrix, as sparse matrices.
    public static SparseMatrix<Double> Index(SparseMatrix<Double> s, NDArray<Double> i, SciAll j) => __Part(s, __List(i, s.Rows), __Every(s.Columns));

    public static SparseMatrix<Double> Index(SparseMatrix<Double> s, SciAll i, NDArray<Double> j) => __Part(s, __Every(s.Rows), __List(j, s.Columns));

    public static SparseMatrix<Double> Index(SparseMatrix<Double> s, NDArray<Double> i, NDArray<Double> j) => __Part(s, __List(i, s.Rows), __List(j, s.Columns));

    // The part of the rows and the columns that are told (they can repeat): the items that are stored stay stored.
    private static SparseMatrix<Double> __Part(SparseMatrix<Double> s, Int32[] rows, Int32[] columns)
    {
        Int32[] ri, ci, src;
        __PartItems(s.RowStart, s.ColumnIndex, s.Columns, rows, columns, out ri, out ci, out src);

        Double[] vi = new Double[src.Length];
        for (Int32 k = 0; k < vi.Length; k++)
            vi[k] = s.Values[src[k]];

        return SparseMatrix<Double>.FromTriplets(rows.Length, columns.Length, ri, ci, vi);
    }

    // The triplets of the part of a matrix (the rows start at rowStart ...): the row and the column of each, and the place of its value in the list of the values. The real
    // and the complex matrices have the same work.
    private static Void __PartItems(Int32[] rowStart, Int32[] columnIndex, Int32 columnCount, Int32[] rows, Int32[] columns,
                                    out Int32[] ri, out Int32[] ci, out Int32[] src)
    {
        // The new places of each old column.
        Int32[] first = new Int32[columnCount];
        Int32[] next = new Int32[columns.Length];

        for (Int32 c = 0; c < first.Length; c++)
            first[c] = -1;

        for (Int32 c = columns.Length - 1; c >= 0; c--)
        {
            next[c] = first[columns[c]];
            first[columns[c]] = c;
        }

        Int32 count = 0;
        for (Int32 r = 0; r < rows.Length; r++)
        {
            for (Int32 p = rowStart[rows[r]]; p < rowStart[rows[r] + 1]; p++)
            {
                for (Int32 c = first[columnIndex[p]]; c >= 0; c = next[c])
                    count++;
            }
        }

        ri = new Int32[count];
        ci = new Int32[count];
        src = new Int32[count];
        Int32 at = 0;

        for (Int32 r = 0; r < rows.Length; r++)
        {
            for (Int32 p = rowStart[rows[r]]; p < rowStart[rows[r] + 1]; p++)
            {
                for (Int32 c = first[columnIndex[p]]; c >= 0; c = next[c])
                {
                    ri[at] = r;
                    ci[at] = c;
                    src[at] = p;
                    at++;
                }
            }
        }
    }

    public static Double Dim(SparseMatrix<Double> s, Double k, Double count) => k == 0.0? s.Rows : s.Columns;

    // S[i, j] = x; the matrix is changed (it costs O(the number of its values)).
    public static Void SetIndex(SparseMatrix<Double> s, Double i, Double j, Double value) => s.Set(__Int(i), __Int(j), value);

    public static Double Rows(SparseMatrix<Double> s) => s.Rows;

    public static Double Cols(SparseMatrix<Double> s) => s.Columns;

    public static NDArray<Double> Diag(SparseMatrix<Double> s) => s.Diagonal();

    public static Void Print(SparseMatrix<Double> s) => Console.WriteLine(s.ToDense());
}

////////// ////////// ////////// ////////// //////////

// The sparse matrices of complex numbers (ComplexSparseMatrix) are values of the language too: the same operators and indexes as the real ones.
public static partial class Sci
{
    public static NDArray<Complex> Times(ComplexSparseMatrix s, NDArray<Complex> x) => s.MatVec(x);

    public static NDArray<Complex> Times(ComplexSparseMatrix s, NDArray<Double> x) => s.MatVec(__Complexes(x));

    public static NDArray<Complex> Times(SparseMatrix<Double> s, NDArray<Complex> x) => __Complex(s).MatVec(x);

    public static ComplexSparseMatrix Times(ComplexSparseMatrix s, Complex factor) => s.Scale(factor);

    public static ComplexSparseMatrix Times(Complex factor, ComplexSparseMatrix s) => s.Scale(factor);

    public static ComplexSparseMatrix Times(ComplexSparseMatrix s, Double factor) => s.Scale(new Complex(factor, 0.0));

    public static ComplexSparseMatrix Times(Double factor, ComplexSparseMatrix s) => s.Scale(new Complex(factor, 0.0));

    public static ComplexSparseMatrix Times(SparseMatrix<Double> s, Complex factor) => __Complex(s).Scale(factor);

    public static ComplexSparseMatrix Times(Complex factor, SparseMatrix<Double> s) => __Complex(s).Scale(factor);

    public static ComplexSparseMatrix Divide(ComplexSparseMatrix s, Complex divisor) => s.Scale(Complex.One / divisor);

    public static ComplexSparseMatrix Divide(ComplexSparseMatrix s, Double divisor) => s.Scale(new Complex(1.0 / divisor, 0.0));

    public static ComplexSparseMatrix Add(ComplexSparseMatrix a, ComplexSparseMatrix b) => __Sum(a, b, Complex.One);

    public static ComplexSparseMatrix Sub(ComplexSparseMatrix a, ComplexSparseMatrix b) => __Sum(a, b, -Complex.One);

    public static ComplexSparseMatrix Add(ComplexSparseMatrix a, SparseMatrix<Double> b) => __Sum(a, __Complex(b), Complex.One);

    public static ComplexSparseMatrix Sub(ComplexSparseMatrix a, SparseMatrix<Double> b) => __Sum(a, __Complex(b), -Complex.One);

    public static ComplexSparseMatrix Add(SparseMatrix<Double> a, ComplexSparseMatrix b) => __Sum(__Complex(a), b, Complex.One);

    public static ComplexSparseMatrix Sub(SparseMatrix<Double> a, ComplexSparseMatrix b) => __Sum(__Complex(a), b, -Complex.One);

    public static ComplexSparseMatrix Neg(ComplexSparseMatrix s) => s.Scale(-Complex.One);

    // The postfix quote is the conjugate transpose, the one with a dot the transpose.
    public static ComplexSparseMatrix T(ComplexSparseMatrix s) => s.ConjugateTranspose();

    public static ComplexSparseMatrix Tp(ComplexSparseMatrix s) => s.Transpose();

    // S \ b: the system of complex numbers (a real matrix with a complex right side too: the same decomposition takes the two parts).
    public static NDArray<Complex> LDiv(ComplexSparseMatrix s, NDArray<Complex> b) => s.Solve(b);

    public static NDArray<Complex> LDiv(ComplexSparseMatrix s, NDArray<Double> b) => s.Solve(__Complexes(b));

    public static NDArray<Complex> LDiv(SparseMatrix<Double> s, NDArray<Complex> b)
    {
        SparseLU<Double> lu = new SparseLU<Double>(s);
        if (lu.IsSingular)
            throw new ArgumentException("the matrix is singular");

        Complex[] items = b.ToArray();
        Double[] re = new Double[items.Length];
        Double[] im = new Double[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            re[k] = items[k].Real;
            im[k] = items[k].Imaginary;
        }

        Double[] x = lu.Solve(NDArray<Double>.FromArray(re, re.Length)).ToArray();
        Double[] y = lu.Solve(NDArray<Double>.FromArray(im, im.Length)).ToArray();
        Complex[] result = new Complex[x.Length];

        for (Int32 k = 0; k < result.Length; k++)
            result[k] = new Complex(x[k], y[k]);

        return NDArray<Complex>.FromArray(result, result.Length);
    }

    public static Complex Index(ComplexSparseMatrix s, Double i, Double j) => s[__At(i, s.Rows), __At(j, s.Columns)];

    public static NDArray<Complex> Index(ComplexSparseMatrix s, Double i, SciAll j)
    {
        Int32 row = __At(i, s.Rows);
        NDArray<Complex> result = new NDArray<Complex>(s.Columns);

        for (Int32 p = s.RowStart[row]; p < s.RowStart[row + 1]; p++)
            result[s.ColumnIndex[p]] = s.Values[p];

        return result;
    }

    public static NDArray<Complex> Index(ComplexSparseMatrix s, SciAll i, Double j)
    {
        Int32 column = __At(j, s.Columns);
        NDArray<Complex> result = new NDArray<Complex>(s.Rows);

        for (Int32 r = 0; r < s.Rows; r++)
            result[r] = s[r, column];

        return result;
    }

    public static ComplexSparseMatrix Index(ComplexSparseMatrix s, SciAll i, SciAll j) => s;

    public static ComplexSparseMatrix Index(ComplexSparseMatrix s, NDArray<Double> i, SciAll j) => __Part(s, __List(i, s.Rows), __Every(s.Columns));

    public static ComplexSparseMatrix Index(ComplexSparseMatrix s, SciAll i, NDArray<Double> j) => __Part(s, __Every(s.Rows), __List(j, s.Columns));

    public static ComplexSparseMatrix Index(ComplexSparseMatrix s, NDArray<Double> i, NDArray<Double> j) => __Part(s, __List(i, s.Rows), __List(j, s.Columns));

    public static Double Dim(ComplexSparseMatrix s, Double k, Double count) => k == 0.0? s.Rows : s.Columns;

    public static Void SetIndex(ComplexSparseMatrix s, Double i, Double j, Complex value) => s.Set(__At(i, s.Rows), __At(j, s.Columns), value);

    public static Double Rows(ComplexSparseMatrix s) => s.Rows;

    public static Double Cols(ComplexSparseMatrix s) => s.Columns;

    public static NDArray<Complex> Diag(ComplexSparseMatrix s)
    {
        Int32 count = Math.Min(s.Rows, s.Columns);
        NDArray<Complex> result = new NDArray<Complex>(count);

        for (Int32 k = 0; k < count; k++)
            result[k] = s[k, k];

        return result;
    }

    public static Void Print(ComplexSparseMatrix s) => Console.WriteLine(s.ToDense());

    ////////// What the methods of the complex sparse matrices use

    private static ComplexSparseMatrix __Part(ComplexSparseMatrix s, Int32[] rows, Int32[] columns)
    {
        Int32[] ri, ci, src;
        __PartItems(s.RowStart, s.ColumnIndex, s.Columns, rows, columns, out ri, out ci, out src);

        Complex[] vi = new Complex[src.Length];
        for (Int32 k = 0; k < vi.Length; k++)
            vi[k] = s.Values[src[k]];

        return ComplexSparseMatrix.FromTriplets(rows.Length, columns.Length, ri, ci, vi);
    }

    // a + sign * b: the triplets of the two follow one another (the values of the same place are added).
    private static ComplexSparseMatrix __Sum(ComplexSparseMatrix a, ComplexSparseMatrix b, Complex sign)
    {
        if (a.Rows != b.Rows || a.Columns != b.Columns)
            throw new ArgumentException("the matrices have not the same size");

        Int32 total = a.Count + b.Count;
        Int32[] ri = new Int32[total];
        Int32[] ci = new Int32[total];
        Complex[] vi = new Complex[total];
        Int32 at = 0;

        for (Int32 r = 0; r < a.Rows; r++)
        {
            for (Int32 p = a.RowStart[r]; p < a.RowStart[r + 1]; p++)
            {
                ri[at] = r;
                ci[at] = a.ColumnIndex[p];
                vi[at] = a.Values[p];
                at++;
            }

            for (Int32 p = b.RowStart[r]; p < b.RowStart[r + 1]; p++)
            {
                ri[at] = r;
                ci[at] = b.ColumnIndex[p];
                vi[at] = sign * b.Values[p];
                at++;
            }
        }

        return ComplexSparseMatrix.FromTriplets(a.Rows, a.Columns, ri, ci, vi);
    }

    // The complex matrix of a real one.
    internal static ComplexSparseMatrix __Complex(SparseMatrix<Double> s)
    {
        Int32[] ri = new Int32[s.Count];
        Int32[] ci = new Int32[s.Count];
        Complex[] vi = new Complex[s.Count];
        Int32 at = 0;

        for (Int32 r = 0; r < s.Rows; r++)
        {
            for (Int32 p = s.RowStart[r]; p < s.RowStart[r + 1]; p++)
            {
                ri[at] = r;
                ci[at] = s.ColumnIndex[p];
                vi[at] = new Complex(s.Values[p], 0.0);
                at++;
            }
        }

        return ComplexSparseMatrix.FromTriplets(s.Rows, s.Columns, ri, ci, vi);
    }

    private static NDArray<Complex> __Complexes(NDArray<Double> a)
    {
        Double[] x = a.ToArray();
        Complex[] items = new Complex[x.Length];

        for (Int32 k = 0; k < x.Length; k++)
            items[k] = new Complex(x[k], 0.0);

        return NDArray<Complex>.FromArray(items, a.Shape);
    }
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

    // cg of a complex matrix: Hermitian and positive definite.
    public static NDArray<Complex> Cg(ComplexSparseMatrix s, NDArray<Complex> b)
    {
        NDArray<Complex> x;
        s.ConjugateGradient(b, 1e-12, s.Rows * 10 + 100, out x);
        return x;
    }

    public static (NDArray<Complex> X, Double Iterations) Cg2(ComplexSparseMatrix s, NDArray<Complex> b)
    {
        NDArray<Complex> x;
        SolveResult<Double> r = s.ConjugateGradient(b, 1e-12, s.Rows * 10 + 100, out x);
        return (x, r.Iterations);
    }

    // The complex sparse matrices: sparse(C), sparse(i, j, v, rows, columns) of complex values, full, nnz and bicgstab.
    public static ComplexSparseMatrix Sparse(NDArray<Complex> a) => ComplexSparseMatrix.FromDense(a);

    public static ComplexSparseMatrix Sparse(NDArray<Double> i, NDArray<Double> j, NDArray<Complex> v, Double rows, Double columns)
    {
        Double[] x = i.ToArray();
        Double[] y = j.ToArray();
        Int32[] r = new Int32[x.Length];
        Int32[] c = new Int32[y.Length];

        for (Int32 k = 0; k < r.Length; k++)
            r[k] = Sci.__Int(x[k]);

        for (Int32 k = 0; k < c.Length; k++)
            c[k] = Sci.__Int(y[k]);

        return ComplexSparseMatrix.FromTriplets(Sci.__Int(rows), Sci.__Int(columns), r, c, v.ToArray());
    }

    public static NDArray<Complex> Full(ComplexSparseMatrix s) => s.ToDense();

    public static Double Nnz(ComplexSparseMatrix s) => s.Count;

    // (A field of the tuple that a call gives is not read here: the compiler cannot import such a field of a generic type from a library.)
    public static NDArray<Complex> BiCgStab(ComplexSparseMatrix s, NDArray<Complex> b)
    {
        NDArray<Complex> x;
        s.SolveIterative(b, 1e-12, s.Rows * 10 + 100, out x);
        return x;
    }

    public static (NDArray<Complex> X, Double Iterations) BiCgStab2(ComplexSparseMatrix s, NDArray<Complex> b)
    {
        NDArray<Complex> x;
        SolveResult<Double> r = s.SolveIterative(b, 1e-12, s.Rows * 10 + 100, out x);
        return (x, r.Iterations);
    }

    public static NDArray<Double> BiCgStab(SparseMatrix<Double> s, NDArray<Double> b) => s.BiCgStab(b).X;

    public static (NDArray<Double> X, Double Iterations) BiCgStab2(SparseMatrix<Double> s, NDArray<Double> b)
    {
        SolveResult<Double> r = s.BiCgStab(b);
        return (r.X, r.Iterations);
    }
}
