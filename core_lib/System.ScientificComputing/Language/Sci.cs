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
using System.ScientificComputing.LinearAlgebra;

////////// ////////// ////////// ////////// //////////

// The index `:` (all the items of a dimension).
public sealed class SciAll
{
    internal SciAll() { }
}

////////// ////////// ////////// ////////// //////////

public static class Sci
{
    ////////// The values

    // `:` in an index.
    public static SciAll All => new SciAll();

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

    // start .. stop : start, start + 1, ... the numbers that are less than stop.
    public static NDArray<Double> Range(Double start, Double stop) => range(start, stop, 1.0);

    public static NDArray<Double> range(Double start, Double stop, Double step)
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
    public static NDArray<Double> linspace(Double a, Double b, Double n)
    {
        Int32 count = __Int(n);
        Double[] items = new Double[count];

        for (Int32 k = 0; k < count; k++)
            items[k] = count == 1? b : a + (b - a) * k / (count - 1);

        return NDArray<Double>.FromArray(items, count);
    }

    public static NDArray<Double> zeros(Double rows) => NDArray<Double>.Zeros(__Int(rows));

    public static NDArray<Double> zeros(Double rows, Double columns) => NDArray<Double>.Zeros(__Int(rows), __Int(columns));

    public static NDArray<Double> ones(Double rows) => NDArray<Double>.Ones(__Int(rows));

    public static NDArray<Double> ones(Double rows, Double columns) => NDArray<Double>.Ones(__Int(rows), __Int(columns));

    public static NDArray<Double> eye(Double size) => NDArray<Double>.Identity(__Int(size));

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

    public static Double Index(NDArray<Double> a, Double i)
    {
        if (a.Rank != 1)
            throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        return a[__At(i, a.Length)];
    }

    public static NDArray<Double> Index(NDArray<Double> a, NDArray<Double> i)
    {
        if (a.Rank != 1)
            throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        Int32[] list = __List(i, a.Length);
        Double[] items = new Double[list.Length];

        for (Int32 k = 0; k < list.Length; k++)
            items[k] = a[list[k]];

        return NDArray<Double>.FromArray(items, items.Length);
    }

    public static NDArray<Double> Index(NDArray<Double> a, SciAll i) => a.Copy();

    public static Double Index(NDArray<Double> a, Double i, Double j)
    {
        __Matrix(a);
        return a[__At(i, a.Rows), __At(j, a.Columns)];
    }

    public static NDArray<Double> Index(NDArray<Double> a, Double i, SciAll j)
    {
        __Matrix(a);
        return __Gather(a, new Int32[] { __At(i, a.Rows) }, __Every(a.Columns)).Reshape(a.Columns);
    }

    public static NDArray<Double> Index(NDArray<Double> a, SciAll i, Double j)
    {
        __Matrix(a);
        return __Gather(a, __Every(a.Rows), new Int32[] { __At(j, a.Columns) }).Reshape(a.Rows);
    }

    public static NDArray<Double> Index(NDArray<Double> a, Double i, NDArray<Double> j)
    {
        __Matrix(a);
        Int32[] columns = __List(j, a.Columns);
        return __Gather(a, new Int32[] { __At(i, a.Rows) }, columns).Reshape(columns.Length);
    }

    public static NDArray<Double> Index(NDArray<Double> a, NDArray<Double> i, Double j)
    {
        __Matrix(a);
        Int32[] rows = __List(i, a.Rows);
        return __Gather(a, rows, new Int32[] { __At(j, a.Columns) }).Reshape(rows.Length);
    }

    public static NDArray<Double> Index(NDArray<Double> a, NDArray<Double> i, NDArray<Double> j)
    {
        __Matrix(a);
        return __Gather(a, __List(i, a.Rows), __List(j, a.Columns));
    }

    public static NDArray<Double> Index(NDArray<Double> a, SciAll i, NDArray<Double> j)
    {
        __Matrix(a);
        return __Gather(a, __Every(a.Rows), __List(j, a.Columns));
    }

    public static NDArray<Double> Index(NDArray<Double> a, NDArray<Double> i, SciAll j)
    {
        __Matrix(a);
        return __Gather(a, __List(i, a.Rows), __Every(a.Columns));
    }

    public static NDArray<Double> Index(NDArray<Double> a, SciAll i, SciAll j) => a.Copy();

    // `end` in A[end - 1]: the size of the dimension k of the array that has n indexes.
    public static Double Dim(NDArray<Double> a, Double k, Double n)
    {
        if (n == 1.0)
            return a.Rank == 1? a.Length : throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        __Matrix(a);
        return k == 0.0? a.Rows : a.Columns;
    }

    ////////// The statements: A[i] = x, A[i, j] = x, A[i, :] = v, for x in v { }, print(x)

    public static Void SetIndex(NDArray<Double> a, Double i, Double value)
    {
        if (a.Rank != 1)
            throw new ArgumentException("a matrix needs two indexes: A[i, j], A[i, :]");

        a[__At(i, a.Length)] = value;
    }

    public static Void SetIndex(NDArray<Double> a, Double i, Double j, Double value)
    {
        __Matrix(a);
        a[__At(i, a.Rows), __At(j, a.Columns)] = value;
    }

    // A[i, :] = v (a number is put in all the items of the row).
    public static Void SetIndex(NDArray<Double> a, Double i, SciAll j, Double value)
    {
        __Matrix(a);
        Int32 row = __At(i, a.Rows);

        for (Int32 k = 0; k < a.Columns; k++)
            a[row, k] = value;
    }

    public static Void SetIndex(NDArray<Double> a, Double i, SciAll j, NDArray<Double> values)
    {
        __Matrix(a);
        Int32 row = __At(i, a.Rows);
        Double[] items = values.ToArray();

        if (items.Length != a.Columns)
            throw new ArgumentException("the row has " + a.Columns + " items, and " + items.Length + " are given");

        for (Int32 k = 0; k < items.Length; k++)
            a[row, k] = items[k];
    }

    // A[:, j] = v
    public static Void SetIndex(NDArray<Double> a, SciAll i, Double j, Double value)
    {
        __Matrix(a);
        Int32 column = __At(j, a.Columns);

        for (Int32 k = 0; k < a.Rows; k++)
            a[k, column] = value;
    }

    public static Void SetIndex(NDArray<Double> a, SciAll i, Double j, NDArray<Double> values)
    {
        __Matrix(a);
        Int32 column = __At(j, a.Columns);
        Double[] items = values.ToArray();

        if (items.Length != a.Rows)
            throw new ArgumentException("the column has " + a.Rows + " items, and " + items.Length + " are given");

        for (Int32 k = 0; k < items.Length; k++)
            a[k, column] = items[k];
    }

    // The items of a value, for `for x in v { }` (the matrices go by rows).
    public static Double[] Items(NDArray<Double> a) => a.ToArray();

    public static Double[] Items(Double a) => new Double[] { a };

    public static Void print(Double x) => Console.WriteLine(x);

    public static Void print(NDArray<Double> a) => Console.WriteLine(a);

    public static Void print(String text) => Console.WriteLine(text);

    // A copy: B = copy(A) is not A (the assignment of an array is not a copy).
    public static NDArray<Double> copy(NDArray<Double> a) => a.Copy();

    ////////// The functions

    public static Double sin(Double x) => Math.Sin(x);
    public static NDArray<Double> sin(NDArray<Double> a) => __Map(0, a);
    public static Double cos(Double x) => Math.Cos(x);
    public static NDArray<Double> cos(NDArray<Double> a) => __Map(1, a);
    public static Double tan(Double x) => Math.Tan(x);
    public static NDArray<Double> tan(NDArray<Double> a) => __Map(2, a);
    public static Double asin(Double x) => Math.Asin(x);
    public static NDArray<Double> asin(NDArray<Double> a) => __Map(3, a);
    public static Double acos(Double x) => Math.Acos(x);
    public static NDArray<Double> acos(NDArray<Double> a) => __Map(4, a);
    public static Double atan(Double x) => Math.Atan(x);
    public static NDArray<Double> atan(NDArray<Double> a) => __Map(5, a);
    public static Double sinh(Double x) => Math.Sinh(x);
    public static NDArray<Double> sinh(NDArray<Double> a) => __Map(6, a);
    public static Double cosh(Double x) => Math.Cosh(x);
    public static NDArray<Double> cosh(NDArray<Double> a) => __Map(7, a);
    public static Double tanh(Double x) => Math.Tanh(x);
    public static NDArray<Double> tanh(NDArray<Double> a) => __Map(8, a);
    public static Double exp(Double x) => Math.Exp(x);
    public static NDArray<Double> exp(NDArray<Double> a) => __Map(9, a);
    public static Double log(Double x) => Math.Log(x);
    public static NDArray<Double> log(NDArray<Double> a) => __Map(10, a);
    public static Double log2(Double x) => Math.Log2(x);
    public static NDArray<Double> log2(NDArray<Double> a) => __Map(11, a);
    public static Double log10(Double x) => Math.Log10(x);
    public static NDArray<Double> log10(NDArray<Double> a) => __Map(12, a);
    public static Double sqrt(Double x) => Math.Sqrt(x);
    public static NDArray<Double> sqrt(NDArray<Double> a) => __Map(13, a);
    public static Double abs(Double x) => x < 0.0? -x : x;
    public static NDArray<Double> abs(NDArray<Double> a) => __Map(14, a);
    public static Double floor(Double x) => Math.Floor(x);
    public static NDArray<Double> floor(NDArray<Double> a) => __Map(15, a);
    public static Double ceil(Double x) => Math.Ceiling(x);
    public static NDArray<Double> ceil(NDArray<Double> a) => __Map(16, a);
    public static Double round(Double x) => Math.Round(x);
    public static NDArray<Double> round(NDArray<Double> a) => __Map(17, a);

    public static Double atan2(Double y, Double x) => Math.Atan2(y, x);

    // The sum of all the items.
    public static Double sum(NDArray<Double> a) => a.Sum();

    // The sum of the items along an axis (0: the rows are added: one number for each column).
    public static NDArray<Double> sum(NDArray<Double> a, Double axis) => a.Sum(__Int(axis));

    public static Double mean(NDArray<Double> a) => a.Mean();

    public static Double min(NDArray<Double> a) => __Extreme(a, true);
    public static Double max(NDArray<Double> a) => __Extreme(a, false);
    public static Double min(Double a, Double b) => a < b? a : b;
    public static Double max(Double a, Double b) => a > b? a : b;

    // The 2-norm of a vector, the Frobenius norm of a matrix.
    public static Double norm(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        Double s = 0.0;

        for (Int32 k = 0; k < items.Length; k++)
            s += items[k] * items[k];

        return Math.Sqrt(s);
    }

    public static Double dot(NDArray<Double> a, NDArray<Double> b) => Linalg.Dot(a, b);

    public static Double det(NDArray<Double> a) => Linalg.Determinant(a);

    public static NDArray<Double> inv(NDArray<Double> a) => Linalg.Inverse(a);

    public static Double trace(NDArray<Double> a) => Linalg.Trace(a);

    public static NDArray<Double> solve(NDArray<Double> a, NDArray<Double> b) => Linalg.Solve(a, b);

    public static NDArray<Double> transpose(NDArray<Double> a) => a.Transpose();

    public static Double rows(NDArray<Double> a) => a.Rows;

    public static Double cols(NDArray<Double> a) => a.Columns;

    // The number of items.
    public static Double len(NDArray<Double> a) => a.Length;

    ////////// What the methods use

    private static Int32 __Int(Double value)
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
        Int32[] list = new Int32[values.Length];

        for (Int32 k = 0; k < values.Length; k++)
            list[k] = __At(values[k], size);

        return list;
    }

    private static Int32[] __Every(Int32 size)
    {
        Int32[] list = new Int32[size];
        for (Int32 k = 0; k < size; k++)
            list[k] = k;

        return list;
    }

    private static Void __Matrix(NDArray<Double> a)
    {
        if (a.Rank != 2)
            throw new ArgumentException("two indexes need a matrix");
    }

    // The items of the rows and the columns that are told, as a matrix.
    private static NDArray<Double> __Gather(NDArray<Double> a, Int32[] rows, Int32[] columns)
    {
        NDArray<Double> result = new NDArray<Double>(rows.Length, columns.Length);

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
