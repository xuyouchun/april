/*
 *  System.dll
 *
 *  MathF: the functions of Math for Single (the result is a Single: the calculation is made in Double, and rounded).
 */

////////// ////////// ////////// ////////// //////////

public static class MathF
{
    public const Single PI = 3.14159265358979323846f;

    public const Single E = 2.7182818284590452354f;

    public const Single Tau = 6.28318530717958647692f;

    public static Single Abs(Single x) => Single.Abs(x);

    public static Single Max(Single x, Single y) => Math.Max<Single>(x, y);

    public static Single Min(Single x, Single y) => Math.Min<Single>(x, y);

    public static Single Clamp(Single value, Single min, Single max) => Math.Clamp<Single>(value, min, max);

    public static Int32 Sign(Single x) => Single.Sign(x);

    public static Single Pow(Single x, Single y) => Single.Pow(x, y);

    public static Single Atan2(Single y, Single x) => Single.Atan2(y, x);

    public static Single Hypot(Single x, Single y) => Single.Hypot(x, y);

    public static Single CopySign(Single x, Single y) => Single.CopySign(x, y);

    public static Single IEEERemainder(Single x, Single y) => Single.Ieee754Remainder(x, y);

    public static Single FusedMultiplyAdd(Single x, Single y, Single z) => Single.FusedMultiplyAdd(x, y, z);

    public static Single ScaleB(Single x, Int32 n) => Single.ScaleB(x, n);

    public static Int32 ILogB(Single x) => Single.ILogB(x);

    public static Single BitIncrement(Single x) => Single.BitIncrement(x);

    public static Single BitDecrement(Single x) => Single.BitDecrement(x);

    public static Single Log(Single x, Single newBase) => Single.Log(x, newBase);

    public static Single Sqrt(Single x) => Single.Sqrt(x);

    public static Single Cbrt(Single x) => Single.Cbrt(x);

    public static Single Exp(Single x) => Single.Exp(x);

    public static Single Log(Single x) => Single.Log(x);

    public static Single Log2(Single x) => Single.Log2(x);

    public static Single Log10(Single x) => Single.Log10(x);

    public static Single Sin(Single x) => Single.Sin(x);

    public static Single Cos(Single x) => Single.Cos(x);

    public static Single Tan(Single x) => Single.Tan(x);

    public static Single Asin(Single x) => Single.Asin(x);

    public static Single Acos(Single x) => Single.Acos(x);

    public static Single Atan(Single x) => Single.Atan(x);

    public static Single Sinh(Single x) => Single.Sinh(x);

    public static Single Cosh(Single x) => Single.Cosh(x);

    public static Single Tanh(Single x) => Single.Tanh(x);

    public static Single Asinh(Single x) => Single.Asinh(x);

    public static Single Acosh(Single x) => Single.Acosh(x);

    public static Single Atanh(Single x) => Single.Atanh(x);

    public static Single Floor(Single x) => Single.Floor(x);

    public static Single Ceiling(Single x) => Single.Ceiling(x);

    public static Single Round(Single x) => Single.Round(x);

    public static Single Truncate(Single x) => Single.Truncate(x);
}
