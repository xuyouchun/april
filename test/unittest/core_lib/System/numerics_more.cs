// BitOperations, MathF, Half, Complex.

/* EXPECT

bits 3 29 4 31 True False 16 3 63
rotate 17 2147483649 1 9223372036854775808
mathf 3 2.5 4 2 True
half 1 -2 0.5 65504 True True False 1.5 6 0.00006103515625 Infinity
half ops 3.5 1.5 3 0.75 -2.5 True True
half bits 15360 49152 31744 True
complex (4, 6) (-2, -2) (-5, 10) 5 True
complex div (0.44, 0.08) (3, 4) True
complex polar 1 90 (0, 1) (-1, 0)
complex fn (2.718281828, 0) (0, 1) (0, 2) (1, 1) True

*/

import System;

using System;
using System.Numerics;

class Program
{
    static String R(Double d) => Math.Round(d, 9).ToString();

    static String C(Complex c) => "(" + R(c.Real) + ", " + R(c.Imaginary) + ")";

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("bits " + BitOperations.PopCount((UInt32)7) + " " + BitOperations.LeadingZeroCount((UInt32)7) + " " + BitOperations.TrailingZeroCount((UInt32)16) + " "
                          + BitOperations.Log2((UInt64)2147483648) + " " + BitOperations.IsPow2((UInt32)64) + " " + BitOperations.IsPow2((UInt32)65) + " "
                          + BitOperations.RoundUpToPowerOf2((UInt32)9) + " " + BitOperations.PopCount((UInt64)7) + " " + BitOperations.LeadingZeroCount((UInt64)1));

        Console.WriteLine("rotate " + BitOperations.RotateLeft((UInt32)2147483656, 1) + " " + BitOperations.RotateRight((UInt32)3, 1) + " "
                          + BitOperations.RotateLeft((UInt64)9223372036854775808, 1) + " " + BitOperations.RotateRight((UInt64)1, 1));

        Console.WriteLine("mathf " + MathF.Floor(3.7f) + " " + MathF.Max(1.5f, 2.5f) + " " + MathF.Sqrt(16.0f) + " " + MathF.Round(2.5f) + " " + (MathF.PI > 3.14f));

        Half one = (Half)1.0f;
        Half two = (Half)(-2.0);
        Half third = (Half)0.5;
        Half big = Half.MaxValue;
        Console.WriteLine("half " + one + " " + two + " " + third + " " + big + " " + Half.IsNaN(Half.NaN) + " " + Half.IsInfinity(Half.PositiveInfinity) + " "
                          + Half.IsFinite(Half.NegativeInfinity) + " " + (Single)(Half)1.5f + " " + (Single)(Half)6.0f + " " + (Double)(Half)0.000061035156f + " "
                          + (Half)100000.0f);

        Half a = (Half)1.5f, b = (Half)2.0f;
        Console.WriteLine("half ops " + (a + b) + " " + (b - (Half)0.5f) + " " + (a * b) + " " + (a / b) + " " + (-(Half)2.5f) + " " + (a < b) + " " + (a != b));

        Console.WriteLine("half bits " + one.ToBits() + " " + two.ToBits() + " " + Half.PositiveInfinity.ToBits() + " " + (Half.FromBits(15360) == one));

        Complex x = new Complex(1, 2), y = new Complex(3, 4);
        Console.WriteLine("complex " + C(x + y) + " " + C(x - y) + " " + C(x * y) + " " + y.Magnitude + " " + (x == new Complex(1, 2)));

        Console.WriteLine("complex div " + C(x / y) + " " + C((x * y) / x) + " " + (Complex.Conjugate(x) == new Complex(1, -2)));

        Complex polar = Complex.FromPolarCoordinates(1.0, Math.PI / 2);
        Console.WriteLine("complex polar " + R(polar.Magnitude) + " " + R(polar.Phase * 180 / Math.PI) + " " + C(polar) + " " + C(Complex.Exp(new Complex(0, Math.PI))));

        Console.WriteLine("complex fn " + C(Complex.Exp(Complex.One)) + " " + C(Complex.Sqrt(new Complex(-1, 0))) + " "
                          + C(Complex.Pow(ImaginaryTwo(), 1.0)) + " " + C(Complex.Sqrt(ImaginaryTwo())) + " " + (Complex.Sin(Complex.Zero) == Complex.Zero));
    }

    static Complex ImaginaryTwo() => new Complex(0, 2);
}
