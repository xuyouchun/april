/*
 *  System.ScientificComputing.dll
 *
 *  Dual<T>: a number with its derivative (automatic differentiation of the forward mode). A function that is written with Dual values gives, besides its value, the exact derivative
 *  (no step of finite differences). Dual<T> has the operators + - * / and the comparisons; DualMath has Sin, Cos, Exp, Log, Sqrt, Pow ... of the dual values. AutoDiff makes
 *  the derivative, the gradient and the Jacobian of a function of Dual values. The delegates have the result first: Func<Dual<T>, Dual<T>[]> takes a vector and gives a number.
 */

import System;

namespace AutoDiff;

using System;
using System.Numerics;

////////// ////////// ////////// ////////// //////////

public struct Dual<T> where T : IFloatingPointIeee754<T>
{
    public Dual(T value, T derivative)
    {
        Value = value;
        Derivative = derivative;
    }

    // A constant (the derivative is 0).
    public Dual(T value)
    {
        Value = value;
        Derivative = T.Zero;
    }

    public T Value { get; private set; }

    public T Derivative { get; private set; }

    // The variable x: the derivative of it is 1.
    public static Dual<T> Variable(T value) => new Dual<T>(value, T.One);

    public static Dual<T> operator +(Dual<T> a, Dual<T> b) => new Dual<T>(a.Value + b.Value, a.Derivative + b.Derivative);

    public static Dual<T> operator -(Dual<T> a, Dual<T> b) => new Dual<T>(a.Value - b.Value, a.Derivative - b.Derivative);

    public static Dual<T> operator -(Dual<T> a) => new Dual<T>(-a.Value, -a.Derivative);

    public static Dual<T> operator *(Dual<T> a, Dual<T> b) => new Dual<T>(a.Value * b.Value, a.Derivative * b.Value + a.Value * b.Derivative);

    public static Dual<T> operator /(Dual<T> a, Dual<T> b)
    {
        T inverse = T.One / b.Value;
        return new Dual<T>(a.Value * inverse, (a.Derivative - a.Value * inverse * b.Derivative) * inverse);
    }

    public static Dual<T> operator +(Dual<T> a, T b) => new Dual<T>(a.Value + b, a.Derivative);

    public static Dual<T> operator +(T a, Dual<T> b) => new Dual<T>(a + b.Value, b.Derivative);

    public static Dual<T> operator -(Dual<T> a, T b) => new Dual<T>(a.Value - b, a.Derivative);

    public static Dual<T> operator -(T a, Dual<T> b) => new Dual<T>(a - b.Value, -b.Derivative);

    public static Dual<T> operator *(Dual<T> a, T b) => new Dual<T>(a.Value * b, a.Derivative * b);

    public static Dual<T> operator *(T a, Dual<T> b) => new Dual<T>(a * b.Value, a * b.Derivative);

    public static Dual<T> operator /(Dual<T> a, T b) => new Dual<T>(a.Value / b, a.Derivative / b);

    public static Dual<T> operator /(T a, Dual<T> b)
    {
        T inverse = T.One / b.Value;
        return new Dual<T>(a * inverse, -a * inverse * inverse * b.Derivative);
    }

    // The comparisons are the ones of the values.
    public static Boolean operator <(Dual<T> a, Dual<T> b) => a.Value < b.Value;

    public static Boolean operator >(Dual<T> a, Dual<T> b) => a.Value > b.Value;

    public static Boolean operator <=(Dual<T> a, Dual<T> b) => a.Value <= b.Value;

    public static Boolean operator >=(Dual<T> a, Dual<T> b) => a.Value >= b.Value;
}

////////// ////////// ////////// ////////// //////////

// The functions of the dual values: the derivative is made by the chain rule.
public static class DualMath
{
    private static Dual<T> __Chain<T>(Dual<T> x, T value, T slope) where T : IFloatingPointIeee754<T> => new Dual<T>(value, slope * x.Derivative);

    public static Dual<T> Sin<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Sin(x.Value), T.Cos(x.Value));

    public static Dual<T> Cos<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Cos(x.Value), -T.Sin(x.Value));

    public static Dual<T> Tan<T>(Dual<T> x) where T : IFloatingPointIeee754<T>
    {
        T t = T.Tan(x.Value);
        return __Chain(x, t, T.One + t * t);
    }

    public static Dual<T> Asin<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Asin(x.Value), T.One / T.Sqrt(T.One - x.Value * x.Value));

    public static Dual<T> Acos<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Acos(x.Value), -T.One / T.Sqrt(T.One - x.Value * x.Value));

    public static Dual<T> Atan<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Atan(x.Value), T.One / (T.One + x.Value * x.Value));

    public static Dual<T> Sinh<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Sinh(x.Value), T.Cosh(x.Value));

    public static Dual<T> Cosh<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Cosh(x.Value), T.Sinh(x.Value));

    public static Dual<T> Tanh<T>(Dual<T> x) where T : IFloatingPointIeee754<T>
    {
        T t = T.Tanh(x.Value);
        return __Chain(x, t, T.One - t * t);
    }

    public static Dual<T> Exp<T>(Dual<T> x) where T : IFloatingPointIeee754<T>
    {
        T e = T.Exp(x.Value);
        return __Chain(x, e, e);
    }

    public static Dual<T> Log<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => __Chain(x, T.Log(x.Value), T.One / x.Value);

    public static Dual<T> Sqrt<T>(Dual<T> x) where T : IFloatingPointIeee754<T>
    {
        T s = T.Sqrt(x.Value);
        return __Chain(x, s, T.One / (s + s));
    }

    public static Dual<T> Abs<T>(Dual<T> x) where T : IFloatingPointIeee754<T> => x.Value < T.Zero? -x : x;

    // x ^ n for a whole n.
    public static Dual<T> Pow<T>(Dual<T> x, Int32 n) where T : IFloatingPointIeee754<T>
    {
        if (n == 0)
            return new Dual<T>(T.One);

        return __Chain(x, T.Pow(x.Value, T.CreateChecked(n)), T.CreateChecked(n) * T.Pow(x.Value, T.CreateChecked(n - 1)));
    }

    // x ^ y for a real exponent y (a constant).
    public static Dual<T> Pow<T>(Dual<T> x, T y) where T : IFloatingPointIeee754<T> => __Chain(x, T.Pow(x.Value, y), y * T.Pow(x.Value, y - T.One));

    // x ^ y of two dual values: exp(y log x).
    public static Dual<T> Pow<T>(Dual<T> x, Dual<T> y) where T : IFloatingPointIeee754<T> => Exp(y * Log(x));
}

////////// ////////// ////////// ////////// //////////

public static class AutoDiff
{
    // The value and the derivative of f at x: f is written with Dual values.
    public static Dual<T> Evaluate<T>(Func<Dual<T>, Dual<T>> f, T x) where T : IFloatingPointIeee754<T> => f(Dual<T>.Variable(x));

    public static T Derivative<T>(Func<Dual<T>, Dual<T>> f, T x) where T : IFloatingPointIeee754<T> => f(Dual<T>.Variable(x)).Derivative;

    // The second derivative of a function of one variable: the difference of the exact first derivatives.
    public static T SecondDerivative<T>(Func<Dual<T>, Dual<T>> f, T x) where T : IFloatingPointIeee754<T>
    {
        T h = T.Cbrt(Kernels.Epsilon<T>()) * (T.One + T.Abs(x));
        T two = T.One + T.One;
        return (f(Dual<T>.Variable(x + h)).Derivative - f(Dual<T>.Variable(x - h)).Derivative) / (two * h);
    }

    // The gradient of a scalar function of a vector: a pass for each variable.
    public static NDArray<T> Gradient<T>(Func<Dual<T>, Dual<T>[]> f, NDArray<T> x) where T : IFloatingPointIeee754<T>
    {
        Int32 n = x.Length;
        NDArray<T> result = new NDArray<T>(n);

        for (Int32 i = 0; i < n; i++)
            result[i] = f(__Seed(x, i)).Derivative;

        return result;
    }

    // The Jacobian of a function of a vector that gives a vector: a matrix of m rows (the outputs) and n columns (the variables).
    public static NDArray<T> Jacobian<T>(Func<Dual<T>[], Dual<T>[]> f, NDArray<T> x) where T : IFloatingPointIeee754<T>
    {
        Int32 n = x.Length;
        NDArray<T> result = null;

        for (Int32 j = 0; j < n; j++)
        {
            Dual<T>[] y = f(__Seed(x, j));

            if (j == 0)
                result = new NDArray<T>(y.Length, n);

            for (Int32 i = 0; i < y.Length; i++)
                result[i, j] = y[i].Derivative;
        }

        return result;
    }

    // The point x as dual values, the derivative is 1 for the variable i only.
    private static Dual<T>[] __Seed<T>(NDArray<T> x, Int32 i) where T : IFloatingPointIeee754<T>
    {
        Dual<T>[] seed = new Dual<T>[x.Length];

        for (Int32 k = 0; k < seed.Length; k++)
            seed[k] = k == i? Dual<T>.Variable(x[k]) : new Dual<T>(x[k]);

        return seed;
    }
}
