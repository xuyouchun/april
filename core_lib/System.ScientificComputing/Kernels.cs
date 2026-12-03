/*
 *  System.ScientificComputing.dll
 *
 *  Kernels: the loops over the items that are one after the other, where the time is spent. They use pointers (Ptr<Double>, Ptr<Single>: one load or
 *  store for an item, no check of the index, the loops are the ones of C) for the types that are the most used, and the operators of the generic
 *  math (T.operator +) for the others. A kernel takes the arrays and the offsets of the first items, not pointers: the pointer is made in the kernel,
 *  and the array is kept alive by the method while the pointer is used.
 */

import System;

using System;
using System.Numerics;
using System.Runtime;
using System.Threading.Loom;

////////// ////////// ////////// ////////// //////////

internal static class Kernels
{
    // The operations of the elementwise kernels.
    public const Int32 Add = 0;
    public const Int32 Subtract = 1;
    public const Int32 Multiply = 2;
    public const Int32 Divide = 3;

    // The value of a Double that a generic param is (T is Double): the bits are read at the address of the variable.
    public static Double AsDouble<T>(T value)
    {
        return Ptr.AddressOfAny(ref value).As<Double>().Value;
    }

    public static Single AsSingle<T>(T value)
    {
        return Ptr.AddressOfAny(ref value).As<Single>().Value;
    }

    // The T that a Double is (T is Double).
    public static T FromDouble<T>(Double value)
    {
        T result = default(T);
        Ptr.AddressOfAny(ref result).As<Double>().Value = value;
        return result;
    }

    // The result of an operation of two numbers.
    public static T Apply<T>(Int32 op, T x, T y) where T : INumberBase<T>
    {
        switch (op)
        {
            case Add:       return x + y;
            case Subtract:  return x - y;
            case Multiply:  return x * y;
            default:        return x / y;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Elementwise: r[k] = a[k] op b[k]

    // The items that a part has at least: a loop over fewer items is not shared (the time of the threads is more than the time of the items).
    private const Int32 __PartItems = 65536;

    // The parts that the items of an elementwise loop are shared in (1: the loop is not parallel). The result is the same whatever the
    // parts are: each item is made by its own operation.
    private static Int32 __Parts(Int32 n)
    {
        return n >= 2 * __PartItems? Math.Min(n / __PartItems, Environment.ProcessorCount) : 1;
    }

    public static Void Binary<T>(Int32 op, T[] r, Int32 ro, T[] a, Int32 ao, T[] b, Int32 bo, Int32 n) where T : INumberBase<T>
    {
        Int32 parts = __Parts(n);
        if (parts <= 1)
        {
            __Binary(op, r, ro, a, ao, b, bo, n);
            return;
        }

        Int32 size = (n + parts - 1) / parts;

        <%lm for part in 0 .. parts par
        {
            Int32 begin = part * size;
            Int32 length = Math.Min(n, begin + size) - begin;

            if (length > 0)
                __Binary(op, r, ro + begin, a, ao + begin, b, bo + begin, length);
        } %>;
    }

    private static Void __Binary<T>(Int32 op, T[] r, Int32 ro, T[] a, Int32 ao, T[] b, Int32 bo, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return;

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> pr = Ptr.AddressOfAny(ref r[ro]).As<Double>();
            Ptr<Double> pa = Ptr.AddressOfAny(ref a[ao]).As<Double>();
            Ptr<Double> pb = Ptr.AddressOfAny(ref b[bo]).As<Double>();

            switch (op)
            {
                case Add:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] + pb[k];
                    break;

                case Subtract:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] - pb[k];
                    break;

                case Multiply:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] * pb[k];
                    break;

                default:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] / pb[k];
                    break;
            }

            return;
        }

        if (typeof(T) == typeof(Single))
        {
            Ptr<Single> pr = Ptr.AddressOfAny(ref r[ro]).As<Single>();
            Ptr<Single> pa = Ptr.AddressOfAny(ref a[ao]).As<Single>();
            Ptr<Single> pb = Ptr.AddressOfAny(ref b[bo]).As<Single>();

            switch (op)
            {
                case Add:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] + pb[k];
                    break;

                case Subtract:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] - pb[k];
                    break;

                case Multiply:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] * pb[k];
                    break;

                default:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] / pb[k];
                    break;
            }

            return;
        }

        switch (op)
        {
            case Add:
                for (Int32 k = 0; k < n; k++) r[ro + k] = a[ao + k] + b[bo + k];
                break;

            case Subtract:
                for (Int32 k = 0; k < n; k++) r[ro + k] = a[ao + k] - b[bo + k];
                break;

            case Multiply:
                for (Int32 k = 0; k < n; k++) r[ro + k] = a[ao + k] * b[bo + k];
                break;

            default:
                for (Int32 k = 0; k < n; k++) r[ro + k] = a[ao + k] / b[bo + k];
                break;
        }
    }

    // r[k] = a[k] op s (scalar on the right), or s op a[k] (on the left).
    public static Void BinaryScalar<T>(Int32 op, T[] r, Int32 ro, T[] a, Int32 ao, T s, Boolean scalarFirst, Int32 n) where T : INumberBase<T>
    {
        Int32 parts = __Parts(n);
        if (parts <= 1)
        {
            __BinaryScalar(op, r, ro, a, ao, s, scalarFirst, n);
            return;
        }

        Int32 size = (n + parts - 1) / parts;

        <%lm for part in 0 .. parts par
        {
            Int32 begin = part * size;
            Int32 length = Math.Min(n, begin + size) - begin;

            if (length > 0)
                __BinaryScalar(op, r, ro + begin, a, ao + begin, s, scalarFirst, length);
        } %>;
    }

    private static Void __BinaryScalar<T>(Int32 op, T[] r, Int32 ro, T[] a, Int32 ao, T s, Boolean scalarFirst, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return;

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> pr = Ptr.AddressOfAny(ref r[ro]).As<Double>();
            Ptr<Double> pa = Ptr.AddressOfAny(ref a[ao]).As<Double>();
            Double d = AsDouble(s);

            switch (op)
            {
                case Add:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] + d;
                    break;

                case Subtract:
                    if (scalarFirst)
                        for (Int32 k = 0; k < n; k++) pr[k] = d - pa[k];
                    else
                        for (Int32 k = 0; k < n; k++) pr[k] = pa[k] - d;
                    break;

                case Multiply:
                    for (Int32 k = 0; k < n; k++) pr[k] = pa[k] * d;
                    break;

                default:
                    if (scalarFirst)
                        for (Int32 k = 0; k < n; k++) pr[k] = d / pa[k];
                    else
                        for (Int32 k = 0; k < n; k++) pr[k] = pa[k] / d;
                    break;
            }

            return;
        }

        // (Not a c ? x : y of two calls: for a T that is a struct the compiler gives a wrong value.)
        if (scalarFirst)
        {
            for (Int32 k = 0; k < n; k++)
                r[ro + k] = Apply(op, s, a[ao + k]);
        }
        else
        {
            for (Int32 k = 0; k < n; k++)
                r[ro + k] = Apply(op, a[ao + k], s);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Reductions, vectors

    public static T Sum<T>(T[] a, Int32 ao, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return T.Zero;

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> p = Ptr.AddressOfAny(ref a[ao]).As<Double>();
            Double s = 0;
            for (Int32 k = 0; k < n; k++) s += p[k];

            return FromDouble<T>(s);
        }

        T total = T.Zero;
        for (Int32 k = 0; k < n; k++)
            total = total + a[ao + k];

        return total;
    }

    // The sum of the products: the dot product of two vectors of n items that are one after the other.
    public static T Dot<T>(T[] a, Int32 ao, T[] b, Int32 bo, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return T.Zero;

        if (typeof(T) == typeof(Double))
        {
            // A long vector: the library of C (BLAS) does it, when it is there.
            Double native;
            if (Blas.TryDot(a, ao, b, bo, n, out native))
                return FromDouble<T>(native);

            Ptr<Double> pa = Ptr.AddressOfAny(ref a[ao]).As<Double>();
            Ptr<Double> pb = Ptr.AddressOfAny(ref b[bo]).As<Double>();

            // Four sums: the additions do not wait one for the other.
            Double s0 = 0, s1 = 0, s2 = 0, s3 = 0;
            Int32 k = 0;

            for (; k + 4 <= n; k += 4)
            {
                s0 += pa[k] * pb[k];
                s1 += pa[k + 1] * pb[k + 1];
                s2 += pa[k + 2] * pb[k + 2];
                s3 += pa[k + 3] * pb[k + 3];
            }

            for (; k < n; k++)
                s0 += pa[k] * pb[k];

            Double sum = (s0 + s1) + (s2 + s3);
            return FromDouble<T>(sum);
        }

        T total = T.Zero;
        for (Int32 k = 0; k < n; k++)
            total = total + a[ao + k] * b[bo + k];

        return total;
    }

    // y[k] += alpha * x[k]
    public static Void Axpy<T>(T[] y, Int32 yo, T[] x, Int32 xo, T alpha, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return;

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> py = Ptr.AddressOfAny(ref y[yo]).As<Double>();
            Ptr<Double> px = Ptr.AddressOfAny(ref x[xo]).As<Double>();
            Double a = AsDouble(alpha);

            for (Int32 k = 0; k < n; k++)
                py[k] += a * px[k];

            return;
        }

        if (typeof(T) == typeof(Single))
        {
            Ptr<Single> py = Ptr.AddressOfAny(ref y[yo]).As<Single>();
            Ptr<Single> px = Ptr.AddressOfAny(ref x[xo]).As<Single>();
            Single a = AsSingle(alpha);

            for (Int32 k = 0; k < n; k++)
                py[k] += a * px[k];

            return;
        }

        for (Int32 k = 0; k < n; k++)
            y[yo + k] = y[yo + k] + alpha * x[xo + k];
    }

    // x[k] *= alpha
    public static Void Scale<T>(T[] x, Int32 xo, T alpha, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return;

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> px = Ptr.AddressOfAny(ref x[xo]).As<Double>();
            Double a = AsDouble(alpha);

            for (Int32 k = 0; k < n; k++)
                px[k] *= a;

            return;
        }

        for (Int32 k = 0; k < n; k++)
            x[xo + k] = x[xo + k] * alpha;
    }

    ////////// ////////// ////////// ////////// //////////
    // Rotations, the machine

    // The plane rotation of two vectors of n items: x' = c x - s y, y' = s x + c y.
    public static Void Rotate<T>(T[] x, Int32 xo, T[] y, Int32 yo, T c, T s, Int32 n) where T : INumberBase<T>
    {
        if (n <= 0)
            return;

        if (typeof(T) == typeof(Double))
        {
            Ptr<Double> px = Ptr.AddressOfAny(ref x[xo]).As<Double>();
            Ptr<Double> py = Ptr.AddressOfAny(ref y[yo]).As<Double>();
            Double cc = AsDouble(c), ss = AsDouble(s);

            for (Int32 k = 0; k < n; k++)
            {
                Double xv = px[k], yv = py[k];
                px[k] = cc * xv - ss * yv;
                py[k] = ss * xv + cc * yv;
            }

            return;
        }

        for (Int32 k = 0; k < n; k++)
        {
            T xv = x[xo + k], yv = y[yo + k];
            x[xo + k] = c * xv - s * yv;
            y[yo + k] = s * xv + c * yv;
        }
    }

    // The absolute value as a Double (the modulus of a Complex): it orders the items that are not ordered by themselves (the pivots of the LU decomposition).
    private static TTo __ToDouble<TTo, TFrom>(TFrom value) where TTo : INumberBase<TTo> where TFrom : INumberBase<TFrom> => TTo.CreateChecked(value);

    public static Double Modulus<T>(T value) where T : INumberBase<T>
    {
        if (typeof(T) == typeof(Double))
            return Math.Abs((Double)(Object)value);

        if (typeof(T) == typeof(Complex))
            return ((Complex)(Object)value).Magnitude;

        return __ToDouble<Double, T>(T.Abs(value));
    }

    // The smallest number that makes 1 + e different from 1 (2^-52 for Double, 2^-23 for Single).
    public static T Epsilon<T>() where T : IFloatingPointIeee754<T>
    {
        T two = T.One + T.One;
        T e = T.One;

        while (T.One + e / two != T.One)
            e = e / two;

        return e;
    }

    ////////// ////////// ////////// ////////// //////////
    // Matrix product

    // c (m x n, row major, ldc) += a (m x p, lda) * b (p x n, ldb) for the rows from first to last: each row of c is made of the rows of b, that are
    // multiplied by an item of a and added (the loops i, k, j: the items that are read are one after the other). The rows of b are used by blocks, so that
    // they stay in the cache while the rows of c take them.
    public static Void GemmRows<T>(T[] c, Int32 co, Int32 ldc, T[] a, Int32 ao, Int32 lda, T[] b, Int32 bo, Int32 ldb,
                                   Int32 first, Int32 last, Int32 p, Int32 n) where T : INumberBase<T>
    {
        const Int32 block = 64;

        if (typeof(T) == typeof(Double))
        {
            __GemmRowsDouble(Ptr.AddressOfAny(ref c[co]).As<Double>(), ldc, Ptr.AddressOfAny(ref a[ao]).As<Double>(), lda, Ptr.AddressOfAny(ref b[bo]).As<Double>(), ldb,
                             first, last, p, n);
            return;
        }

        for (Int32 k0 = 0; k0 < p; k0 += block)
        {
            Int32 k1 = Math.Min(k0 + block, p);

            for (Int32 i = first; i < last; i++)
            {
                for (Int32 k = k0; k < k1; k++)
                    Axpy(c, co + i * ldc, b, bo + k * ldb, a[ao + i * lda + k], n);
            }
        }
    }

    // The rows first .. last of C += A B for Double: the rows of B are taken 4 by 4 (a row of C is read and written once for 4 rows of B), the columns by blocks that stay in the cache.
    private static Void __GemmRowsDouble(Ptr<Double> c, Int32 ldc, Ptr<Double> a, Int32 lda, Ptr<Double> b, Int32 ldb, Int32 first, Int32 last, Int32 p, Int32 n)
    {
        const Int32 kBlock = 128, jBlock = 512;

        for (Int32 j0 = 0; j0 < n; j0 += jBlock)
        {
            Int32 j1 = Math.Min(j0 + jBlock, n);

            for (Int32 k0 = 0; k0 < p; k0 += kBlock)
            {
                Int32 k1 = Math.Min(k0 + kBlock, p);

                for (Int32 i = first; i < last; i++)
                {
                    Ptr<Double> ci = c + i * ldc, ai = a + i * lda;
                    Int32 k = k0;

                    for (; k + 3 < k1; k += 4)
                    {
                        Double a0 = ai[k], a1 = ai[k + 1], a2 = ai[k + 2], a3 = ai[k + 3];
                        Ptr<Double> b0 = b + k * ldb, b1 = b0 + ldb, b2 = b1 + ldb, b3 = b2 + ldb;

                        for (Int32 j = j0; j < j1; j++)
                            ci[j] += a0 * b0[j] + a1 * b1[j] + a2 * b2[j] + a3 * b3[j];
                    }

                    for (; k < k1; k++)
                    {
                        Double a0 = ai[k];
                        Ptr<Double> b0 = b + k * ldb;

                        for (Int32 j = j0; j < j1; j++)
                            ci[j] += a0 * b0[j];
                    }
                }
            }
        }
    }
}
