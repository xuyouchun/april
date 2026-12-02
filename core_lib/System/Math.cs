/*
 *  System.dll
 *
 *  Math: the functions of the numbers.
 *
 *  Max, Min, Clamp, Abs, Sign, DivRem are generic: one function for all the numbers (and for what is ordered: Char, String),
 *  made with the interfaces of the numbers (Numerics). The functions of the real numbers (Sqrt, Sin, Floor ...) work on Double,
 *  as the ones of the other platforms do, an integer or a Single is converted to Double; the types have their own
 *  (Single.Sqrt(x), T.Sqrt(x) of a generic T that is an IRootFunctions<T>).
 */

using Numerics;

public static class Math
{
    ////////// ////////// ////////// ////////// //////////
    // Constants

    public const Double PI = 3.14159265358979323846;

    public const Double E = 2.7182818284590452354;

    public const Double Tau = 6.28318530717958647692;

    ////////// ////////// ////////// ////////// //////////
    // Max, Min, Clamp: the NaN of a floating point type is the result when it is one of the values.

    public static T Max<T>(T val1, T val2) where T : IComparisonOperators<T, T, Boolean>
    {
        // The comparisons are those that the values need most of the time: only a NaN makes both of them false.
        if (val1 > val2)
            return val1;

        if (val1 <= val2)
            return val2;

        return val1 != val1? val1 : val2;
    }

    public static T Min<T>(T val1, T val2) where T : IComparisonOperators<T, T, Boolean>
    {
        if (val1 < val2)
            return val1;

        if (val1 >= val2)
            return val2;

        return val1 != val1? val1 : val2;
    }

    // Values of different types (Math.Max(1, x) of a Double x): the numbers that convert to the type of the overload, as the overloads of the language do.
    public static Double Max(Double val1, Double val2) => Max<Double>(val1, val2);

    public static Double Min(Double val1, Double val2) => Min<Double>(val1, val2);

    public static Single Max(Single val1, Single val2) => Max<Single>(val1, val2);

    public static Single Min(Single val1, Single val2) => Min<Single>(val1, val2);

    public static Int64 Max(Int64 val1, Int64 val2) => Max<Int64>(val1, val2);

    public static Int64 Min(Int64 val1, Int64 val2) => Min<Int64>(val1, val2);

    // The reference to the larger variable: Math.Max(ref a, ref b) = 0; sets the larger one.
    public static ref T Max<T>(ref T val1, ref T val2) where T : IComparisonOperators<T, T, Boolean>
    {
        if (val1 > val2)
            return ref val1;

        if (val1 <= val2)
            return ref val2;

        if (val1 != val1)
            return ref val1;

        return ref val2;
    }

    // The reference to the smaller variable.
    public static ref T Min<T>(ref T val1, ref T val2) where T : IComparisonOperators<T, T, Boolean>
    {
        if (val1 < val2)
            return ref val1;

        if (val1 >= val2)
            return ref val2;

        if (val1 != val1)
            return ref val1;

        return ref val2;
    }

    // The value in the range from min to max (an ArgumentException when min is larger than max).
    public static T Clamp<T>(T value, T min, T max) where T : IComparisonOperators<T, T, Boolean>
    {
        if (min > max)
            throw new ArgumentException();

        if (value < min)
            return min;

        if (value > max)
            return max;

        return value;
    }

    ////////// ////////// ////////// ////////// //////////
    // Abs, Sign, DivRem

    // The absolute value: an OverflowException for the lowest value of a signed integer type.
    public static T Abs<T>(T value) where T : INumberBase<T> => T.Abs(value);

    // -1, 0 or 1: an ArgumentException for the NaN of a floating point type.
    public static Int32 Sign<T>(T value) where T : INumber<T> => T.Sign(value);

    // The quotient and the remainder of the division of integers.
    public static Tuple<T, T> DivRem<T>(T left, T right) where T : IBinaryInteger<T> => T.DivRem(left, right);

    ////////// ////////// ////////// ////////// //////////
    // Rounding

    public static Double Floor(Double val) => Internal.Math_Floor(val);

    // The same for the decimals (the digits that are left are exact).
    public static Decimal Floor(Decimal val) => Decimal.Floor(val);

    public static Decimal Ceiling(Decimal val) => Decimal.Ceiling(val);

    public static Decimal Truncate(Decimal val) => Decimal.Truncate(val);

    public static Decimal Round(Decimal val) => Decimal.Round(val);

    public static Decimal Round(Decimal val, Int32 decimals) => Decimal.Round(val, decimals);

    public static Decimal Round(Decimal val, MidpointRounding mode) => Decimal.Round(val, mode);

    public static Decimal Round(Decimal val, Int32 decimals, MidpointRounding mode) => Decimal.Round(val, decimals, mode);

    public static Double Ceiling(Double val) => Internal.Math_Ceiling(val);

    public static Double Truncate(Double val) => Internal.Math_Truncate(val);

    // The nearest integer; the middle of two integers is rounded to the even one.
    public static Double Round(Double val) => Internal.Math_Round(val);

    // The value rounded to the digits (0 to 15) that follow the point.
    public static Double Round(Double val, Int32 digits)
    {
        if (digits < 0 || digits > 15)
            throw new OutOfRangeException();

        if (digits == 0 || val != val || val == NumberParse.InfinityValue() || val == -NumberParse.InfinityValue())
            return Internal.Math_Round(val);

        Double scale = Internal.Math_Pow(10, digits);
        return Internal.Math_Round(val * scale) / scale;
    }

    ////////// ////////// ////////// ////////// //////////
    // Powers, roots, logarithms

    public static Double Sqrt(Double val) => Internal.Math_Sqrt(val);

    public static Double Cbrt(Double val) => Internal.Math_Cbrt(val);

    public static Double Pow(Double x, Double y) => Internal.Math_Pow(x, y);

    public static Double Exp(Double val) => Internal.Math_Exp(val);

    public static Double Log(Double val) => Internal.Math_Log(val);

    // The logarithm of the base.
    public static Double Log(Double val, Double newBase) => Internal.Math_Log(val) / Internal.Math_Log(newBase);

    public static Double Log2(Double val) => Internal.Math_Log2(val);

    public static Double Log10(Double val) => Internal.Math_Log10(val);

    // The square root of x * x + y * y.
    public static Double Hypot(Double x, Double y) => Internal.Math_Hypot(x, y);

    ////////// ////////// ////////// ////////// //////////
    // Trigonometry

    public static Double Sin(Double val) => Internal.Math_Sin(val);

    public static Double Cos(Double val) => Internal.Math_Cos(val);

    public static Double Tan(Double val) => Internal.Math_Tan(val);

    public static Double Sinh(Double val) => Internal.Math_Sinh(val);

    public static Double Cosh(Double val) => Internal.Math_Cosh(val);

    public static Double Tanh(Double val) => Internal.Math_Tanh(val);

    public static Double Asin(Double val) => Internal.Math_Asin(val);

    public static Double Acos(Double val) => Internal.Math_Acos(val);

    public static Double Atan(Double val) => Internal.Math_Atan(val);

    // The angle of the point (x, y) from the axis x, in radians.
    public static Double Atan2(Double y, Double x) => Internal.Math_Atan2(y, x);

    public static Double Asinh(Double val) => Internal.Math_Asinh(val);

    public static Double Acosh(Double val) => Internal.Math_Acosh(val);

    public static Double Atanh(Double val) => Internal.Math_Atanh(val);

    ////////// ////////// ////////// ////////// //////////
    // Others

    // The remainder of the division as the standard IEEE 754 has it: x - y * Round(x / y).
    public static Double IEEERemainder(Double x, Double y) => Internal.Math_Remainder(x, y);

    // The magnitude of the value with the sign of sign.
    public static Double CopySign(Double value, Double sign) => Internal.Math_CopySign(value, sign);

    // x * y + z with one rounding.
    public static Double FusedMultiplyAdd(Double x, Double y, Double z) => Internal.Math_Fma(x, y, z);

    public static Double BitIncrement(Double val) => Internal.Math_NextAfter(val, NumberParse.InfinityValue());

    public static Double BitDecrement(Double val) => Internal.Math_NextAfter(val, -NumberParse.InfinityValue());
}
