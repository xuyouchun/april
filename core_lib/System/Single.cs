
/*
 *  System.dll
 *
 *  Single: the members of the type (the declaration is in +types.cs).
 */

////////// ////////// ////////// ////////// //////////

public partial struct Single
{
    public Int32 CompareTo(Single other) => Primitives.Compare(this, other);

    public Boolean Equals(Single other) => Primitives.Same(this, other);

    public Boolean Equals(Object? obj) => obj is Single && Primitives.Same(this, (Single)obj);

    public Int32 GetHashCode() => Primitives.Hash(this);

    public String ToString() => Internal.Single_ToString(this);

    public String ToString(String? format)
        => NumberFormat.FormatFloating((Double)this, Internal.Single_ToString(this), format, Globalization.NumberFormatInfo.CurrentInfo);

    public String ToString(String? format, IFormatProvider? provider)
        => NumberFormat.FormatFloating((Double)this, Internal.Single_ToString(this), format, Globalization.NumberFormatInfo.GetInstance(provider));

    // The number of a text: spaces, a sign and digits (see NumberParse). FormatException, OverflowException.
    public static Single Parse(String text) => Parse(text, null);

    public static Single Parse(String text, IFormatProvider? provider)
    {
        String normalized;
        Int32 kind = NumberParse.Floating(text, Globalization.NumberFormatInfo.GetInstance(provider), out normalized);
        if (kind == 0)
            NumberParse.Throw(1, text, "Single");

        return __Make(kind, normalized);
    }

    public static Boolean TryParse(String? text, out Single result) => TryParse(text, null, out result);

    public static Boolean TryParse(String? text, IFormatProvider? provider, out Single result)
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

    private static Single __Make(Int32 kind, String normalized)
    {
        if (kind == 2)
            return (Single)NumberParse.NaNValue();

        if (kind == 3)
            return (Single)NumberParse.InfinityValue();

        if (kind == 4)
            return (Single)(-NumberParse.InfinityValue());

        return Internal.Single_Parse(normalized);
    }

    // ---- generic math: made by tools/gen_numerics.py, do not edit it here ----

    public static Single operator +(Single left, Single right) => (Single)(left + right);

    public static Single operator -(Single left, Single right) => (Single)(left - right);

    public static Single operator *(Single left, Single right) => (Single)(left * right);

    public static Single operator /(Single left, Single right) => (Single)(left / right);

    public static Single operator %(Single left, Single right) => (Single)(Internal.Math_Fmod((Double)left, (Double)right));

    public static Single operator +(Single value) => value;

    public static Single operator -(Single value) => (Single)(-value);

    public static Single operator ++(Single value) => (Single)(value + (Single)1);

    public static Single operator --(Single value) => (Single)(value - (Single)1);

    public static Boolean operator ==(Single left, Single right) => left == right;

    public static Boolean operator !=(Single left, Single right) => left != right;

    public static Boolean operator <(Single left, Single right) => left < right;

    public static Boolean operator >(Single left, Single right) => left > right;

    public static Boolean operator <=(Single left, Single right) => left <= right;

    public static Boolean operator >=(Single left, Single right) => left >= right;

    public static Single MinValue => (Single)(-3.4028234663852886e38);

    public static Single MaxValue => (Single)3.4028234663852886e38;

    public static Single Zero => (Single)0;

    public static Single One => (Single)1;

    public static Single NegativeOne => (Single)(-1);

    public static Int32 Radix => 2;

    public static Single AdditiveIdentity => (Single)0;

    public static Single MultiplicativeIdentity => (Single)1;

    public static Single E => (Single)2.7182818284590452354;

    public static Single Pi => (Single)3.14159265358979323846;

    public static Single Tau => (Single)6.28318530717958647692;

    public static Single Epsilon => (Single)1.401298464324817e-45;

    public static Single NaN => (Single)NumberParse.NaNValue();

    public static Single PositiveInfinity => (Single)NumberParse.InfinityValue();

    public static Single NegativeInfinity => (Single)(-NumberParse.InfinityValue());

    public static Single NegativeZero => (Single)((Double)1 / -NumberParse.InfinityValue());

    public static Single Abs(Single value) => value < (Single)0? (Single)(-value) : (value == (Single)0? (Single)0 : value);

    public static Boolean IsCanonical(Single value) => true;

    public static Boolean IsComplexNumber(Single value) => false;

    public static Boolean IsImaginaryNumber(Single value) => false;

    public static Boolean IsRealNumber(Single value) => value == value;

    public static Boolean IsNaN(Single value) => value != value;

    public static Boolean IsPositiveInfinity(Single value) => value == PositiveInfinity;

    public static Boolean IsNegativeInfinity(Single value) => value == NegativeInfinity;

    public static Boolean IsInfinity(Single value) => value == PositiveInfinity || value == NegativeInfinity;

    public static Boolean IsFinite(Single value) => value == value && value != PositiveInfinity && value != NegativeInfinity;

    public static Boolean IsZero(Single value) => value == (Single)0;

    // The sign bit is set: -0 is negative.
    public static Boolean IsNegative(Single value) => value < (Single)0 || (value == (Single)0 && (Double)1 / (Double)value < 0);

    public static Boolean IsPositive(Single value) => !IsNegative(value);

    public static Boolean IsNormal(Single value) => IsFinite(value) && Abs(value) >= (Single)1.1754943508222875e-38;

    public static Boolean IsSubnormal(Single value) => IsFinite(value) && value != (Single)0 && Abs(value) < (Single)1.1754943508222875e-38;

    public static Boolean IsInteger(Single value) => IsFinite(value) && Truncate(value) == value;

    public static Boolean IsEvenInteger(Single value) => IsInteger(value) && Internal.Math_Fmod((Double)value, 2) == 0;

    public static Boolean IsOddInteger(Single value) => IsInteger(value) && Internal.Math_Fmod((Double)value, 2) != 0;

    // The sign of the value; NaN has none.
    public static Int32 Sign(Single value)
    {
        if (value != value)
            throw new ArgumentException();

        return value < (Single)0? -1 : (value > (Single)0? 1 : 0);
    }

    // The value that has the larger absolute value; NaN if one of them is NaN.
    public static Single MaxMagnitude(Single x, Single y)
    {
        Single ax = Abs(x), ay = Abs(y);

        if (ax > ay || ax != ax)
            return x;

        if (ax == ay)
            return IsNegative(x)? y : x;

        return y;
    }

    public static Single MaxMagnitudeNumber(Single x, Single y)
    {
        Single ax = Abs(x), ay = Abs(y);

        if (ax > ay || ay != ay)
            return x;

        if (ax == ay)
            return IsNegative(x)? y : x;

        return y;
    }

    public static Single MinMagnitude(Single x, Single y)
    {
        Single ax = Abs(x), ay = Abs(y);

        if (ax < ay || ax != ax)
            return x;

        if (ax == ay)
            return IsNegative(x)? x : y;

        return y;
    }

    public static Single MinMagnitudeNumber(Single x, Single y)
    {
        Single ax = Abs(x), ay = Abs(y);

        if (ax < ay || ay != ay)
            return x;

        if (ax == ay)
            return IsNegative(x)? x : y;

        return y;
    }

    public static Single CopySign(Single value, Single sign) => (Single)(Internal.Math_CopySign((Double)value, (Double)sign));

    public static Single Ceiling(Single x) => (Single)(Internal.Math_Ceiling((Double)x));

    public static Single Floor(Single x) => (Single)(Internal.Math_Floor((Double)x));

    public static Single Round(Single x) => (Single)(Internal.Math_Round((Double)x));

    public static Single Truncate(Single x) => (Single)(Internal.Math_Truncate((Double)x));

    public static Single Exp(Single x) => (Single)(Internal.Math_Exp((Double)x));

    public static Single Exp2(Single x) => (Single)(Internal.Math_Exp2((Double)x));

    public static Single Log(Single x) => (Single)(Internal.Math_Log((Double)x));

    public static Single Log2(Single x) => (Single)(Internal.Math_Log2((Double)x));

    public static Single Log10(Single x) => (Single)(Internal.Math_Log10((Double)x));

    public static Single Cbrt(Single x) => (Single)(Internal.Math_Cbrt((Double)x));

    public static Single Sqrt(Single x) => (Single)(Internal.Math_Sqrt((Double)x));

    public static Single Sin(Single x) => (Single)(Internal.Math_Sin((Double)x));

    public static Single Cos(Single x) => (Single)(Internal.Math_Cos((Double)x));

    public static Single Tan(Single x) => (Single)(Internal.Math_Tan((Double)x));

    public static Single Asin(Single x) => (Single)(Internal.Math_Asin((Double)x));

    public static Single Acos(Single x) => (Single)(Internal.Math_Acos((Double)x));

    public static Single Atan(Single x) => (Single)(Internal.Math_Atan((Double)x));

    public static Single Sinh(Single x) => (Single)(Internal.Math_Sinh((Double)x));

    public static Single Cosh(Single x) => (Single)(Internal.Math_Cosh((Double)x));

    public static Single Tanh(Single x) => (Single)(Internal.Math_Tanh((Double)x));

    public static Single Asinh(Single x) => (Single)(Internal.Math_Asinh((Double)x));

    public static Single Acosh(Single x) => (Single)(Internal.Math_Acosh((Double)x));

    public static Single Atanh(Single x) => (Single)(Internal.Math_Atanh((Double)x));

    public static Single Exp10(Single x) => (Single)(Internal.Math_Exp2((Double)x * 3.3219280948873623478703194294894));

    public static Single Log(Single x, Single newBase) => (Single)(Internal.Math_Log((Double)x) / Internal.Math_Log((Double)newBase));

    public static Single Pow(Single x, Single y) => (Single)(Internal.Math_Pow((Double)x, (Double)y));

    public static Single Hypot(Single x, Single y) => (Single)(Internal.Math_Hypot((Double)x, (Double)y));

    public static Single Atan2(Single y, Single x) => (Single)(Internal.Math_Atan2((Double)y, (Double)x));

    public static Single Ieee754Remainder(Single left, Single right) => (Single)(Internal.Math_Remainder((Double)left, (Double)right));

    public static Single FusedMultiplyAdd(Single left, Single right, Single addend)
        => (Single)(Internal.Math_Fma((Double)left, (Double)right, (Double)addend));

    // The n-th root: a negative value has a root when n is odd.
    public static Single RootN(Single x, Int32 n)
    {
        if (n == 0)
            return NaN;

        if (x < (Single)0)
        {
            if ((n & 1) == 0)
                return NaN;

            return (Single)(-(Single)(Internal.Math_Pow((Double)(-x), (Double)1 / n)));
        }

        return (Single)(Internal.Math_Pow((Double)x, (Double)1 / n));
    }

    // The exponent of the value (the base 2 logarithm, rounded down). 0 has the lowest Int32, NaN and the infinities the highest.
    public static Int32 ILogB(Single x)
    {
        if (x != x || IsInfinity(x))
            return 2147483647;

        if (x == (Single)0)
            return -2147483647 - 1;

        Double a = (Double)Abs(x);
        Int32 e = (Int32)Internal.Math_Floor(Internal.Math_Log2(a));

        // The logarithm can be rounded up to an integer when the value is just below a power of 2.
        if (Internal.Math_Exp2(e) > a)
            e--;
        else if (Internal.Math_Exp2(e + 1) <= a)
            e++;

        return e;
    }

    // x * 2^n.
    public static Single ScaleB(Single x, Int32 n)
    {
        Int32 half = n / 2;
        return (Single)((Double)x * Internal.Math_Exp2(half) * Internal.Math_Exp2(n - half));
    }

    // The value that is nearest to x and larger (smaller) than it.
    public static Single BitIncrement(Single x) => __Step(x, true);

    public static Single BitDecrement(Single x) => __Step(x, false);

    // The next (previous) Single: the step is a power of 2 that is that of the exponent of the value, in a Double that holds it.
    private static Single __Step(Single x, Boolean up)
    {
        if (x != x || (up && x == PositiveInfinity) || (!up && x == NegativeInfinity))
            return x;

        if (x == 0)
            return up? Epsilon : -Epsilon;

        Double a = (Double)Abs(x);
        Int32 e = ILogB(x);
        Double ulp = Internal.Math_Exp2(e < -126? -149 : e - 23);

        // Away from zero the step is the one of the exponent; towards zero from a power of 2 it is half of it.
        Boolean away = (x > 0) == up;
        if (!away && a == Internal.Math_Exp2(e) && e > -126)
            ulp = ulp / 2;

        return (Single)(away? (Double)x + (x > 0? ulp : -ulp) : (Double)x - (x > 0? ulp : -ulp));
    }

    public static Boolean TryConvertFromChecked<TOther>(TOther value, out Single result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (Single)0;
            return false;
        }

        result = (Single)number;
        return true;
    }

    public static Boolean TryConvertToChecked<TTarget>(Single value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.Checked, out result);

    public static Boolean TryConvertFromSaturating<TOther>(TOther value, out Single result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (Single)0;
            return false;
        }

        result = (Single)number;
        return true;
    }

    public static Boolean TryConvertToSaturating<TTarget>(Single value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.Saturating, out result);

    public static Boolean TryConvertFromTruncating<TOther>(TOther value, out Single result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Double number;

        if (!Numerics.FloatConversions.TryRead(value, out number))
        {
            result = (Single)0;
            return false;
        }

        result = (Single)number;
        return true;
    }

    public static Boolean TryConvertToTruncating<TTarget>(Single value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => Numerics.FloatConversions.TryWrite<TTarget>((Double)value, Numerics.FloatConversions.Truncating, out result);

    // ---- end of generic math ----
}
