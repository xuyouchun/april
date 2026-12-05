/*
 *  System.ScientificComputing.dll
 *
 *  SparseMatrix<T>: a matrix that has few values that are not 0, in the form CSR (compressed rows): the values, the column of each one, and the place where each row starts. Made
 *  of triplets (row, column, value) with FromTriplets (the values of the same place are added), or of a dense matrix. It has the product with a vector, the product with a
 *  matrix, the transpose, the sum, the diagonal, and the solvers of the systems A x = b of the iterations: ConjugateGradient (A symmetric, positive definite) and BiCgStab
 *  (any square A), with the preconditioner of the diagonal (Jacobi).
 */

import System;

namespace Sparse;

using System;
using System.Numerics;
using System.Threading.Loom;

////////// ////////// ////////// ////////// //////////

public sealed class SparseMatrix<T> where T : IFloatingPointIeee754<T>
{
    private SparseMatrix(Int32 rows, Int32 columns, Int32[] rowStart, Int32[] columnIndex, T[] values)
    {
        Rows = rows;
        Columns = columns;
        RowStart = rowStart;
        ColumnIndex = columnIndex;
        Values = values;
    }

    public Int32 Rows { get; private set; }

    public Int32 Columns { get; private set; }

    // The number of the values that are stored.
    public Int32 Count => Values.Length;

    // The values of the row i are Values[RowStart[i] .. RowStart[i + 1]], at the columns of ColumnIndex (in the order that goes up).
    public Int32[] RowStart { get; private set; }

    public Int32[] ColumnIndex { get; private set; }

    public T[] Values { get; private set; }

    // The matrix of the triplets: the three arrays have the same length; the values that are of the same place are added; the zeros are not stored.
    public static SparseMatrix<T> FromTriplets(Int32 rows, Int32 columns, Int32[] rowIndex, Int32[] columnIndex, T[] values)
    {
        if (rowIndex.Length != columnIndex.Length || rowIndex.Length != values.Length)
            throw new ArgumentException("the three arrays must have the same length");

        Int32 count = values.Length;

        for (Int32 k = 0; k < count; k++)
        {
            if ((UInt32)rowIndex[k] >= (UInt32)rows || (UInt32)columnIndex[k] >= (UInt32)columns)
                throw new ArgumentException("a triplet is out of the matrix");
        }

        // The sort by column (stable), and then by row (stable): the triplets are in the order of the rows and then of the columns.
        Int32[] order = __SortedOrder(count, columnIndex, columns);
        Int32[] byRow = new Int32[count];
        Int32[] rowCount = new Int32[rows + 1];

        for (Int32 k = 0; k < count; k++)
            rowCount[rowIndex[k] + 1]++;

        for (Int32 i = 0; i < rows; i++)
            rowCount[i + 1] += rowCount[i];

        Int32[] fill = new Int32[rows];
        for (Int32 k = 0; k < count; k++)
        {
            Int32 t = order[k];
            Int32 r = rowIndex[t];
            byRow[rowCount[r] + fill[r]] = t;
            fill[r]++;
        }

        // The values of the same place are next to each other: they are added.
        Int32[] start = new Int32[rows + 1];
        Int32[] columnsOut = new Int32[count];
        T[] valuesOut = new T[count];
        Int32 n = 0;

        for (Int32 i = 0; i < rows; i++)
        {
            Int32 rowBegin = n;

            for (Int32 p = rowCount[i]; p < rowCount[i + 1]; p++)
            {
                Int32 t = byRow[p];

                if (n > rowBegin && columnsOut[n - 1] == columnIndex[t])
                    valuesOut[n - 1] = valuesOut[n - 1] + values[t];
                else
                {
                    columnsOut[n] = columnIndex[t];
                    valuesOut[n] = values[t];
                    n++;
                }
            }

            start[i + 1] = n;
        }

        // The zeros that were added are taken away.
        return __Pack(rows, columns, start, columnsOut, valuesOut);
    }

    private static Int32[] __SortedOrder(Int32 count, Int32[] key, Int32 keyRange)
    {
        // The sort of the counting, stable.
        Int32[] positions = new Int32[keyRange + 1];

        for (Int32 k = 0; k < count; k++)
            positions[key[k] + 1]++;

        for (Int32 c = 0; c < keyRange; c++)
            positions[c + 1] += positions[c];

        Int32[] order = new Int32[count];
        for (Int32 k = 0; k < count; k++)
        {
            order[positions[key[k]]] = k;
            positions[key[k]]++;
        }

        return order;
    }

    private static SparseMatrix<T> __Pack(Int32 rows, Int32 columns, Int32[] start, Int32[] columnIndex, T[] values)
    {
        Int32[] newStart = new Int32[rows + 1];
        Int32 n = 0;

        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 p = start[i]; p < start[i + 1]; p++)
            {
                if (values[p] != T.Zero)
                {
                    columnIndex[n] = columnIndex[p];
                    values[n] = values[p];
                    n++;
                }
            }

            newStart[i + 1] = n;
        }

        Int32[] c = new Int32[n];
        T[] v = new T[n];

        for (Int32 k = 0; k < n; k++)
        {
            c[k] = columnIndex[k];
            v[k] = values[k];
        }

        return new SparseMatrix<T>(rows, columns, newStart, c, v);
    }

    // The sparse matrix of a dense one (the zeros are not stored).
    public static SparseMatrix<T> FromDense(NDArray<T> a)
    {
        if (a.Rank != 2)
            throw new ArgumentException("the matrix must have two dimensions");

        Int32 rows = a.Dimension(0), columns = a.Dimension(1);
        Int32 n = 0;

        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                if (a[i, j] != T.Zero)
                    n++;
            }
        }

        Int32[] start = new Int32[rows + 1], index = new Int32[n];
        T[] values = new T[n];
        n = 0;

        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                if (a[i, j] != T.Zero)
                {
                    index[n] = j;
                    values[n] = a[i, j];
                    n++;
                }
            }

            start[i + 1] = n;
        }

        return new SparseMatrix<T>(rows, columns, start, index, values);
    }

    public static SparseMatrix<T> Identity(Int32 n)
    {
        Int32[] start = new Int32[n + 1], index = new Int32[n];
        T[] values = new T[n];

        for (Int32 i = 0; i < n; i++)
        {
            start[i + 1] = i + 1;
            index[i] = i;
            values[i] = T.One;
        }

        return new SparseMatrix<T>(n, n, start, index, values);
    }

    public NDArray<T> ToDense()
    {
        NDArray<T> result = new NDArray<T>(Rows, Columns);

        for (Int32 i = 0; i < Rows; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
                result[i, ColumnIndex[p]] = Values[p];
        }

        return result;
    }

    // The value at (i, j): 0 when it is not stored.
    public T this[Int32 i, Int32 j]
    {
        get
        {
            if ((UInt32)i >= (UInt32)Rows || (UInt32)j >= (UInt32)Columns)
                throw new OutOfRangeException();

            Int32 low = RowStart[i], high = RowStart[i + 1] - 1;
            while (low <= high)
            {
                Int32 mid = (low + high) / 2;

                if (ColumnIndex[mid] == j)
                    return Values[mid];

                if (ColumnIndex[mid] < j)
                    low = mid + 1;
                else
                    high = mid - 1;
            }

            return T.Zero;
        }
    }

    // Sets the value at (i, j): a value is stored, replaced or (a zero) removed. The arrays are made again (they may be the ones of another matrix), so it costs
    // O(Count): to make a matrix of many values use FromTriplets.
    public void Set(Int32 i, Int32 j, T value)
    {
        if ((UInt32)i >= (UInt32)Rows || (UInt32)j >= (UInt32)Columns)
            throw new OutOfRangeException();

        Int32 end = RowStart[i + 1];
        Int32 p = RowStart[i];
        while (p < end && ColumnIndex[p] < j)
            p++;

        Boolean found = p < end && ColumnIndex[p] == j;
        Boolean zero = value == T.Zero;

        if (found && !zero)
        {
            T[] same = new T[Values.Length];
            for (Int32 k = 0; k < same.Length; k++)
                same[k] = Values[k];

            same[p] = value;
            Values = same;
            return;
        }

        if (!found && zero)
            return;

        Int32 delta = found? -1 : 1;
        Int32 count = Values.Length + delta;
        Int32[] columns = new Int32[count];
        T[] values = new T[count];
        Int32 at = 0;

        for (Int32 k = 0; k < Values.Length; k++)
        {
            if (k == p && !found)
            {
                columns[at] = j;
                values[at] = value;
                at++;
            }

            if (k == p && found)
                continue;

            columns[at] = ColumnIndex[k];
            values[at] = Values[k];
            at++;
        }

        if (p == Values.Length && !found)
        {
            columns[at] = j;
            values[at] = value;
        }

        Int32[] start = new Int32[RowStart.Length];
        for (Int32 r = 0; r < start.Length; r++)
            start[r] = r > i? RowStart[r] + delta : RowStart[r];

        RowStart = start;
        ColumnIndex = columns;
        Values = values;
    }

    // The product with a vector: y = A x.
    public NDArray<T> MatVec(NDArray<T> x)
    {
        if (x.Length != Columns)
            throw new ArgumentException("the vector has not the length of the columns");

        T[] input = x.ToArray(), output = new T[Rows];
        __Multiply(input, output);

        return NDArray<T>.FromArray(output, Rows);
    }

    // The rows of a block that the parallel product shares: the matrices that have fewer items are made by one thread.
    private const Int32 __ItemsForParts = 131072;

    private Void __Multiply(T[] x, T[] y)
    {
        Int32 rows = Rows;
        Int32 parts = Values.Length >= __ItemsForParts && rows >= 2? Math.Min(rows, Environment.ProcessorCount * 4) : 1;

        if (parts <= 1)
        {
            __MultiplyRows(x, y, 0, rows);
            return;
        }

        // Each part makes its own rows of the result (a row is the sum of its items, in the order that they are: the result of the
        // product does not depend on the parts).
        Int32 size = (rows + parts - 1) / parts;

        <%lm for part in 0 .. parts par
        {
            Int32 begin = part * size;
            __MultiplyRows(x, y, begin, Math.Min(rows, begin + size));
        } %>;
    }

    private Void __MultiplyRows(T[] x, T[] y, Int32 begin, Int32 until)
    {
        for (Int32 i = begin; i < until; i++)
        {
            T sum = T.Zero;
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
                sum = sum + Values[p] * x[ColumnIndex[p]];

            y[i] = sum;
        }
    }

    // The product with a dense matrix (Columns x m).
    public NDArray<T> MatMul(NDArray<T> b)
    {
        if (b.Rank != 2 || b.Dimension(0) != Columns)
            throw new ArgumentException("the matrix has not the rows that this one has columns");

        Int32 m = b.Dimension(1);
        NDArray<T> result = new NDArray<T>(Rows, m);

        for (Int32 i = 0; i < Rows; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
            {
                T v = Values[p];
                Int32 c = ColumnIndex[p];

                for (Int32 j = 0; j < m; j++)
                    result[i, j] = result[i, j] + v * b[c, j];
            }
        }

        return result;
    }

    public SparseMatrix<T> Transpose()
    {
        Int32[] start = new Int32[Columns + 1];

        for (Int32 p = 0; p < Count; p++)
            start[ColumnIndex[p] + 1]++;

        for (Int32 j = 0; j < Columns; j++)
            start[j + 1] += start[j];

        Int32[] fill = new Int32[Columns], index = new Int32[Count];
        T[] values = new T[Count];

        // The rows are visited in order: the columns of the result are in order.
        for (Int32 i = 0; i < Rows; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
            {
                Int32 c = ColumnIndex[p];
                Int32 q = start[c] + fill[c];
                index[q] = i;
                values[q] = Values[p];
                fill[c]++;
            }
        }

        return new SparseMatrix<T>(Columns, Rows, start, index, values);
    }

    public SparseMatrix<T> Scale(T factor)
    {
        T[] values = new T[Count];
        for (Int32 k = 0; k < values.Length; k++)
            values[k] = Values[k] * factor;

        return new SparseMatrix<T>(Rows, Columns, RowStart, ColumnIndex, values);
    }

    public static SparseMatrix<T> operator +(SparseMatrix<T> a, SparseMatrix<T> b) => __Combine(a, b, T.One);

    public static SparseMatrix<T> operator -(SparseMatrix<T> a, SparseMatrix<T> b) => __Combine(a, b, -T.One);

    // The product of two sparse matrices: the row i of the result is the sum of the rows of `other` that the values of the row i of this one pick (the triplets that have the
    // same place are added by FromTriplets).
    public SparseMatrix<T> Multiply(SparseMatrix<T> other)
    {
        if (Columns != other.Rows)
            throw new ArgumentException("the matrices have not the sizes of a product");

        Int32 count = 0;
        for (Int32 p = 0; p < Values.Length; p++)
            count += other.RowStart[ColumnIndex[p] + 1] - other.RowStart[ColumnIndex[p]];

        Int32[] rowIndex = new Int32[count];
        Int32[] columnIndex = new Int32[count];
        T[] items = new T[count];
        Int32 at = 0;

        for (Int32 i = 0; i < Rows; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
            {
                Int32 k = ColumnIndex[p];

                for (Int32 q = other.RowStart[k]; q < other.RowStart[k + 1]; q++)
                {
                    rowIndex[at] = i;
                    columnIndex[at] = other.ColumnIndex[q];
                    items[at] = Values[p] * other.Values[q];
                    at++;
                }
            }
        }

        return FromTriplets(Rows, other.Columns, rowIndex, columnIndex, items);
    }

    public static SparseMatrix<T> operator *(SparseMatrix<T> a, SparseMatrix<T> b) => a.Multiply(b);

    public static SparseMatrix<T> operator *(SparseMatrix<T> a, T factor) => a.Scale(factor);

    public static NDArray<T> operator *(SparseMatrix<T> a, NDArray<T> x) => a.MatVec(x);

    // a + sign b: the rows are merged.
    private static SparseMatrix<T> __Combine(SparseMatrix<T> a, SparseMatrix<T> b, T sign)
    {
        if (a.Rows != b.Rows || a.Columns != b.Columns)
            throw new ArgumentException("the matrices have not the same size");

        Int32 capacity = a.Count + b.Count;
        Int32[] start = new Int32[a.Rows + 1], index = new Int32[capacity];
        T[] values = new T[capacity];
        Int32 n = 0;

        for (Int32 i = 0; i < a.Rows; i++)
        {
            Int32 p = a.RowStart[i], pe = a.RowStart[i + 1], q = b.RowStart[i], qe = b.RowStart[i + 1];

            while (p < pe || q < qe)
            {
                Int32 ca = p < pe? a.ColumnIndex[p] : Int32.MaxValue, cb = q < qe? b.ColumnIndex[q] : Int32.MaxValue;
                T value;
                Int32 column;

                if (ca == cb)
                {
                    column = ca;
                    value = a.Values[p] + sign * b.Values[q];
                    p++;
                    q++;
                }
                else if (ca < cb)
                {
                    column = ca;
                    value = a.Values[p];
                    p++;
                }
                else
                {
                    column = cb;
                    value = sign * b.Values[q];
                    q++;
                }

                if (value != T.Zero)
                {
                    index[n] = column;
                    values[n] = value;
                    n++;
                }
            }

            start[i + 1] = n;
        }

        T[] v = new T[n];
        Int32[] c = new Int32[n];

        for (Int32 k = 0; k < n; k++)
        {
            v[k] = values[k];
            c[k] = index[k];
        }

        return new SparseMatrix<T>(a.Rows, a.Columns, start, c, v);
    }

    public NDArray<T> Diagonal()
    {
        Int32 n = Math.Min(Rows, Columns);
        NDArray<T> result = new NDArray<T>(n);

        for (Int32 i = 0; i < n; i++)
            result[i] = this[i, i];

        return result;
    }

    // The order of the rows and of the columns that makes the profile of the matrix narrow (the algorithm of Cuthill and McKee, reversed): the pattern of A + A^T is walked by
    // levels from a node of a small degree. order[j] is the index of the row (and of the column) that is put at the position j.
    public Int32[] ReverseCuthillMcKee()
    {
        if (Rows != Columns)
            throw new ArgumentException("the matrix must be square");

        Int32 n = Rows;
        SparseMatrix<T> t = Transpose();
        Int32[] degree = new Int32[n];
        for (Int32 i = 0; i < n; i++)
            degree[i] = RowStart[i + 1] - RowStart[i] + t.RowStart[i + 1] - t.RowStart[i];

        Int32[] order = new Int32[n];
        Boolean[] visited = new Boolean[n];
        Int32 head = 0, tail = 0;
        Int32[] around = new Int32[n];

        while (tail < n)
        {
            Int32 start = -1;
            for (Int32 i = 0; i < n; i++)
            {
                if (!visited[i] && (start < 0 || degree[i] < degree[start]))
                    start = i;
            }

            visited[start] = true;
            order[tail] = start;
            tail++;

            while (head < tail)
            {
                Int32 u = order[head];
                head++;
                Int32 count = 0;

                for (Int32 side = 0; side < 2; side++)
                {
                    SparseMatrix<T> m = side == 0? this : t;
                    for (Int32 p = m.RowStart[u]; p < m.RowStart[u + 1]; p++)
                    {
                        Int32 w = m.ColumnIndex[p];
                        if (!visited[w])
                        {
                            visited[w] = true;
                            around[count] = w;
                            count++;
                        }
                    }
                }

                // The neighbors by their degree that goes up (the insertion sort: there are few).
                for (Int32 i = 1; i < count; i++)
                {
                    Int32 value = around[i];
                    Int32 j = i;
                    while (j > 0 && degree[around[j - 1]] > degree[value])
                    {
                        around[j] = around[j - 1];
                        j--;
                    }

                    around[j] = value;
                }

                for (Int32 i = 0; i < count; i++)
                {
                    order[tail] = around[i];
                    tail++;
                }
            }
        }

        Int32[] result = new Int32[n];
        for (Int32 i = 0; i < n; i++)
            result[i] = order[n - 1 - i];

        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // The solvers of the iterations

    // The solution of A x = b where A is symmetric and positive definite (the method of the conjugate gradients, the preconditioner of the diagonal). The iterations stop when the
    // norm of the residual is not more than tolerance times the norm of b.
    public SolveResult<T> ConjugateGradient(NDArray<T> b, T tolerance, Int32 maxIterations) => ConjugateGradient(b, tolerance, maxIterations, new DiagonalPreconditioner<T>(this));

    // With a preconditioner that is symmetric and positive definite (IncompleteCholesky makes the iterations much fewer).
    public SolveResult<T> ConjugateGradient(NDArray<T> b, T tolerance, Int32 maxIterations, IPreconditioner<T> preconditioner)
    {
        __CheckSquare(b);
        Int32 n = Rows;
        T[] rhs = b.ToArray(), x = new T[n], r = new T[n], z = new T[n], p = new T[n], ap = new T[n];

        for (Int32 i = 0; i < n; i++)
            r[i] = rhs[i];

        preconditioner.Apply(r, z);
        for (Int32 i = 0; i < n; i++)
            p[i] = z[i];

        T bNorm = T.Sqrt(__Dot(rhs, rhs, n));
        if (bNorm == T.Zero)
            return new SolveResult<T>(NDArray<T>.FromArray(x, n), 0, T.Zero, true);

        T rz = __Dot(r, z, n);
        T residual = T.Sqrt(__Dot(r, r, n));

        Int32 iteration = 0;
        while (residual > tolerance * bNorm && iteration < maxIterations)
        {
            __Multiply(p, ap);
            T alpha = rz / __Dot(p, ap, n);

            for (Int32 i = 0; i < n; i++)
            {
                x[i] = x[i] + alpha * p[i];
                r[i] = r[i] - alpha * ap[i];
            }

            preconditioner.Apply(r, z);

            T rzNew = __Dot(r, z, n);
            T beta = rzNew / rz;
            rz = rzNew;

            for (Int32 i = 0; i < n; i++)
                p[i] = z[i] + beta * p[i];

            residual = T.Sqrt(__Dot(r, r, n));
            iteration++;
        }

        return new SolveResult<T>(NDArray<T>.FromArray(x, n), iteration, residual / bNorm, residual <= tolerance * bNorm);
    }

    public SolveResult<T> ConjugateGradient(NDArray<T> b) => ConjugateGradient(b, Kernels.Epsilon<T>() * T.CreateChecked(100), Rows * 10 + 100);

    // The solution of A x = b for any square A (the stabilised method of the biconjugate gradients, the preconditioner of the diagonal).
    public SolveResult<T> BiCgStab(NDArray<T> b, T tolerance, Int32 maxIterations) => BiCgStab(b, tolerance, maxIterations, new DiagonalPreconditioner<T>(this));

    // With a preconditioner (IncompleteLU makes the iterations much fewer).
    public SolveResult<T> BiCgStab(NDArray<T> b, T tolerance, Int32 maxIterations, IPreconditioner<T> preconditioner)
    {
        __CheckSquare(b);
        Int32 n = Rows;
        T[] rhs = b.ToArray(), x = new T[n], r = new T[n], rh = new T[n], p = new T[n], v = new T[n], s = new T[n], t = new T[n], ph = new T[n], sh = new T[n];

        for (Int32 i = 0; i < n; i++)
        {
            r[i] = rhs[i];
            rh[i] = r[i];
        }

        T bNorm = T.Sqrt(__Dot(rhs, rhs, n));
        if (bNorm == T.Zero)
            return new SolveResult<T>(NDArray<T>.FromArray(x, n), 0, T.Zero, true);

        T rho = T.One, alpha = T.One, omega = T.One;
        T residual = bNorm;
        Int32 iteration = 0;

        while (residual > tolerance * bNorm && iteration < maxIterations)
        {
            T rhoNew = __Dot(rh, r, n);
            if (rhoNew == T.Zero)
                break;

            if (iteration == 0)
            {
                for (Int32 i = 0; i < n; i++)
                    p[i] = r[i];
            }
            else
            {
                T beta = (rhoNew / rho) * (alpha / omega);
                for (Int32 i = 0; i < n; i++)
                    p[i] = r[i] + beta * (p[i] - omega * v[i]);
            }

            rho = rhoNew;

            preconditioner.Apply(p, ph);

            __Multiply(ph, v);
            alpha = rho / __Dot(rh, v, n);

            for (Int32 i = 0; i < n; i++)
                s[i] = r[i] - alpha * v[i];

            if (T.Sqrt(__Dot(s, s, n)) <= tolerance * bNorm)
            {
                for (Int32 i = 0; i < n; i++)
                    x[i] = x[i] + alpha * ph[i];

                residual = T.Sqrt(__Dot(s, s, n));
                iteration++;
                break;
            }

            preconditioner.Apply(s, sh);

            __Multiply(sh, t);
            omega = __Dot(t, s, n) / __Dot(t, t, n);

            for (Int32 i = 0; i < n; i++)
            {
                x[i] = x[i] + alpha * ph[i] + omega * sh[i];
                r[i] = s[i] - omega * t[i];
            }

            residual = T.Sqrt(__Dot(r, r, n));
            iteration++;

            if (omega == T.Zero)
                break;
        }

        return new SolveResult<T>(NDArray<T>.FromArray(x, n), iteration, residual / bNorm, residual <= tolerance * bNorm);
    }

    public SolveResult<T> BiCgStab(NDArray<T> b) => BiCgStab(b, Kernels.Epsilon<T>() * T.CreateChecked(100), Rows * 10 + 100);

    private Void __CheckSquare(NDArray<T> b)
    {
        if (Rows != Columns)
            throw new ArgumentException("the matrix must be square");

        if (b.Length != Rows)
            throw new ArgumentException("the right side has not the length of the rows");
    }

    private static T __Dot(T[] a, T[] b, Int32 n)
    {
        T sum = T.Zero;
        for (Int32 k = 0; k < n; k++)
            sum = sum + a[k] * b[k];

        return sum;
    }
}

////////// ////////// ////////// ////////// //////////

// The result of an iterative solver.
public sealed class SolveResult<T> where T : IFloatingPointIeee754<T>
{
    public SolveResult(NDArray<T> x, Int32 iterations, T relativeResidual, Boolean converged)
    {
        X = x;
        Iterations = iterations;
        RelativeResidual = relativeResidual;
        Converged = converged;
    }

    public NDArray<T> X { get; private set; }

    public Int32 Iterations { get; private set; }

    // The norm of b - A x, divided by the norm of b.
    public T RelativeResidual { get; private set; }

    public Boolean Converged { get; private set; }
}
