/*
 *  System.ScientificComputing.dll
 *
 *  The eigenvalues and the eigenvectors of a square matrix of Complex numbers. The matrix is made upper Hessenberg by the Householder reflections (similar transformations),
 *  and the QR algorithm with the shift of Wilkinson (the rotations of Givens, deflation of the small items of the subdiagonal) finds the eigenvalues one after the other. The
 *  eigenvectors are made by the inverse iteration with an eigenvalue that is moved a little (the LU decomposition of the complex matrix).
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class ComplexEigenvalues
{
    public ComplexEigenvalues(NDArray<Complex> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) != matrix.Dimension(1))
            throw new ArgumentException("the eigenvalues need a square matrix");

        __n = matrix.Dimension(0);
        __values = new Complex[__n];
        __vectors = new Complex[__n][];
        __matrix = matrix.Copy();

        if (__n == 0)
            return;

        Complex[] h = new Complex[__n * __n];
        for (Int32 i = 0; i < __n; i++)
            for (Int32 j = 0; j < __n; j++)
                h[i * __n + j] = matrix[i, j];

        __Hessenberg(h, __n);
        __QR(h, __n, __values);
    }

    public Int32 Count => __n;

    // The eigenvalues, in the order that the algorithm found them (they are not sorted).
    public NDArray<Complex> Values
    {
        get
        {
            Complex[] copy = new Complex[__n];
            for (Int32 k = 0; k < __n; k++)
                copy[k] = __values[k];

            return NDArray<Complex>.FromArray(copy, __n);
        }
    }

    // The eigenvector of the eigenvalue k (A v = lambda v): its length is 1, its item of the largest modulus is real and positive.
    public NDArray<Complex> Vector(Int32 k)
    {
        if (k < 0 || k >= __n)
            throw new ArgumentException("the number of the eigenvalue is out of the range");

        Complex[] vector = __Cached(k);

        Complex[] copy = new Complex[__n];
        for (Int32 i = 0; i < __n; i++)
            copy[i] = vector[i];

        return NDArray<Complex>.FromArray(copy, __n);
    }

    // The matrix that has the eigenvectors as its columns.
    public NDArray<Complex> Vectors
    {
        get
        {
            NDArray<Complex> result = new NDArray<Complex>(__n, __n);
            for (Int32 k = 0; k < __n; k++)
            {
                NDArray<Complex> v = Vector(k);
                for (Int32 i = 0; i < __n; i++)
                    result[i, k] = v[i];
            }

            return result;
        }
    }

    // The vector of the eigenvalue k, made once. The eigenvalues that are the same as this one and come before it: the vector is made orthogonal to their vectors, so that a
    // repeated eigenvalue has different vectors (when the matrix has them; if it has not (a defective matrix), the vector that is orthogonal is not an eigenvector, and the
    // plain one is kept).
    private Complex[] __Cached(Int32 k)
    {
        if (__vectors[k] != null)
            return __vectors[k];

        Double close = 1e-8 * (1 + __values[k].Magnitude);
        Int32 count = 0;
        for (Int32 j = 0; j < k; j++)
        {
            if ((__values[j] - __values[k]).Magnitude <= close)
                count++;
        }

        Complex[] result = null;
        if (count > 0)
        {
            Int32[] against = new Int32[count];
            count = 0;
            for (Int32 j = 0; j < k; j++)
            {
                if ((__values[j] - __values[k]).Magnitude <= close)
                    against[count++] = j;
            }

            result = __MakeVector(k, against);
            if (!__IsEigenvector(k, result))
                result = null;
        }

        if (result == null)
            result = __MakeVector(k, new Int32[0]);

        __vectors[k] = result;
        return result;
    }

    private Boolean __IsEigenvector(Int32 k, Complex[] v)
    {
        Int32 n = __n;

        Double norm = 0;
        for (Int32 i = 0; i < n; i++)
            for (Int32 j = 0; j < n; j++)
                norm = Math.Max(norm, __matrix[i, j].Magnitude);

        Double limit = 1e-6 * (norm * n + 1);
        for (Int32 i = 0; i < n; i++)
        {
            Complex s = Complex.Zero;
            for (Int32 j = 0; j < n; j++)
                s += __matrix[i, j] * v[j];

            if ((s - __values[k] * v[i]).Magnitude > limit)
                return false;
        }

        return true;
    }

    private Complex[] __MakeVector(Int32 k, Int32[] against)
    {
        Int32 n = __n;

        Double norm = 0;
        for (Int32 i = 0; i < n; i++)
        {
            Double row = 0;
            for (Int32 j = 0; j < n; j++)
                row += __matrix[i, j].Magnitude;

            if (row > norm)
                norm = row;
        }

        Complex shift = __values[k] + 16 * 2.220446049250313e-16 * (norm + 1);

        NDArray<Complex> m = __matrix.Copy();
        for (Int32 i = 0; i < n; i++)
            m[i, i] = m[i, i] - shift;

        LU<Complex> lu = new LU<Complex>(m);
        NDArray<Complex> x = new NDArray<Complex>(n);
        for (Int32 i = 0; i < n; i++)
            x[i] = new Complex(1 + (Double)((i * 7919) % 13) / 13, (Double)((i * 104729) % 11) / 11);

        for (Int32 step = 0; step < 4; step++)
        {
            x = lu.Solve(x);

            for (Int32 c = 0; c < against.Length; c++)
            {
                Complex[] v = __Cached(against[c]);

                // x - <v, x> v with <v, x> = the sum of conj(v) x.
                Complex dot = Complex.Zero;
                for (Int32 i = 0; i < n; i++)
                    dot += Complex.Conjugate(v[i]) * x[i];

                for (Int32 i = 0; i < n; i++)
                    x[i] = x[i] - dot * v[i];
            }

            Double length = 0;
            for (Int32 i = 0; i < n; i++)
                length += x[i].Real * x[i].Real + x[i].Imaginary * x[i].Imaginary;

            length = Math.Sqrt(length);
            for (Int32 i = 0; i < n; i++)
                x[i] = x[i] / length;
        }

        // The phase: the item of the largest modulus becomes real and positive.
        Int32 big = 0;
        for (Int32 i = 1; i < n; i++)
        {
            if (x[i].Magnitude > x[big].Magnitude)
                big = i;
        }

        Complex turn = Complex.Conjugate(x[big]) / x[big].Magnitude;
        Complex[] result = new Complex[n];
        for (Int32 i = 0; i < n; i++)
            result[i] = x[i] * turn;

        return result;
    }

    // The matrix is made upper Hessenberg: for each column k the reflection that zeroes the items under the row k + 1, applied on both sides.
    private static Void __Hessenberg(Complex[] h, Int32 n)
    {
        for (Int32 k = 0; k < n - 2; k++)
        {
            Double sum = 0;
            for (Int32 i = k + 1; i < n; i++)
            {
                Complex item = h[i * n + k];
                sum += item.Real * item.Real + item.Imaginary * item.Imaginary;
            }

            Double norm = Math.Sqrt(sum);
            if (norm == 0)
                continue;

            Complex x0 = h[(k + 1) * n + k];
            Double modulus = x0.Magnitude;
            Complex phase = modulus == 0? Complex.One : x0 / modulus;
            Complex alpha = -(phase * norm);

            Complex[] v = new Complex[n - k - 1];
            Double vnorm2 = 0;
            for (Int32 i = k + 1; i < n; i++)
            {
                Complex item = h[i * n + k];
                if (i == k + 1)
                    item = item - alpha;

                v[i - k - 1] = item;
                vnorm2 += item.Real * item.Real + item.Imaginary * item.Imaginary;
            }

            if (vnorm2 == 0)
                continue;

            // H h: the rows k + 1 .. n - 1.
            for (Int32 j = 0; j < n; j++)
            {
                Complex dot = Complex.Zero;
                for (Int32 i = k + 1; i < n; i++)
                    dot += Complex.Conjugate(v[i - k - 1]) * h[i * n + j];

                Complex factor = dot * (2 / vnorm2);
                for (Int32 i = k + 1; i < n; i++)
                    h[i * n + j] = h[i * n + j] - factor * v[i - k - 1];
            }

            // h H: the columns k + 1 .. n - 1.
            for (Int32 i = 0; i < n; i++)
            {
                Complex dot = Complex.Zero;
                for (Int32 j = k + 1; j < n; j++)
                    dot += h[i * n + j] * v[j - k - 1];

                Complex factor = dot * (2 / vnorm2);
                for (Int32 j = k + 1; j < n; j++)
                    h[i * n + j] = h[i * n + j] - factor * Complex.Conjugate(v[j - k - 1]);
            }

            for (Int32 i = k + 2; i < n; i++)
                h[i * n + k] = Complex.Zero;
        }
    }

    // The QR algorithm with a shift on an upper Hessenberg matrix (it is destroyed): only the window of the rows and the columns that are not yet separated is changed, because
    // the eigenvalues of the window do not depend on the rest.
    private static Void __QR(Complex[] h, Int32 n, Complex[] values)
    {
        Double eps = 2.220446049250313e-16;
        Int32 hi = n - 1;
        Int32 iterations = 0;
        Complex[] cs = new Complex[n];
        Complex[] sn = new Complex[n];

        while (hi >= 0)
        {
            // The first row of the window: under it a small item of the subdiagonal splits the matrix.
            Int32 l = hi;
            while (l > 0)
            {
                Double scale = h[(l - 1) * n + l - 1].Magnitude + h[l * n + l].Magnitude;
                if (scale == 0)
                    scale = 1;

                if (h[l * n + l - 1].Magnitude <= eps * scale)
                {
                    h[l * n + l - 1] = Complex.Zero;
                    break;
                }

                l--;
            }

            if (l == hi)
            {
                values[hi] = h[hi * n + hi];
                hi--;
                iterations = 0;
                continue;
            }

            iterations++;
            if (iterations > 60 * n)
                throw new InvalidOperationException("the QR algorithm does not converge");

            // The shift: the eigenvalue of the 2 x 2 block at the end that is nearer to the last item (Wilkinson); another one now and then, to leave a cycle.
            Complex mu;
            if (iterations % 11 == 10)
            {
                mu = h[hi * n + hi] + (h[hi * n + hi - 1].Magnitude + (hi >= 2? h[(hi - 1) * n + hi - 2].Magnitude : 0.0)) * 0.75;
            }
            else
            {
                Complex a = h[(hi - 1) * n + hi - 1], b = h[(hi - 1) * n + hi], c = h[hi * n + hi - 1], d = h[hi * n + hi];
                Complex half = (a - d) * 0.5;
                Complex root = Complex.Sqrt(half * half + b * c);
                Complex middle = (a + d) * 0.5;
                Complex first = middle + root, second = middle - root;
                mu = (first - d).Magnitude < (second - d).Magnitude? first : second;
            }

            for (Int32 k = l; k <= hi; k++)
                h[k * n + k] = h[k * n + k] - mu;

            // R: the rotations on the rows k and k + 1 that zero the item under the diagonal.
            for (Int32 k = l; k < hi; k++)
            {
                Complex a = h[k * n + k], b = h[(k + 1) * n + k];
                Double r = Math.Sqrt(a.Real * a.Real + a.Imaginary * a.Imaginary + b.Real * b.Real + b.Imaginary * b.Imaginary);
                Complex c = r == 0? Complex.One : a / r;
                Complex s = r == 0? Complex.Zero : b / r;
                cs[k] = c;
                sn[k] = s;

                Complex cc = Complex.Conjugate(c), sc = Complex.Conjugate(s);
                for (Int32 j = k; j <= hi; j++)
                {
                    Complex top = h[k * n + j], bottom = h[(k + 1) * n + j];
                    h[k * n + j] = cc * top + sc * bottom;
                    h[(k + 1) * n + j] = -(s * top) + c * bottom;
                }
            }

            // R Q: the same rotations on the columns (R is upper triangular: the rows up to k + 1).
            for (Int32 k = l; k < hi; k++)
            {
                Complex c = cs[k], s = sn[k];
                Complex cc = Complex.Conjugate(c), sc = Complex.Conjugate(s);
                Int32 last = k + 1;

                for (Int32 i = l; i <= last; i++)
                {
                    Complex left = h[i * n + k], right = h[i * n + k + 1];
                    h[i * n + k] = c * left + s * right;
                    h[i * n + k + 1] = -(sc * left) + cc * right;
                }
            }

            for (Int32 k = l; k <= hi; k++)
                h[k * n + k] = h[k * n + k] + mu;
        }
    }

    private Int32 __n;
    private Complex[] __values;
    private Complex[][] __vectors;
    private NDArray<Complex> __matrix;
}

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The eigenvalues (and the eigenvectors) of a square matrix of Complex numbers.
    public static ComplexEigenvalues Eigen(NDArray<Complex> a) => new ComplexEigenvalues(a);
}
