/*
 *  System.ScientificComputing.dll
 *
 *  Sci (the part for more functions): the functions of the language `sci` that the library has already (statistics, matrices, the decompositions, polynomials, interpolation,
 *  random numbers), as methods of Sci for the values of the language (Double, Complex, NDArray<Double>, NDArray<Complex>). The name of a function in the code is in lower case
 *  (cumsum); the method has the name that Scientific.MethodOf(name) makes (CumSum).
 *
 *  A vector is an array of one dimension; the statistics take the items of an array of any shape as one list.
 */

import System;

using System;
using System.Numerics;
using System.ScientificComputing.LinearAlgebra;
using System.ScientificComputing.NumericalAnalysis;
using System.ScientificComputing.Statistics;

public static partial class Sci
{
    ////////// The statistics

    // The product of all the items.
    public static Double Prod(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        Double p = 1.0;

        for (Int32 k = 0; k < items.Length; k++)
            p *= items[k];

        return p;
    }

    // The sums of the items until each one (the array is read as a list).
    public static NDArray<Double> CumSum(NDArray<Double> a) => Describe.CumulativeSum(a);

    public static NDArray<Double> CumProd(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        Double p = 1.0;

        for (Int32 k = 0; k < items.Length; k++)
        {
            p *= items[k];
            items[k] = p;
        }

        return NDArray<Double>.FromArray(items, items.Length);
    }

    // The differences of the neighbors of a vector (one item less).
    public static NDArray<Double> Diff(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        if (items.Length < 2)
            return new NDArray<Double>(0);

        Double[] result = new Double[items.Length - 1];
        for (Int32 k = 0; k < result.Length; k++)
            result[k] = items[k + 1] - items[k];

        return NDArray<Double>.FromArray(result, result.Length);
    }

    // The items in ascending order, as a vector.
    public static NDArray<Double> Sort(NDArray<Double> a) => Describe.Sorted(a);

    // The index (in the list of the items) of the greatest and of the least.
    public static Double ArgMax(NDArray<Double> a) => __Arg(a, false);

    public static Double ArgMin(NDArray<Double> a) => __Arg(a, true);

    // The variance and the standard deviation (the sum of the squares is divided by n - 1), the median.
    public static Double Var(NDArray<Double> a) => Describe.Variance(a);

    public static Double Std(NDArray<Double> a) => Describe.StdDev(a);

    public static Double Median(NDArray<Double> a) => Describe.Median(a);

    // The covariance and the correlation of two vectors.
    public static Double Cov(NDArray<Double> x, NDArray<Double> y) => Describe.Covariance(x, y);

    public static Double Corr(NDArray<Double> x, NDArray<Double> y) => Describe.Correlation(x, y);

    ////////// The numbers

    // -1, 0 or 1.
    public static Double Sign(Double x) => x > 0.0? 1.0 : x < 0.0? -1.0 : 0.0;

    public static NDArray<Double> Sign(NDArray<Double> a)
    {
        Double[] items = a.ToArray();
        for (Int32 k = 0; k < items.Length; k++)
            items[k] = Sign(items[k]);

        return NDArray<Double>.FromArray(items, a.Shape);
    }

    // The rest of a division that has the sign of the divisor (mod(-1, 3) is 2).
    public static Double Mod(Double a, Double b) => b == 0.0? a : a - Math.Floor(a / b) * b;

    public static NDArray<Double> Mod(NDArray<Double> a, Double b)
    {
        Double[] items = a.ToArray();
        for (Int32 k = 0; k < items.Length; k++)
            items[k] = Mod(items[k], b);

        return NDArray<Double>.FromArray(items, a.Shape);
    }

    ////////// The shape of arrays

    // The same items (row after row) in a matrix of rows x columns.
    public static NDArray<T> Reshape<T>(NDArray<T> a, Double rows, Double columns) where T : INumberBase<T>
    {
        Int32 r = __Int(rows);
        Int32 c = __Int(columns);

        if (r * c != a.Length)
            throw new ArgumentException("reshape: the matrix has not the same number of items");

        return a.Copy().Reshape(r, c);
    }

    // A vector gives the matrix that has it on its diagonal; a matrix gives the vector of its diagonal.
    public static NDArray<T> Diag<T>(NDArray<T> a) where T : INumberBase<T>
    {
        if (a.Rank == 1)
        {
            Int32 n = a.Length;
            NDArray<T> m = new NDArray<T>(n, n);

            for (Int32 k = 0; k < n; k++)
                m[k, k] = a[k];

            return m;
        }

        if (a.Rank != 2)
            throw new ArgumentException("diag: the argument is a vector or a matrix");

        Int32 count = Math.Min(a.Rows, a.Columns);
        T[] items = new T[count];

        for (Int32 k = 0; k < count; k++)
            items[k] = a[k, k];

        return NDArray<T>.FromArray(items, count);
    }

    // The product of Kronecker, the outer product of two vectors (a column by a row).
    public static NDArray<T> Kron<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T> => Linalg.Kron(a, b);

    public static NDArray<T> Outer<T>(NDArray<T> a, NDArray<T> b) where T : INumberBase<T> => Linalg.Outer(a, b);

    // The cross product of two vectors of 3 items.
    public static NDArray<Double> Cross(NDArray<Double> a, NDArray<Double> b)
    {
        if (a.Length != 3 || b.Length != 3)
            throw new ArgumentException("cross: the vectors have 3 items");

        Double[] x = a.ToArray();
        Double[] y = b.ToArray();

        return NDArray<Double>.FromArray(new Double[] { x[1] * y[2] - x[2] * y[1], x[2] * y[0] - x[0] * y[2], x[0] * y[1] - x[1] * y[0] }, 3);
    }

    ////////// The matrices

    // The eigenvalues of a matrix: complex numbers (use real(eig(A)) when they are real); EigSym is for a symmetric matrix: real, in ascending order.
    public static NDArray<Complex> Eig(NDArray<Double> a)
    {
        Eigenvalues<Double> e = new Eigenvalues<Double>(a);
        Double[] re = e.Real.ToArray();
        Double[] im = e.Imaginary.ToArray();
        Complex[] items = new Complex[re.Length];

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = new Complex(re[k], im[k]);

        return NDArray<Complex>.FromArray(items, items.Length);
    }

    public static NDArray<Complex> Eig(NDArray<Complex> a) => new ComplexEigenvalues(a).Values;

    public static NDArray<Double> EigSym(NDArray<Double> a) => new SymmetricEigen<Double>(a).Values;

    // The singular values (from the greatest), the rank, the condition number, the pseudo-inverse.
    public static NDArray<Double> Svd(NDArray<Double> a) => new SVD<Double>(a).Values;

    public static NDArray<Double> Svd(NDArray<Complex> a) => new ComplexSVD(a).Values;

    public static Double Rank(NDArray<Double> a) => new SVD<Double>(a).Rank();

    public static Double Rank(NDArray<Complex> a) => new ComplexSVD(a).Rank();

    public static Double Cond(NDArray<Double> a) => new SVD<Double>(a).Condition;

    public static Double Cond(NDArray<Complex> a) => new ComplexSVD(a).Condition;

    public static NDArray<Double> Pinv(NDArray<Double> a) => new SVD<Double>(a).PseudoInverse();

    public static NDArray<Complex> Pinv(NDArray<Complex> a) => new ComplexSVD(a).PseudoInverse();

    // The solution x of A x = b that has the least squares of the error (A has more rows than columns).
    public static NDArray<Double> LeastSquares(NDArray<Double> a, NDArray<Double> b) => Linalg.LeastSquares(a, b);

    // The lower triangular matrix L of a symmetric positive matrix A = L L'.
    public static NDArray<Double> Chol(NDArray<Double> a)
    {
        Cholesky<Double> c = new Cholesky<Double>(a);
        if (!c.IsPositiveDefinite)
            throw new ArgumentException("chol: the matrix is not positive definite");

        return c.L;
    }

    // The exponential and the square root of a matrix.
    public static NDArray<Double> Expm(NDArray<Double> a) => Linalg.Expm(a);

    public static NDArray<Double> Sqrtm(NDArray<Double> a) => Linalg.Sqrtm(a);

    ////////// The polynomials (the coefficients are from the lowest degree: [1, 2, 3] is 1 + 2 x + 3 x^2)

    // The coefficients of the polynomial of the degree that is the nearest to the points (x, y).
    public static NDArray<Double> PolyFit(NDArray<Double> x, NDArray<Double> y, Double degree)
    {
        Double[] c = Polynomial<Double>.Fit(x, y, __Int(degree)).Coefficients();
        return NDArray<Double>.FromArray(c, c.Length);
    }

    public static Double PolyVal(NDArray<Double> coefficients, Double x) => new Polynomial<Double>(coefficients.ToArray()).Evaluate(x);

    public static NDArray<Double> PolyVal(NDArray<Double> coefficients, NDArray<Double> x) => new Polynomial<Double>(coefficients.ToArray()).Evaluate(x);

    // The roots of the polynomial (complex numbers).
    public static NDArray<Complex> Roots(NDArray<Double> coefficients)
    {
        Eigenvalues<Double> e = new Polynomial<Double>(coefficients.ToArray()).Roots();
        Double[] re = e.Real.ToArray();
        Double[] im = e.Imaginary.ToArray();
        Complex[] items = new Complex[re.Length];

        for (Int32 k = 0; k < items.Length; k++)
            items[k] = new Complex(re[k], im[k]);

        return NDArray<Complex>.FromArray(items, items.Length);
    }

    ////////// Interpolation and integration

    // The value at xi of the line through the points (x, y) (the points are in ascending order).
    public static Double Interp(NDArray<Double> x, NDArray<Double> y, Double xi) => Interpolator<Double>.Linear(x, y).Evaluate(xi);

    public static NDArray<Double> Interp(NDArray<Double> x, NDArray<Double> y, NDArray<Double> xi) => Interpolator<Double>.Linear(x, y).Evaluate(xi);

    // The integral of samples y at the points x (the trapezoid rule), or at the distance 1.
    public static Double Trapezoid(NDArray<Double> y, NDArray<Double> x) => Integration.Trapezoid(y, x);

    public static Double Trapezoid(NDArray<Double> y) => Integration.Trapezoid(y, 1.0);

    ////////// The random numbers (uniform [0, 1) and normal; rand(n) is a vector of n numbers, rand(r, c) a matrix)

    private static Xoshiro256 __random = new Xoshiro256();

    // The same numbers again: seed(1);
    public static Void Seed(Double value)
    {
        __random = new Xoshiro256((UInt64)__Int(value));
    }

    public static NDArray<Double> Rand(Double n) => __random.Uniform(__Int(n));

    public static NDArray<Double> Rand(Double rows, Double columns) => __random.Uniform(__Int(rows), __Int(columns));

    public static NDArray<Double> RandN(Double n) => __random.Normal(__Int(n));

    public static NDArray<Double> RandN(Double rows, Double columns) => __random.Normal(__Int(rows), __Int(columns));

    ////////// What the methods use

    // The index of the least or the greatest item.
    internal static Double __Arg(NDArray<Double> a, Boolean least)
    {
        Double[] items = a.ToArray();
        if (items.Length == 0)
            throw new ArgumentException("the array has no items");

        Int32 best = 0;
        for (Int32 k = 1; k < items.Length; k++)
        {
            if (least? items[k] < items[best] : items[k] > items[best])
                best = k;
        }

        return best;
    }
}
