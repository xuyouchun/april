/*
 *  System.ScientificComputing.dll
 *
 *  The eigenvalues of any square matrix of floating point numbers (not only the symmetric ones): the matrix is made upper Hessenberg (zeros under the first
 *  subdiagonal) by eliminations with the pivoting, and the QR algorithm with the double shift of Francis finds the eigenvalues: the real ones, and the pairs of complex
 *  conjugates (the real part and the imaginary part are kept apart: there is no complex number of the generic math yet). After EISPACK (elmhes, hqr).
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class Eigenvalues<T> where T : IFloatingPointIeee754<T>
{
    public Eigenvalues(NDArray<T> matrix)
    {
        if (matrix.Rank != 2 || matrix.Dimension(0) != matrix.Dimension(1))
            throw new ArgumentException("the eigenvalues need a square matrix");

        __n = matrix.Dimension(0);
        __real = new T[__n];
        __imaginary = new T[__n];

        if (__n == 0)
            return;

        // The items are numbered from 1 as in the algorithm (the row 0 and the column 0 are not used).
        Int32 w = __n + 1;
        T[] a = new T[w * w];

        for (Int32 i = 1; i <= __n; i++)
            for (Int32 j = 1; j <= __n; j++)
                a[i * w + j] = matrix[i - 1, j - 1];

        __matrix = new T[__n * __n];
        for (Int32 i = 0; i < __n; i++)
            for (Int32 j = 0; j < __n; j++)
                __matrix[i * __n + j] = matrix[i, j];

        __vectors = new T[__n][];

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> pa = Ptr.AddressOfAny(ref a[0]).As<Double>();
            __HessenbergDouble(pa, __n, w);
            __QRDouble(pa, __n, w, Ptr.AddressOfAny(ref __real[0]).As<Double>(), Ptr.AddressOfAny(ref __imaginary[0]).As<Double>());
            return;
        }

        __Hessenberg(a, __n, w);
        __QR(a, __n, w, __real, __imaginary);
    }

    // The real part of the eigenvector of the eigenvalue k (A v = lambda v, the length of v is 1, and its largest item is real and positive).
    public NDArray<T> VectorReal(Int32 k)
    {
        T[] v = __Vector(k);
        T[] part = new T[__n];
        for (Int32 i = 0; i < __n; i++)
            part[i] = v[i];

        return NDArray<T>.FromArray(part, __n);
    }

    // The imaginary part of the eigenvector of the eigenvalue k (all 0 for a real eigenvalue).
    public NDArray<T> VectorImaginary(Int32 k)
    {
        T[] v = __Vector(k);
        T[] part = new T[__n];
        for (Int32 i = 0; i < __n; i++)
            part[i] = v[__n + i];

        return NDArray<T>.FromArray(part, __n);
    }

    // The eigenvectors by the inverse iteration with the eigenvalue a little moved: it is made of the real system of the size n for a real eigenvalue, and of the real
    // form (the real part and the imaginary part apart) of the size 2n for a complex one. The result is the n real items, then the n imaginary items.
    private T[] __Vector(Int32 k)
    {
        if (k < 0 || k >= __n)
            throw new ArgumentException("the number of the eigenvalue is out of the range");

        if (__vectors[k] != null)
            return __vectors[k];

        // The eigenvalues that are the same as this one and come before it: the vector is made orthogonal to their vectors, so that a repeated eigenvalue has different vectors
        // (when the matrix has them; if it has not (a defective matrix), the vector that is orthogonal is not an eigenvector, and the plain one is kept).
        T scale = T.One + T.Abs(__real[k]) + T.Abs(__imaginary[k]);
        T close = T.CreateChecked(1e-8) * scale;
        Int32 count = 0;
        for (Int32 j = 0; j < k; j++)
        {
            if (T.Abs(__real[j] - __real[k]) + T.Abs(__imaginary[j] - __imaginary[k]) <= close)
                count++;
        }

        T[] result = null;
        if (count > 0)
        {
            Int32[] against = new Int32[count];
            count = 0;
            for (Int32 j = 0; j < k; j++)
            {
                if (T.Abs(__real[j] - __real[k]) + T.Abs(__imaginary[j] - __imaginary[k]) <= close)
                    against[count++] = j;
            }

            result = __Compute(k, against);
            if (!__IsEigenvector(k, result))
                result = null;
        }

        if (result == null)
            result = __Compute(k, new Int32[0]);

        return result;
    }

    // Whether A v = lambda v for the vector (the error is small with the size of the matrix).
    private Boolean __IsEigenvector(Int32 k, T[] v)
    {
        Int32 n = __n;
        T a = __real[k], b = __imaginary[k];

        T norm = T.Zero;
        for (Int32 i = 0; i < n * n; i++)
        {
            if (T.Abs(__matrix[i]) > norm)
                norm = T.Abs(__matrix[i]);
        }

        T limit = T.CreateChecked(1e-6) * (norm * T.CreateChecked(n) + T.One);
        for (Int32 i = 0; i < n; i++)
        {
            T sr = T.Zero, si = T.Zero;
            for (Int32 j = 0; j < n; j++)
            {
                sr = sr + __matrix[i * n + j] * v[j];
                si = si + __matrix[i * n + j] * v[n + j];
            }

            T er = sr - (a * v[i] - b * v[n + i]);
            T ei = si - (a * v[n + i] + b * v[i]);
            if (T.Abs(er) > limit || T.Abs(ei) > limit)
                return false;
        }

        return true;
    }

    private T[] __Compute(Int32 k, Int32[] against)
    {
        Int32 n = __n;
        Boolean isComplex = __imaginary[k] != T.Zero;
        Int32 size = isComplex? 2 * n : n;
        T a = __real[k], b = __imaginary[k];

        T norm = T.Zero;
        for (Int32 i = 0; i < n; i++)
        {
            T row = T.Zero;
            for (Int32 j = 0; j < n; j++)
                row = row + T.Abs(__matrix[i * n + j]);

            if (row > norm)
                norm = row;
        }

        T sixteen = T.CreateChecked(16);
        T shift = a + sixteen * Kernels.Epsilon<T>() * (norm + T.One);

        NDArray<T> m = new NDArray<T>(size, size);
        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 j = 0; j < n; j++)
            {
                T item = __matrix[i * n + j] - (i == j? shift : T.Zero);
                m[i, j] = item;

                if (isComplex)
                    m[n + i, n + j] = item;
            }

            if (isComplex)
            {
                m[i, n + i] = b;
                m[n + i, i] = -b;
            }
        }

        LU<T> lu = new LU<T>(m);
        NDArray<T> x = new NDArray<T>(size);
        for (Int32 i = 0; i < size; i++)
            x[i] = T.One + T.CreateChecked((i * 7919) % 13) / T.CreateChecked(13);

        for (Int32 step = 0; step < 4; step++)
        {
            x = lu.Solve(x);

            for (Int32 c = 0; c < against.Length; c++)
            {
                T[] v = __Vector(against[c]);

                if (isComplex)
                {
                    // x - <v, x> v with <v, x> = the sum of conj(v) x.
                    T dr = T.Zero, di = T.Zero;
                    for (Int32 i = 0; i < n; i++)
                    {
                        dr = dr + v[i] * x[i] + v[n + i] * x[n + i];
                        di = di + v[i] * x[n + i] - v[n + i] * x[i];
                    }

                    for (Int32 i = 0; i < n; i++)
                    {
                        x[i] = x[i] - (dr * v[i] - di * v[n + i]);
                        x[n + i] = x[n + i] - (dr * v[n + i] + di * v[i]);
                    }
                }
                else
                {
                    T dot = T.Zero;
                    for (Int32 i = 0; i < n; i++)
                        dot = dot + v[i] * x[i];

                    for (Int32 i = 0; i < n; i++)
                        x[i] = x[i] - dot * v[i];
                }
            }

            T length = T.Zero;
            for (Int32 i = 0; i < size; i++)
                length = length + x[i] * x[i];

            length = T.Sqrt(length);
            for (Int32 i = 0; i < size; i++)
                x[i] = x[i] / length;
        }

        T[] result = new T[2 * n];
        for (Int32 i = 0; i < n; i++)
        {
            result[i] = x[i];
            result[n + i] = isComplex? x[n + i] : T.Zero;
        }

        if (isComplex)
        {
            // The phase: the item of the largest modulus becomes real and positive.
            Int32 big = 0;
            T bigModulus = T.Zero;
            for (Int32 i = 0; i < n; i++)
            {
                T modulus = result[i] * result[i] + result[n + i] * result[n + i];
                if (modulus > bigModulus)
                {
                    bigModulus = modulus;
                    big = i;
                }
            }

            T root = T.Sqrt(bigModulus);
            T cr = result[big] / root, ci = -result[n + big] / root;

            for (Int32 i = 0; i < n; i++)
            {
                T re = result[i], im = result[n + i];
                result[i] = re * cr - im * ci;
                result[n + i] = re * ci + im * cr;
            }
        }
        else
        {
            Int32 big = 0;
            for (Int32 i = 1; i < n; i++)
            {
                if (T.Abs(result[i]) > T.Abs(result[big]))
                    big = i;
            }

            if (result[big] < T.Zero)
            {
                for (Int32 i = 0; i < n; i++)
                    result[i] = -result[i];
            }
        }

        __vectors[k] = result;
        return result;
    }

    public Int32 Count => __n;

    public NDArray<T> Real => NDArray<T>.FromArray(__Copy(__real), __n);

    public NDArray<T> Imaginary => NDArray<T>.FromArray(__Copy(__imaginary), __n);

    // Whether all the eigenvalues are real.
    public Boolean AllReal
    {
        get
        {
            for (Int32 k = 0; k < __n; k++)
            {
                if (__imaginary[k] != T.Zero)
                    return false;
            }

            return true;
        }
    }

    private static T[] __Copy(T[] values)
    {
        T[] copy = new T[values.Length];
        for (Int32 k = 0; k < copy.Length; k++)
            copy[k] = values[k];

        return copy;
    }

    private static T __Sign(T magnitude, T sign) => sign >= T.Zero? T.Abs(magnitude) : -T.Abs(magnitude);

    // The matrix is made upper Hessenberg by the similar transformations that use the largest item of the column as the pivot.
    private static Void __Hessenberg(T[] a, Int32 n, Int32 w)
    {
        for (Int32 m = 2; m < n; m++)
        {
            T x = T.Zero;
            Int32 i = m;

            for (Int32 j = m; j <= n; j++)
            {
                if (T.Abs(a[j * w + m - 1]) > T.Abs(x))
                {
                    x = a[j * w + m - 1];
                    i = j;
                }
            }

            if (i != m)
            {
                for (Int32 j = m - 1; j <= n; j++)
                {
                    T swap = a[i * w + j];
                    a[i * w + j] = a[m * w + j];
                    a[m * w + j] = swap;
                }

                for (Int32 j = 1; j <= n; j++)
                {
                    T swap = a[j * w + i];
                    a[j * w + i] = a[j * w + m];
                    a[j * w + m] = swap;
                }
            }

            if (x != T.Zero)
            {
                for (i = m + 1; i <= n; i++)
                {
                    T y = a[i * w + m - 1];
                    if (y == T.Zero)
                        continue;

                    y = y / x;
                    a[i * w + m - 1] = y;

                    for (Int32 j = m; j <= n; j++)
                        a[i * w + j] = a[i * w + j] - y * a[m * w + j];

                    for (Int32 j = 1; j <= n; j++)
                        a[j * w + m] = a[j * w + m] + y * a[j * w + i];
                }
            }
        }

        // The multipliers that were kept under the subdiagonal are not a part of the matrix.
        for (Int32 i = 3; i <= n; i++)
            for (Int32 j = 1; j <= i - 2; j++)
                a[i * w + j] = T.Zero;
    }

    // The QR algorithm with the double shift: the eigenvalues of an upper Hessenberg matrix (it is destroyed).
    private static Void __QR(T[] a, Int32 n, Int32 w, T[] wr, T[] wi)
    {
        T half = T.CreateChecked(0.5), shiftScale = T.CreateChecked(0.75), shiftWeight = T.CreateChecked(-0.4375);
        T anorm = T.Zero;

        for (Int32 i = 1; i <= n; i++)
            for (Int32 j = Math.Max(i - 1, 1); j <= n; j++)
                anorm = anorm + T.Abs(a[i * w + j]);

        Int32 nn = n;
        T t = T.Zero;
        T z = T.Zero, y = T.Zero, x = T.Zero, ww = T.Zero, v = T.Zero, u = T.Zero, s = T.Zero, r = T.Zero, q = T.Zero, p = T.Zero;

        while (nn >= 1)
        {
            Int32 its = 0;
            Int32 l;

            do
            {
                // A small item of the subdiagonal splits the matrix.
                for (l = nn; l >= 2; l--)
                {
                    s = T.Abs(a[(l - 1) * w + l - 1]) + T.Abs(a[l * w + l]);
                    if (s == T.Zero)
                        s = anorm;

                    if (T.Abs(a[l * w + l - 1]) + s == s)
                    {
                        a[l * w + l - 1] = T.Zero;
                        break;
                    }
                }

                x = a[nn * w + nn];

                if (l == nn)
                {
                    // One root.
                    wr[nn - 1] = x + t;
                    wi[nn - 1] = T.Zero;
                    nn--;
                }
                else
                {
                    y = a[(nn - 1) * w + nn - 1];
                    ww = a[nn * w + nn - 1] * a[(nn - 1) * w + nn];

                    if (l == nn - 1)
                    {
                        // Two roots: real, or a pair of complex ones.
                        p = half * (y - x);
                        q = p * p + ww;
                        z = T.Sqrt(T.Abs(q));
                        x = x + t;

                        if (q >= T.Zero)
                        {
                            z = p + __Sign(z, p);
                            wr[nn - 2] = x + z;
                            wr[nn - 1] = x + z;

                            if (z != T.Zero)
                                wr[nn - 1] = x - ww / z;

                            wi[nn - 2] = T.Zero;
                            wi[nn - 1] = T.Zero;
                        }
                        else
                        {
                            wr[nn - 2] = x + p;
                            wr[nn - 1] = x + p;
                            wi[nn - 1] = z;
                            wi[nn - 2] = -z;
                        }

                        nn -= 2;
                    }
                    else
                    {
                        if (its == 60)
                            throw new InvalidOperationException("the QR algorithm does not converge");

                        // An exceptional shift.
                        if (its == 10 || its == 20)
                        {
                            t = t + x;
                            for (Int32 i = 1; i <= nn; i++)
                                a[i * w + i] = a[i * w + i] - x;

                            s = T.Abs(a[nn * w + nn - 1]) + T.Abs(a[(nn - 1) * w + nn - 2]);
                            x = shiftScale * s;
                            y = x;
                            ww = shiftWeight * s * s;
                        }

                        its++;

                        // The row where the double shift starts.
                        Int32 m;
                        for (m = nn - 2; m >= l; m--)
                        {
                            z = a[m * w + m];
                            r = x - z;
                            s = y - z;
                            p = (r * s - ww) / a[(m + 1) * w + m] + a[m * w + m + 1];
                            q = a[(m + 1) * w + m + 1] - z - r - s;
                            r = a[(m + 2) * w + m + 1];
                            s = T.Abs(p) + T.Abs(q) + T.Abs(r);
                            p = p / s;
                            q = q / s;
                            r = r / s;

                            if (m == l)
                                break;

                            u = T.Abs(a[m * w + m - 1]) * (T.Abs(q) + T.Abs(r));
                            v = T.Abs(p) * (T.Abs(a[(m - 1) * w + m - 1]) + T.Abs(z) + T.Abs(a[(m + 1) * w + m + 1]));

                            if (u + v == v)
                                break;
                        }

                        for (Int32 i = m + 2; i <= nn; i++)
                        {
                            a[i * w + i - 2] = T.Zero;

                            if (i != m + 2)
                                a[i * w + i - 3] = T.Zero;
                        }

                        // The double QR step on the rows from l to nn and the columns from m to nn.
                        for (Int32 k = m; k <= nn - 1; k++)
                        {
                            if (k != m)
                            {
                                p = a[k * w + k - 1];
                                q = a[(k + 1) * w + k - 1];
                                r = T.Zero;

                                if (k != nn - 1)
                                    r = a[(k + 2) * w + k - 1];

                                x = T.Abs(p) + T.Abs(q) + T.Abs(r);
                                if (x != T.Zero)
                                {
                                    p = p / x;
                                    q = q / x;
                                    r = r / x;
                                }
                            }

                            s = __Sign(T.Sqrt(p * p + q * q + r * r), p);

                            if (s != T.Zero)
                            {
                                if (k == m)
                                {
                                    if (l != m)
                                        a[k * w + k - 1] = -a[k * w + k - 1];
                                }
                                else
                                {
                                    a[k * w + k - 1] = -s * x;
                                }

                                p = p + s;
                                x = p / s;
                                y = q / s;
                                z = r / s;
                                q = q / p;
                                r = r / p;

                                for (Int32 j = k; j <= nn; j++)
                                {
                                    p = a[k * w + j] + q * a[(k + 1) * w + j];

                                    if (k != nn - 1)
                                    {
                                        p = p + r * a[(k + 2) * w + j];
                                        a[(k + 2) * w + j] = a[(k + 2) * w + j] - p * z;
                                    }

                                    a[(k + 1) * w + j] = a[(k + 1) * w + j] - p * y;
                                    a[k * w + j] = a[k * w + j] - p * x;
                                }

                                Int32 last = nn < k + 3? nn : k + 3;

                                for (Int32 i = l; i <= last; i++)
                                {
                                    p = x * a[i * w + k] + y * a[i * w + k + 1];

                                    if (k != nn - 1)
                                    {
                                        p = p + z * a[i * w + k + 2];
                                        a[i * w + k + 2] = a[i * w + k + 2] - p * r;
                                    }

                                    a[i * w + k + 1] = a[i * w + k + 1] - p * q;
                                    a[i * w + k] = a[i * w + k] - p;
                                }
                            }
                        }
                    }
                }
            }
            while (l < nn - 1);
        }
    }

    // The same two steps for Double, with pointers (no check of the indexes, no generic arithmetic).
    private static Double __SignDouble(Double magnitude, Double sign) => sign >= 0? Math.Abs(magnitude) : -Math.Abs(magnitude);

    private static Void __HessenbergDouble(Ptr<Double> a, Int32 n, Int32 w)
    {
        for (Int32 m = 2; m < n; m++)
        {
            Double x = 0.0;
            Int32 i = m;

            for (Int32 j = m; j <= n; j++)
            {
                if (Math.Abs(a[j * w + m - 1]) > Math.Abs(x))
                {
                    x = a[j * w + m - 1];
                    i = j;
                }
            }

            if (i != m)
            {
                for (Int32 j = m - 1; j <= n; j++)
                {
                    Double swap = a[i * w + j];
                    a[i * w + j] = a[m * w + j];
                    a[m * w + j] = swap;
                }

                for (Int32 j = 1; j <= n; j++)
                {
                    Double swap = a[j * w + i];
                    a[j * w + i] = a[j * w + m];
                    a[j * w + m] = swap;
                }
            }

            if (x != 0.0)
            {
                for (i = m + 1; i <= n; i++)
                {
                    Double y = a[i * w + m - 1];
                    if (y == 0.0)
                        continue;

                    y = y / x;
                    a[i * w + m - 1] = y;

                    for (Int32 j = m; j <= n; j++)
                        a[i * w + j] = a[i * w + j] - y * a[m * w + j];

                    for (Int32 j = 1; j <= n; j++)
                        a[j * w + m] = a[j * w + m] + y * a[j * w + i];
                }
            }
        }

        // The multipliers that were kept under the subdiagonal are not a part of the matrix.
        for (Int32 i = 3; i <= n; i++)
            for (Int32 j = 1; j <= i - 2; j++)
                a[i * w + j] = 0.0;
    }

    private static Void __QRDouble(Ptr<Double> a, Int32 n, Int32 w, Ptr<Double> wr, Ptr<Double> wi)
    {
        Double half = 0.5, shiftScale = 0.75, shiftWeight = -0.4375;
        Double anorm = 0.0;

        for (Int32 i = 1; i <= n; i++)
            for (Int32 j = Math.Max(i - 1, 1); j <= n; j++)
                anorm = anorm + Math.Abs(a[i * w + j]);

        Int32 nn = n;
        Double t = 0.0;
        Double z = 0.0, y = 0.0, x = 0.0, ww = 0.0, v = 0.0, u = 0.0, s = 0.0, r = 0.0, q = 0.0, p = 0.0;

        while (nn >= 1)
        {
            Int32 its = 0;
            Int32 l;

            do
            {
                // A small item of the subdiagonal splits the matrix.
                for (l = nn; l >= 2; l--)
                {
                    s = Math.Abs(a[(l - 1) * w + l - 1]) + Math.Abs(a[l * w + l]);
                    if (s == 0.0)
                        s = anorm;

                    if (Math.Abs(a[l * w + l - 1]) + s == s)
                    {
                        a[l * w + l - 1] = 0.0;
                        break;
                    }
                }

                x = a[nn * w + nn];

                if (l == nn)
                {
                    // One root.
                    wr[nn - 1] = x + t;
                    wi[nn - 1] = 0.0;
                    nn--;
                }
                else
                {
                    y = a[(nn - 1) * w + nn - 1];
                    ww = a[nn * w + nn - 1] * a[(nn - 1) * w + nn];

                    if (l == nn - 1)
                    {
                        // Two roots: real, or a pair of complex ones.
                        p = half * (y - x);
                        q = p * p + ww;
                        z = Math.Sqrt(Math.Abs(q));
                        x = x + t;

                        if (q >= 0.0)
                        {
                            z = p + __SignDouble(z, p);
                            wr[nn - 2] = x + z;
                            wr[nn - 1] = x + z;

                            if (z != 0.0)
                                wr[nn - 1] = x - ww / z;

                            wi[nn - 2] = 0.0;
                            wi[nn - 1] = 0.0;
                        }
                        else
                        {
                            wr[nn - 2] = x + p;
                            wr[nn - 1] = x + p;
                            wi[nn - 1] = z;
                            wi[nn - 2] = -z;
                        }

                        nn -= 2;
                    }
                    else
                    {
                        if (its == 60)
                            throw new InvalidOperationException("the QR algorithm does not converge");

                        // An exceptional shift.
                        if (its == 10 || its == 20)
                        {
                            t = t + x;
                            for (Int32 i = 1; i <= nn; i++)
                                a[i * w + i] = a[i * w + i] - x;

                            s = Math.Abs(a[nn * w + nn - 1]) + Math.Abs(a[(nn - 1) * w + nn - 2]);
                            x = shiftScale * s;
                            y = x;
                            ww = shiftWeight * s * s;
                        }

                        its++;

                        // The row where the double shift starts.
                        Int32 m;
                        for (m = nn - 2; m >= l; m--)
                        {
                            z = a[m * w + m];
                            r = x - z;
                            s = y - z;
                            p = (r * s - ww) / a[(m + 1) * w + m] + a[m * w + m + 1];
                            q = a[(m + 1) * w + m + 1] - z - r - s;
                            r = a[(m + 2) * w + m + 1];
                            s = Math.Abs(p) + Math.Abs(q) + Math.Abs(r);
                            p = p / s;
                            q = q / s;
                            r = r / s;

                            if (m == l)
                                break;

                            u = Math.Abs(a[m * w + m - 1]) * (Math.Abs(q) + Math.Abs(r));
                            v = Math.Abs(p) * (Math.Abs(a[(m - 1) * w + m - 1]) + Math.Abs(z) + Math.Abs(a[(m + 1) * w + m + 1]));

                            if (u + v == v)
                                break;
                        }

                        for (Int32 i = m + 2; i <= nn; i++)
                        {
                            a[i * w + i - 2] = 0.0;

                            if (i != m + 2)
                                a[i * w + i - 3] = 0.0;
                        }

                        // The double QR step on the rows from l to nn and the columns from m to nn.
                        for (Int32 k = m; k <= nn - 1; k++)
                        {
                            if (k != m)
                            {
                                p = a[k * w + k - 1];
                                q = a[(k + 1) * w + k - 1];
                                r = 0.0;

                                if (k != nn - 1)
                                    r = a[(k + 2) * w + k - 1];

                                x = Math.Abs(p) + Math.Abs(q) + Math.Abs(r);
                                if (x != 0.0)
                                {
                                    p = p / x;
                                    q = q / x;
                                    r = r / x;
                                }
                            }

                            s = __SignDouble(Math.Sqrt(p * p + q * q + r * r), p);

                            if (s != 0.0)
                            {
                                if (k == m)
                                {
                                    if (l != m)
                                        a[k * w + k - 1] = -a[k * w + k - 1];
                                }
                                else
                                {
                                    a[k * w + k - 1] = -s * x;
                                }

                                p = p + s;
                                x = p / s;
                                y = q / s;
                                z = r / s;
                                q = q / p;
                                r = r / p;

                                for (Int32 j = k; j <= nn; j++)
                                {
                                    p = a[k * w + j] + q * a[(k + 1) * w + j];

                                    if (k != nn - 1)
                                    {
                                        p = p + r * a[(k + 2) * w + j];
                                        a[(k + 2) * w + j] = a[(k + 2) * w + j] - p * z;
                                    }

                                    a[(k + 1) * w + j] = a[(k + 1) * w + j] - p * y;
                                    a[k * w + j] = a[k * w + j] - p * x;
                                }

                                Int32 last = nn < k + 3? nn : k + 3;

                                for (Int32 i = l; i <= last; i++)
                                {
                                    p = x * a[i * w + k] + y * a[i * w + k + 1];

                                    if (k != nn - 1)
                                    {
                                        p = p + z * a[i * w + k + 2];
                                        a[i * w + k + 2] = a[i * w + k + 2] - p * r;
                                    }

                                    a[i * w + k + 1] = a[i * w + k + 1] - p * q;
                                    a[i * w + k] = a[i * w + k] - p;
                                }
                            }
                        }
                    }
                }
            }
            while (l < nn - 1);
        }
    }

    private Int32 __n;
    private T[] __real;
    private T[] __imaginary;
    private T[] __matrix;
    private T[][] __vectors;
}

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The eigenvalues of a square matrix: the real parts and the imaginary parts (in an Eigenvalues<T>).
    public static Eigenvalues<T> Eigen<T>(NDArray<T> a) where T : IFloatingPointIeee754<T> => new Eigenvalues<T>(a);
}
