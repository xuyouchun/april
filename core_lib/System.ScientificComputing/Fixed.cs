/*
 *  System.ScientificComputing.dll
 *
 *  Vec<T, N> and Mat<T, R, C>: vectors and matrices whose sizes are in their types (Mat<Double, 3, 4> has 3 rows and 4 columns). They are values (the
 *  items are inline in the variable, not in the heap, not collected), so they are for the small ones: the sizes go from 1 to 32. The sizes that do not
 *  fit are mistakes of the compiler: a product needs the columns of the first to be the rows of the second (Mat<T, R, K> * Mat<T, K, C>), the sum needs
 *  the same sizes. For the big ones, and the sizes that are known when the program runs, NDArray<T> is the type.
 */

import System;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public struct Vec<T, Int32 N> : IStringable
    where T : INumberBase<T>
    where N >= 1 and N <= 32
{
    typedef TSelf = Vec<T, N>;

    public static Int32 Length => N;

    public static TSelf Zero => new TSelf();

    public static TSelf Fill(T value)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = value;

        return result;
    }

    // The vector of the items of the array (it has N items).
    public static TSelf FromArray(T[] items)
    {
        if (items.Length != N)
            throw new ArgumentException("the vector has " + N + " items, the array has " + items.Length);

        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = items[k];

        return result;
    }

    public T this[Int32 index]
    {
        get
        {
            if ((UInt32)index >= (UInt32)N)
                throw new OutOfRangeException();

            return __items[index];
        }
        set
        {
            if ((UInt32)index >= (UInt32)N)
                throw new OutOfRangeException();

            __items[index] = value;
        }
    }

    public static TSelf operator +(TSelf a, TSelf b)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = a.__items[k] + b.__items[k];

        return result;
    }

    public static TSelf operator -(TSelf a, TSelf b)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = a.__items[k] - b.__items[k];

        return result;
    }

    public static TSelf operator -(TSelf a)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = -a.__items[k];

        return result;
    }

    // The items are multiplied by the number.
    public static TSelf operator *(TSelf a, T scale)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = a.__items[k] * scale;

        return result;
    }

    public static TSelf operator *(T scale, TSelf a) => a * scale;

    public static TSelf operator /(TSelf a, T scale)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < N; k++)
            result.__items[k] = a.__items[k] / scale;

        return result;
    }

    public T Dot(TSelf other)
    {
        T total = T.Zero;
        for (Int32 k = 0; k < N; k++)
            total = total + __items[k] * other.__items[k];

        return total;
    }

    public T LengthSquared() => Dot(this);

    public T Sum()
    {
        T total = T.Zero;
        for (Int32 k = 0; k < N; k++)
            total = total + __items[k];

        return total;
    }

    public Boolean Equals(TSelf other)
    {
        for (Int32 k = 0; k < N; k++)
        {
            if (!(__items[k] == other.__items[k]))
                return false;
        }

        return true;
    }

    public NDArray<T> ToNDArray()
    {
        NDArray<T> result = new NDArray<T>(N);
        for (Int32 k = 0; k < N; k++)
            result[k] = __items[k];

        return result;
    }

    public String ToString()
    {
        Text.StringBuilder sb = new Text.StringBuilder();
        sb.Append('<');

        for (Int32 k = 0; k < N; k++)
        {
            if (k > 0)
                sb.Append(", ");

            sb.Append("" + __items[k]);
        }

        sb.Append('>');
        return sb.ToString();
    }

    private T __items[N];
}

////////// ////////// ////////// ////////// //////////

public struct Mat<T, Int32 R, Int32 C> : IStringable
    where T : INumberBase<T>
    where R >= 1 and R <= 32 and C >= 1 and C <= 32
{
    typedef TSelf = Mat<T, R, C>;

    public static Int32 Rows => R;

    public static Int32 Columns => C;

    public static TSelf Zero => new TSelf();

    public static TSelf Fill(T value)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < R * C; k++)
            result.__items[k] = value;

        return result;
    }

    // The matrix that has 1 on its diagonal (the rows and the columns are the same number).
    public static TSelf Identity()
    {
        if (R != C)
            throw new InvalidOperationException("the identity is a square matrix");

        TSelf result = new TSelf();
        for (Int32 k = 0; k < R; k++)
            result.__items[k * C + k] = T.One;

        return result;
    }

    // The matrix of the items of the array, row by row (it has R * C items).
    public static TSelf FromArray(T[] items)
    {
        if (items.Length != R * C)
            throw new ArgumentException("the matrix has " + R * C + " items, the array has " + items.Length);

        TSelf result = new TSelf();
        for (Int32 k = 0; k < R * C; k++)
            result.__items[k] = items[k];

        return result;
    }

    public T this[Int32 i, Int32 j]
    {
        get
        {
            if ((UInt32)i >= (UInt32)R || (UInt32)j >= (UInt32)C)
                throw new OutOfRangeException();

            return __items[i * C + j];
        }
        set
        {
            if ((UInt32)i >= (UInt32)R || (UInt32)j >= (UInt32)C)
                throw new OutOfRangeException();

            __items[i * C + j] = value;
        }
    }

    public static TSelf operator +(TSelf a, TSelf b)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < R * C; k++)
            result.__items[k] = a.__items[k] + b.__items[k];

        return result;
    }

    public static TSelf operator -(TSelf a, TSelf b)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < R * C; k++)
            result.__items[k] = a.__items[k] - b.__items[k];

        return result;
    }

    public static TSelf operator -(TSelf a)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < R * C; k++)
            result.__items[k] = -a.__items[k];

        return result;
    }

    public static TSelf operator *(TSelf a, T scale)
    {
        TSelf result = new TSelf();
        for (Int32 k = 0; k < R * C; k++)
            result.__items[k] = a.__items[k] * scale;

        return result;
    }

    public static TSelf operator *(T scale, TSelf a) => a * scale;

    // The rows are the columns of the other matrix.
    public Mat<T, C, R> Transpose()
    {
        Mat<T, C, R> result = new Mat<T, C, R>();

        for (Int32 i = 0; i < R; i++)
            for (Int32 j = 0; j < C; j++)
                result[j, i] = __items[i * C + j];

        return result;
    }

    public Vec<T, C> Row(Int32 i)
    {
        Vec<T, C> result = new Vec<T, C>();
        for (Int32 j = 0; j < C; j++)
            result[j] = this[i, j];

        return result;
    }

    public Vec<T, R> Column(Int32 j)
    {
        Vec<T, R> result = new Vec<T, R>();
        for (Int32 i = 0; i < R; i++)
            result[i] = this[i, j];

        return result;
    }

    public Boolean Equals(TSelf other)
    {
        for (Int32 k = 0; k < R * C; k++)
        {
            if (!(__items[k] == other.__items[k]))
                return false;
        }

        return true;
    }

    public NDArray<T> ToNDArray()
    {
        NDArray<T> result = new NDArray<T>(R, C);
        for (Int32 i = 0; i < R; i++)
            for (Int32 j = 0; j < C; j++)
                result[i, j] = __items[i * C + j];

        return result;
    }

    public String ToString()
    {
        Text.StringBuilder sb = new Text.StringBuilder();
        sb.Append('[');

        for (Int32 i = 0; i < R; i++)
        {
            if (i > 0)
                sb.Append(",\n");

            sb.Append('[');
            for (Int32 j = 0; j < C; j++)
            {
                if (j > 0)
                    sb.Append(", ");

                sb.Append("" + __items[i * C + j]);
            }

            sb.Append(']');
        }

        sb.Append(']');
        return sb.ToString();
    }

    private T __items[R * C];
}

////////// ////////// ////////// ////////// //////////

// The products: their sizes come from the sizes of the matrices (the columns of the first are the rows of the second), so they are methods that have
// the sizes as their own params.
public static class FixedExtensions
{
    // Mat<R, K> times Mat<K, C> is Mat<R, C>.
    public static Mat<T, R, C> Multiply<T, Int32 R, Int32 K, Int32 C>(this Mat<T, R, K> a, Mat<T, K, C> b) where T : INumberBase<T>
        where R >= 1 and R <= 32 and K >= 1 and K <= 32 and C >= 1 and C <= 32
    {
        Mat<T, R, C> result = new Mat<T, R, C>();

        for (Int32 i = 0; i < R; i++)
        {
            for (Int32 j = 0; j < C; j++)
            {
                T total = T.Zero;
                for (Int32 k = 0; k < K; k++)
                    total = total + a[i, k] * b[k, j];

                result[i, j] = total;
            }
        }

        return result;
    }

    // Mat<R, C> times Vec<C> is Vec<R>.
    public static Vec<T, R> Multiply<T, Int32 R, Int32 C>(this Mat<T, R, C> a, Vec<T, C> v) where T : INumberBase<T>
        where R >= 1 and R <= 32 and C >= 1 and C <= 32
    {
        Vec<T, R> result = new Vec<T, R>();

        for (Int32 i = 0; i < R; i++)
        {
            T total = T.Zero;
            for (Int32 j = 0; j < C; j++)
                total = total + a[i, j] * v[j];

            result[i] = total;
        }

        return result;
    }
}
