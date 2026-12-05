/*
 *  System.ScientificComputing.dll
 *
 *  Sci: what the code of the language `sci` (<%sci A \ b %>, Language/Scientific.dialect) calls. A value of the language is a Double, or an
 *  NDArray<Double> (a vector, a matrix); the translation of a block is a chain of calls of this class, and the overloads of C# choose what each
 *  operator does for the values that it has: A * B is the product of matrices, A .* B the product of the items, A \ b solves A x = b, A' is the
 *  transpose, 0 .. n is the numbers from 0 to n - 1 (the indexes begin at 0 and the ranges do not have their end, as in the rest of the library).
 *
 *  An index of A[i, j] is a Double (one item, the dimension is gone), a range or a vector (the items that it tells), or `:` (all the items).
 */

import System;

using System;
using System.Numerics;
using System.ScientificComputing.LinearAlgebra;

////////// ////////// ////////// ////////// //////////

// The index `:` (all the items of a dimension).
public sealed class SciAll
{
    internal SciAll() { }
}

////////// ////////// ////////// ////////// //////////

public static partial class Sci
{
    ////////// The values

    // `:` in an index.
    public static SciAll Colon => new SciAll();

    // [1, 2, 3]
    public static NDArray<Double> Vector(params Double[] items) => NDArray<Double>.FromArray(items, items.Length);

    // 1, 2, 3 (a row of a matrix)
    public static Double[] Row(params Double[] items) => items;

    // [1, 2; 3, 4]
    public static NDArray<Double> Matrix(params Double[][] rows)
    {
        for (Int32 k = 1; k < rows.Length; k++)
        {
            if (rows[k].Length != rows[0].Length)
                throw new ArgumentException("the rows of the matrix have not the same number of items");
        }

        return NDArray<Double>.FromRows(rows);
    }

    // The value of an item of a literal [a, b; c, d]: a number is a vector of one item.
    public static NDArray<Double> V(Double x) => NDArray<Double>.FromArray(new Double[] { x }, 1);

    public static NDArray<Double> V(NDArray<Double> a) => a;

    // The items of a row of a literal, side by side. Vectors and numbers only: a vector. A matrix in it: a matrix that has the rows of the matrices; a vector that has as
    // many items is a column of it (and when the row has one row, a vector is a part of it).
    private static NDArray<T> __HCat<T>(NDArray<T>[] items) where T : INumberBase<T>
    {
        Int32 rows = 0;
        Int32 count = 0;

        for (Int32 k = 0; k < items.Length; k++)
        {
            if (items[k].Rank == 2)
            {
                if (rows != 0 && items[k].Rows != rows)
                    throw new ArgumentException("the items of a row have not the same number of rows: " + rows + " and " + items[k].Rows);

                rows = items[k].Rows;
            }
            else
            {
                count += items[k].Length;
            }
        }

        if (rows == 0)
        {
            T[] all = new T[count];
            Int32 at = 0;

            for (Int32 k = 0; k < items.Length; k++)
            {
                T[] part = items[k].ToArray();
                for (Int32 j = 0; j < part.Length; j++)
                    all[at++] = part[j];
            }

            return NDArray<T>.FromArray(all, all.Length);
        }

        // The width of the result.
        Int32 columns = 0;
        for (Int32 k = 0; k < items.Length; k++)
        {
            if (items[k].Rank == 2)
                columns += items[k].Columns;
            else if (items[k].Length == rows)
                columns += 1;
            else if (rows == 1)
                columns += items[k].Length;
            else
                throw new ArgumentException("a vector of " + items[k].Length + " items cannot be put by a matrix of " + rows + " rows");
        }

        NDArray<T> result = new NDArray<T>(rows, columns);
        Int32 column = 0;

        for (Int32 k = 0; k < items.Length; k++)
        {
            NDArray<T> item = items[k];

            if (item.Rank == 2)
            {
                for (Int32 i = 0; i < rows; i++)
                {
                    for (Int32 j = 0; j < item.Columns; j++)
                        result[i, column + j] = item[i, j];
                }

                column += item.Columns;
            }
            else if (item.Length == rows)
            {
                for (Int32 i = 0; i < rows; i++)
                    result[i, column] = item[i];

                column += 1;
            }
            else
            {
                for (Int32 j = 0; j < item.Length; j++)
                    result[0, column + j] = item[j];

                column += item.Length;
            }
        }

        return result;
    }

    // The rows of a literal, one under the other: vectors only: a matrix that has them as rows. A matrix in them: its rows, and the vectors with as many items are rows.
    private static NDArray<T> __VCat<T>(NDArray<T>[] rows) where T : INumberBase<T>
    {
        Int32 columns = -1;
        Int32 total = 0;

        for (Int32 k = 0; k < rows.Length; k++)
        {
            Int32 width = rows[k].Rank == 2? rows[k].Columns : -1;
            if (width >= 0)
            {
                if (columns >= 0 && columns != width)
                    throw new ArgumentException("the rows of the matrix have not the same number of items: " + columns + " and " + width);

                columns = width;
            }
        }

        if (columns < 0)
            columns = rows[0].Length;

        for (Int32 k = 0; k < rows.Length; k++)
        {
            if (rows[k].Rank == 2)
            {
                total += rows[k].Rows;
            }
            else
            {
                if (rows[k].Length != columns)
                    throw new ArgumentException("the rows of the matrix have not the same number of items: " + columns + " and " + rows[k].Length);

                total += 1;
            }
        }

        NDArray<T> result = new NDArray<T>(total, columns);
        Int32 row = 0;

        for (Int32 k = 0; k < rows.Length; k++)
        {
            if (rows[k].Rank == 2)
            {
                for (Int32 i = 0; i < rows[k].Rows; i++)
                {
                    for (Int32 j = 0; j < columns; j++)
                        result[row + i, j] = rows[k][i, j];
                }

                row += rows[k].Rows;
            }
            else
            {
                for (Int32 j = 0; j < columns; j++)
                    result[row, j] = rows[k][j];

                row += 1;
            }
        }

        return result;
    }

    // start .. stop : start, start + 1, ... the numbers that are less than stop.
    public static NDArray<Double> Range(Double start, Double stop) => Range(start, stop, 1.0);

    public static NDArray<Double> Range(Double start, Double stop, Double step)
    {
        if (step == 0.0)
            throw new ArgumentException("the step of a range is 0");

        Double span = (stop - start) / step;
        Int32 count = span > 0.0? (Int32)Math.Ceiling(span) : 0;

        Double[] items = new Double[count];
        for (Int32 k = 0; k < count; k++)
            items[k] = start + k * step;

        return NDArray<Double>.FromArray(items, count);
    }

    // n numbers from a to b (b is the last one).
    public static NDArray<Double> LinSpace(Double a, Double b, Double n)
    {
        Int32 count = __Int(n);
        Double[] items = new Double[count];

        for (Int32 k = 0; k < count; k++)
            items[k] = count == 1? b : a + (b - a) * k / (count - 1);

        return NDArray<Double>.FromArray(items, count);
    }

    public static NDArray<Double> Zeros(Double rows) => NDArray<Double>.Zeros(__Int(rows));

    public static NDArray<Double> Zeros(Double rows, Double columns) => NDArray<Double>.Zeros(__Int(rows), __Int(columns));

    public static NDArray<Double> Ones(Double rows) => NDArray<Double>.Ones(__Int(rows));

    public static NDArray<Double> Ones(Double rows, Double columns) => NDArray<Double>.Ones(__Int(rows), __Int(columns));

    public static NDArray<Double> Eye(Double size) => NDArray<Double>.Identity(__Int(size));

    ////////// The operators: + - .* ./ .^

    public static Double Add(Double a, Double b) => a + b;
    public static NDArray<Double> Add(NDArray<Double> a, NDArray<Double> b) => a + b;
    public static NDArray<Double> Add(NDArray<Double> a, Double b) => a + b;
    public static NDArray<Double> Add(Double a, NDArray<Double> b) => a + b;

    public static Double Sub(Double a, Double b) => a - b;
    public static NDArray<Double> Sub(NDArray<Double> a, NDArray<Double> b) => a - b;
    public static NDArray<Double> Sub(NDArray<Double> a, Double b) => a - b;
    public static NDArray<Double> Sub(Double a, NDArray<Double> b) => a - b;

    public static Double Neg(Double a) => -a;
    public static NDArray<Double> Neg(NDArray<Double> a) => -a;

    public static Double EMul(Double a, Double b) => a * b;
    public static NDArray<Double> EMul(NDArray<Double> a, NDArray<Double> b) => a * b;
    public static NDArray<Double> EMul(NDArray<Double> a, Double b) => a * b;
    public static NDArray<Double> EMul(Double a, NDArray<Double> b) => a * b;

    public static Double EDiv(Double a, Double b) => a / b;
    public static NDArray<Double> EDiv(NDArray<Double> a, NDArray<Double> b) => a / b;
    public static NDArray<Double> EDiv(NDArray<Double> a, Double b) => a / b;
    public static NDArray<Double> EDiv(Double a, NDArray<Double> b) => a / b;

    public static Double EPow(Double a, Double b) => Math.Pow(a, b);

    public static NDArray<Double> EPow(NDArray<Double> a, Double b)
    {
        Double[] items = a.ToArray();
        for (Int32 k = 0; k < items.Length; k++)
            items[k] = Math.Pow(items[k], b);

        return NDArray<Double>.FromArray(items, a.Shape);
    }

    public static NDArray<Double> EPow(Double a, NDArray<Double> b)
    {
        Double[] items = b.ToArray();
        for (Int32 k = 0; k < items.Length; k++)
            items[k] = Math.Pow(a, items[k]);

        return NDArray<Double>.FromArray(items, b.Shape);
    }

    public static NDArray<Double> EPow(NDArray<Double> a, NDArray<Double> b)
    {
        Double[] x = a.ToArray();
        Double[] y = b.ToArray();

        if (x.Length != y.Length)
            throw new ArgumentException("the arrays of .^ have not the same size");

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = Math.Pow(x[k], y[k]);

        return NDArray<Double>.FromArray(x, a.Shape);
    }

    ////////// The operators of the matrices: * / \ ^ '

    // A * B: the product of the matrices (a vector is a column), of two vectors (the dot product), or the scale of the items by a number.
    public static Double Times(Double a, Double b) => a * b;
    public static NDArray<Double> Times(NDArray<Double> a, Double b) => a * b;
    public static NDArray<Double> Times(Double a, NDArray<Double> b) => a * b;

    public static NDArray<Double> Times(NDArray<Double> a, NDArray<Double> b)
    {
        if (a.Rank == 1 && b.Rank == 1)
            throw new ArgumentException("the product of two vectors: use dot(a, b) for the dot product, or .* for the items");

        return Linalg.MatMul(a, b);
    }

    // A / b: the items divided by a number.
    public static Double Divide(Double a, Double b) => a / b;
    public static NDArray<Double> Divide(NDArray<Double> a, Double b) => a / b;

    public static NDArray<Double> Divide(Double a, NDArray<Double> b)
    {
        throw new ArgumentException("a number / an array: use ./ for the items");
    }

    public static NDArray<Double> Divide(NDArray<Double> a, NDArray<Double> b)
    {
        throw new ArgumentException("an array / an array: use ./ for the items, or \\ to solve a system");
    }

    // A \ b: the x of A x = b.
    public static Double LDiv(Double a, Double b) => b / a;
    public static NDArray<Double> LDiv(Double a, NDArray<Double> b) => b / a;
    public static NDArray<Double> LDiv(NDArray<Double> a, NDArray<Double> b) => Linalg.Solve(a, b);

    public static NDArray<Double> LDiv(NDArray<Double> a, Double b)
    {
        throw new ArgumentException("an array \\ a number: the system needs an array on the right");
    }

    // A ^ n: the power of a number, or of a square matrix by a whole number.
    public static Double Power(Double a, Double b) => Math.Pow(a, b);

    public static NDArray<Double> Power(NDArray<Double> a, Double b)
    {
        Int32 n = __Int(b);

        if (n < 0 || a.Rank != 2 || a.Rows != a.Columns)
            throw new ArgumentException("A ^ n needs a square matrix and a whole number that is not negative: use .^ for the items");

        NDArray<Double> result = NDArray<Double>.Identity(a.Rows);
        NDArray<Double> base_ = a;

        while (n > 0)
        {
            if ((n & 1) == 1)
                result = Linalg.MatMul(result, base_);

            n >>= 1;
            if (n > 0)
                base_ = Linalg.MatMul(base_, base_);
        }

        return result;
    }

    public static NDArray<Double> Power(Double a, NDArray<Double> b)
    {
        throw new ArgumentException("a number ^ an array: use .^ for the items");
    }

    // A'
    public static Double T(Double a) => a;

    public static NDArray<Double> T(NDArray<Double> a) => a.Transpose();

    ////////// The indexes: A[i], A[i, j]

    public static T Index<T>(NDArray<T> a, Double i) where T : INumberBase<T>
    {
        if (a.Rank != 1)
            throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        return a[__At(i, a.Length)];
    }

    // A[list] takes the items of the places of the list; A[mask] (the result of a comparison: v[v > 2]) takes the items where the mask is true. A matrix has a mask of its
    // shape (A[A > 0]), the items are taken by rows; the result is a vector.
    public static NDArray<T> Index<T>(NDArray<T> a, NDArray<Double> i) where T : INumberBase<T>
    {
        Int32[] list = __Places(a, i);
        T[] items = new T[list.Length];

        for (Int32 k = 0; k < list.Length; k++)
            items[k] = __Get(a, list[k]);

        return NDArray<T>.FromArray(items, items.Length);
    }

    public static NDArray<T> Index<T>(NDArray<T> a, SciAll i) where T : INumberBase<T> => a.Copy();

    public static T Index<T>(NDArray<T> a, Double i, Double j) where T : INumberBase<T>
    {
        __Matrix(a);
        return a[__At(i, a.Rows), __At(j, a.Columns)];
    }

    public static NDArray<T> Index<T>(NDArray<T> a, Double i, SciAll j) where T : INumberBase<T>
    {
        __Matrix(a);
        return __Gather(a, new Int32[] { __At(i, a.Rows) }, __Every(a.Columns)).Reshape(a.Columns);
    }

    public static NDArray<T> Index<T>(NDArray<T> a, SciAll i, Double j) where T : INumberBase<T>
    {
        __Matrix(a);
        return __Gather(a, __Every(a.Rows), new Int32[] { __At(j, a.Columns) }).Reshape(a.Rows);
    }

    public static NDArray<T> Index<T>(NDArray<T> a, Double i, NDArray<Double> j) where T : INumberBase<T>
    {
        __Matrix(a);
        Int32[] columns = __List(j, a.Columns);
        return __Gather(a, new Int32[] { __At(i, a.Rows) }, columns).Reshape(columns.Length);
    }

    public static NDArray<T> Index<T>(NDArray<T> a, NDArray<Double> i, Double j) where T : INumberBase<T>
    {
        __Matrix(a);
        Int32[] rows = __List(i, a.Rows);
        return __Gather(a, rows, new Int32[] { __At(j, a.Columns) }).Reshape(rows.Length);
    }

    public static NDArray<T> Index<T>(NDArray<T> a, NDArray<Double> i, NDArray<Double> j) where T : INumberBase<T>
    {
        __Matrix(a);
        return __Gather(a, __List(i, a.Rows), __List(j, a.Columns));
    }

    public static NDArray<T> Index<T>(NDArray<T> a, SciAll i, NDArray<Double> j) where T : INumberBase<T>
    {
        __Matrix(a);
        return __Gather(a, __Every(a.Rows), __List(j, a.Columns));
    }

    public static NDArray<T> Index<T>(NDArray<T> a, NDArray<Double> i, SciAll j) where T : INumberBase<T>
    {
        __Matrix(a);
        return __Gather(a, __List(i, a.Rows), __Every(a.Columns));
    }

    public static NDArray<T> Index<T>(NDArray<T> a, SciAll i, SciAll j) where T : INumberBase<T> => a.Copy();

    // `end` in A[end - 1]: the size of the dimension k of the array that has n indexes.
    public static Double Dim<T>(NDArray<T> a, Double k, Double n) where T : INumberBase<T>
    {
        if (n == 1.0)
            return a.Rank == 1? a.Length : throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        __Matrix(a);
        return k == 0.0? a.Rows : a.Columns;
    }

    ////////// The comparisons and the booleans: numbers give a Boolean, arrays give an array of 1 (true) and 0 (false)

    public static Boolean Eq(Double a, Double b) => a == b;
    public static Boolean Ne(Double a, Double b) => a != b;
    public static Boolean Lt(Double a, Double b) => a < b;
    public static Boolean Le(Double a, Double b) => a <= b;
    public static Boolean Gt(Double a, Double b) => a > b;
    public static Boolean Ge(Double a, Double b) => a >= b;

    public static NDArray<Double> Eq(NDArray<Double> a, NDArray<Double> b) => __Compare(0, a, b);
    public static NDArray<Double> Ne(NDArray<Double> a, NDArray<Double> b) => __Compare(1, a, b);
    public static NDArray<Double> Lt(NDArray<Double> a, NDArray<Double> b) => __Compare(2, a, b);
    public static NDArray<Double> Le(NDArray<Double> a, NDArray<Double> b) => __Compare(3, a, b);
    public static NDArray<Double> Gt(NDArray<Double> a, NDArray<Double> b) => __Compare(4, a, b);
    public static NDArray<Double> Ge(NDArray<Double> a, NDArray<Double> b) => __Compare(5, a, b);

    public static NDArray<Double> Eq(NDArray<Double> a, Double b) => __CompareNumber(0, a, b, false);
    public static NDArray<Double> Ne(NDArray<Double> a, Double b) => __CompareNumber(1, a, b, false);
    public static NDArray<Double> Lt(NDArray<Double> a, Double b) => __CompareNumber(2, a, b, false);
    public static NDArray<Double> Le(NDArray<Double> a, Double b) => __CompareNumber(3, a, b, false);
    public static NDArray<Double> Gt(NDArray<Double> a, Double b) => __CompareNumber(4, a, b, false);
    public static NDArray<Double> Ge(NDArray<Double> a, Double b) => __CompareNumber(5, a, b, false);

    public static NDArray<Double> Eq(Double a, NDArray<Double> b) => __CompareNumber(0, b, a, true);
    public static NDArray<Double> Ne(Double a, NDArray<Double> b) => __CompareNumber(1, b, a, true);
    public static NDArray<Double> Lt(Double a, NDArray<Double> b) => __CompareNumber(2, b, a, true);
    public static NDArray<Double> Le(Double a, NDArray<Double> b) => __CompareNumber(3, b, a, true);
    public static NDArray<Double> Gt(Double a, NDArray<Double> b) => __CompareNumber(4, b, a, true);
    public static NDArray<Double> Ge(Double a, NDArray<Double> b) => __CompareNumber(5, b, a, true);

    // a & b, a | b, !a: the items that are not 0 are true.
    public static Boolean And(Boolean a, Boolean b) => a && b;
    public static Boolean Or(Boolean a, Boolean b) => a || b;
    public static Boolean Not(Boolean a) => !a;

    public static NDArray<Double> And(NDArray<Double> a, NDArray<Double> b)
    {
        a = __Align(a, b);
        b = __Align(b, a);
        Double[] x = __Same(a, b);
        Double[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = (x[k] != 0.0 && y[k] != 0.0)? 1.0 : 0.0;

        return NDArray<Double>.FromArray(x, a.Shape).AsLogical();
    }

    public static NDArray<Double> Or(NDArray<Double> a, NDArray<Double> b)
    {
        a = __Align(a, b);
        b = __Align(b, a);
        Double[] x = __Same(a, b);
        Double[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = (x[k] != 0.0 || y[k] != 0.0)? 1.0 : 0.0;

        return NDArray<Double>.FromArray(x, a.Shape).AsLogical();
    }

    public static NDArray<Double> Not(NDArray<Double> a)
    {
        Double[] x = a.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = x[k] == 0.0? 1.0 : 0.0;

        return NDArray<Double>.FromArray(x, a.Shape).AsLogical();
    }

    // Whether one item is true, whether all the items are, the numbers of the true items (of a matrix: by rows), whether the arrays are the same.
    public static Boolean Any(NDArray<Double> a)
    {
        Double[] x = a.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] != 0.0)
                return true;
        }

        return false;
    }

    public static Boolean All(NDArray<Double> a)
    {
        Double[] x = a.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] == 0.0)
                return false;
        }

        return true;
    }

    public static NDArray<Double> Find(NDArray<Double> a)
    {
        Double[] x = a.ToArray();
        Int32 count = 0;

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] != 0.0)
                count++;
        }

        Double[] places = new Double[count];
        Int32 at = 0;

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] != 0.0)
                places[at++] = (Double)k;
        }

        return NDArray<Double>.FromArray(places, count);
    }

    public static Boolean IsEqual(Double a, Double b) => a == b;

    public static Boolean IsEqual(NDArray<Double> a, NDArray<Double> b)
    {
        if (!__SameShape(a, b))
            return false;

        Double[] x = a.ToArray();
        Double[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
        {
            if (x[k] != y[k])
                return false;
        }

        return true;
    }

    ////////// The statements: A[i] = x, A[i, j] = x, A[i, :] = v, for x in v { }, print(x)

    public static Void SetIndex<T>(NDArray<T> a, Double i, T value) where T : INumberBase<T>
    {
        if (a.Rank != 1)
            throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        a[__At(i, a.Length)] = value;
    }

    // A[list] = x, A[mask] = x (v[v < 0] = 0): the items of the places, or where the mask is true; a vector of values gives one item to each place.
    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, T value) where T : INumberBase<T>
    {
        Int32[] places = __Places(a, i);

        for (Int32 k = 0; k < places.Length; k++)
            __Put(a, places[k], value);
    }

    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, NDArray<T> values) where T : INumberBase<T>
    {
        Int32[] places = __Places(a, i);
        T[] items = values.ToArray();

        if (items.Length != places.Length)
            throw new ArgumentException("the index tells " + places.Length + " items, and " + items.Length + " are given");

        for (Int32 k = 0; k < places.Length; k++)
            __Put(a, places[k], items[k]);
    }

    public static Void SetIndex<T>(NDArray<T> a, Double i, Double j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        a[__At(i, a.Rows), __At(j, a.Columns)] = value;
    }

    // A[i, :] = v (a number is put in all the items of the row).
    public static Void SetIndex<T>(NDArray<T> a, Double i, SciAll j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        Int32 row = __At(i, a.Rows);

        for (Int32 k = 0; k < a.Columns; k++)
            a[row, k] = value;
    }

    public static Void SetIndex<T>(NDArray<T> a, Double i, SciAll j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        Int32 row = __At(i, a.Rows);
        T[] items = values.ToArray();

        if (items.Length != a.Columns)
            throw new ArgumentException("the row has " + a.Columns + " items, and " + items.Length + " are given");

        for (Int32 k = 0; k < items.Length; k++)
            a[row, k] = items[k];
    }

    // A[:, j] = v
    public static Void SetIndex<T>(NDArray<T> a, SciAll i, Double j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        Int32 column = __At(j, a.Columns);

        for (Int32 k = 0; k < a.Rows; k++)
            a[k, column] = value;
    }

    public static Void SetIndex<T>(NDArray<T> a, SciAll i, Double j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        Int32 column = __At(j, a.Columns);
        T[] items = values.ToArray();

        if (items.Length != a.Rows)
            throw new ArgumentException("the column has " + a.Rows + " items, and " + items.Length + " are given");

        for (Int32 k = 0; k < items.Length; k++)
            a[k, column] = items[k];
    }

    // A[rows, columns] = x where an index is a list, a range or a mask (A[A[:, 0] > 0, :] = 0, A[[0, 2], 1] = v): a number goes to all the items of the block, and the values
    // (a vector or a matrix of as many items) go row by row.
    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, SciAll j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __List(i, a.Rows), __Every(a.Columns), value);
    }

    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, SciAll j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __List(i, a.Rows), __Every(a.Columns), values);
    }

    public static Void SetIndex<T>(NDArray<T> a, SciAll i, NDArray<Double> j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __Every(a.Rows), __List(j, a.Columns), value);
    }

    public static Void SetIndex<T>(NDArray<T> a, SciAll i, NDArray<Double> j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __Every(a.Rows), __List(j, a.Columns), values);
    }

    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, NDArray<Double> j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __List(i, a.Rows), __List(j, a.Columns), value);
    }

    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, NDArray<Double> j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __List(i, a.Rows), __List(j, a.Columns), values);
    }

    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, Double j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __List(i, a.Rows), new Int32[] { __At(j, a.Columns) }, value);
    }

    public static Void SetIndex<T>(NDArray<T> a, NDArray<Double> i, Double j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, __List(i, a.Rows), new Int32[] { __At(j, a.Columns) }, values);
    }

    public static Void SetIndex<T>(NDArray<T> a, Double i, NDArray<Double> j, T value) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, new Int32[] { __At(i, a.Rows) }, __List(j, a.Columns), value);
    }

    public static Void SetIndex<T>(NDArray<T> a, Double i, NDArray<Double> j, NDArray<T> values) where T : INumberBase<T>
    {
        __Matrix(a);
        __SetBlock(a, new Int32[] { __At(i, a.Rows) }, __List(j, a.Columns), values);
    }

    private static Void __SetBlock<T>(NDArray<T> a, Int32[] rows, Int32[] columns, T value) where T : INumberBase<T>
    {
        for (Int32 r = 0; r < rows.Length; r++)
        {
            for (Int32 c = 0; c < columns.Length; c++)
                a[rows[r], columns[c]] = value;
        }
    }

    private static Void __SetBlock<T>(NDArray<T> a, Int32[] rows, Int32[] columns, NDArray<T> values) where T : INumberBase<T>
    {
        T[] items = values.ToArray();

        if (items.Length != rows.Length * columns.Length)
            throw new ArgumentException("the index tells " + (rows.Length * columns.Length) + " items, and " + items.Length + " are given");

        Int32 at = 0;
        for (Int32 r = 0; r < rows.Length; r++)
        {
            for (Int32 c = 0; c < columns.Length; c++)
                a[rows[r], columns[c]] = items[at++];
        }
    }

    // The items of a value, for `for x in v { }` (the matrices go by rows).
    public static T[] Items<T>(NDArray<T> a) where T : INumberBase<T> => a.ToArray();

    public static Double[] Items(Double a) => new Double[] { a };

    public static Void Print(Double x) => Console.WriteLine(x);

    public static Void Print<T>(NDArray<T> a) where T : INumberBase<T> => Console.WriteLine(a);

    public static Void Print(String text) => Console.WriteLine(text);

    // A copy: B = copy(A) is not A (the assignment of an array is not a copy).
    public static NDArray<T> Copy<T>(NDArray<T> a) where T : INumberBase<T> => a.Copy();

    ////////// The functions

    public static Double Sin(Double x) => Math.Sin(x);
    public static NDArray<Double> Sin(NDArray<Double> a) => __Map(0, a);
    public static Double Cos(Double x) => Math.Cos(x);
    public static NDArray<Double> Cos(NDArray<Double> a) => __Map(1, a);
    public static Double Tan(Double x) => Math.Tan(x);
    public static NDArray<Double> Tan(NDArray<Double> a) => __Map(2, a);
    public static Double Asin(Double x) => Math.Asin(x);
    public static NDArray<Double> Asin(NDArray<Double> a) => __Map(3, a);
    public static Double Acos(Double x) => Math.Acos(x);
    public static NDArray<Double> Acos(NDArray<Double> a) => __Map(4, a);
    public static Double Atan(Double x) => Math.Atan(x);
    public static NDArray<Double> Atan(NDArray<Double> a) => __Map(5, a);
    public static Double Sinh(Double x) => Math.Sinh(x);
    public static NDArray<Double> Sinh(NDArray<Double> a) => __Map(6, a);
    public static Double Cosh(Double x) => Math.Cosh(x);
    public static NDArray<Double> Cosh(NDArray<Double> a) => __Map(7, a);
    public static Double Tanh(Double x) => Math.Tanh(x);
    public static NDArray<Double> Tanh(NDArray<Double> a) => __Map(8, a);
    public static Double Exp(Double x) => Math.Exp(x);
    public static NDArray<Double> Exp(NDArray<Double> a) => __Map(9, a);
    public static Double Log(Double x) => Math.Log(x);
    public static NDArray<Double> Log(NDArray<Double> a) => __Map(10, a);
    public static Double Log2(Double x) => Math.Log2(x);
    public static NDArray<Double> Log2(NDArray<Double> a) => __Map(11, a);
    public static Double Log10(Double x) => Math.Log10(x);
    public static NDArray<Double> Log10(NDArray<Double> a) => __Map(12, a);
    public static Double Sqrt(Double x) => Math.Sqrt(x);
    public static NDArray<Double> Sqrt(NDArray<Double> a) => __Map(13, a);
    public static Double Abs(Double x) => x < 0.0? -x : x;
    public static NDArray<Double> Abs(NDArray<Double> a) => __Map(14, a);
    public static Double Floor(Double x) => Math.Floor(x);
    public static NDArray<Double> Floor(NDArray<Double> a) => __Map(15, a);
    public static Double Ceil(Double x) => Math.Ceiling(x);
    public static NDArray<Double> Ceil(NDArray<Double> a) => __Map(16, a);
    public static Double Round(Double x) => Math.Round(x);
    public static NDArray<Double> Round(NDArray<Double> a) => __Map(17, a);

    public static Double Atan2(Double y, Double x) => Math.Atan2(y, x);

    // The sum of all the items.
    public static Double Sum(NDArray<Double> a) => a.Sum();

    // The sum of the items along an axis (0: the rows are added: one number for each column).
    public static NDArray<Double> Sum(NDArray<Double> a, Double axis) => a.Sum(__Int(axis));

    public static Double Mean(NDArray<Double> a) => a.Mean();

    public static Double Min(NDArray<Double> a) => __Extreme(a, true);
    public static Double Max(NDArray<Double> a) => __Extreme(a, false);
    public static Double Min(Double a, Double b) => a < b? a : b;
    public static Double Max(Double a, Double b) => a > b? a : b;

    // The 2-norm of a vector, the Frobenius norm of a matrix.
    public static Double Norm(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        Double s = 0.0;

        for (Int32 k = 0; k < items.Length; k++)
            s += items[k] * items[k];

        return Math.Sqrt(s);
    }

    public static Double Dot(NDArray<Double> a, NDArray<Double> b) => Linalg.Dot(a, b);

    public static Double Det(NDArray<Double> a) => Linalg.Determinant(a);

    public static NDArray<Double> Inv(NDArray<Double> a) => Linalg.Inverse(a);

    public static Double Trace(NDArray<Double> a) => Linalg.Trace(a);

    public static NDArray<Double> Solve(NDArray<Double> a, NDArray<Double> b) => Linalg.Solve(a, b);

    public static NDArray<Double> Transpose(NDArray<Double> a) => a.Transpose();

    public static Double Rows<T>(NDArray<T> a) where T : INumberBase<T> => a.Rows;

    public static Double Cols<T>(NDArray<T> a) where T : INumberBase<T> => a.Columns;

    // The number of items.
    public static Double Len<T>(NDArray<T> a) where T : INumberBase<T> => a.Length;

    ////////// What the methods use

    private static Boolean __SameShape(NDArray<Double> a, NDArray<Double> b)
    {
        Int32[] shape = a.Shape;
        Int32[] other = b.Shape;

        if (shape.Length != other.Length)
            return false;

        for (Int32 k = 0; k < shape.Length; k++)
        {
            if (shape[k] != other[k])
                return false;
        }

        return true;
    }

    // The items of the first array, when the two have the same shape.
    private static Double[] __Same(NDArray<Double> a, NDArray<Double> b)
    {
        if (!__SameShape(a, b))
            throw new ArgumentException("the arrays have not the same shape");

        return a.ToArray();
    }

    // The array that has the shape that it and `other` give together (as the operators of the arrays do: a dimension of 1 is repeated); itself when it has it.
    private static NDArray<Double> __Align(NDArray<Double> a, NDArray<Double> other)
    {
        if (__SameShape(a, other))
            return a;

        return a + new NDArray<Double>(ShapeHelper.Broadcast(a.Shape, other.Shape));
    }

    private static Boolean __Test(Int32 op, Double x, Double y)
    {
        switch (op)
        {
            case 0:     return x == y;
            case 1:     return x != y;
            case 2:     return x < y;
            case 3:     return x <= y;
            case 4:     return x > y;
            default:    return x >= y;
        }
    }

    private static NDArray<Double> __Compare(Int32 op, NDArray<Double> a, NDArray<Double> b)
    {
        a = __Align(a, b);
        b = __Align(b, a);
        Double[] x = __Same(a, b);
        Double[] y = b.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = __Test(op, x[k], y[k])? 1.0 : 0.0;

        return NDArray<Double>.FromArray(x, a.Shape).AsLogical();
    }

    // The array and a number (the number is the left side of the comparison when number_first).
    private static NDArray<Double> __CompareNumber(Int32 op, NDArray<Double> a, Double number, Boolean number_first)
    {
        Double[] x = a.ToArray();

        for (Int32 k = 0; k < x.Length; k++)
            x[k] = (number_first? __Test(op, number, x[k]) : __Test(op, x[k], number))? 1.0 : 0.0;

        return NDArray<Double>.FromArray(x, a.Shape).AsLogical();
    }

    internal static Int32 __Int(Double value)
    {
        Int32 n = (Int32)value;
        if ((Double)n != value)
            throw new ArgumentException("a whole number is needed, and it is " + value);

        return n;
    }

    // The index of an item: a whole number inside the dimension.
    private static Int32 __At(Double value, Int32 size)
    {
        Int32 n = __Int(value);
        if (n < 0 || n >= size)
            throw new ArgumentException("the index " + n + " is out of the dimension (0 .. " + size + ")");

        return n;
    }

    private static Int32[] __List(NDArray<Double> indexes, Int32 size)
    {
        Double[] values = indexes.ToArray();

        // A mask (the result of a comparison) tells the items that are taken: it has an item for each one.
        if (indexes.IsLogical)
            return __True(values, size);

        Int32[] list = new Int32[values.Length];

        for (Int32 k = 0; k < values.Length; k++)
            list[k] = __At(values[k], size);

        return list;
    }

    // The places of the true items of a mask that has an item for each one of the `size` items.
    private static Int32[] __True(Double[] mask, Int32 size)
    {
        if (mask.Length != size)
            throw new ArgumentException("the mask has " + mask.Length + " items, and " + size + " are needed");

        Int32 count = 0;
        for (Int32 k = 0; k < mask.Length; k++)
        {
            if (mask[k] != 0.0)
                count++;
        }

        Int32[] list = new Int32[count];
        Int32 at = 0;

        for (Int32 k = 0; k < mask.Length; k++)
        {
            if (mask[k] != 0.0)
                list[at++] = k;
        }

        return list;
    }

    // The places (in the list of the items, by rows) that one index of an array tells: a list of places or a mask of a vector, the mask of a matrix has its shape.
    private static Int32[] __Places<T>(NDArray<T> a, NDArray<Double> index) where T : INumberBase<T>
    {
        if (a.Rank == 1)
            return __List(index, a.Length);

        if (a.Rank == 2 && index.IsLogical && __SameDims(a.Shape, index.Shape))
            return __True(index.ToArray(), a.Length);

        throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :] (or a mask of its shape)");
    }

    private static Boolean __SameDims(Int32[] a, Int32[] b)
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

    // An item by its place in the list of the items (by rows).
    private static T __Get<T>(NDArray<T> a, Int32 place) where T : INumberBase<T>
    {
        if (a.Rank == 1)
            return a[place];

        return a[place / a.Columns, place % a.Columns];
    }

    private static Void __Put<T>(NDArray<T> a, Int32 place, T value) where T : INumberBase<T>
    {
        if (a.Rank == 1)
            a[place] = value;
        else
            a[place / a.Columns, place % a.Columns] = value;
    }

    private static Int32[] __Every(Int32 size)
    {
        Int32[] list = new Int32[size];
        for (Int32 k = 0; k < size; k++)
            list[k] = k;

        return list;
    }

    private static Void __Matrix<T>(NDArray<T> a) where T : INumberBase<T>
    {
        if (a.Rank != 2)
            throw new ArgumentException("two indexes need a matrix");
    }

    // The items of the rows and the columns that are told, as a matrix.
    private static NDArray<T> __Gather<T>(NDArray<T> a, Int32[] rows, Int32[] columns) where T : INumberBase<T>
    {
        NDArray<T> result = new NDArray<T>(rows.Length, columns.Length);

        for (Int32 r = 0; r < rows.Length; r++)
        {
            for (Int32 c = 0; c < columns.Length; c++)
                result[r, c] = a[rows[r], columns[c]];
        }

        return result;
    }

    private static Double __Extreme(NDArray<Double> a, Boolean least)
    {
        Double[] items = a.ToArray();
        if (items.Length == 0)
            throw new ArgumentException("an empty array has no minimum or maximum");

        Double best = items[0];
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (least? items[k] < best : items[k] > best)
                best = items[k];
        }

        return best;
    }

    private static NDArray<Double> __Map(Int32 op, NDArray<Double> a)
    {
        Double[] items = a.ToArray();

        for (Int32 k = 0; k < items.Length; k++)
        {
            Double x = items[k];

            switch (op)
            {
                case 0:     x = Math.Sin(x);    break;
                case 1:     x = Math.Cos(x);    break;
                case 2:     x = Math.Tan(x);    break;
                case 3:     x = Math.Asin(x);   break;
                case 4:     x = Math.Acos(x);   break;
                case 5:     x = Math.Atan(x);   break;
                case 6:     x = Math.Sinh(x);   break;
                case 7:     x = Math.Cosh(x);   break;
                case 8:     x = Math.Tanh(x);   break;
                case 9:     x = Math.Exp(x);    break;
                case 10:    x = Math.Log(x);    break;
                case 11:    x = Math.Log2(x);   break;
                case 12:    x = Math.Log10(x);  break;
                case 13:    x = Math.Sqrt(x);   break;
                case 14:    x = x < 0.0? -x : x;    break;
                case 15:    x = Math.Floor(x);  break;
                case 16:    x = Math.Ceiling(x);    break;
                default:    x = Math.Round(x);  break;
            }

            items[k] = x;
        }

        return NDArray<Double>.FromArray(items, a.Shape);
    }
}
