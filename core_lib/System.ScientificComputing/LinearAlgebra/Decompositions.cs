/*
 *  System.ScientificComputing.dll
 *
 *  The decompositions of matrices of floating point numbers (Single, Double): QR (the Householder reflections), Cholesky, the eigenvalues and the eigenvectors of
 *  a symmetric matrix (the rotations of Jacobi), the singular values (the one sided Jacobi of Hestenes), and what is made of them: least squares, the rank, the
 *  condition, the pseudo inverse. The matrices are kept as their columns are rows where the loops go along a column, so that the items that a loop reads are
 *  one after the other (the kernels of Kernels.cs run on them).
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

// A = Q R: Q has orthogonal columns (m x n), R is upper triangular (n x n); the matrix has at least as many rows as columns.
public sealed class QR<T> where T : IFloatingPointIeee754<T>
{
    public QR(NDArray<T> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) < matrix.Dimension(1))
            throw new ArgumentException("the QR decomposition needs a matrix that has at least as many rows as columns");

        __m = matrix.Dimension(0);
        __n = matrix.Dimension(1);
        __at = new T[__n * __m];
        __rdiag = new T[__n];

        // The row j of the work is the column j of the matrix.
        for (Int32 i = 0; i < __m; i++)
            for (Int32 j = 0; j < __n; j++)
                __at[j * __m + i] = matrix[i, j];

        for (Int32 k = 0; k < __n; k++)
        {
            Int32 col = k * __m;
            T norm = T.Sqrt(Kernels.Dot(__at, col + k, __at, col + k, __m - k));

            if (norm != T.Zero)
            {
                if (__at[col + k] < T.Zero)
                    norm = -norm;

                // The vector of the reflection is the column from the diagonal down, divided by the norm, with 1 added to its first item.
                Kernels.Scale(__at, col + k, T.One / norm, __m - k);
                __at[col + k] = __at[col + k] + T.One;

                for (Int32 j = k + 1; j < __n; j++)
                {
                    T s = -Kernels.Dot(__at, col + k, __at, j * __m + k, __m - k) / __at[col + k];
                    Kernels.Axpy(__at, j * __m + k, __at, col + k, s, __m - k);
                }
            }

            __rdiag[k] = -norm;
        }
    }

    // Whether the diagonal of R has no 0: the columns of the matrix are independent.
    public Boolean IsFullRank
    {
        get
        {
            for (Int32 k = 0; k < __n; k++)
            {
                if (__rdiag[k] == T.Zero)
                    return false;
            }

            return true;
        }
    }

    // The upper triangular matrix (n x n).
    public NDArray<T> R
    {
        get
        {
            NDArray<T> result = new NDArray<T>(__n, __n);

            for (Int32 i = 0; i < __n; i++)
            {
                result[i, i] = __rdiag[i];

                for (Int32 j = i + 1; j < __n; j++)
                    result[i, j] = __at[j * __m + i];
            }

            return result;
        }
    }

    // The matrix that has the orthogonal columns (m x n): the reflections are applied to the first columns of the identity.
    public NDArray<T> Q
    {
        get
        {
            T[] q = new T[__m * __n];

            for (Int32 k = __n - 1; k >= 0; k--)
            {
                q[k * __n + k] = T.One;

                for (Int32 j = k; j < __n; j++)
                {
                    T pivot = __at[k * __m + k];
                    if (pivot == T.Zero)
                        continue;

                    T s = T.Zero;
                    for (Int32 i = k; i < __m; i++)
                        s = s + __at[k * __m + i] * q[i * __n + j];

                    s = -s / pivot;
                    for (Int32 i = k; i < __m; i++)
                        q[i * __n + j] = q[i * __n + j] + s * __at[k * __m + i];
                }
            }

            return NDArray<T>.FromArray(q, __m, __n);
        }
    }

    // The x that makes the sum of the squares of A x - b the smallest (the solution of the equations when there is one): b is a vector of m items, or a matrix that
    // has the vectors as columns.
    public NDArray<T> Solve(NDArray<T> b)
    {
        if (!IsFullRank)
            throw new InvalidOperationException("the matrix has not a full rank: use the SVD");

        Boolean vector = b.Rank == 1;
        if ((vector && b.Length != __m) || (!vector && (b.Rank != 2 || b.Dimension(0) != __m)))
            throw new ArgumentException("the right side has not the rows of the matrix");

        Int32 columns = vector? 1 : b.Dimension(1);
        T[] x = new T[__m * columns];

        for (Int32 i = 0; i < __m; i++)
            for (Int32 c = 0; c < columns; c++)
                x[i * columns + c] = vector? b[i] : b[i, c];

        // Q^T b: the reflections.
        for (Int32 k = 0; k < __n; k++)
        {
            for (Int32 c = 0; c < columns; c++)
            {
                T s = T.Zero;
                for (Int32 i = k; i < __m; i++)
                    s = s + __at[k * __m + i] * x[i * columns + c];

                s = -s / __at[k * __m + k];
                for (Int32 i = k; i < __m; i++)
                    x[i * columns + c] = x[i * columns + c] + s * __at[k * __m + i];
            }
        }

        // R x = Q^T b, from the last row.
        for (Int32 k = __n - 1; k >= 0; k--)
        {
            for (Int32 c = 0; c < columns; c++)
            {
                x[k * columns + c] = x[k * columns + c] / __rdiag[k];

                for (Int32 i = 0; i < k; i++)
                    x[i * columns + c] = x[i * columns + c] - x[k * columns + c] * __at[k * __m + i];
            }
        }

        T[] result = new T[__n * columns];
        for (Int32 i = 0; i < __n * columns; i++)
            result[i] = x[i];

        return vector? NDArray<T>.FromArray(result, __n) : NDArray<T>.FromArray(result, __n, columns);
    }

    private Int32 __m;
    private Int32 __n;
    private T[] __at;
    private T[] __rdiag;
}

////////// ////////// ////////// ////////// //////////

// A = L L^T for a symmetric matrix whose eigenvalues are all positive: L is lower triangular. Only the lower triangle of the matrix is read.
public sealed class Cholesky<T> where T : IFloatingPointIeee754<T>
{
    public Cholesky(NDArray<T> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) != matrix.Dimension(1))
            throw new ArgumentException("the Cholesky decomposition needs a square matrix");

        __n = matrix.Dimension(0);
        __l = new T[__n * __n];
        __positive = true;

        for (Int32 j = 0; j < __n && __positive; j++)
        {
            T d = matrix[j, j] - Kernels.Dot(__l, j * __n, __l, j * __n, j);

            if (!(d > T.Zero))
            {
                __positive = false;
                break;
            }

            T diagonal = T.Sqrt(d);
            __l[j * __n + j] = diagonal;

            for (Int32 i = j + 1; i < __n; i++)
                __l[i * __n + j] = (matrix[i, j] - Kernels.Dot(__l, i * __n, __l, j * __n, j)) / diagonal;
        }
    }

    // Whether the matrix is symmetric and positive definite (the decomposition exists).
    public Boolean IsPositiveDefinite => __positive;

    public NDArray<T> L
    {
        get
        {
            __Require();

            T[] copy = new T[__l.Length];
            for (Int32 k = 0; k < copy.Length; k++)
                copy[k] = __l[k];

            return NDArray<T>.FromArray(copy, __n, __n);
        }
    }

    public T Determinant
    {
        get
        {
            __Require();

            T result = T.One;
            for (Int32 k = 0; k < __n; k++)
                result = result * __l[k * __n + k] * __l[k * __n + k];

            return result;
        }
    }

    // The x that makes A x = b (b is a vector, or a matrix that has the vectors as columns).
    public NDArray<T> Solve(NDArray<T> b)
    {
        __Require();

        if (b.Rank == 1)
        {
            if (b.Length != __n)
                throw new ArgumentException("the vector has not the size of the matrix");

            return NDArray<T>.FromArray(__SolveVector(b.ToArray()), __n);
        }

        if (b.Rank != 2 || b.Dimension(0) != __n)
            throw new ArgumentException("the right side has not the size of the matrix");

        NDArray<T> result = new NDArray<T>(__n, b.Dimension(1));
        for (Int32 j = 0; j < b.Dimension(1); j++)
        {
            T[] x = __SolveVector(b.Column(j).ToArray());
            for (Int32 i = 0; i < __n; i++)
                result[i, j] = x[i];
        }

        return result;
    }

    public NDArray<T> Inverse() => Solve(NDArray<T>.Identity(__n));

    private Void __Require()
    {
        if (!__positive)
            throw new InvalidOperationException("the matrix is not positive definite");
    }

    private T[] __SolveVector(T[] b)
    {
        T[] x = new T[__n];

        // L y = b
        for (Int32 i = 0; i < __n; i++)
            x[i] = (b[i] - Kernels.Dot(__l, i * __n, x, 0, i)) / __l[i * __n + i];

        // L^T x = y: the column i of L, from the diagonal down.
        for (Int32 i = __n - 1; i >= 0; i--)
        {
            T s = x[i];
            for (Int32 k = i + 1; k < __n; k++)
                s = s - __l[k * __n + i] * x[k];

            x[i] = s / __l[i * __n + i];
        }

        return x;
    }

    private Int32 __n;
    private T[] __l;
    private Boolean __positive;
}

////////// ////////// ////////// ////////// //////////

// The eigenvalues and the eigenvectors of a symmetric matrix A V = V diag(values): the values are in ascending order, the eigenvectors are the columns of V (they
// are orthogonal). The method of Jacobi: the rotations that make 0 the items out of the diagonal, one after the other; it gives small values with a small error.
public sealed class SymmetricEigen<T> where T : IFloatingPointIeee754<T>
{
    public SymmetricEigen(NDArray<T> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) != matrix.Dimension(1))
            throw new ArgumentException("the eigenvalues of a symmetric matrix need a square matrix");

        Int32 n = matrix.Dimension(0);
        T[] a = new T[n * n];
        T[] vt = new T[n * n];

        // The matrix is made symmetric from its lower triangle.
        for (Int32 i = 0; i < n; i++)
        {
            vt[i * n + i] = T.One;

            for (Int32 j = 0; j <= i; j++)
            {
                a[i * n + j] = matrix[i, j];
                a[j * n + i] = matrix[i, j];
            }
        }

        T eps = Kernels.Epsilon<T>();
        T total = T.Zero;
        for (Int32 k = 0; k < n * n; k++)
            total = total + a[k] * a[k];

        T two = T.One + T.One;

        // A large matrix: the reduction to a tridiagonal matrix (Householder) and the iterations QL are faster than the rotations of Jacobi (O(n^3) once, not for each sweep).
        Int32 sweeps = 80;
        if (n >= __TridiagonalFrom)
        {
            __TridiagonalQl(a, vt, n);
            sweeps = 0;
        }

        for (Int32 sweep = 0; sweep < sweeps; sweep++)
        {
            T off = T.Zero;
            for (Int32 p = 0; p < n; p++)
                for (Int32 q = p + 1; q < n; q++)
                    off = off + a[p * n + q] * a[p * n + q];

            if (off <= eps * eps * total * T.CreateChecked(0.01))
                break;

            for (Int32 p = 0; p < n - 1; p++)
            {
                for (Int32 q = p + 1; q < n; q++)
                {
                    T apq = a[p * n + q];
                    if (apq == T.Zero)
                        continue;

                    T app = a[p * n + p], aqq = a[q * n + q];
                    T theta = (aqq - app) / (two * apq);
                    T t = (theta < T.Zero? -T.One : T.One) / (T.Abs(theta) + T.Sqrt(theta * theta + T.One));
                    T c = T.One / T.Sqrt(t * t + T.One);
                    T s = t * c;

                    // The rows p and q are rotated (the items are one after the other); the columns are the same items (the matrix is symmetric).
                    Kernels.Rotate(a, p * n, a, q * n, c, s, n);

                    for (Int32 r = 0; r < n; r++)
                    {
                        if (r == p || r == q)
                            continue;

                        a[r * n + p] = a[p * n + r];
                        a[r * n + q] = a[q * n + r];
                    }

                    a[p * n + p] = app - t * apq;
                    a[q * n + q] = aqq + t * apq;
                    a[p * n + q] = T.Zero;
                    a[q * n + p] = T.Zero;

                    // The row k of vt is the eigenvector k.
                    Kernels.Rotate(vt, p * n, vt, q * n, c, s, n);
                }
            }
        }

        // In ascending order.
        Int32[] order = new Int32[n];
        for (Int32 k = 0; k < n; k++)
            order[k] = k;

        for (Int32 i = 0; i < n - 1; i++)
        {
            Int32 least = i;
            for (Int32 j = i + 1; j < n; j++)
            {
                if (a[order[j] * n + order[j]] < a[order[least] * n + order[least]])
                    least = j;
            }

            Int32 swap = order[i];
            order[i] = order[least];
            order[least] = swap;
        }

        __values = new NDArray<T>(n);
        __vectors = new NDArray<T>(n, n);

        for (Int32 k = 0; k < n; k++)
        {
            __values[k] = a[order[k] * n + order[k]];

            for (Int32 r = 0; r < n; r++)
                __vectors[r, k] = vt[order[k] * n + r];
        }
    }

    private const Int32 __TridiagonalFrom = 24;

    // The eigenvalues and the eigenvectors of the symmetric matrix a (n x n, both triangles): the values are put on the diagonal of a, the row k of vt is the vector k. The
    // reduction to the tridiagonal form is the one of Householder (tred2), the iterations are the QL with the shifts of the form implicit (tqli).
    private static Void __TridiagonalQl(T[] a, T[] vt, Int32 n)
    {
        T[] d = new T[n], e = new T[n];
        T zero = T.Zero, one = T.One, two = T.One + T.One;

        for (Int32 i = n - 1; i > 0; i--)
        {
            Int32 l = i - 1;
            T h = zero, scale = zero;

            if (l > 0)
            {
                for (Int32 k = 0; k <= l; k++)
                    scale = scale + T.Abs(a[i * n + k]);

                if (scale == zero)
                    e[i] = a[i * n + l];
                else
                {
                    for (Int32 k = 0; k <= l; k++)
                    {
                        a[i * n + k] = a[i * n + k] / scale;
                        h = h + a[i * n + k] * a[i * n + k];
                    }

                    T f = a[i * n + l];
                    T g = f >= zero? -T.Sqrt(h) : T.Sqrt(h);
                    e[i] = scale * g;
                    h = h - f * g;
                    a[i * n + l] = f - g;
                    f = zero;

                    for (Int32 j = 0; j <= l; j++)
                    {
                        a[j * n + i] = a[i * n + j] / h;
                        g = zero;

                        for (Int32 k = 0; k <= j; k++)
                            g = g + a[j * n + k] * a[i * n + k];

                        for (Int32 k = j + 1; k <= l; k++)
                            g = g + a[k * n + j] * a[i * n + k];

                        e[j] = g / h;
                        f = f + e[j] * a[i * n + j];
                    }

                    T hh = f / (h + h);
                    for (Int32 j = 0; j <= l; j++)
                    {
                        f = a[i * n + j];
                        g = e[j] - hh * f;
                        e[j] = g;

                        for (Int32 k = 0; k <= j; k++)
                            a[j * n + k] = a[j * n + k] - (f * e[k] + g * a[i * n + k]);
                    }
                }
            }
            else
                e[i] = a[i * n + l];

            d[i] = h;
        }

        d[0] = zero;
        e[0] = zero;

        for (Int32 i = 0; i < n; i++)
        {
            Int32 l = i - 1;

            if (d[i] != zero)
            {
                for (Int32 j = 0; j <= l; j++)
                {
                    T g = zero;
                    for (Int32 k = 0; k <= l; k++)
                        g = g + a[i * n + k] * a[k * n + j];

                    for (Int32 k = 0; k <= l; k++)
                        a[k * n + j] = a[k * n + j] - g * a[k * n + i];
                }
            }

            d[i] = a[i * n + i];
            a[i * n + i] = one;

            for (Int32 j = 0; j <= l; j++)
            {
                a[j * n + i] = zero;
                a[i * n + j] = zero;
            }
        }

        // The matrix a is now Q (the columns are the vectors); the rows of z are made of its transpose, so that the rotations touch the items that are one after the other.
        T[] z = new T[n * n];
        for (Int32 i = 0; i < n; i++)
            for (Int32 j = 0; j < n; j++)
                z[j * n + i] = a[i * n + j];

        for (Int32 i = 1; i < n; i++)
            e[i - 1] = e[i];

        e[n - 1] = zero;

        for (Int32 l = 0; l < n; l++)
        {
            Int32 iterations = 0;
            Int32 m;

            do
            {
                for (m = l; m < n - 1; m++)
                {
                    T dd = T.Abs(d[m]) + T.Abs(d[m + 1]);
                    if (T.Abs(e[m]) + dd == dd)
                        break;
                }

                if (m != l)
                {
                    if (iterations++ == 80)
                        throw new ArgumentException("the eigenvalues of the symmetric matrix do not converge");

                    T g = (d[l + 1] - d[l]) / (two * e[l]);
                    T r = T.Sqrt(g * g + one);
                    g = d[m] - d[l] + e[l] / (g + (g >= zero? T.Abs(r) : -T.Abs(r)));
                    T s = one, c = one, p = zero;
                    Int32 i;
                    Boolean underflow = false;

                    for (i = m - 1; i >= l; i--)
                    {
                        T f = s * e[i], b = c * e[i];
                        r = T.Sqrt(f * f + g * g);
                        e[i + 1] = r;

                        if (r == zero)
                        {
                            d[i + 1] = d[i + 1] - p;
                            e[m] = zero;
                            underflow = true;
                            break;
                        }

                        s = f / r;
                        c = g / r;
                        g = d[i + 1] - p;
                        r = (d[i] - g) * s + two * c * b;
                        p = s * r;
                        d[i + 1] = g + p;
                        g = c * r - b;

                        // The vectors i and i + 1 (the rows of z) are rotated.
                        Kernels.Rotate(z, i * n, z, (i + 1) * n, c, s, n);
                    }

                    if (underflow)
                        continue;

                    d[l] = d[l] - p;
                    e[l] = g;
                    e[m] = zero;
                }
            }
            while (m != l);
        }

        for (Int32 k = 0; k < n; k++)
        {
            a[k * n + k] = d[k];

            for (Int32 r = 0; r < n; r++)
                vt[k * n + r] = z[k * n + r];
        }
    }

    public NDArray<T> Values => __values.Copy();

    // The eigenvectors: the column k belongs to the value k.
    public NDArray<T> Vectors => __vectors.Copy();

    private NDArray<T> __values;
    private NDArray<T> __vectors;
}

////////// ////////// ////////// ////////// //////////

// A = U diag(S) V^T for a matrix of m x n: with k = min(m, n), U is m x k and V is n x k (both have orthogonal columns, but the columns of the singular values that are 0),
// the singular values S are in descending order. The method of Hestenes (the rotations of Jacobi of the columns of the matrix): the values that are small have a small error.
public sealed class SVD<T> where T : IFloatingPointIeee754<T>
{
    public SVD(NDArray<T> matrix)
    {
        if (matrix.Rank != 2)
            throw new ArgumentException("the SVD needs a matrix");

        __rows = matrix.Dimension(0);
        __columns = matrix.Dimension(1);

        Boolean transposed = __rows < __columns;
        NDArray<T> source = transposed? matrix.Transpose() : matrix;
        Int32 m = source.Dimension(0), n = source.Dimension(1);

        // The row j of u is the column j of the matrix; the row j of v is the column j of V (it starts as the identity).
        T[] u = new T[n * m];
        T[] v = new T[n * n];

        for (Int32 i = 0; i < m; i++)
            for (Int32 j = 0; j < n; j++)
                u[j * m + i] = source[i, j];

        for (Int32 k = 0; k < n; k++)
            v[k * n + k] = T.One;

        T eps = Kernels.Epsilon<T>();
        T two = T.One + T.One;

        // The squared lengths of the columns are kept (they change by gamma t when a pair is rotated), and made again at the start of a sweep.
        T[] norms = new T[n];

        for (Int32 sweep = 0; sweep < 60; sweep++)
        {
            Boolean rotated = false;

            for (Int32 k = 0; k < n; k++)
                norms[k] = Kernels.Dot(u, k * m, u, k * m, m);

            for (Int32 i = 0; i < n - 1; i++)
            {
                for (Int32 j = i + 1; j < n; j++)
                {
                    T alpha = norms[i];
                    T beta = norms[j];
                    T gamma = Kernels.Dot(u, i * m, u, j * m, m);

                    if (gamma == T.Zero || T.Abs(gamma) <= eps * T.Sqrt(alpha * beta))
                        continue;

                    rotated = true;

                    T zeta = (beta - alpha) / (two * gamma);
                    T t = (zeta < T.Zero? -T.One : T.One) / (T.Abs(zeta) + T.Sqrt(T.One + zeta * zeta));
                    T c = T.One / T.Sqrt(T.One + t * t);
                    T s = c * t;

                    norms[i] = alpha - t * gamma;
                    norms[j] = beta + t * gamma;

                    Kernels.Rotate(u, i * m, u, j * m, c, s, m);
                    Kernels.Rotate(v, i * n, v, j * n, c, s, n);
                }
            }

            if (!rotated)
                break;
        }

        // The singular values are the lengths of the columns; they are put in descending order.
        T[] values = new T[n];
        Int32[] order = new Int32[n];

        for (Int32 j = 0; j < n; j++)
        {
            values[j] = T.Sqrt(Kernels.Dot(u, j * m, u, j * m, m));
            order[j] = j;
        }

        for (Int32 i = 0; i < n - 1; i++)
        {
            Int32 best = i;
            for (Int32 j = i + 1; j < n; j++)
            {
                if (values[order[j]] > values[order[best]])
                    best = j;
            }

            Int32 swap = order[i];
            order[i] = order[best];
            order[best] = swap;
        }

        NDArray<T> left = new NDArray<T>(m, n);
        NDArray<T> right = new NDArray<T>(n, n);
        __values = new NDArray<T>(n);

        for (Int32 k = 0; k < n; k++)
        {
            Int32 j = order[k];
            T sigma = values[j];
            __values[k] = sigma;

            for (Int32 i = 0; i < m; i++)
                left[i, k] = sigma == T.Zero? T.Zero : u[j * m + i] / sigma;

            for (Int32 i = 0; i < n; i++)
                right[i, k] = v[j * n + i];
        }

        // A^T = U S V^T is A = V S U^T.
        __u = transposed? right : left;
        __v = transposed? left : right;
    }

    public Int32 Rows => __rows;

    public Int32 Columns => __columns;

    // The singular values, the largest first.
    public NDArray<T> Values => __values.Copy();

    public NDArray<T> U => __u.Copy();

    public NDArray<T> V => __v.Copy();

    // The number of the singular values that are more than the tolerance (by default the largest one times the larger size of the matrix times the epsilon of the type).
    public Int32 Rank()
    {
        T tolerance = Kernels.Epsilon<T>() * T.CreateChecked(Math.Max(__rows, __columns)) * (__values.Length > 0? __values[0] : T.Zero);
        return Rank(tolerance);
    }

    public Int32 Rank(T tolerance)
    {
        Int32 count = 0;
        for (Int32 k = 0; k < __values.Length; k++)
        {
            if (__values[k] > tolerance)
                count++;
        }

        return count;
    }

    // The 2-norm of the matrix: its largest singular value.
    public T Norm2 => __values.Length > 0? __values[0] : T.Zero;

    // The largest singular value divided by the smallest one (it is large for a matrix that is nearly singular).
    public T Condition
    {
        get
        {
            Int32 k = __values.Length - 1;
            if (k < 0 || __values[k] == T.Zero)
                return T.PositiveInfinity;

            return __values[0] / __values[k];
        }
    }

    // The matrix V diag(1 / S) U^T (n x m): the singular values that are not more than the tolerance are taken as 0.
    public NDArray<T> PseudoInverse()
    {
        T tolerance = Kernels.Epsilon<T>() * T.CreateChecked(Math.Max(__rows, __columns)) * (__values.Length > 0? __values[0] : T.Zero);
        Int32 k = __values.Length;
        NDArray<T> scaled = __v.Copy();

        for (Int32 j = 0; j < k; j++)
        {
            T factor = __values[j] > tolerance? T.One / __values[j] : T.Zero;
            for (Int32 i = 0; i < __columns; i++)
                scaled[i, j] = scaled[i, j] * factor;
        }

        return Linalg.MatMul(scaled, __u.Transpose());
    }

    // The x of the smallest length that makes the sum of the squares of A x - b the smallest (b is a vector, or a matrix that has the vectors as columns): it is the
    // solution of the least squares of a matrix that has not a full rank too.
    public NDArray<T> Solve(NDArray<T> b)
    {
        if (b.Dimension(0) != __rows)
            throw new ArgumentException("the right side has not the rows of the matrix");

        return Linalg.MatMul(PseudoInverse(), b);
    }

    private Int32 __rows;
    private Int32 __columns;
    private NDArray<T> __values;
    private NDArray<T> __u;
    private NDArray<T> __v;
}

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The x that makes the sum of the squares of A x - b the smallest: the QR decomposition when the matrix has a full rank (and at least as many rows as columns), the
    // SVD (the solution of the smallest length) when it has not.
    public static NDArray<T> LeastSquares<T>(NDArray<T> a, NDArray<T> b) where T : IFloatingPointIeee754<T>
    {
        if (a.Rank == 2 && a.Dimension(0) >= a.Dimension(1))
        {
            QR<T> qr = new QR<T>(a);
            if (qr.IsFullRank)
                return qr.Solve(b);
        }

        return new SVD<T>(a).Solve(b);
    }

    // The length of a vector, or the Frobenius norm of a matrix: the square root of the sum of the squares of the items.
    public static T Norm<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        NDArray<T> flat = a.IsContiguous? a : a.Copy();
        return T.Sqrt(Kernels.Dot(flat.Data, flat.Offset, flat.Data, flat.Offset, flat.Length));
    }

    public static Int32 Rank<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => new SVD<T>(a).Rank();

    // The 2-norm condition number: it tells how much the errors of the data are made larger by the solution of a system.
    public static T Condition<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => new SVD<T>(a).Condition;

    public static NDArray<T> PseudoInverse<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => new SVD<T>(a).PseudoInverse();
}
