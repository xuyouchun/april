
/*
 *  System.dll
 *
 *  Double: the members of the type (the declaration is in +types.cs).
 */

////////// ////////// ////////// ////////// //////////

public partial struct Double
{
    public Int32 CompareTo(Double other) => Primitives.Compare(this, other);

    public Boolean Equals(Double other) => Primitives.Same(this, other);

    public Boolean Equals(Object? obj) => obj is Double && Primitives.Same(this, (Double)obj);

    public Int32 GetHashCode() => Primitives.Hash(this);

    public String ToString() => Internal.Double_ToString(this);

    public String ToString(String? format)
        => NumberFormat.FormatFloating(this, Internal.Double_ToString(this), format, Globalization.NumberFormatInfo.CurrentInfo);

    public String ToString(String? format, IFormatProvider? provider)
        => NumberFormat.FormatFloating(this, Internal.Double_ToString(this), format, Globalization.NumberFormatInfo.GetInstance(provider));

    // The number of a text: spaces, a sign and digits (see NumberParse). FormatException, OverflowException.
    public static Double Parse(String text) => Parse(text, null);

    public static Double Parse(String text, IFormatProvider? provider)
    {
        String normalized;
        Int32 kind = NumberParse.Floating(text, Globalization.NumberFormatInfo.GetInstance(provider), out normalized);
        if (kind == 0)
            NumberParse.Throw(1, text, "Double");

        return __Make(kind, normalized);
    }

    public static Boolean TryParse(String? text, out Double result) => TryParse(text, null, out result);

    public static Boolean TryParse(String? text, IFormatProvider? provider, out Double result)
    {
        String normalized;
        Int32 kind = NumberParse.Floating(text, Globalization.NumberFormatInfo.GetInstance(provider), out normalized);
        if (kind == 0)
        {
            result = 0;
            return false;
        }

        result = __Make(kind, normalized);
        return true;
    }

    private static Double __Make(Int32 kind, String normalized)
    {
        if (kind == 2)
            return (Double)NumberParse.NaNValue();

        if (kind == 3)
            return (Double)NumberParse.InfinityValue();

        if (kind == 4)
            return (Double)(-NumberParse.InfinityValue());

        return Internal.Double_Parse(normalized);
    }

    // ---- generic math: made by tools/gen_numerics.py, do not edit it here ----

    public static Double operator +(Double left, Double right) => (Double)(left + right);

    public static Double operator -(Double left, Double right) => (Double)(left - right);

    public static Double operator *(Double left, Double right) => (Double)(left * right);

    public static Double operator /(Double left, Double right) => (Double)(left / right);

    public static Double operator %(Double left, Double right) => Internal.Math_Fmod(left, right);

    public static Double operator +(Double value) => value;

    public static Double operator -(Double value) => (Double)(-value);

    public static Double operator ++(Double value) => (Double)(value + (Double)1);

    public static Double operator --(Double value) => (Double)(value - (Double)1);

    public static Boolean operator ==(Double left, Double right) => left == right;

    public static Boolean operator !=(Double left, Double right) => left != right;

    public static Boolean operator <(Double left, Double right) => left < right;

    public static Boolean operator >(Double left, Double right) => left > right;

    public static Boolean operator <=(Double left, Double right) => left <= right;

    public static Boolean operator >=(Double left, Double right) => left >= right;

    public static Double MinValue => (Double)(-1.7976931348623157e308);

    public static Double MaxValue => (Double)1.7976931348623157e308;

    public static Double Zero => (Double)0;

    public static Double One => (Double)1;

    public static Double NegativeOne => (Double)(-1);

    public static Int32 Radix => 2;

    public static Double AdditiveIdentity => (Double)0;

    public static Double MultiplicativeIdentity => (Double)1;

    public static Double E => (Double)2.7182818284590452354;

    public static Double Pi => (Double)3.14159265358979323846;

    public static Double Tau => (Double)6.28318530717958647692;

    public static Double Epsilon => (Double)4.9406564584124654e-324;

    public static Double NaN => (Double)NumberParse.NaNValue();

    public static Double PositiveInfinity => (Double)NumberParse.InfinityValue();

    public static Double NegativeInfinity => (Double)(-NumberParse.InfinityValue());

    public static Double NegativeZero => (Double)((Double)1 / -NumberParse.InfinityValue());

    public static Double Abs(Double value) => value < (Double)0? (Double)(-value) : (value == (Double)0? (Double)0 : value);

    public static Boolean IsCanonical(Double value) => true;

    public static Boolean IsComplexNumber(Double value) => false;

    public static Boolean IsImaginaryNumber(Double value) => false;

    public static Boolean IsRealNumber(Double value) => value == value;

    public static Boolean IsNaN(Double value) => value != value;

    public static Boolean IsPositiveInfinity(Double value) => value == PositiveInfinity;

    public static Boolean IsNegativeInfinity(Double value) => value == NegativeInfinity;

    public static Boolean IsInfinity(Double value) => value == PositiveInfinity || value == NegativeInfinity;

    public static Boolean IsFinite(Double value) => value == value && value != PositiveInfinity && value != NegativeInfinity;

    public static Boolean IsZero(Double value) => value == (Double)0;

    // The sign bit is set: -0 is negative.
    public static Boolean IsNegative(Double value) => value < (Double)0 || (value == (Double)0 && (Double)1 / value < 0);

    public static Boolean IsPositive(Double value) => !IsNegative(value);

    public static Boolean IsNormal(Double value) => IsFinite(value) && Abs(value) >= (Double)2.2250738585072014e-308;

    public static Boolean IsSubnormal(Double value) => IsFinite(value) && value != (Double)0 && Abs(value) < (Double)2.2250738585072014e-308;

    public static Boolean IsInteger(Double value) => IsFinite(value) && Truncate(value) == value;

    public static Boolean IsEvenInteger(Double value) => IsInteger(value) && Internal.Math_Fmod(value, 2) == 0;

    public static Boolean IsOddInteger(Double value) => IsInteger(value) && Internal.Math_Fmod(value, 2) != 0;

    // The sign of the value; NaN has none.
    public static Int32 Sign(Double value)
    {
        if (value != value)
            throw new ArgumentException();

        return value < (Double)0? -1 : (value > (Double)0? 1 : 0);
    }

    // The value that has the larger absolute value; NaN if one of them is NaN.
    public static Double MaxMagnitude(Double x, Double y)
    {
        Double ax = Abs(x), ay = Abs(y);

        if (ax > ay || ax != ax)
            return x;

        if (ax == ay)
            return IsNegative(x)? y : x;

        return y;
    }

    public static Double MaxMagnitudeNumber(Double x, Double y)
    {
        Double ax = Abs(x), ay = Abs(y);

        if (ax > ay || ay != ay)
            return x;

        if (ax == ay)
            return IsNegative(x)? y : x;

        return y;
    }

    public static Double MinMagnitude(Double x, Double y)
    {
        Double ax = Abs(x), ay = Abs(y);

        if (ax < ay || ax != ax)
            return x;

        if (ax == ay)
            return IsNegative(x)? x : y;

        return y;
    }

    public static Double MinMagnitudeNumber(Double x, Double y)
    {
        Double ax = Abs(x), ay = Abs(y);

        if (ax < ay || ay != ay)
            return x;

        if (ax == ay)
            return IsNegative(x)? x : y;

        return y;
    }

    public static Double CopySign(Double value, Double sign) => Internal.Math_CopySign(value, sign);

    public static Double Ceiling(Double x) => Internal.Math_Ceiling(x);

    public static Double Floor(Double x) => Internal.Math_Floor(x);

    public static Double Round(Double x) => Internal.Math_Round(x);

    public static Double Truncate(Double x) => Internal.Math_Truncate(x);

    public static Double Exp(Double x) => Internal.Math_Exp(x);

    public static Double Exp2(Double x) => Internal.Math_Exp2(x);

    public static Double Log(Double x) => Internal.Math_Log(x);

    public static Double Log2(Double x) => Internal.Math_Log2(x);

    public static Double Log10(Double x) => Internal.Math_Log10(x);

    public static Double Cbrt(Double x) => Internal.Math_Cbrt(x);

    public static Double Sqrt(Double x) => Internal.Math_Sqrt(x);

    public static Double Sin(Double x) => Internal.Math_Sin(x);

    public static Double Cos(Double x) => Internal.Math_Cos(x);

    public static Double Tan(Double x) => Internal.Math_Tan(x);

    public static Double Asin(Double x) => Internal.Math_Asin(x);

    public static Double Acos(Double x) => Internal.Math_Acos(x);

    public static Double Atan(Double x) => Internal.Math_Atan(x);

    public static Double Sinh(Double x) => Internal.Math_Sinh(x);

    public static Double Cosh(Double x) => Internal.Math_Cosh(x);

    public static Double Tanh(Double x) => Internal.Math_Tanh(x);

    public static Double Asinh(Double x) => Internal.Math_Asinh(x);

    public static Double Acosh(Double x) => Internal.Math_Acosh(x);

    public static Double Atanh(Double x) => Internal.Math_Atanh(x);

    public static Double Exp10(Double x) => Internal.Math_Exp2(x * 3.3219280948873623478703194294894);

    public static Double Log(Double x, Double newBase) => Internal.Math_Log(x) / Internal.Math_Log(newBase);

    public static Double Pow(Double x, Double y) => Internal.Math_Pow(x, y);

    public static Double Hypot(Double x, Double y) => Internal.Math_Hypot(x, y);

    public static Double Atan2(Double y, Double x) => Internal.Math_Atan2(y, x);

    public static Double Ieee754Remainder(Double left, Double right) => Internal.Math_Remainder(left, right);

    public static Double FusedMultiplyAdd(Double left, Double right, Double addend)
        => Internal.Math_Fma(left, right, addend);

    // The n-th root: a negative value has a root when n is odd.
    public static Double RootN(Double x, Int32 n)
    {
        if (n == 0)
            return NaN;

        if (x < (Double)0)
        {
            if ((n & 1) == 0)
                return NaN;

            return (Double)(-Internal.Math_Pow(-x, (Double)1 / n));
        }

        return Internal.Math_Pow(x, (Double)1 / n);
    }

    // The exponent of the value (the base 2 logarithm, rounded down). 0 has the lowest Int32, NaN and the infinities the highest.
    public static Int32 ILogB(Double x)
    {
        if (x != x || IsInfinity(x))
            return 2147483647;

        if (x == (Double)0)
            return -2147483647 - 1;

        Double a = Abs(x);
        Int32 e = (Int32)Internal.Math_Floor(Internal.Math_Log2(a));

        // The logarithm can be rounded up to an integer when the value is just below a power of 2.
        if (Internal.Math_Exp2(e) > a)
            e--;
        else if (Internal.Math_Exp2(e + 1) <= a)
            e++;

        return e;
    }

    // x * 2^n.
    public static Double ScaleB(Double x, Int32 n)
    {
        Int32 half = n / 2;
        return x * Internal.Math_Exp2(half) * Internal.Math_Exp2(n - half);
    }

    // The value that is nearest to x and larger (smaller) than it.
    public static Double BitIncrement(Double x) => Internal.Math_NextAfter(x, PositiveInfinity);

    public static Double BitDecrement(Double x) => Internal.Math_NextAfter(x, NegativeInfinity);

    public static Boolean TryConvertFromChecked<TOther>(TOther value, out Double result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (Double)0;
            return false;
        }

        result = (Double)number;
        return true;
    }

    public static Boolean TryConvertToChecked<TTarget>(Double value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.Checked, out result);

    public static Boolean TryConvertFromSaturating<TOther>(TOther value, out Double result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (Double)0;
            return false;
        }

        result = (Double)number;
        return true;
    }

    public static Boolean TryConvertToSaturating<TTarget>(Double value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.Saturating, out result);

    public static Boolean TryConvertFromTruncating<TOther>(TOther value, out Double result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (Double)0;
            return false;
        }

        result = (Double)number;
        return true;
    }

    public static Boolean TryConvertToTruncating<TTarget>(Double value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.Truncating, out result);

    // ---- end of generic math ----
}
