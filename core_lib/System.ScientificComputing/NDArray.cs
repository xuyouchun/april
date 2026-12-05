/*
 *  System.ScientificComputing.dll
 *
 *  NDArray<T>: an array of any number of dimensions (its shape) of numbers, in the memory of an array of the language. It is a view: the
 *  transposition, a slice, a row, a reshape of an array that has its items one after the other are other views of the same data, no copy. The items are
 *  found by the strides (the distance in the data between two items of a dimension), the first dimension changes the slowest (row major).
 *  The operators + - * / work on the items (the shapes are broadcast, as NumPy does it), the product of matrices is LinearAlgebra.MatMul.
 */

import System;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class NDArray<T> : IStringable where T : INumberBase<T>
{
    // An array of the shape, its items are zero.
    public NDArray(params Int32[] shape)
    {
        __shape = ShapeHelper.Copy(shape);
        __strides = ShapeHelper.Strides(__shape);
        __data = new T[ShapeHelper.Count(__shape)];
        __offset = 0;
    }

    internal NDArray(T[] data, Int32 offset, Int32[] shape, Int32[] strides)
    {
        __data = data;
        __offset = offset;
        __shape = shape;
        __strides = strides;
    }

    ////////// ////////// ////////// ////////// //////////
    // Making an array

    public static NDArray<T> Zeros(params Int32[] shape) => new NDArray<T>(shape);

    public static NDArray<T> Full(T value, params Int32[] shape)
    {
        NDArray<T> result = new NDArray<T>(shape);
        result.Fill(value);
        return result;
    }

    public static NDArray<T> Ones(params Int32[] shape) => Full(T.One, shape);

    // The square matrix that has 1 on its diagonal.
    public static NDArray<T> Identity(Int32 size)
    {
        NDArray<T> result = new NDArray<T>(size, size);

        for (Int32 k = 0; k < size; k++)
            result.__data[k * size + k] = T.One;

        return result;
    }

    // The numbers 0, 1, 2 ... count - 1.
    public static NDArray<T> Range(Int32 count)
    {
        NDArray<T> result = new NDArray<T>(count);

        for (Int32 k = 0; k < count; k++)
            result.__data[k] = T.CreateChecked(k);

        return result;
    }

    // The array that has the items of the data (it is not copied: a change of an item is a change of the array that was given), in the shape.
    public static NDArray<T> FromArray(T[] data, params Int32[] shape)
    {
        if (data == null)
            throw new ArgumentException("the data is null");

        if (ShapeHelper.Count(shape) != data.Length)
            throw new ArgumentException("the shape " + ShapeHelper.Text(shape) + " does not have the " + data.Length + " items of the data");

        Int32[] copy = ShapeHelper.Copy(shape);
        return new NDArray<T>(data, 0, copy, ShapeHelper.Strides(copy));
    }

    // A matrix of the rows (they have the same length).
    public static NDArray<T> FromRows(T[][] rows)
    {
        Int32 columns = rows.Length == 0? 0 : rows[0].Length;
        NDArray<T> result = new NDArray<T>(rows.Length, columns);

        for (Int32 i = 0; i < rows.Length; i++)
        {
            if (rows[i].Length != columns)
                throw new ArgumentException("the rows have not the same length");

            for (Int32 j = 0; j < columns; j++)
                result.__data[i * columns + j] = rows[i][j];
        }

        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // The shape

    // The number of dimensions: 0 for a scalar, 1 for a vector, 2 for a matrix.
    public Int32 Rank => __shape.Length;

    // The number of items.
    public Int32 Length => ShapeHelper.Count(__shape);

    // The number of items of a dimension.
    public Int32 Dimension(Int32 axis)
    {
        if (axis < 0 || axis >= __shape.Length)
            throw new OutOfRangeException();

        return __shape[axis];
    }

    public Int32[] Shape => ShapeHelper.Copy(__shape);

    // A logical array is the result of a comparison (or of & | !) of the language `sci`: as an index it tells the items that are taken (a mask), and not their places. The
    // arrays that are made from it (a sum, a copy) are not logical.
    public Boolean IsLogical => __logical;

    public NDArray<T> AsLogical()
    {
        __logical = true;
        return this;
    }

    public Int32 Rows => __shape.Length >= 1? __shape[0] : 1;

    public Int32 Columns => __shape.Length >= 2? __shape[1] : 1;

    // Whether the items are one after the other in the data (the array is made of a part of it that starts at the offset).
    public Boolean IsContiguous => ShapeHelper.IsContiguous(__shape, __strides);

    ////////// ////////// ////////// ////////// //////////
    // The items

    private Int32 __At(Int32 i, Int32 axis)
    {
        if ((UInt32)i >= (UInt32)__shape[axis])
            throw new OutOfRangeException();

        return i * __strides[axis];
    }

    public T this[Int32 i]
    {
        get
        {
            if (__shape.Length != 1)
                throw new ArgumentException("the array has " + __shape.Length + " dimensions, not 1");

            return __data[__offset + __At(i, 0)];
        }
        set
        {
            if (__shape.Length != 1)
                throw new ArgumentException("the array has " + __shape.Length + " dimensions, not 1");

            __data[__offset + __At(i, 0)] = value;
        }
    }

    public T this[Int32 i, Int32 j]
    {
        get
        {
            if (__shape.Length != 2)
                throw new ArgumentException("the array has " + __shape.Length + " dimensions, not 2");

            return __data[__offset + __At(i, 0) + __At(j, 1)];
        }
        set
        {
            if (__shape.Length != 2)
                throw new ArgumentException("the array has " + __shape.Length + " dimensions, not 2");

            __data[__offset + __At(i, 0) + __At(j, 1)] = value;
        }
    }

    public T this[Int32 i, Int32 j, Int32 k]
    {
        get
        {
            if (__shape.Length != 3)
                throw new ArgumentException("the array has " + __shape.Length + " dimensions, not 3");

            return __data[__offset + __At(i, 0) + __At(j, 1) + __At(k, 2)];
        }
        set
        {
            if (__shape.Length != 3)
                throw new ArgumentException("the array has " + __shape.Length + " dimensions, not 3");

            __data[__offset + __At(i, 0) + __At(j, 1) + __At(k, 2)] = value;
        }
    }

    // The item that the indices give (one for each dimension).
    public T Get(params Int32[] indices) => __data[__IndexOf(indices)];

    public Void Set(T value, params Int32[] indices)
    {
        __data[__IndexOf(indices)] = value;
    }

    private Int32 __IndexOf(Int32[] indices)
    {
        if (indices.Length != __shape.Length)
            throw new ArgumentException("the array has " + __shape.Length + " dimensions, " + indices.Length + " indices were given");

        Int32 position = __offset;
        for (Int32 axis = 0; axis < indices.Length; axis++)
            position += __At(indices[axis], axis);

        return position;
    }

    public Void Fill(T value)
    {
        if (IsPlain)
        {
            Int32 total = Length;
            for (Int32 k = 0; k < total; k++)
                __data[__offset + k] = value;

            return;
        }

        Int32[] position = new Int32[__shape.Length];
        Int32 count = Length;
        Int32 at = __offset;

        for (Int32 n = 0; n < count; n++)
        {
            __data[at] = value;
            at = Advance(position, at);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Views and copies

    // The same items in another shape: a view when the items are one after the other, a copy when they are not. One dimension can be -1: what is left.
    public NDArray<T> Reshape(params Int32[] shape)
    {
        Int32[] target = ShapeHelper.Copy(shape);
        Int32 unknown = -1, known = 1;

        for (Int32 k = 0; k < target.Length; k++)
        {
            if (target[k] == -1 && unknown < 0)
                unknown = k;
            else
                known *= target[k];
        }

        if (unknown >= 0)
        {
            if (known == 0 || Length % known != 0)
                throw new ArgumentException("the " + Length + " items do not fit the shape " + ShapeHelper.Text(shape));

            target[unknown] = Length / known;
        }

        if (ShapeHelper.Count(target) != Length)
            throw new ArgumentException("the " + Length + " items do not fit the shape " + ShapeHelper.Text(target));

        NDArray<T> source = IsContiguous? this : Copy();
        return new NDArray<T>(source.__data, source.__offset, target, ShapeHelper.Strides(target));
    }

    // The matrix that has the rows as columns (a view).
    public NDArray<T> Transpose()
    {
        Int32 rank = __shape.Length;
        Int32[] axes = new Int32[rank];

        for (Int32 k = 0; k < rank; k++)
            axes[k] = rank - 1 - k;

        return Transpose(axes);
    }

    // The dimensions in the order of the axes (a view).
    public NDArray<T> Transpose(Int32[] axes)
    {
        if (axes.Length != __shape.Length)
            throw new ArgumentException("the axes are not the dimensions of the array");

        Int32[] shape = new Int32[axes.Length];
        Int32[] strides = new Int32[axes.Length];
        Boolean[] used = new Boolean[axes.Length];

        for (Int32 k = 0; k < axes.Length; k++)
        {
            if (axes[k] < 0 || axes[k] >= axes.Length || used[axes[k]])
                throw new ArgumentException("the axes are not the dimensions of the array");

            used[axes[k]] = true;
            shape[k] = __shape[axes[k]];
            strides[k] = __strides[axes[k]];
        }

        return new NDArray<T>(__data, __offset, shape, strides);
    }

    // The items from start, count of them, one every step, of a dimension (a view).
    public NDArray<T> Slice(Int32 axis, Int32 start, Int32 count, Int32 step = 1)
    {
        if (axis < 0 || axis >= __shape.Length)
            throw new OutOfRangeException();

        if (step < 1 || start < 0 || count < 0 || (count > 0 && start + (count - 1) * step >= __shape[axis]))
            throw new OutOfRangeException();

        Int32[] shape = ShapeHelper.Copy(__shape);
        Int32[] strides = ShapeHelper.Copy(__strides);

        shape[axis] = count;
        strides[axis] = __strides[axis] * step;

        return new NDArray<T>(__data, __offset + start * __strides[axis], shape, strides);
    }

    // The item i of the first dimension: the row of a matrix (a view of one dimension less).
    public NDArray<T> Row(Int32 i) => __Index(0, i);

    // The item j of the second dimension: the column of a matrix (a view).
    public NDArray<T> Column(Int32 j) => __Index(1, j);

    private NDArray<T> __Index(Int32 axis, Int32 i)
    {
        if (axis >= __shape.Length)
            throw new ArgumentException("the array has not the dimension " + axis);

        if ((UInt32)i >= (UInt32)__shape[axis])
            throw new OutOfRangeException();

        Int32[] shape = new Int32[__shape.Length - 1];
        Int32[] strides = new Int32[__shape.Length - 1];

        for (Int32 k = 0, m = 0; k < __shape.Length; k++)
        {
            if (k == axis)
                continue;

            shape[m] = __shape[k];
            strides[m] = __strides[k];
            m++;
        }

        return new NDArray<T>(__data, __offset + i * __strides[axis], shape, strides);
    }

    // The items in a new array, one after the other.
    public NDArray<T> Copy()
    {
        NDArray<T> result = new NDArray<T>(__shape);
        __CopyTo(result.__data);
        return result;
    }

    // The items, one after the other (in the order of the shape), in a new array of the language.
    public T[] ToArray()
    {
        T[] result = new T[Length];
        __CopyTo(result);
        return result;
    }

    private Void __CopyTo(T[] target)
    {
        Int32 count = Length;

        if (IsPlain)
        {
            for (Int32 k = 0; k < count; k++)
                target[k] = __data[__offset + k];

            return;
        }

        Int32[] position = new Int32[__shape.Length];
        Int32 at = __offset;

        for (Int32 n = 0; n < count; n++)
        {
            target[n] = __data[at];
            at = Advance(position, at);
        }
    }

    // Moves the position to the next item (the last dimension first); returns the place of that item in the data.
    internal Int32 Advance(Int32[] position, Int32 at)
    {
        for (Int32 axis = __shape.Length - 1; axis >= 0; axis--)
        {
            position[axis]++;
            at += __strides[axis];

            if (position[axis] < __shape[axis])
                return at;

            at -= __strides[axis] * __shape[axis];
            position[axis] = 0;
        }

        return at;
    }

    // The items are one after the other: the loops of the kernels can run over them.
    internal Boolean IsPlain => IsContiguous;

    internal T[] Data => __data;

    internal Int32 Offset => __offset;

    internal Int32[] StridesOf => __strides;

    internal Int32[] ShapeOf => __shape;

    ////////// ////////// ////////// ////////// //////////
    // Operators

    private static NDArray<T> __Binary(Int32 op, NDArray<T> a, NDArray<T> b)
    {
        Int32[] shape = ShapeHelper.Broadcast(a.__shape, b.__shape);
        NDArray<T> result = new NDArray<T>(shape);
        Int32 count = result.Length;

        if (count == 0)
            return result;

        if (ShapeHelper.Equal(a.__shape, b.__shape) && a.IsPlain && b.IsPlain)
        {
            Kernels.Binary(op, result.__data, 0, a.__data, a.__offset, b.__data, b.__offset, count);
            return result;
        }

        // A scalar (one item) and an array that has its items one after the other.
        if (b.Length == 1 && a.IsPlain && ShapeHelper.Equal(shape, a.__shape))
        {
            Kernels.BinaryScalar(op, result.__data, 0, a.__data, a.__offset, b.__data[b.__offset], false, count);
            return result;
        }

        if (a.Length == 1 && b.IsPlain && ShapeHelper.Equal(shape, b.__shape))
        {
            Kernels.BinaryScalar(op, result.__data, 0, b.__data, b.__offset, a.__data[a.__offset], true, count);
            return result;
        }

        // The other cases: the strides of the dimensions that are broadcast are 0.
        Int32[] sa = ShapeHelper.BroadcastStrides(a.__shape, a.__strides, shape);
        Int32[] sb = ShapeHelper.BroadcastStrides(b.__shape, b.__strides, shape);
        Int32[] position = new Int32[shape.Length];
        Int32 oa = a.__offset, ob = b.__offset;

        for (Int32 n = 0; n < count; n++)
        {
            result.__data[n] = Kernels.Apply(op, a.__data[oa], b.__data[ob]);

            for (Int32 axis = shape.Length - 1; axis >= 0; axis--)
            {
                position[axis]++;
                oa += sa[axis];
                ob += sb[axis];

                if (position[axis] < shape[axis])
                    break;

                oa -= sa[axis] * shape[axis];
                ob -= sb[axis] * shape[axis];
                position[axis] = 0;
            }
        }

        return result;
    }

    private static NDArray<T> __Scalar(T value) => FromArray(new T[] { value });

    public static NDArray<T> operator +(NDArray<T> a, NDArray<T> b) => __Binary(Kernels.Add, a, b);

    public static NDArray<T> operator -(NDArray<T> a, NDArray<T> b) => __Binary(Kernels.Subtract, a, b);

    // The product of the items (the product of matrices is LinearAlgebra.MatMul).
    public static NDArray<T> operator *(NDArray<T> a, NDArray<T> b) => __Binary(Kernels.Multiply, a, b);

    public static NDArray<T> operator /(NDArray<T> a, NDArray<T> b) => __Binary(Kernels.Divide, a, b);

    public static NDArray<T> operator +(NDArray<T> a, T b) => __Binary(Kernels.Add, a, __Scalar(b));

    public static NDArray<T> operator -(NDArray<T> a, T b) => __Binary(Kernels.Subtract, a, __Scalar(b));

    public static NDArray<T> operator *(NDArray<T> a, T b) => __Binary(Kernels.Multiply, a, __Scalar(b));

    public static NDArray<T> operator /(NDArray<T> a, T b) => __Binary(Kernels.Divide, a, __Scalar(b));

    public static NDArray<T> operator +(T a, NDArray<T> b) => __Binary(Kernels.Add, __Scalar(a), b);

    public static NDArray<T> operator -(T a, NDArray<T> b) => __Binary(Kernels.Subtract, __Scalar(a), b);

    public static NDArray<T> operator *(T a, NDArray<T> b) => __Binary(Kernels.Multiply, __Scalar(a), b);

    public static NDArray<T> operator /(T a, NDArray<T> b) => __Binary(Kernels.Divide, __Scalar(a), b);

    public static NDArray<T> operator -(NDArray<T> a) => __Binary(Kernels.Subtract, __Scalar(T.Zero), a);

    ////////// ////////// ////////// ////////// //////////
    // Reductions

    // The sum of all the items.
    public T Sum()
    {
        if (IsPlain)
            return Kernels.Sum(__data, __offset, Length);

        T total = T.Zero;
        Int32[] position = new Int32[__shape.Length];
        Int32 count = Length;
        Int32 at = __offset;

        for (Int32 n = 0; n < count; n++)
        {
            total = total + __data[at];
            at = Advance(position, at);
        }

        return total;
    }

    // The sums along a dimension: an array that has not it.
    public NDArray<T> Sum(Int32 axis)
    {
        if (axis < 0 || axis >= __shape.Length)
            throw new OutOfRangeException();

        Int32[] shape = new Int32[__shape.Length - 1];
        Int32[] strides = new Int32[__shape.Length - 1];

        for (Int32 k = 0, m = 0; k < __shape.Length; k++)
        {
            if (k == axis)
                continue;

            shape[m] = __shape[k];
            strides[m] = __strides[k];
            m++;
        }

        NDArray<T> result = new NDArray<T>(shape);
        Int32 count = result.Length;
        Int32 length = __shape[axis], step = __strides[axis];
        Int32[] position = new Int32[shape.Length];
        Int32 at = __offset;

        for (Int32 n = 0; n < count; n++)
        {
            T total = T.Zero;

            if (step == 1)
            {
                total = Kernels.Sum(__data, at, length);
            }
            else
            {
                for (Int32 k = 0; k < length; k++)
                    total = total + __data[at + k * step];
            }

            result.__data[n] = total;

            for (Int32 d = shape.Length - 1; d >= 0; d--)
            {
                position[d]++;
                at += strides[d];

                if (position[d] < shape[d])
                    break;

                at -= strides[d] * shape[d];
                position[d] = 0;
            }
        }

        return result;
    }

    public T Mean() => Sum() / T.CreateChecked(Length);

    public NDArray<T> Mean(Int32 axis) => Sum(axis) / T.CreateChecked(__shape[axis]);

    ////////// ////////// ////////// ////////// //////////
    // Comparison, text

    // Whether the arrays have the same shape and the same items.
    public Boolean Equals(NDArray<T> other)
    {
        if (other == null || !ShapeHelper.Equal(__shape, other.__shape))
            return false;

        Int32 count = Length;
        Int32[] pa = new Int32[__shape.Length], pb = new Int32[__shape.Length];
        Int32 oa = __offset, ob = other.__offset;

        for (Int32 n = 0; n < count; n++)
        {
            if (!(__data[oa] == other.__data[ob]))
                return false;

            oa = Advance(pa, oa);
            ob = other.Advance(pb, ob);
        }

        return true;
    }

    public String ToString()
    {
        Text.StringBuilder sb = new Text.StringBuilder();
        __Write(sb, 0, __offset);
        return sb.ToString();
    }

    private Void __Write(Text.StringBuilder sb, Int32 axis, Int32 at)
    {
        if (axis == __shape.Length)
        {
            sb.Append("" + __data[at]);
            return;
        }

        sb.Append('[');

        for (Int32 k = 0; k < __shape[axis]; k++)
        {
            if (k > 0)
                sb.Append(axis == __shape.Length - 1? ", " : ",\n");

            __Write(sb, axis + 1, at + k * __strides[axis]);
        }

        sb.Append(']');
    }

    private Boolean __logical;
    private T[] __data;
    private Int32 __offset;
    private Int32[] __shape;
    private Int32[] __strides;
}
