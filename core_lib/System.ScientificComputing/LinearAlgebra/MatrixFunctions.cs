/*
 *  System.ScientificComputing.dll
 *
 *  The norms of a matrix (1, infinity) and the condition numbers that come from them (the exact one and the estimate of Hager and Higham, that needs only some solutions of
 *  systems), the Kronecker product, the matrix power, the functions of a matrix (the exponential by the Pade approximation of the degree 13 with the scaling and the squaring,
 *  the square root by the iteration of Denman and Beavers, the logarithm by the inverse scaling and squaring), and the solvers of the triangular, the tridiagonal and the banded
 *  matrices.
 */

import System;

namespace LinearAlgebra;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public static partial class Linalg
{
    // The 1-norm of a matrix: the largest sum of the moduli of a column.
    public static T Norm1<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckMatrix(a);

        T best = T.Zero;
        for (Int32 j = 0; j < a.Dimension(1); j++)
        {
            T sum = T.Zero;
            for (Int32 i = 0; i < a.Dimension(0); i++)
                sum += T.Abs(a[i, j]);

            if (sum > best)
                best = sum;
        }

        return best;
    }

    // The infinity norm of a matrix: the largest sum of the moduli of a row.
    public static T NormInf<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckMatrix(a);

        T best = T.Zero;
        for (Int32 i = 0; i < a.Dimension(0); i++)
        {
            T sum = T.Zero;
            for (Int32 j = 0; j < a.Dimension(1); j++)
                sum += T.Abs(a[i, j]);

            if (sum > best)
                best = sum;
        }

        return best;
    }

    // The condition number for the 1-norm: |A|1 |A^-1|1 (the inverse is calculated; infinity for a matrix that is singular).
    public static T Condition1<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        LU<T> lu = new LU<T>(a);
        if (lu.IsSingular)
            return T.PositiveInfinity;

        return Norm1(a) * Norm1(lu.Inverse());
    }

    // The estimate of the condition number for the 1-norm: the algorithm of Hager (improved by Higham) finds |A^-1|1 with the solutions of some systems with A and A^T, without the
    // inverse. It is a lower bound, and in practice it is within a factor of 3 of the exact one.
    public static T ConditionEstimate1<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        Int32 n = a.Dimension(0);
        LU<T> lu = new LU<T>(a);
        if (lu.IsSingular)
            return T.PositiveInfinity;

        LU<T> lut = new LU<T>(a.Transpose().Copy());
        NDArray<T> x = NDArray<T>.Full(T.One / T.CreateChecked(n), n);
        T estimate = T.Zero;
        Int32 previous = -1;

        for (Int32 iteration = 0; iteration < 5; iteration++)
        {
            NDArray<T> y = lu.Solve(x);

            T norm = T.Zero;
            for (Int32 i = 0; i < n; i++)
                norm += T.Abs(y[i]);

            if (iteration > 0 && norm <= estimate)
                break;

            estimate = norm;

            NDArray<T> sign = new NDArray<T>(n);
            for (Int32 i = 0; i < n; i++)
                sign[i] = y[i] < T.Zero? -T.One : T.One;

            NDArray<T> z = lut.Solve(sign);

            Int32 best = 0;
            T largest = T.Abs(z[0]), inner = T.Zero;
            for (Int32 i = 0; i < n; i++)
            {
                inner += z[i] * x[i];
                if (T.Abs(z[i]) > largest)
                {
                    largest = T.Abs(z[i]);
                    best = i;
                }
            }

            if (iteration > 0 && (largest <= inner || best == previous))
                break;

            previous = best;
            x = new NDArray<T>(n);
            x[best] = T.One;
        }

        return Norm1(a) * estimate;
    }

    // The condition number for the infinity norm (the inverse is calculated).
    public static T ConditionInf<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        LU<T> lu = new LU<T>(a);
        if (lu.IsSingular)
            return T.PositiveInfinity;

        return NormInf(a) * NormInf(lu.Inverse());
    }

    // The Kronecker product: the block (i, j) of the result is a[i, j] * b.
    public static NDArray<T> Kron<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T>
    {
        if (a.Rank != 2 || b.Rank != 2)
            throw new ArgumentException("the Kronecker product needs matrices");

        Int32 am = a.Dimension(0), an = a.Dimension(1), bm = b.Dimension(0), bn = b.Dimension(1);
        NDArray<T> result = new NDArray<T>(am * bm, an * bn);

        for (Int32 i = 0; i < am; i++)
        {
            for (Int32 j = 0; j < an; j++)
            {
                T factor = a[i, j];
                for (Int32 p = 0; p < bm; p++)
                    for (Int32 q = 0; q < bn; q++)
                        result[i * bm + p, j * bn + q] = factor * b[p, q];
            }
        }

        return result;
    }

    // A^k for an integer k (the inverse for a negative one), by the squaring.
    public static NDArray<T> MatrixPower<T>(NDArray<T> a, Int32 k) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        NDArray<T> baseValue = k < 0? Inverse(a) : a.Copy();
        Int32 e = k < 0? -k : k;
        NDArray<T> result = NDArray<T>.Identity(a.Dimension(0));

        while (e > 0)
        {
            if ((e & 1) != 0)
                result = MatMul(result, baseValue);

            e >>= 1;
            if (e > 0)
                baseValue = MatMul(baseValue, baseValue);
        }

        return result;
    }

    // The exponential of a matrix: the approximation of Pade of the degree 13, after A is scaled so that its 1-norm is small (and the result is squared as many times).
    public static NDArray<T> Expm<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        Int32 n = a.Dimension(0);
        Double norm = __Convert<Double, T>(Norm1(a));
        if (Double.IsNaN(norm) || Double.IsInfinity(norm))
            throw new ArgumentException("the matrix has an item that is not a finite number");

        Int32 s = 0;
        if (norm > 5.371920351148152)
            s = Math.Max(0, (Int32)Math.Ceiling(Math.Log(norm / 5.371920351148152) / Math.Log(2.0)));

        NDArray<T> scaled = s == 0? a.Copy() : a * T.CreateChecked(Math.Pow(2.0, -s));

        Double[] c = new Double[] { 64764752532480000.0, 32382376266240000.0, 7771770303897600.0, 1187353796428800.0, 129060195264000.0, 10559470521600.0, 670442572800.0,
                                    33522128640.0, 1323241920.0, 40840800.0, 960960.0, 16380.0, 182.0, 1.0 };

        NDArray<T> identity = NDArray<T>.Identity(n);
        NDArray<T> a2 = MatMul(scaled, scaled), a4 = MatMul(a2, a2), a6 = MatMul(a4, a2);

        NDArray<T> u1 = a6 * T.CreateChecked(c[13]) + a4 * T.CreateChecked(c[11]) + a2 * T.CreateChecked(c[9]);
        NDArray<T> u2 = MatMul(a6, u1) + a6 * T.CreateChecked(c[7]) + a4 * T.CreateChecked(c[5]) + a2 * T.CreateChecked(c[3]) + identity * T.CreateChecked(c[1]);
        NDArray<T> u = MatMul(scaled, u2);

        NDArray<T> v1 = a6 * T.CreateChecked(c[12]) + a4 * T.CreateChecked(c[10]) + a2 * T.CreateChecked(c[8]);
        NDArray<T> v = MatMul(a6, v1) + a6 * T.CreateChecked(c[6]) + a4 * T.CreateChecked(c[4]) + a2 * T.CreateChecked(c[2]) + identity * T.CreateChecked(c[0]);

        NDArray<T> result = Solve(v - u, v + u);
        for (Int32 k = 0; k < s; k++)
            result = MatMul(result, result);

        return result;
    }

    // The principal square root of a matrix (the one whose eigenvalues have a positive real part): the iteration of Denman and Beavers. The matrix must not have an eigenvalue that
    // is a negative real number or 0.
    public static NDArray<T> Sqrtm<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        Int32 n = a.Dimension(0);
        NDArray<T> y = a.Copy();
        NDArray<T> z = NDArray<T>.Identity(n);
        T half = T.One / (T.One + T.One);
        T tolerance = Kernels.Epsilon<T>() * T.CreateChecked(n) * T.CreateChecked(4);

        for (Int32 iteration = 0; iteration < 60; iteration++)
        {
            LU<T> ly = new LU<T>(y), lz = new LU<T>(z);
            if (ly.IsSingular || lz.IsSingular)
                throw new ArgumentException("the matrix has not a square root (it is singular)");

            NDArray<T> next = (y + lz.Inverse()) * half;
            NDArray<T> nextZ = (z + ly.Inverse()) * half;

            T change = Norm1(next - y), size = Norm1(next);
            y = next;
            z = nextZ;

            if (change <= tolerance * size)
                return y;
        }

        throw new ArgumentException("the iteration of the square root does not converge (the matrix has an eigenvalue that is a negative real number)");
    }

    // The principal logarithm of a matrix: the square roots are taken until the matrix is near the identity, then the series of log(1 + x), and the result is doubled as many times.
    public static NDArray<T> Logm<T>(NDArray<T> a) where T : IFloatingPointIeee754<T>
    {
        __CheckSquare(a);

        Int32 n = a.Dimension(0);
        NDArray<T> identity = NDArray<T>.Identity(n);
        NDArray<T> x = a.Copy();
        T limit = T.One / T.CreateChecked(4);
        Int32 k = 0;

        while (Norm1(x - identity) > limit)
        {
            if (k >= 60)
                throw new ArgumentException("the logarithm does not exist (the matrix has an eigenvalue that is a negative real number or 0)");

            x = Sqrtm(x);
            k++;
        }

        // log(1 + e) = e - e^2 / 2 + e^3 / 3 - ...
        NDArray<T> e = x - identity;
        NDArray<T> power = e.Copy();
        NDArray<T> sum = e.Copy();
        T eps = Kernels.Epsilon<T>() * T.CreateChecked(0.01);

        for (Int32 term = 2; term < 80; term++)
        {
            power = MatMul(power, e);
            T factor = T.One / T.CreateChecked(term);
            NDArray<T> add = power * factor;
            sum = (term & 1) == 0? sum - add : sum + add;

            if (Norm1(add) <= eps * Norm1(sum))
                break;
        }

        return sum * T.CreateChecked(Math.Pow(2.0, k));
    }

    // The x of T x = b for a triangular matrix T (lower or upper; with unit = true its diagonal is taken as 1, and is not read); b is a vector or a matrix that has the vectors as columns.
    public static NDArray<T> SolveTriangular<T>(NDArray<T> t, NDArray<T> b, Boolean lower, Boolean unit = false) where T : INumberBase<T>
    {
        if (t.Rank != 2 || t.Dimension(0) != t.Dimension(1))
            throw new ArgumentException("the system needs a matrix that is square");

        Int32 n = t.Dimension(0);
        if (b.Dimension(0) != n)
            throw new ArgumentException("the right side has not the size of the matrix");

        Boolean vector = b.Rank == 1;
        NDArray<T> x = vector? b.Copy().Reshape(n, 1) : b.Copy();
        Int32 columns = x.Dimension(1);

        for (Int32 step = 0; step < n; step++)
        {
            Int32 i = lower? step : n - 1 - step;

            for (Int32 c = 0; c < columns; c++)
            {
                T sum = x[i, c];
                if (lower)
                {
                    for (Int32 j = 0; j < i; j++)
                        sum -= t[i, j] * x[j, c];
                }
                else
                {
                    for (Int32 j = i + 1; j < n; j++)
                        sum -= t[i, j] * x[j, c];
                }

                if (!unit)
                {
                    if (t[i, i] == T.Zero)
                        throw new ArgumentException("the matrix is singular");

                    sum = sum / t[i, i];
                }

                x[i, c] = sum;
            }
        }

        return vector? x.Reshape(n) : x;
    }

    // The solution of a tridiagonal system: the sub diagonal (n - 1 items), the diagonal (n), the super diagonal (n - 1), the right side; the rows are exchanged when it is needed.
    public static NDArray<T> SolveTridiagonal<T>(NDArray<T> lower, NDArray<T> diagonal, NDArray<T> upper, NDArray<T> b) where T : IFloatingPointIeee754<T>
    {
        Int32 n = diagonal.Length;
        if (lower.Length != n - 1 || upper.Length != n - 1)
            throw new ArgumentException("the diagonals have not the sizes of a tridiagonal matrix");

        NDArray<T> a = new NDArray<T>(n, n);
        for (Int32 i = 0; i < n; i++)
        {
            a[i, i] = diagonal[i];
            if (i > 0)
                a[i, i - 1] = lower[i - 1];

            if (i < n - 1)
                a[i, i + 1] = upper[i];
        }

        return SolveBanded(a, 1, 1, b);
    }

    // The solution of a system whose matrix is banded (kl diagonals under the main one, ku above it; the items out of the band are not read): the elimination with the exchange of rows,
    // that costs n kl (kl + ku) instead of n^3.
    public static NDArray<T> SolveBanded<T>(NDArray<T> a, Int32 kl, Int32 ku, NDArray<T> b) where T : IFloatingPointIeee754<T>
    {
        if (a.Rank != 2 || a.Dimension(0) != a.Dimension(1))
            throw new ArgumentException("the system needs a matrix that is square");

        Int32 n = a.Dimension(0);
        if (kl < 0 || ku < 0)
            throw new ArgumentException("the number of the diagonals is negative");

        if (b.Dimension(0) != n)
            throw new ArgumentException("the right side has not the size of the matrix");

        Boolean vector = b.Rank == 1;
        NDArray<T> rhs = vector? b.Copy().Reshape(n, 1) : b.Copy();
        Int32 columns = rhs.Dimension(1);

        // The row r keeps the columns from r - kl: the item of the column j is at j - r + kl.
        Int32 width = 2 * kl + ku + 1;
        T[] rows = new T[n * width];
        for (Int32 r = 0; r < n; r++)
        {
            Int32 first = Math.Max(0, r - kl), stop = Math.Min(n - 1, r + ku);
            for (Int32 j = first; j <= stop; j++)
                rows[(r) * width + (j - r + kl)] = a[r, j];
        }

        for (Int32 i = 0; i < n; i++)
        {
            Int32 last = Math.Min(n - 1, i + kl);
            Int32 pivot = i;
            T best = T.Abs(rows[(i) * width + (kl)]);
            for (Int32 p = i + 1; p <= last; p++)
            {
                T candidate = T.Abs(rows[(p) * width + (i - p + kl)]);
                if (candidate > best)
                {
                    best = candidate;
                    pivot = p;
                }
            }

            if (best == T.Zero)
                throw new ArgumentException("the matrix is singular");

            Int32 reach = Math.Min(n - 1, i + kl + ku);
            if (pivot != i)
            {
                for (Int32 j = i; j <= reach; j++)
                {
                    T swap = rows[(i) * width + (j - i + kl)];
                    rows[(i) * width + (j - i + kl)] = rows[(pivot) * width + (j - pivot + kl)];
                    rows[(pivot) * width + (j - pivot + kl)] = swap;
                }

                for (Int32 c = 0; c < columns; c++)
                {
                    T swap = rhs[i, c];
                    rhs[i, c] = rhs[pivot, c];
                    rhs[pivot, c] = swap;
                }
            }

            T head = rows[(i) * width + (kl)];
            for (Int32 p = i + 1; p <= last; p++)
            {
                T below = rows[(p) * width + (i - p + kl)];
                if (below == T.Zero)
                    continue;

                T factor = below / head;
                rows[(p) * width + (i - p + kl)] = T.Zero;

                for (Int32 j = i + 1; j <= reach; j++)
                    rows[(p) * width + (j - p + kl)] -= factor * rows[(i) * width + (j - i + kl)];

                for (Int32 c = 0; c < columns; c++)
                    rhs[p, c] -= factor * rhs[i, c];
            }
        }

        for (Int32 i = n - 1; i >= 0; i--)
        {
            Int32 reach = Math.Min(n - 1, i + kl + ku);
            for (Int32 c = 0; c < columns; c++)
            {
                T sum = rhs[i, c];
                for (Int32 j = i + 1; j <= reach; j++)
                    sum -= rows[(i) * width + (j - i + kl)] * rhs[j, c];

                rhs[i, c] = sum / rows[(i) * width + (kl)];
            }
        }

        return vector? rhs.Reshape(n) : rhs;
    }

    private static TTo __Convert<TTo, TFrom>(TFrom value) where TTo : INumberBase<TTo> where TFrom : INumberBase<TFrom> => TTo.CreateChecked(value);

    private static Void __CheckMatrix<T>(NDArray<T> a) where T : INumberBase<T>
    {
        if (a.Rank != 2)
            throw new ArgumentException("a matrix is needed");
    }

    private static Void __CheckSquare<T>(NDArray<T> a) where T : INumberBase<T>
    {
        if (a.Rank != 2 || a.Dimension(0) != a.Dimension(1))
            throw new ArgumentException("a matrix that is square is needed");
    }
}
