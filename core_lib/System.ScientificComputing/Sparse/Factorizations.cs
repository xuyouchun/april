/*
 *  System.ScientificComputing.dll
 *
 *  The direct solvers of the sparse systems, and the preconditioners of the iterations. SparseLU: the factorization A = P^-1 L U with the exchange of rows (a column after the other, with
 *  a dense work vector). SparseCholesky: A = L L^T of a matrix that is symmetric and positive definite (a column after the other). ReverseCuthillMcKee: the order of the rows and of the
 *  columns that makes the profile of the matrix narrow, so that the factors have few values that are not 0. IncompleteLU (ILU(0)) and IncompleteCholesky (IC(0)): the factors that keep
 *  the places of the values of A, used as the preconditioner of the iterations (SparseMatrix.ConjugateGradient / BiCgStab). ComplexSparseMatrix: the same form for Complex numbers.
 */

import System;

namespace Sparse;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

// A preconditioner: z = M^-1 r, where M is near to the matrix of the system.
public interface IPreconditioner<T> where T : IFloatingPointIeee754<T>
{
    Void Apply(T[] r, T[] z);
}

// The preconditioner of the diagonal (Jacobi).
public sealed class DiagonalPreconditioner<T> : IPreconditioner<T> where T : IFloatingPointIeee754<T>
{
    public DiagonalPreconditioner(SparseMatrix<T> a)
    {
        Int32 n = Math.Min(a.Rows, a.Columns);
        __inverse = new T[n];

        for (Int32 i = 0; i < n; i++)
        {
            T d = a[i, i];
            __inverse[i] = d == T.Zero? T.One : T.One / d;
        }
    }

    public Void Apply(T[] r, T[] z)
    {
        for (Int32 i = 0; i < __inverse.Length; i++)
            z[i] = r[i] * __inverse[i];
    }

    private T[] __inverse;
}

////////// ////////// ////////// ////////// //////////

// The values and the places of the columns that are made one after the other.
internal sealed class SparseColumns<T> where T : IFloatingPointIeee754<T>
{
    public SparseColumns(Int32 n)
    {
        Start = new Int32[n + 1];
        Index = new Int32[Math.Max(16, n * 4)];
        Value = new T[Index.Length];
        Count = 0;
    }

    public Int32[] Start;
    public Int32[] Index;
    public T[] Value;
    public Int32 Count;

    public Void Add(Int32 index, T value)
    {
        if (Count == Index.Length)
        {
            Int32[] index2 = new Int32[Count * 2];
            T[] value2 = new T[Count * 2];
            for (Int32 k = 0; k < Count; k++)
            {
                index2[k] = Index[k];
                value2[k] = Value[k];
            }

            Index = index2;
            Value = value2;
        }

        Index[Count] = index;
        Value[Count] = value;
        Count++;
    }

    public Void Close(Int32 column)
    {
        Start[column + 1] = Count;
    }
}

////////// ////////// ////////// ////////// //////////

// A = P^-1 L U: L is lower triangular and has 1 on its diagonal, U is upper triangular; the rows are exchanged to take the greatest values as the pivots.
public sealed class SparseLU<T> where T : IFloatingPointIeee754<T>
{
    public SparseLU(SparseMatrix<T> matrix)
    {
        __Factor(matrix, false);
    }

    // With ordering = true the columns are put in the order of ReverseCuthillMcKee (fewer values that are not 0 in the factors).
    public SparseLU(SparseMatrix<T> matrix, Boolean ordering)
    {
        __Factor(matrix, ordering);
    }

    public Int32 Size => __n;

    public Boolean IsSingular => __singular;

    // The number of the values that are stored in L and in U.
    public Int32 FactorCount => __l.Count + __u.Count;

    // The determinant: the product of the diagonal of U, with the sign of the exchanges of the rows and of the columns.
    public T Determinant
    {
        get
        {
            if (__singular)
                return T.Zero;

            T result = T.One;
            for (Int32 k = 0; k < __n; k++)
                result = result * __diagonal[k];

            return (__Parity(__pivotRow) + __Parity(__order)) % 2 == 0? result : -result;
        }
    }

    // The x of A x = b (b is a vector, or a matrix that has the vectors as columns).
    public NDArray<T> Solve(NDArray<T> b)
    {
        if (__singular)
            throw new ArgumentException("the matrix is singular");

        if (b.Dimension(0) != __n)
            throw new ArgumentException("the right side has not the size of the matrix");

        if (b.Rank == 1)
            return NDArray<T>.FromArray(__SolveVector(b.ToArray()), __n);

        Int32 columns = b.Dimension(1);
        NDArray<T> result = new NDArray<T>(__n, columns);
        for (Int32 c = 0; c < columns; c++)
        {
            T[] x = __SolveVector(b.Column(c).ToArray());
            for (Int32 i = 0; i < __n; i++)
                result[i, c] = x[i];
        }

        return result;
    }

    private T[] __SolveVector(T[] b)
    {
        // L z = b, in the numbering of the rows of the matrix; y[k] is the value of the pivot row of the step k.
        T[] z = new T[__n];
        for (Int32 i = 0; i < __n; i++)
            z[i] = b[i];

        T[] y = new T[__n];
        for (Int32 k = 0; k < __n; k++)
        {
            T zk = z[__pivotRow[k]];
            y[k] = zk;

            if (zk == T.Zero)
                continue;

            for (Int32 p = __l.Start[k]; p < __l.Start[k + 1]; p++)
                z[__l.Index[p]] = z[__l.Index[p]] - __l.Value[p] * zk;
        }

        // U w = y, from the last column; the unknown w[j] is the one of the column __order[j].
        for (Int32 j = __n - 1; j >= 0; j--)
        {
            T wj = y[j] / __diagonal[j];
            y[j] = wj;

            if (wj == T.Zero)
                continue;

            for (Int32 p = __u.Start[j]; p < __u.Start[j + 1]; p++)
                y[__u.Index[p]] = y[__u.Index[p]] - __u.Value[p] * wj;
        }

        T[] x = new T[__n];
        for (Int32 j = 0; j < __n; j++)
            x[__order[j]] = y[j];

        return x;
    }

    private Void __Factor(SparseMatrix<T> matrix, Boolean ordering)
    {
        if (matrix.Rows != matrix.Columns)
            throw new ArgumentException("the factorization needs a matrix that is square");

        __n = matrix.Rows;
        Int32 n = __n;
        __order = ordering? matrix.ReverseCuthillMcKee() : __Identity(n);
        __pivotRow = new Int32[n];
        __diagonal = new T[n];
        __l = new SparseColumns<T>(n);
        __u = new SparseColumns<T>(n);

        // The row j of the transpose is the column j of the matrix.
        SparseMatrix<T> columns = matrix.Transpose();
        Int32[] pinv = new Int32[n];
        for (Int32 i = 0; i < n; i++)
            pinv[i] = -1;

        T[] x = new T[n];
        Boolean[] touched = new Boolean[n];
        Int32[] pattern = new Int32[n];

        for (Int32 j = 0; j < n; j++)
        {
            Int32 source = __order[j];
            Int32 count = 0;

            for (Int32 p = columns.RowStart[source]; p < columns.RowStart[source + 1]; p++)
            {
                Int32 i = columns.ColumnIndex[p];
                x[i] = columns.Values[p];
                touched[i] = true;
                pattern[count] = i;
                count++;
            }

            // The column is made by the columns of L that are before: x = L^-1 a, in the order of the steps.
            for (Int32 k = 0; k < j; k++)
            {
                Int32 row = __pivotRow[k];
                if (!touched[row])
                    continue;

                T u = x[row];
                if (u == T.Zero)
                    continue;

                __u.Add(k, u);

                for (Int32 p = __l.Start[k]; p < __l.Start[k + 1]; p++)
                {
                    Int32 i = __l.Index[p];
                    if (!touched[i])
                    {
                        touched[i] = true;
                        pattern[count] = i;
                        count++;
                        x[i] = T.Zero;
                    }

                    x[i] = x[i] - __l.Value[p] * u;
                }
            }

            // The pivot: the greatest value of the rows that are not pivots yet.
            Int32 best = -1;
            T largest = T.Zero;
            for (Int32 q = 0; q < count; q++)
            {
                Int32 i = pattern[q];
                if (pinv[i] >= 0)
                    continue;

                T size = T.Abs(x[i]);
                if (size > largest)
                {
                    largest = size;
                    best = i;
                }
            }

            if (best < 0 || largest == T.Zero)
            {
                __singular = true;
                return;
            }

            T pivot = x[best];
            __diagonal[j] = pivot;
            __pivotRow[j] = best;
            pinv[best] = j;

            for (Int32 q = 0; q < count; q++)
            {
                Int32 i = pattern[q];
                if (pinv[i] < 0 && x[i] != T.Zero)
                    __l.Add(i, x[i] / pivot);
            }

            __u.Close(j);
            __l.Close(j);

            for (Int32 q = 0; q < count; q++)
            {
                Int32 i = pattern[q];
                x[i] = T.Zero;
                touched[i] = false;
            }
        }
    }

    private static Int32[] __Identity(Int32 n)
    {
        Int32[] result = new Int32[n];
        for (Int32 i = 0; i < n; i++)
            result[i] = i;

        return result;
    }

    // The parity of the number of the exchanges that make a permutation (the number of the cycles).
    private static Int32 __Parity(Int32[] permutation)
    {
        Int32 n = permutation.Length;
        Boolean[] seen = new Boolean[n];
        Int32 exchanges = 0;

        for (Int32 i = 0; i < n; i++)
        {
            if (seen[i])
                continue;

            Int32 length = 0;
            for (Int32 j = i; !seen[j]; j = permutation[j])
            {
                seen[j] = true;
                length++;
            }

            exchanges += length - 1;
        }

        return exchanges % 2;
    }

    private Int32 __n;
    private Boolean __singular;
    private Int32[] __order;
    private Int32[] __pivotRow;
    private T[] __diagonal;
    private SparseColumns<T> __l;
    private SparseColumns<T> __u;
}

////////// ////////// ////////// ////////// //////////

// A = L L^T of a matrix that is symmetric and positive definite (only the lower triangle is read).
public sealed class SparseCholesky<T> where T : IFloatingPointIeee754<T>
{
    public SparseCholesky(SparseMatrix<T> matrix)
    {
        __Factor(matrix, false);
    }

    // With ordering = true the rows and the columns are put in the order of ReverseCuthillMcKee (fewer values that are not 0 in L).
    public SparseCholesky(SparseMatrix<T> matrix, Boolean ordering)
    {
        __Factor(matrix, ordering);
    }

    public Int32 Size => __n;

    public Boolean IsPositiveDefinite => __positive;

    public Int32 FactorCount => __l.Count;

    // The determinant of the matrix: the square of the product of the diagonal of L.
    public T Determinant
    {
        get
        {
            T result = T.One;
            for (Int32 k = 0; k < __n; k++)
                result = result * __diagonal[k];

            return result * result;
        }
    }

    public NDArray<T> Solve(NDArray<T> b)
    {
        if (!__positive)
            throw new ArgumentException("the matrix is not positive definite");

        if (b.Dimension(0) != __n)
            throw new ArgumentException("the right side has not the size of the matrix");

        if (b.Rank == 1)
            return NDArray<T>.FromArray(__SolveVector(b.ToArray()), __n);

        Int32 columns = b.Dimension(1);
        NDArray<T> result = new NDArray<T>(__n, columns);
        for (Int32 c = 0; c < columns; c++)
        {
            T[] x = __SolveVector(b.Column(c).ToArray());
            for (Int32 i = 0; i < __n; i++)
                result[i, c] = x[i];
        }

        return result;
    }

    private T[] __SolveVector(T[] b)
    {
        // The unknowns are in the order of the ordering: y[j] is for the row __order[j].
        T[] y = new T[__n];
        for (Int32 j = 0; j < __n; j++)
            y[j] = b[__order[j]];

        // L w = y: by columns, from the first.
        for (Int32 j = 0; j < __n; j++)
        {
            T wj = y[j] / __diagonal[j];
            y[j] = wj;

            for (Int32 p = __l.Start[j]; p < __l.Start[j + 1]; p++)
                y[__l.Index[p]] = y[__l.Index[p]] - __l.Value[p] * wj;
        }

        // L^T v = w: by columns, from the last.
        for (Int32 j = __n - 1; j >= 0; j--)
        {
            T sum = y[j];
            for (Int32 p = __l.Start[j]; p < __l.Start[j + 1]; p++)
                sum = sum - __l.Value[p] * y[__l.Index[p]];

            y[j] = sum / __diagonal[j];
        }

        T[] x = new T[__n];
        for (Int32 j = 0; j < __n; j++)
            x[__order[j]] = y[j];

        return x;
    }

    private Void __Factor(SparseMatrix<T> matrix, Boolean ordering)
    {
        if (matrix.Rows != matrix.Columns)
            throw new ArgumentException("the factorization needs a matrix that is square");

        __n = matrix.Rows;
        Int32 n = __n;
        __positive = true;
        __order = ordering? matrix.ReverseCuthillMcKee() : __Identity(n);
        __diagonal = new T[n];
        __l = new SparseColumns<T>(n);

        Int32[] position = new Int32[n];
        for (Int32 j = 0; j < n; j++)
            position[__order[j]] = j;

        // The rows of L: for each row, the columns that have a value in it (and the values: the places in the columns of L).
        Int32[] rowCount = new Int32[n];
        Int32[][] rowColumns = new Int32[n][];
        Int32[][] rowPlaces = new Int32[n][];

        for (Int32 i = 0; i < n; i++)
        {
            rowColumns[i] = new Int32[4];
            rowPlaces[i] = new Int32[4];
        }

        T[] x = new T[n];
        Boolean[] touched = new Boolean[n];
        Int32[] pattern = new Int32[n];

        for (Int32 j = 0; j < n; j++)
        {
            Int32 count = 0;
            Int32 source = __order[j];

            // The lower part of the column j of the permuted matrix: the entries (source, c) of the row of the matrix, whose position is not less than j (A is symmetric).
            for (Int32 p = matrix.RowStart[source]; p < matrix.RowStart[source + 1]; p++)
            {
                Int32 i = position[matrix.ColumnIndex[p]];
                if (i < j)
                    continue;

                x[i] = matrix.Values[p];
                touched[i] = true;
                pattern[count] = i;
                count++;
            }

            // x = x - L(:, k) L(j, k) for each column k that has a value in the row j.
            for (Int32 q = 0; q < rowCount[j]; q++)
            {
                Int32 k = rowColumns[j][q];
                T ljk = __l.Value[rowPlaces[j][q]];

                for (Int32 p = rowPlaces[j][q]; p < __l.Start[k + 1]; p++)
                {
                    Int32 i = __l.Index[p];
                    if (!touched[i])
                    {
                        touched[i] = true;
                        pattern[count] = i;
                        count++;
                        x[i] = T.Zero;
                    }

                    x[i] = x[i] - __l.Value[p] * ljk;
                }
            }

            T d = touched[j]? x[j] : T.Zero;
            if (!(d > T.Zero))
            {
                __positive = false;
                return;
            }

            T root = T.Sqrt(d);
            __diagonal[j] = root;

            // The column j of L, in the order of the rows that go up.
            Int32[] rows = new Int32[count];
            Int32 used = 0;
            for (Int32 q = 0; q < count; q++)
            {
                if (pattern[q] > j && x[pattern[q]] != T.Zero)
                {
                    rows[used] = pattern[q];
                    used++;
                }
            }

            Int32[] sorted = new Int32[used];
            for (Int32 q = 0; q < used; q++)
                sorted[q] = rows[q];

            __Sort(sorted);

            for (Int32 q = 0; q < used; q++)
            {
                Int32 i = sorted[q];
                Int32 place = __l.Count;
                __l.Add(i, x[i] / root);

                // The row i has a value in the column j, at this place.
                if (rowCount[i] == rowColumns[i].Length)
                {
                    Int32[] columns2 = new Int32[rowCount[i] * 2], places2 = new Int32[rowCount[i] * 2];
                    for (Int32 r = 0; r < rowCount[i]; r++)
                    {
                        columns2[r] = rowColumns[i][r];
                        places2[r] = rowPlaces[i][r];
                    }

                    rowColumns[i] = columns2;
                    rowPlaces[i] = places2;
                }

                rowColumns[i][rowCount[i]] = j;
                rowPlaces[i][rowCount[i]] = place;
                rowCount[i]++;
            }

            __l.Close(j);

            for (Int32 q = 0; q < count; q++)
            {
                x[pattern[q]] = T.Zero;
                touched[pattern[q]] = false;
            }
        }
    }

    // The sort by the insertion (the columns are short) or the heap sort for a long one.
    private static Void __Sort(Int32[] items)
    {
        Int32 n = items.Length;
        if (n < 2)
            return;

        // The shell sort.
        Int32 gap = 1;
        while (gap < n / 3)
            gap = gap * 3 + 1;

        for (; gap >= 1; gap /= 3)
        {
            for (Int32 i = gap; i < n; i++)
            {
                Int32 value = items[i];
                Int32 j = i;
                while (j >= gap && items[j - gap] > value)
                {
                    items[j] = items[j - gap];
                    j -= gap;
                }

                items[j] = value;
            }
        }
    }

    private static Int32[] __Identity(Int32 n)
    {
        Int32[] result = new Int32[n];
        for (Int32 i = 0; i < n; i++)
            result[i] = i;

        return result;
    }

    private Int32 __n;
    private Boolean __positive;
    private Int32[] __order;
    private T[] __diagonal;
    private SparseColumns<T> __l;
}

////////// ////////// ////////// ////////// //////////

// The incomplete factorization ILU(0): L and U have the places of the values of A (no fill), the preconditioner M = L U.
public sealed class IncompleteLU<T> : IPreconditioner<T> where T : IFloatingPointIeee754<T>
{
    public IncompleteLU(SparseMatrix<T> a)
    {
        if (a.Rows != a.Columns)
            throw new ArgumentException("the factorization needs a matrix that is square");

        __n = a.Rows;
        Int32 n = __n;
        __start = a.RowStart;
        __index = a.ColumnIndex;
        __value = new T[a.Values.Length];
        for (Int32 k = 0; k < __value.Length; k++)
            __value[k] = a.Values[k];
        __diagonal = new Int32[n];

        Int32[] placeOf = new Int32[n];
        for (Int32 j = 0; j < n; j++)
            placeOf[j] = -1;

        for (Int32 i = 0; i < n; i++)
        {
            __diagonal[i] = -1;
            for (Int32 p = __start[i]; p < __start[i + 1]; p++)
            {
                placeOf[__index[p]] = p;
                if (__index[p] == i)
                    __diagonal[i] = p;
            }

            if (__diagonal[i] < 0)
                throw new ArgumentException("the matrix has a diagonal value that is 0 or not stored");

            // The row i: for each column k before the diagonal, the row is reduced by the row k of U.
            for (Int32 p = __start[i]; p < __diagonal[i]; p++)
            {
                Int32 k = __index[p];
                T pivot = __value[__diagonal[k]];
                if (pivot == T.Zero)
                    throw new ArgumentException("the factorization has a pivot that is 0");

                T factor = __value[p] / pivot;
                __value[p] = factor;

                for (Int32 q = __diagonal[k] + 1; q < __start[k + 1]; q++)
                {
                    Int32 place = placeOf[__index[q]];
                    if (place >= 0)
                        __value[place] = __value[place] - factor * __value[q];
                }
            }

            for (Int32 p = __start[i]; p < __start[i + 1]; p++)
                placeOf[__index[p]] = -1;

            if (__value[__diagonal[i]] == T.Zero)
                throw new ArgumentException("the factorization has a pivot that is 0");
        }
    }

    // z = (L U)^-1 r.
    public Void Apply(T[] r, T[] z)
    {
        for (Int32 i = 0; i < __n; i++)
        {
            T sum = r[i];
            for (Int32 p = __start[i]; p < __diagonal[i]; p++)
                sum = sum - __value[p] * z[__index[p]];

            z[i] = sum;
        }

        for (Int32 i = __n - 1; i >= 0; i--)
        {
            T sum = z[i];
            for (Int32 p = __diagonal[i] + 1; p < __start[i + 1]; p++)
                sum = sum - __value[p] * z[__index[p]];

            z[i] = sum / __value[__diagonal[i]];
        }
    }

    private Int32 __n;
    private Int32[] __start;
    private Int32[] __index;
    private T[] __value;
    private Int32[] __diagonal;
}

////////// ////////// ////////// ////////// //////////

// The incomplete factorization IC(0) of a matrix that is symmetric and positive definite: L has the places of the lower triangle of A, the preconditioner M = L L^T.
public sealed class IncompleteCholesky<T> : IPreconditioner<T> where T : IFloatingPointIeee754<T>
{
    public IncompleteCholesky(SparseMatrix<T> a)
    {
        if (a.Rows != a.Columns)
            throw new ArgumentException("the factorization needs a matrix that is square");

        __n = a.Rows;
        Int32 n = __n;

        // The lower triangle, by rows.
        __start = new Int32[n + 1];
        Int32 count = 0;
        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 p = a.RowStart[i]; p < a.RowStart[i + 1]; p++)
            {
                if (a.ColumnIndex[p] <= i)
                    count++;
            }

            __start[i + 1] = count;
        }

        __index = new Int32[count];
        __value = new T[count];
        Int32 at = 0;
        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 p = a.RowStart[i]; p < a.RowStart[i + 1]; p++)
            {
                if (a.ColumnIndex[p] <= i)
                {
                    __index[at] = a.ColumnIndex[p];
                    __value[at] = a.Values[p];
                    at++;
                }
            }

            if (__start[i + 1] == __start[i] || __index[__start[i + 1] - 1] != i)
                throw new ArgumentException("the matrix has a diagonal value that is not stored");
        }

        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 p = __start[i]; p < __start[i + 1]; p++)
            {
                Int32 j = __index[p];

                // The sum of L(i, k) L(j, k) over the columns k < j that the rows i and j have both.
                T sum = __value[p];
                Int32 a1 = __start[i], a2 = __start[j];
                while (a1 < p && a2 < __start[j + 1] && __index[a2] < j)
                {
                    if (__index[a1] == __index[a2])
                    {
                        sum = sum - __value[a1] * __value[a2];
                        a1++;
                        a2++;
                    }
                    else if (__index[a1] < __index[a2])
                        a1++;
                    else
                        a2++;
                }

                if (j < i)
                {
                    __value[p] = sum / __value[__start[j + 1] - 1];
                }
                else
                {
                    if (!(sum > T.Zero))
                        throw new ArgumentException("the matrix is not positive definite for the incomplete factorization");

                    __value[p] = T.Sqrt(sum);
                }
            }
        }
    }

    // z = (L L^T)^-1 r.
    public Void Apply(T[] r, T[] z)
    {
        for (Int32 i = 0; i < __n; i++)
        {
            T sum = r[i];
            Int32 last = __start[i + 1] - 1;
            for (Int32 p = __start[i]; p < last; p++)
                sum = sum - __value[p] * z[__index[p]];

            z[i] = sum / __value[last];
        }

        for (Int32 i = __n - 1; i >= 0; i--)
        {
            Int32 last = __start[i + 1] - 1;
            T zi = z[i] / __value[last];
            z[i] = zi;

            for (Int32 p = __start[i]; p < last; p++)
                z[__index[p]] = z[__index[p]] - __value[p] * zi;
        }
    }

    private Int32 __n;
    private Int32[] __start;
    private Int32[] __index;
    private T[] __value;
}

////////// ////////// ////////// ////////// //////////

// The matrix of Complex numbers that has few values that are not 0 (the form CSR). The direct solution and the iterations are made on the real matrix of 2n x 2n that has the same
// system: [Re -Im; Im Re] [x; y] = [b; c] for (Re + i Im) (x + i y) = b + i c.
public sealed class ComplexSparseMatrix
{
    private ComplexSparseMatrix(Int32 rows, Int32 columns, Int32[] rowStart, Int32[] columnIndex, Complex[] values)
    {
        Rows = rows;
        Columns = columns;
        RowStart = rowStart;
        ColumnIndex = columnIndex;
        Values = values;
    }

    public Int32 Rows { get; private set; }

    public Int32 Columns { get; private set; }

    public Int32 Count => Values.Length;

    public Int32[] RowStart { get; private set; }

    public Int32[] ColumnIndex { get; private set; }

    public Complex[] Values { get; private set; }

    // The matrix of the triplets (the values of the same place are added, the zeros are not stored).
    public static ComplexSparseMatrix FromTriplets(Int32 rows, Int32 columns, Int32[] rowIndex, Int32[] columnIndex, Complex[] values)
    {
        if (rowIndex.Length != columnIndex.Length || rowIndex.Length != values.Length)
            throw new ArgumentException("the three arrays must have the same length");

        // The real and the imaginary parts take the same places: the real matrix of the real parts is made with the places, and the imaginary parts follow them.
        Int32 count = values.Length;
        Double[] real = new Double[count], imaginary = new Double[count];
        for (Int32 k = 0; k < count; k++)
        {
            real[k] = values[k].Real;
            imaginary[k] = values[k].Imaginary;
        }

        // The places are given an item that is not 0 (the index of the triplet + 1) to make the pattern; the parts are read back by the position of the place.
        SparseMatrix<Double> pattern = SparseMatrix<Double>.FromTriplets(rows, columns, rowIndex, columnIndex, __Ones(count));
        Int32[] start = pattern.RowStart, index = pattern.ColumnIndex;
        Complex[] items = new Complex[index.Length];

        for (Int32 k = 0; k < count; k++)
        {
            Int32 place = __Find(start, index, rowIndex[k], columnIndex[k]);
            if (place >= 0)
                items[place] = items[place] + values[k];
        }

        // The places that have a sum of 0 stay (they do no harm).
        return new ComplexSparseMatrix(rows, columns, __Copy(start), __Copy(index), items);
    }

    public static ComplexSparseMatrix FromDense(NDArray<Complex> a)
    {
        if (a.Rank != 2)
            throw new ArgumentException("a matrix is needed");

        Int32 rows = a.Dimension(0), columns = a.Dimension(1);
        Int32[] start = new Int32[rows + 1];
        Int32 count = 0;

        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                if (a[i, j] != Complex.Zero)
                    count++;
            }

            start[i + 1] = count;
        }

        Int32[] index = new Int32[count];
        Complex[] items = new Complex[count];
        Int32 at = 0;
        for (Int32 i = 0; i < rows; i++)
        {
            for (Int32 j = 0; j < columns; j++)
            {
                if (a[i, j] != Complex.Zero)
                {
                    index[at] = j;
                    items[at] = a[i, j];
                    at++;
                }
            }
        }

        return new ComplexSparseMatrix(rows, columns, start, index, items);
    }

    public NDArray<Complex> ToDense()
    {
        NDArray<Complex> result = new NDArray<Complex>(Rows, Columns);
        for (Int32 i = 0; i < Rows; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
                result[i, ColumnIndex[p]] = Values[p];
        }

        return result;
    }

    public Complex this[Int32 i, Int32 j]
    {
        get
        {
            Int32 place = __Find(RowStart, ColumnIndex, i, j);
            return place >= 0? Values[place] : Complex.Zero;
        }
    }

    // Sets the value at (i, j): a value is stored, replaced or (a zero) removed. The arrays are made again (they may be the ones of another matrix), so it costs
    // O(Count): to make a matrix of many values use FromTriplets.
    public void Set(Int32 i, Int32 j, Complex value)
    {
        if ((UInt32)i >= (UInt32)Rows || (UInt32)j >= (UInt32)Columns)
            throw new OutOfRangeException();

        Int32 end = RowStart[i + 1];
        Int32 p = RowStart[i];
        while (p < end && ColumnIndex[p] < j)
            p++;

        Boolean found = p < end && ColumnIndex[p] == j;
        Boolean zero = value == Complex.Zero;

        if (found && !zero)
        {
            Complex[] same = new Complex[Values.Length];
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
        Complex[] values = new Complex[count];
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

    public NDArray<Complex> MatVec(NDArray<Complex> x)
    {
        if (x.Length != Columns)
            throw new ArgumentException("the vector has not the length of the columns");

        NDArray<Complex> result = new NDArray<Complex>(Rows);
        for (Int32 i = 0; i < Rows; i++)
        {
            Complex sum = Complex.Zero;
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
                sum = sum + Values[p] * x[ColumnIndex[p]];

            result[i] = sum;
        }

        return result;
    }

    // The product of two sparse matrices: the row i of the result is the sum of the rows of `other` that the values of the row i of this one pick (the triplets that have the
    // same place are added by FromTriplets).
    public ComplexSparseMatrix Multiply(ComplexSparseMatrix other)
    {
        if (Columns != other.Rows)
            throw new ArgumentException("the matrices have not the sizes of a product");

        Int32 count = 0;
        for (Int32 p = 0; p < Values.Length; p++)
            count += other.RowStart[ColumnIndex[p] + 1] - other.RowStart[ColumnIndex[p]];

        Int32[] rowIndex = new Int32[count];
        Int32[] columnIndex = new Int32[count];
        Complex[] items = new Complex[count];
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

    public static ComplexSparseMatrix operator *(ComplexSparseMatrix a, ComplexSparseMatrix b) => a.Multiply(b);

    public static NDArray<Complex> operator *(ComplexSparseMatrix a, NDArray<Complex> x) => a.MatVec(x);

    public ComplexSparseMatrix Transpose() => __Transposed(false);

    // The transpose of the conjugates (the adjoint).
    public ComplexSparseMatrix ConjugateTranspose() => __Transposed(true);

    private ComplexSparseMatrix __Transposed(Boolean conjugate)
    {
        Int32[] count = new Int32[Columns + 1];
        for (Int32 p = 0; p < Count; p++)
            count[ColumnIndex[p] + 1]++;

        for (Int32 j = 0; j < Columns; j++)
            count[j + 1] += count[j];

        Int32[] fill = new Int32[Columns];
        Int32[] index = new Int32[Count];
        Complex[] items = new Complex[Count];

        for (Int32 i = 0; i < Rows; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
            {
                Int32 j = ColumnIndex[p];
                Int32 at = count[j] + fill[j];
                fill[j]++;
                index[at] = i;
                items[at] = conjugate? Complex.Conjugate(Values[p]) : Values[p];
            }
        }

        return new ComplexSparseMatrix(Columns, Rows, count, index, items);
    }

    public ComplexSparseMatrix Scale(Complex factor)
    {
        Complex[] items = new Complex[Count];
        for (Int32 p = 0; p < Count; p++)
            items[p] = Values[p] * factor;

        return new ComplexSparseMatrix(Rows, Columns, __Copy(RowStart), __Copy(ColumnIndex), items);
    }

    // The solution of A x = b by the factorization of the real system of 2n x 2n (ordering = true makes the factors smaller for the matrices that come from a mesh).
    public NDArray<Complex> Solve(NDArray<Complex> b, Boolean ordering = true)
    {
        __CheckSquare(b);

        SparseLU<Double> lu = new SparseLU<Double>(__Real(), ordering);
        if (lu.IsSingular)
            throw new ArgumentException("the matrix is singular");

        return __Combine(lu.Solve(__RealRight(b)));
    }

    // The solution by the iterations (the stabilised biconjugate gradients on the real system), for the matrices that are too big for the factorization.
    public SolveResult<Double> SolveIterative(NDArray<Complex> b, Double tolerance, Int32 maxIterations, out NDArray<Complex> x)
    {
        __CheckSquare(b);

        SparseMatrix<Double> real = __Real();
        SolveResult<Double> result = real.BiCgStab(__RealRight(b), tolerance, maxIterations);
        x = __Combine(result.X);

        return result;
    }

    // The solution by the conjugate gradients (the matrix is Hermitian and positive definite: then the real system of 2n x 2n is symmetric and positive definite).
    public SolveResult<Double> ConjugateGradient(NDArray<Complex> b, Double tolerance, Int32 maxIterations, out NDArray<Complex> x)
    {
        __CheckSquare(b);

        SparseMatrix<Double> real = __Real();
        SolveResult<Double> result = real.ConjugateGradient(__RealRight(b), tolerance, maxIterations);
        x = __Combine(result.X);

        return result;
    }

    private Void __CheckSquare(NDArray<Complex> b)
    {
        if (Rows != Columns)
            throw new ArgumentException("the matrix must be square");

        if (b.Length != Rows)
            throw new ArgumentException("the right side has not the length of the rows");
    }

    private SparseMatrix<Double> __Real()
    {
        Int32 n = Rows;
        Int32 count = Count * 4;
        Int32[] rowIndex = new Int32[count], columnIndex = new Int32[count];
        Double[] items = new Double[count];
        Int32 at = 0;

        for (Int32 i = 0; i < n; i++)
        {
            for (Int32 p = RowStart[i]; p < RowStart[i + 1]; p++)
            {
                Int32 j = ColumnIndex[p];
                Double re = Values[p].Real, im = Values[p].Imaginary;

                rowIndex[at] = i;
                columnIndex[at] = j;
                items[at] = re;
                at++;

                rowIndex[at] = i;
                columnIndex[at] = j + n;
                items[at] = -im;
                at++;

                rowIndex[at] = i + n;
                columnIndex[at] = j;
                items[at] = im;
                at++;

                rowIndex[at] = i + n;
                columnIndex[at] = j + n;
                items[at] = re;
                at++;
            }
        }

        return SparseMatrix<Double>.FromTriplets(2 * n, 2 * n, rowIndex, columnIndex, items);
    }

    private NDArray<Double> __RealRight(NDArray<Complex> b)
    {
        Int32 n = Rows;
        NDArray<Double> result = new NDArray<Double>(2 * n);
        for (Int32 i = 0; i < n; i++)
        {
            result[i] = b[i].Real;
            result[i + n] = b[i].Imaginary;
        }

        return result;
    }

    private NDArray<Complex> __Combine(NDArray<Double> x)
    {
        Int32 n = Rows;
        NDArray<Complex> result = new NDArray<Complex>(n);
        for (Int32 i = 0; i < n; i++)
            result[i] = new Complex(x[i], x[i + n]);

        return result;
    }

    private static Int32[] __Copy(Int32[] a)
    {
        Int32[] result = new Int32[a.Length];
        for (Int32 k = 0; k < a.Length; k++)
            result[k] = a[k];

        return result;
    }

    private static Double[] __Ones(Int32 count)
    {
        Double[] result = new Double[count];
        for (Int32 k = 0; k < count; k++)
            result[k] = 1;

        return result;
    }

    // The place of the value (i, j) in the arrays of the form CSR (-1 when it is not stored).
    private static Int32 __Find(Int32[] start, Int32[] index, Int32 i, Int32 j)
    {
        Int32 low = start[i], high = start[i + 1] - 1;
        while (low <= high)
        {
            Int32 middle = (low + high) / 2;
            if (index[middle] == j)
                return middle;

            if (index[middle] < j)
                low = middle + 1;
            else
                high = middle - 1;
        }

        return -1;
    }
}
