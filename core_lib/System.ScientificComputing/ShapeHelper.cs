/*
 *  System.ScientificComputing.dll
 *
 *  ShapeHelper: the shapes and the strides of the arrays (the number of items of each dimension, and the distance in the data from one item of a
 *  dimension to the next one). The first dimension is the one that changes the slowest (row major, as C and NumPy have it).
 */

import System;

using System;

////////// ////////// ////////// ////////// //////////

internal static class ShapeHelper
{
    // The number of items of an array of the shape: 1 for no dimension (a scalar).
    public static Int32 Count(Int32[] shape)
    {
        Int64 count = 1;

        for (Int32 k = 0; k < shape.Length; k++)
        {
            if (shape[k] < 0)
                throw new ArgumentException("a dimension cannot be negative");

            count *= shape[k];
            if (count > 2147483647)
                throw new ArgumentException("the array has too many items");
        }

        return (Int32)count;
    }

    // The strides of an array that has its items one after the other, the last dimension first.
    public static Int32[] Strides(Int32[] shape)
    {
        Int32[] strides = new Int32[shape.Length];
        Int32 stride = 1;

        for (Int32 k = shape.Length - 1; k >= 0; k--)
        {
            strides[k] = stride;
            stride *= shape[k] > 0? shape[k] : 1;
        }

        return strides;
    }

    public static Int32[] Copy(Int32[] values)
    {
        Int32[] result = new Int32[values.Length];

        for (Int32 k = 0; k < values.Length; k++)
            result[k] = values[k];

        return result;
    }

    public static Boolean Equal(Int32[] a, Int32[] b)
    {
        if (a.Length != b.Length)
            return false;

        for (Int32 k = 0; k < a.Length; k++)
        {
            if (a[k] != b[k])
                return false;
        }

        return true;
    }

    // The shape that the two shapes give when they are broadcast: the dimensions are compared from the last one, they are the same, or one of them is 1.
    public static Int32[] Broadcast(Int32[] a, Int32[] b)
    {
        Int32 rank = Math.Max(a.Length, b.Length);
        Int32[] result = new Int32[rank];

        for (Int32 k = 0; k < rank; k++)
        {
            Int32 da = k < rank - a.Length? 1 : a[k - (rank - a.Length)];
            Int32 db = k < rank - b.Length? 1 : b[k - (rank - b.Length)];

            if (da != db && da != 1 && db != 1)
                throw new ArgumentException("the shapes cannot be broadcast together");

            result[k] = da == 1? db : da;
        }

        return result;
    }

    // The strides that read an array of the shape and the strides as if it had the shape that is the result of a broadcast (0 for a dimension that is repeated).
    public static Int32[] BroadcastStrides(Int32[] shape, Int32[] strides, Int32[] target)
    {
        Int32 rank = target.Length;
        Int32[] result = new Int32[rank];

        for (Int32 k = 0; k < rank; k++)
        {
            Int32 source = k - (rank - shape.Length);
            result[k] = source < 0 || (shape[source] == 1 && target[k] != 1)? 0 : strides[source];
        }

        return result;
    }

    // Whether the items are one after the other, in the order of the shape.
    public static Boolean IsContiguous(Int32[] shape, Int32[] strides)
    {
        Int32 expected = 1;

        for (Int32 k = shape.Length - 1; k >= 0; k--)
        {
            if (shape[k] != 1 && strides[k] != expected)
                return false;

            expected *= shape[k];
        }

        return true;
    }

    public static String Text(Int32[] shape)
    {
        Text.StringBuilder sb = new Text.StringBuilder();
        sb.Append('(');

        for (Int32 k = 0; k < shape.Length; k++)
        {
            if (k > 0)
                sb.Append(", ");

            sb.Append(shape[k].ToString());
        }

        sb.Append(shape.Length == 1? ",)" : ")");
        return sb.ToString();
    }
}
