// The generic functions of Math (Max, Min, Clamp, Abs, Sign, DivRem, and the ref ones: Math.Max(ref a, ref b) is the larger
// variable), the floating point types through the interfaces of the numbers (IFloatingPointIeee754<T>: the constants, the rounding,
// the functions, the conversions CreateChecked / CreateSaturating / CreateTruncating), and the remainder of floating point numbers.

/* EXPECT

7 3 2.5 b x
NaN NaN
5 2.5 -1 1
10 -1
9 100
2 3 2 4 -2
3.14 4 3 5 0.7853981633974483
2.5 2.5 5 10
-2 2 3.141592653589793 2.7182817
True True True
5 7 3 127
3 2
3 1 -2 9 48
1.5 -1.5 -0.5

*/

import System;
using System;
using System.Numerics;

class Program
{
    static T Half<T>(T x) where T : IFloatingPointIeee754<T>
    {
        return x / (T.One + T.One);
    }

    static T Hyp<T>(T a, T b) where T : IFloatingPointIeee754<T>
    {
        return T.Sqrt(a * a + b * b);
    }

    static T Checked<T, U>(U v) where T : INumberBase<T> where U : INumberBase<U> => T.CreateChecked(v);
    static T Sat<T, U>(U v) where T : INumberBase<T> where U : INumberBase<U> => T.CreateSaturating(v);
    static T Trunc<T, U>(U v) where T : INumberBase<T> where U : INumberBase<U> => T.CreateTruncating(v);

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Math.Max(3, 7) + " " + Math.Min(3, 7) + " " + Math.Max(2.5, 1.5) + " " + Math.Max("a", "b") + " " + Math.Min('x', 'y'));
        Console.WriteLine(Math.Max(Double.NaN, 1.0) + " " + Math.Min(1.0, Double.NaN));
        Console.WriteLine(Math.Abs(-5) + " " + Math.Abs(-2.5) + " " + Math.Sign(-9) + " " + Math.Sign(0.5));
        Console.WriteLine(Math.Clamp(15, 0, 10) + " " + Math.Clamp(-2.5, -1.0, 1.0));
        Int32 a = 4, b = 9;
        Math.Max(ref a, ref b) = 100;
        Math.Min(ref a, ref b) += 5;
        Console.WriteLine(a + " " + b);
        Console.WriteLine(Math.Floor(2.7) + " " + Math.Ceiling(2.1) + " " + Math.Round(2.5) + " " + Math.Round(3.5) + " " + Math.Truncate(-2.7));
        Console.WriteLine(Math.Round(3.14159, 2) + " " + Math.Sqrt(16) + " " + Math.Cbrt(27) + " " + Math.Hypot(3, 4) + " " + Math.Atan2(1, 1));
        Console.WriteLine(Half(5.0) + " " + Half(5.0f) + " " + Hyp(3.0, 4.0) + " " + Hyp(6.0f, 8.0f));
        Console.WriteLine(Double.Floor(-1.5) + " " + Single.Ceiling(1.25f) + " " + Double.Pi + " " + Single.E);
        Console.WriteLine(Double.IsNaN(Double.NaN) + " " + Double.IsInfinity(Double.PositiveInfinity) + " " + Double.IsNegative(Double.NegativeZero));
        Console.WriteLine(Checked<Double, Int32>(5) + " " + Trunc<Int32, Double>(7.9) + " " + Sat<Single, Int32>(3) + " " + Sat<Int8, Double>(1000.5));
        Console.WriteLine(Math.DivRem(17, 5).Item1 + " " + Math.DivRem(17, 5).Item2);
        Console.WriteLine(Double.Log2(8.0) + " " + Double.Exp(0.0) + " " + Double.RootN(-8.0, 3) + " " + Double.ILogB(1000.0) + " " + Double.ScaleB(3.0, 4));
        Console.WriteLine(7.5 % 2 + " " + (-7.5) % 2 + " " + Double.Ieee754Remainder(7.5, 2.0));
    }
}
