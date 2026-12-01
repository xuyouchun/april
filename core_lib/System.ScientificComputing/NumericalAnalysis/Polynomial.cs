/*
 *  System.ScientificComputing.dll
 *
 *  Polynomial<T>: c0 + c1 x + c2 x^2 + ... (the coefficients go from the lowest degree). The value (the rule of Horner), the derivative, the integral, the sum, the difference and the
 *  product, the roots (the eigenvalues of the companion matrix: real and complex), the fit of the data by the least squares.
 */

import System;

namespace NumericalAnalysis;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public sealed class Polynomial<T> : IStringable where T : IFloatingPointIeee754<T>
{
    // The coefficients from the lowest degree (the zeros at the end are not kept: the polynomial 0 has no coefficient).
    public Polynomial(params T[] coefficients)
    {
        Int32 count = coefficients.Length;
        while (count > 0 && coefficients[count - 1] == T.Zero)
            count--;

        __c = new T[count];
        for (Int32 k = 0; k < count; k++)
            __c[k] = coefficients[k];
    }

    // The polynomial that has the roots (a product of x - r).
    public static Polynomial<T> FromRoots(params T[] roots)
    {
        T[] c = new T[roots.Length + 1];
        c[0] = T.One;

        for (Int32 k = 0; k < roots.Length; k++)
        {
            // c := c (x - roots[k]): from the highest degree.
            for (Int32 j = k + 1; j >= 1; j--)
                c[j] = c[j - 1] - roots[k] * c[j];

            c[0] = -roots[k] * c[0];
        }

        return new Polynomial<T>(c);
    }

    // The degree (-1 for the polynomial 0).
    public Int32 Degree => __c.Length - 1;

    public T this[Int32 degree] => degree >= 0 && degree < __c.Length? __c[degree] : T.Zero;

    public T[] Coefficients()
    {
        T[] copy = new T[__c.Length];
        for (Int32 k = 0; k < copy.Length; k++)
            copy[k] = __c[k];

        return copy;
    }

    public T Evaluate(T x)
    {
        T result = T.Zero;
        for (Int32 k = __c.Length - 1; k >= 0; k--)
            result = result * x + __c[k];

        return result;
    }

    public NDArray<T> Evaluate(NDArray<T> x)
    {
        NDArray<T> result = new NDArray<T>(x.Shape);
        NDArray<T> flat = x.Copy().Reshape(x.Length);
        NDArray<T> target = result.Reshape(result.Length);

        for (Int32 k = 0; k < flat.Length; k++)
            target[k] = Evaluate(flat[k]);

        return result;
    }

    public Polynomial<T> Derivative()
    {
        if (__c.Length <= 1)
            return new Polynomial<T>(new T[0]);

        T[] d = new T[__c.Length - 1];
        for (Int32 k = 1; k < __c.Length; k++)
            d[k - 1] = __c[k] * T.CreateChecked(k);

        return new Polynomial<T>(d);
    }

    // The antiderivative that is the constant at 0.
    public Polynomial<T> Integral(T constant)
    {
        T[] r = new T[__c.Length + 1];
        r[0] = constant;

        for (Int32 k = 0; k < __c.Length; k++)
            r[k + 1] = __c[k] / T.CreateChecked(k + 1);

        return new Polynomial<T>(r);
    }

    public Polynomial<T> Integral() => Integral(T.Zero);

    public static Polynomial<T> operator +(Polynomial<T> a, Polynomial<T> b)
    {
        Int32 count = Math.Max(a.__c.Length, b.__c.Length);
        T[] r = new T[count];

        for (Int32 k = 0; k < count; k++)
            r[k] = a[k] + b[k];

        return new Polynomial<T>(r);
    }

    public static Polynomial<T> operator -(Polynomial<T> a, Polynomial<T> b)
    {
        Int32 count = Math.Max(a.__c.Length, b.__c.Length);
        T[] r = new T[count];

        for (Int32 k = 0; k < count; k++)
            r[k] = a[k] - b[k];

        return new Polynomial<T>(r);
    }

    public static Polynomial<T> operator *(Polynomial<T> a, Polynomial<T> b)
    {
        if (a.__c.Length == 0 || b.__c.Length == 0)
            return new Polynomial<T>(new T[0]);

        T[] r = new T[a.__c.Length + b.__c.Length - 1];
        for (Int32 i = 0; i < a.__c.Length; i++)
            for (Int32 j = 0; j < b.__c.Length; j++)
                r[i + j] = r[i + j] + a.__c[i] * b.__c[j];

        return new Polynomial<T>(r);
    }

    public static Polynomial<T> operator *(Polynomial<T> a, T scale)
    {
        T[] r = new T[a.__c.Length];
        for (Int32 k = 0; k < r.Length; k++)
            r[k] = a.__c[k] * scale;

        return new Polynomial<T>(r);
    }

    // The roots (as many as the degree): the eigenvalues of the companion matrix, the real parts and the imaginary parts. A polynomial of the degree 0 or less has none.
    public LinearAlgebra.Eigenvalues<T> Roots()
    {
        Int32 n = Degree;
        if (n < 1)
            return new LinearAlgebra.Eigenvalues<T>(new NDArray<T>(0, 0));

        NDArray<T> companion = new NDArray<T>(n, n);
        T lead = __c[n];

        for (Int32 k = 1; k < n; k++)
            companion[k, k - 1] = T.One;

        for (Int32 k = 0; k < n; k++)
            companion[k, n - 1] = -__c[k] / lead;

        return new LinearAlgebra.Eigenvalues<T>(companion);
    }

    // The polynomial of the degree that is the nearest to the points (x, y) by the least squares.
    public static Polynomial<T> Fit(NDArray<T> x, NDArray<T> y, Int32 degree)
    {
        if (x.Rank != 1 || y.Rank != 1 || x.Length != y.Length || degree < 0 || x.Length <= degree)
            throw new ArgumentException("the fit needs vectors of the same length, and more points than the degree");

        // The matrix of Vandermonde: the powers of the points.
        NDArray<T> v = new NDArray<T>(x.Length, degree + 1);
        for (Int32 i = 0; i < x.Length; i++)
        {
            T power = T.One;
            for (Int32 j = 0; j <= degree; j++)
            {
                v[i, j] = power;
                power = power * x[i];
            }
        }

        return new Polynomial<T>(LinearAlgebra.Linalg.LeastSquares(v, y).ToArray());
    }

    public String ToString()
    {
        if (__c.Length == 0)
            return "0";

        Text.StringBuilder sb = new Text.StringBuilder();

        for (Int32 k = __c.Length - 1; k >= 0; k--)
        {
            if (__c[k] == T.Zero)
                continue;

            if (sb.Length > 0)
                sb.Append(__c[k] < T.Zero? " - " : " + ");
            else if (__c[k] < T.Zero)
                sb.Append("-");

            T magnitude = T.Abs(__c[k]);

            if (k == 0 || magnitude != T.One)
                sb.Append("" + magnitude);

            if (k >= 1)
                sb.Append(k == 1? "x" : "x^" + k);
        }

        return sb.ToString();
    }

    private T[] __c;
}
