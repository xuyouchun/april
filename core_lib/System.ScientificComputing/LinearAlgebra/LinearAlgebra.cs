/*
 *  System.ScientificComputing.dll
 *
 *  LinearAlgebra: the product of matrices and vectors, and the LU decomposition (with the partial pivoting) with what is made of it: the solution
 *  of a system of equations, the determinant, the inverse. The product of two big matrices runs in the threads of the pool, a block of rows for each.
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;
using System.Threading.Tasks;

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The dot product of two vectors that have the same length.
    public static T Dot<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T>
    {
        if (a.Rank != 1 || b.Rank != 1 || a.Length != b.Length)
            throw new ArgumentException("the dot product needs two vectors of the same length");

        // The items that are not one after the other are copied.
        NDArray<T> x = a.IsContiguous? a : a.Copy();
        NDArray<T> y = b.IsContiguous? b : b.Copy();

        return Kernels.Dot(x.Data, x.Offset, y.Data, y.Offset, x.Length);
    }

    // The product of two matrices (m x p and p x n give m x n), of a matrix and a vector (a vector of m items), or of a vector and a matrix (a vector of n items).
    public static NDArray<T> MatMul<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T>
    {
        if (a.Rank == 2 && b.Rank == 2)
            return __Multiply(a, b);

        if (a.Rank == 2 && b.Rank == 1)
            return __Multiply(a, b.Reshape(b.Length, 1)).Reshape(a.Dimension(0));

        if (a.Rank == 1 && b.Rank == 2)
            return __Multiply(a.Reshape(1, a.Length), b).Reshape(b.Dimension(1));

        throw new ArgumentException("the product needs matrices (2 dimensions), or a matrix and a vector");
    }

    private static NDArray<T> __Multiply<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T>
    {
        Int32 m = a.Dimension(0), p = a.Dimension(1), n = b.Dimension(1);

        if (b.Dimension(0) != p)
            throw new ArgumentException("the shapes " + ShapeHelper.Text(a.Shape) + " and " + ShapeHelper.Text(b.Shape) + " cannot be multiplied");

        NDArray<T> x = a.IsContiguous? a : a.Copy();
        NDArray<T> y = b.IsContiguous? b : b.Copy();
        NDArray<T> result = new NDArray<T>(m, n);

        if (m == 0 || n == 0 || p == 0)
            return result;

        T[] cd = result.Data, ad = x.Data, bd = y.Data;
        Int32 ao = x.Offset, bo = y.Offset;

        // The library of C (BLAS) does the product of Double and Single, when it is there and the matrices are not small.
        if (Blas.TryGemm(cd, 0, ad, ao, bd, bo, m, n, p))
            return result;

        // Many operations and many rows: the rows are shared by the threads (each one makes its own rows of the result).
        Int64 work = (Int64)m * n * p;
        Int32 parts = work >= 262144 && m >= 2? Math.Min(m, Environment.ProcessorCount) : 1;

        if (parts <= 1)
        {
            Kernels.GemmRows(cd, 0, n, ad, ao, p, bd, bo, n, 0, m, p, n);
            return result;
        }

        GemmJob<T> job = new GemmJob<T>(cd, ad, ao, bd, bo, m, p, n, (m + parts - 1) / parts);
        Parallel.For(0, parts, job.Run);

        return result;
    }

    // The product of two vectors that makes a matrix: result[i, j] = a[i] * b[j].
    public static NDArray<T> Outer<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T>
    {
        if (a.Rank != 1 || b.Rank != 1)
            throw new ArgumentException("the outer product needs two vectors");

        return a.Reshape(a.Length, 1) * b.Reshape(1, b.Length);
    }

    // The sum of the items of the diagonal of a square matrix.
    public static T Trace<T>(NDArray<T> a) where T : INumberBase<T>
    {
        if (a.Rank != 2 || a.Dimension(0) != a.Dimension(1))
            throw new ArgumentException("the trace needs a square matrix");

        T total = T.Zero;
        for (Int32 k = 0; k < a.Dimension(0); k++)
            total = total + a[k, k];

        return total;
    }

    public static NDArray<T> Solve<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T>
    {
        // A square matrix of Double and one or more right sides: LAPACK (dgesv) does it, when it is there; a matrix that is singular, and the shapes that are
        // not right, are for the LU (that tells what is wrong).
        if (typeof(T) == typeof(Double) && a.Rank == 2 && (b.Rank == 1 || b.Rank == 2) && a.Dimension(0) == a.Dimension(1) && b.Dimension(0) == a.Dimension(0))
        {
            Int32 n = a.Dimension(0), nrhs = b.Rank == 1? 1 : b.Dimension(1);
            T[] ad = a.ToArray(), bd = b.ToArray();

            if (Blas.TrySolve(ad, bd, n, nrhs))
                return NDArray<T>.FromArray(bd, b.Shape);
        }

        return new LU<T>(a).Solve(b);
    }

    public static T Determinant<T>(NDArray<T> a) where T : INumberBase<T> => new LU<T>(a).Determinant;

    public static NDArray<T> Inverse<T>(NDArray<T> a) where T : INumberBase<T> => new LU<T>(a).Inverse();
}

////////// ////////// ////////// ////////// //////////

// The part of the rows of the product of two matrices that a thread makes.
internal sealed class GemmJob<T> where T : INumberBase<T>
{
    public GemmJob(T[] c, T[] a, Int32 ao, T[] b, Int32 bo, Int32 m, Int32 p, Int32 n, Int32 rowsPerPart)
    {
        __c = c;
        __a = a;
        __ao = ao;
        __b = b;
        __bo = bo;
        __m = m;
        __p = p;
        __n = n;
        __rowsPerPart = rowsPerPart;
    }

    public Void Run(Int32 part)
    {
        Int32 first = part * __rowsPerPart;
        Int32 last = Math.Min(__m, first + __rowsPerPart);

        if (first < last)
            Kernels.GemmRows(__c, 0, __n, __a, __ao, __p, __b, __bo, __n, first, last, __p, __n);
    }

    private T[] __c;
    private T[] __a;
    private Int32 __ao;
    private T[] __b;
    private Int32 __bo;
    private Int32 __m;
    private Int32 __p;
    private Int32 __n;
    private Int32 __rowsPerPart;
}

////////// ////////// ////////// ////////// //////////

// The decomposition of a square matrix A into P A = L U: L is lower triangular with 1 on its diagonal, U is upper triangular, P is a permutation of the
// rows (the one that puts the item of the largest absolute value of the column on the diagonal, which keeps the errors small).
public sealed class LU<T> where T : INumberBase<T>
{
    public LU(NDArray<T> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) != matrix.Dimension(1))
            throw new ArgumentException("the LU decomposition needs a square matrix");

        __size = matrix.Dimension(0);
        __lu = matrix.ToArray();
        __perm = new Int32[__size];
        __sign = 1;

        Int32 n = __size;
        for (Int32 k = 0; k < n; k++)
            __perm[k] = k;

        for (Int32 k = 0; k < n; k++)
        {
            // The row of the largest item of the column, from the diagonal down.
            Int32 pivot = k;
            Double best = Kernels.Modulus(__lu[k * n + k]);

            for (Int32 i = k + 1; i < n; i++)
            {
                Double value = Kernels.Modulus(__lu[i * n + k]);
                if (value > best)
                {
                    best = value;
                    pivot = i;
                }
            }

            if (best == 0)
            {
                __singular = true;
                continue;
            }

            if (pivot != k)
            {
                for (Int32 j = 0; j < n; j++)
                {
                    T swap = __lu[k * n + j];
                    __lu[k * n + j] = __lu[pivot * n + j];
                    __lu[pivot * n + j] = swap;
                }

                Int32 row = __perm[k];
                __perm[k] = __perm[pivot];
                __perm[pivot] = row;
                __sign = -__sign;
            }

            T diagonal = __lu[k * n + k];
            for (Int32 i = k + 1; i < n; i++)
            {
                T factor = __lu[i * n + k] / diagonal;
                __lu[i * n + k] = factor;

                // The row i loses factor times the row k, from the column k + 1 on.
                Kernels.Axpy(__lu, i * n + k + 1, __lu, k * n + k + 1, -factor, n - k - 1);
            }
        }
    }

    public Int32 Size => __size;

    // Whether a pivot is 0: the matrix has no inverse.
    public Boolean IsSingular => __singular;

    public T Determinant
    {
        get
        {
            if (__singular)
                return T.Zero;

            T result = T.One;
            if (__sign < 0)
                result = -result;

            for (Int32 k = 0; k < __size; k++)
                result = result * __lu[k * __size + k];

            return result;
        }
    }

    // The L and U in one matrix (L under the diagonal, without its 1, and U from the diagonal up).
    public NDArray<T> Factors
    {
        get
        {
            T[] copy = new T[__lu.Length];
            for (Int32 k = 0; k < copy.Length; k++)
                copy[k] = __lu[k];

            return NDArray<T>.FromArray(copy, __size, __size);
        }
    }

    // The rows of the matrix in the order of the decomposition: row k of P A is the row Permutation[k] of A.
    public Int32[] Permutation => ShapeHelper.Copy(__perm);

    // The x that makes A x = b: b is a vector of the size, or a matrix that has the vectors as columns.
    public NDArray<T> Solve(NDArray<T> b)
    {
        if (__singular)
            throw new InvalidOperationException("the matrix is singular");

        if (b.Rank == 1)
        {
            if (b.Length != __size)
                throw new ArgumentException("the vector has not the size of the matrix");

            return NDArray<T>.FromArray(__SolveVector(b.ToArray()), __size);
        }

        if (b.Rank != 2 || b.Dimension(0) != __size)
            throw new ArgumentException("the right side has not the size of the matrix");

        Int32 columns = b.Dimension(1);
        NDArray<T> result = new NDArray<T>(__size, columns);

        for (Int32 j = 0; j < columns; j++)
        {
            T[] x = __SolveVector(b.Column(j).ToArray());

            for (Int32 i = 0; i < __size; i++)
                result[i, j] = x[i];
        }

        return result;
    }

    public NDArray<T> Inverse() => Solve(NDArray<T>.Identity(__size));

    private T[] __SolveVector(T[] b)
    {
        Int32 n = __size;
        T[] x = new T[n];

        for (Int32 i = 0; i < n; i++)
            x[i] = b[__perm[i]];

        // L y = P b (the 1 of the diagonal of L is not stored).
        for (Int32 i = 1; i < n; i++)
            x[i] = x[i] - Kernels.Dot(__lu, i * n, x, 0, i);

        // U x = y
        for (Int32 i = n - 1; i >= 0; i--)
            x[i] = (x[i] - Kernels.Dot(__lu, i * n + i + 1, x, i + 1, n - i - 1)) / __lu[i * n + i];

        return x;
    }

    private Int32 __size;
    private T[] __lu;
    private Int32[] __perm;
    private Int32 __sign;
    private Boolean __singular;
}
