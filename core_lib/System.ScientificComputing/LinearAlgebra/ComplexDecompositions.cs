/*
 *  System.ScientificComputing.dll
 *
 *  The QR and the Cholesky decompositions of matrices of Complex numbers. QR: A = Q R with the Householder reflections H = I - 2 v v^H / (v^H v) (Q has orthonormal columns:
 *  Q^H Q = I; the diagonal of R is complex, it has the phase that makes the reflection stable). Cholesky: A = L L^H of a hermitian matrix that is positive definite (L is lower
 *  triangular, its diagonal is real and positive).
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

// A = Q R for a matrix of m x n (m >= n): Q is m x n, R is n x n and upper triangular.
public sealed class ComplexQR
{
    public ComplexQR(NDArray<Complex> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) < matrix.Dimension(1))
            throw new ArgumentException("the QR decomposition needs a matrix that has at least as many rows as columns");

        __m = matrix.Dimension(0);
        __n = matrix.Dimension(1);
        __a = new Complex[__m * __n];
        __v = new Complex[__n][];
        __norm2 = new Double[__n];
        __rdiag = new Complex[__n];

        for (Int32 i = 0; i < __m; i++)
            for (Int32 j = 0; j < __n; j++)
                __a[i * __n + j] = matrix[i, j];

        for (Int32 k = 0; k < __n; k++)
        {
            Double sum = 0;
            for (Int32 i = k; i < __m; i++)
            {
                Complex item = __a[i * __n + k];
                sum += item.Real * item.Real + item.Imaginary * item.Imaginary;
            }

            Double norm = Math.Sqrt(sum);
            if (norm == 0)
                continue;

            Complex x0 = __a[k * __n + k];
            Double modulus = x0.Magnitude;
            Complex phase = modulus == 0? Complex.One : x0 / modulus;
            Complex alpha = -(phase * norm);

            // The vector of the reflection: the column from the diagonal down, with alpha taken from the first item.
            Complex[] v = new Complex[__m - k];
            Double vnorm2 = 0;
            for (Int32 i = k; i < __m; i++)
            {
                Complex item = __a[i * __n + k];
                if (i == k)
                    item = item - alpha;

                v[i - k] = item;
                vnorm2 += item.Real * item.Real + item.Imaginary * item.Imaginary;
            }

            __v[k] = v;
            __norm2[k] = vnorm2;
            __rdiag[k] = alpha;

            for (Int32 j = k + 1; j < __n; j++)
            {
                Complex dot = Complex.Zero;
                for (Int32 i = k; i < __m; i++)
                    dot += Complex.Conjugate(v[i - k]) * __a[i * __n + j];

                Complex factor = dot * (2 / vnorm2);
                for (Int32 i = k; i < __m; i++)
                    __a[i * __n + j] = __a[i * __n + j] - factor * v[i - k];
            }
        }
    }

    // Whether the diagonal of R has no 0: the columns of the matrix are independent.
    public Boolean IsFullRank
    {
        get
        {
            for (Int32 k = 0; k < __n; k++)
            {
                if (__v[k] == null)
                    return false;
            }

            return true;
        }
    }

    public NDArray<Complex> R
    {
        get
        {
            NDArray<Complex> result = new NDArray<Complex>(__n, __n);

            for (Int32 i = 0; i < __n; i++)
            {
                result[i, i] = __rdiag[i];

                for (Int32 j = i + 1; j < __n; j++)
                    result[i, j] = __a[i * __n + j];
            }

            return result;
        }
    }

    // The matrix that has the orthonormal columns (m x n): the reflections are applied to the first columns of the identity.
    public NDArray<Complex> Q
    {
        get
        {
            Complex[] q = new Complex[__m * __n];
            for (Int32 k = 0; k < __n; k++)
                q[k * __n + k] = Complex.One;

            for (Int32 k = __n - 1; k >= 0; k--)
                __Reflect(k, q, __n);

            return NDArray<Complex>.FromArray(q, __m, __n);
        }
    }

    // The x that makes the sum of the squares of |A x - b| the smallest (b is a vector of m items, or a matrix that has the vectors as columns).
    public NDArray<Complex> Solve(NDArray<Complex> b)
    {
        if (!IsFullRank)
            throw new InvalidOperationException("the matrix has not a full rank");

        Boolean vector = b.Rank == 1;
        if ((vector && b.Length != __m) || (!vector && (b.Rank != 2 || b.Dimension(0) != __m)))
            throw new ArgumentException("the right side has not the rows of the matrix");

        Int32 columns = vector? 1 : b.Dimension(1);
        Complex[] x = new Complex[__m * columns];

        for (Int32 i = 0; i < __m; i++)
            for (Int32 c = 0; c < columns; c++)
                x[i * columns + c] = vector? b[i] : b[i, c];

        // Q^H b: the reflections in order (each is hermitian).
        for (Int32 k = 0; k < __n; k++)
            __Reflect(k, x, columns);

        // R x = Q^H b, from the last row.
        for (Int32 k = __n - 1; k >= 0; k--)
        {
            for (Int32 c = 0; c < columns; c++)
            {
                Complex s = x[k * columns + c];
                for (Int32 j = k + 1; j < __n; j++)
                    s = s - __a[k * __n + j] * x[j * columns + c];

                x[k * columns + c] = s / __rdiag[k];
            }
        }

        Complex[] result = new Complex[__n * columns];
        for (Int32 i = 0; i < __n * columns; i++)
            result[i] = x[i];

        return vector? NDArray<Complex>.FromArray(result, __n) : NDArray<Complex>.FromArray(result, __n, columns);
    }

    // The reflection k applied to the rows k.. of a matrix of m rows and the given columns (row major).
    private Void __Reflect(Int32 k, Complex[] target, Int32 columns)
    {
        Complex[] v = __v[k];
        if (v == null)
            return;

        for (Int32 c = 0; c < columns; c++)
        {
            Complex dot = Complex.Zero;
            for (Int32 i = k; i < __m; i++)
                dot += Complex.Conjugate(v[i - k]) * target[i * columns + c];

            Complex factor = dot * (2 / __norm2[k]);
            for (Int32 i = k; i < __m; i++)
                target[i * columns + c] = target[i * columns + c] - factor * v[i - k];
        }
    }

    private Int32 __m;
    private Int32 __n;
    private Complex[] __a;
    private Complex[][] __v;
    private Double[] __norm2;
    private Complex[] __rdiag;
}

////////// ////////// ////////// ////////// //////////

// A = L L^H for a hermitian matrix whose eigenvalues are all positive. Only the lower triangle of the matrix is read (the imaginary part of the diagonal is not).
public sealed class ComplexCholesky
{
    public ComplexCholesky(NDArray<Complex> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) != matrix.Dimension(1))
            throw new ArgumentException("the Cholesky decomposition needs a square matrix");

        __n = matrix.Dimension(0);
        __l = new Complex[__n * __n];
        __positive = true;

        for (Int32 j = 0; j < __n; j++)
        {
            Double d = matrix[j, j].Real;
            for (Int32 k = 0; k < j; k++)
            {
                Complex item = __l[j * __n + k];
                d -= item.Real * item.Real + item.Imaginary * item.Imaginary;
            }

            if (!(d > 0))
            {
                __positive = false;
                break;
            }

            Double diagonal = Math.Sqrt(d);
            __l[j * __n + j] = new Complex(diagonal, 0);

            for (Int32 i = j + 1; i < __n; i++)
            {
                Complex s = matrix[i, j];
                for (Int32 k = 0; k < j; k++)
                    s = s - __l[i * __n + k] * Complex.Conjugate(__l[j * __n + k]);

                __l[i * __n + j] = s / diagonal;
            }
        }
    }

    // Whether the matrix is hermitian and positive definite (the decomposition exists).
    public Boolean IsPositiveDefinite => __positive;

    public NDArray<Complex> L
    {
        get
        {
            __Require();

            Complex[] copy = new Complex[__l.Length];
            for (Int32 k = 0; k < copy.Length; k++)
                copy[k] = __l[k];

            return NDArray<Complex>.FromArray(copy, __n, __n);
        }
    }

    // The determinant of a hermitian matrix is real.
    public Double Determinant
    {
        get
        {
            __Require();

            Double result = 1;
            for (Int32 k = 0; k < __n; k++)
                result *= __l[k * __n + k].Real * __l[k * __n + k].Real;

            return result;
        }
    }

    public NDArray<Complex> Solve(NDArray<Complex> b)
    {
        __Require();

        if (b.Rank == 1)
        {
            if (b.Length != __n)
                throw new ArgumentException("the vector has not the size of the matrix");

            return NDArray<Complex>.FromArray(__SolveVector(b.ToArray()), __n);
        }

        if (b.Rank != 2 || b.Dimension(0) != __n)
            throw new ArgumentException("the right side has not the size of the matrix");

        NDArray<Complex> result = new NDArray<Complex>(__n, b.Dimension(1));
        for (Int32 j = 0; j < b.Dimension(1); j++)
        {
            Complex[] x = __SolveVector(b.Column(j).ToArray());
            for (Int32 i = 0; i < __n; i++)
                result[i, j] = x[i];
        }

        return result;
    }

    public NDArray<Complex> Inverse() => Solve(NDArray<Complex>.Identity(__n));

    private Void __Require()
    {
        if (!__positive)
            throw new InvalidOperationException("the matrix is not positive definite");
    }

    private Complex[] __SolveVector(Complex[] b)
    {
        Complex[] x = new Complex[__n];

        // L y = b
        for (Int32 i = 0; i < __n; i++)
        {
            Complex s = b[i];
            for (Int32 k = 0; k < i; k++)
                s = s - __l[i * __n + k] * x[k];

            x[i] = s / __l[i * __n + i].Real;
        }

        // L^H x = y
        for (Int32 i = __n - 1; i >= 0; i--)
        {
            Complex s = x[i];
            for (Int32 k = i + 1; k < __n; k++)
                s = s - Complex.Conjugate(__l[k * __n + i]) * x[k];

            x[i] = s / __l[i * __n + i].Real;
        }

        return x;
    }

    private Int32 __n;
    private Complex[] __l;
    private Boolean __positive;
}

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The least squares of a complex system: the QR decomposition.
    public static NDArray<Complex> LeastSquares(NDArray<Complex> a, NDArray<Complex> b) => new ComplexQR(a).Solve(b);
}
