/*
 *  System.ScientificComputing.dll
 *
 *  The singular value decomposition of a matrix of Complex numbers: A = U diag(S) V^H. The method of Hestenes (the one sided Jacobi): the columns of the matrix are rotated
 *  two by two until they are orthogonal; the rotation of a pair is a real rotation after a phase makes their scalar product real and positive. The singular values are the
 *  lengths of the columns, and are real.
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

// A = U diag(S) V^H for a matrix of m x n: with k = min(m, n), U is m x k and V is n x k (both have orthonormal columns, but the columns of the singular values that are 0),
// the singular values S are in descending order.
public sealed class ComplexSVD
{
    public ComplexSVD(NDArray<Complex> matrix)
    {
        if (matrix.Rank != 2)
            throw new ArgumentException("the SVD needs a matrix");

        __rows = matrix.Dimension(0);
        __columns = matrix.Dimension(1);

        // A^H = U S V^H is A = V S U^H: a matrix that has more columns than rows is made from its conjugate transpose.
        Boolean transposed = __rows < __columns;
        Int32 m = transposed? __columns : __rows;
        Int32 n = transposed? __rows : __columns;

        // The row j of u is the column j of the matrix; the row j of v is the column j of V (it starts as the identity).
        Complex[] u = new Complex[n * m];
        Complex[] v = new Complex[n * n];

        for (Int32 i = 0; i < m; i++)
            for (Int32 j = 0; j < n; j++)
                u[j * m + i] = transposed? Complex.Conjugate(matrix[j, i]) : matrix[i, j];

        for (Int32 k = 0; k < n; k++)
            v[k * n + k] = Complex.One;

        Double eps = 2.220446049250313e-16;
        Double[] norms = new Double[n];

        for (Int32 sweep = 0; sweep < 60; sweep++)
        {
            Boolean rotated = false;

            for (Int32 k = 0; k < n; k++)
                norms[k] = __Norm2(u, k * m, m);

            for (Int32 i = 0; i < n - 1; i++)
            {
                for (Int32 j = i + 1; j < n; j++)
                {
                    Double alpha = norms[i], beta = norms[j];

                    // gamma = u_i^H u_j
                    Complex gamma = Complex.Zero;
                    for (Int32 r = 0; r < m; r++)
                        gamma += Complex.Conjugate(u[i * m + r]) * u[j * m + r];

                    Double size = gamma.Magnitude;
                    if (size == 0 || size <= eps * Math.Sqrt(alpha * beta))
                        continue;

                    rotated = true;

                    Complex turn = Complex.Conjugate(gamma) / size;
                    Double zeta = (beta - alpha) / (2 * size);
                    Double t = (zeta < 0? -1.0 : 1.0) / (Math.Abs(zeta) + Math.Sqrt(1 + zeta * zeta));
                    Double c = 1 / Math.Sqrt(1 + t * t);
                    Double s = c * t;

                    norms[i] = alpha - t * size;
                    norms[j] = beta + t * size;

                    __Rotate(u, i * m, j * m, m, turn, c, s);
                    __Rotate(v, i * n, j * n, n, turn, c, s);
                }
            }

            if (!rotated)
                break;
        }

        // The singular values are the lengths of the columns; they are put in descending order.
        Double[] values = new Double[n];
        Int32[] order = new Int32[n];

        for (Int32 j = 0; j < n; j++)
        {
            values[j] = Math.Sqrt(__Norm2(u, j * m, m));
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

        NDArray<Complex> left = new NDArray<Complex>(m, n);
        NDArray<Complex> right = new NDArray<Complex>(n, n);
        __values = new NDArray<Double>(n);

        for (Int32 k = 0; k < n; k++)
        {
            Int32 j = order[k];
            Double sigma = values[j];
            __values[k] = sigma;

            for (Int32 i = 0; i < m; i++)
                left[i, k] = sigma == 0? Complex.Zero : u[j * m + i] / sigma;

            for (Int32 i = 0; i < n; i++)
                right[i, k] = v[j * n + i];
        }

        __u = transposed? right : left;
        __v = transposed? left : right;
    }

    public Int32 Rows => __rows;

    public Int32 Columns => __columns;

    // The singular values (real), the largest first.
    public NDArray<Double> Values => __values.Copy();

    public NDArray<Complex> U => __u.Copy();

    public NDArray<Complex> V => __v.Copy();

    // The number of the singular values that are more than the tolerance (by default the largest one times the larger size of the matrix times the epsilon).
    public Int32 Rank()
    {
        Double tolerance = 2.220446049250313e-16 * Math.Max(__rows, __columns) * (__values.Length > 0? __values[0] : 0.0);
        return Rank(tolerance);
    }

    public Int32 Rank(Double tolerance)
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
    public Double Norm2 => __values.Length > 0? __values[0] : 0.0;

    // The largest singular value divided by the smallest one.
    public Double Condition
    {
        get
        {
            Int32 k = __values.Length - 1;
            if (k < 0 || __values[k] == 0)
                return Double.PositiveInfinity;

            return __values[0] / __values[k];
        }
    }

    // The matrix V diag(1 / S) U^H (n x m): the singular values that are not more than the tolerance are taken as 0.
    public NDArray<Complex> PseudoInverse()
    {
        Double tolerance = 2.220446049250313e-16 * Math.Max(__rows, __columns) * (__values.Length > 0? __values[0] : 0.0);
        Int32 k = __values.Length;
        NDArray<Complex> result = new NDArray<Complex>(__columns, __rows);

        for (Int32 j = 0; j < k; j++)
        {
            if (!(__values[j] > tolerance))
                continue;

            Double factor = 1 / __values[j];
            for (Int32 i = 0; i < __columns; i++)
            {
                Complex left = __v[i, j] * factor;
                for (Int32 r = 0; r < __rows; r++)
                    result[i, r] = result[i, r] + left * Complex.Conjugate(__u[r, j]);
            }
        }

        return result;
    }

    // The x of the smallest length that makes the sum of the squares of |A x - b| the smallest (b is a vector, or a matrix that has the vectors as columns).
    public NDArray<Complex> Solve(NDArray<Complex> b)
    {
        if (b.Dimension(0) != __rows)
            throw new ArgumentException("the right side has not the rows of the matrix");

        NDArray<Complex> p = PseudoInverse();
        if (b.Rank == 1)
            return Linalg.MatMul(p, b.Reshape(__rows, 1)).Reshape(__columns);

        return Linalg.MatMul(p, b);
    }

    private static Double __Norm2(Complex[] items, Int32 offset, Int32 count)
    {
        Double sum = 0;
        for (Int32 k = 0; k < count; k++)
        {
            Complex item = items[offset + k];
            sum += item.Real * item.Real + item.Imaginary * item.Imaginary;
        }

        return sum;
    }

    // x' = c x - s (turn y), y' = s x + c (turn y) for the two rows that start at xo and yo.
    private static Void __Rotate(Complex[] items, Int32 xo, Int32 yo, Int32 count, Complex turn, Double c, Double s)
    {
        for (Int32 k = 0; k < count; k++)
        {
            Complex x = items[xo + k], y = items[yo + k] * turn;
            items[xo + k] = x * c - y * s;
            items[yo + k] = x * s + y * c;
        }
    }

    private Int32 __rows;
    private Int32 __columns;
    private NDArray<Double> __values;
    private NDArray<Complex> __u;
    private NDArray<Complex> __v;
}

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The pseudo inverse of a complex matrix.
    public static NDArray<Complex> PseudoInverse(NDArray<Complex> a) => new ComplexSVD(a).PseudoInverse();

    public static Int32 Rank(NDArray<Complex> a) => new ComplexSVD(a).Rank();
}
