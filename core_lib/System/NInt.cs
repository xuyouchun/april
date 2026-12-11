/*
 *  System.dll
 *
 *  NInt: the members of the type (the declaration is in +types.cs).
 *
 *  An integer of the width of the machine that runs the program: 32 bits on a machine of 32 bits, 64 bits on one of 64 bits
 *  (the size of the type is not a constant: it is known when the program runs, Runtime.NativeMemory.SizeOf<NInt>() is the number of its bytes).
 */

////////// ////////// ////////// ////////// //////////

public partial struct NInt
{
    // The number of the bytes of the type: 4 or 8.
    public static Int32 Size => (Int32)Runtime.NativeMemory.SizeOf<NInt>();

    public Int32 CompareTo(NInt other) => Primitives.Compare(this, other);

    public Boolean Equals(NInt other) => Primitives.Same(this, other);

    public Boolean Equals(Object? obj) => obj is NInt && Primitives.Same(this, (NInt)obj);

    public Int32 GetHashCode() => Primitives.Hash(this);

    public String ToString() => ((Int64)this).ToString();

    public String ToString(String? format) => NumberFormat.FormatSigned((Int64)this, __Bits, format, Globalization.NumberFormatInfo.CurrentInfo);

    public String ToString(String? format, IFormatProvider? provider)
        => NumberFormat.FormatSigned((Int64)this, __Bits, format, Globalization.NumberFormatInfo.GetInstance(provider));

    // The number of a text: spaces, a sign and digits (see NumberParse). FormatException, OverflowException.
    public static NInt Parse(String text) => Parse(text, null);

    public static NInt Parse(String text, IFormatProvider? provider)
    {
        Int64 value;
        Int32 status = NumberParse.Signed(text, Globalization.NumberFormatInfo.GetInstance(provider), (Int64)MinValue, (Int64)MaxValue, out value);
        if (status != 0)
            NumberParse.Throw(status, text, "NInt");

        return (NInt)value;
    }

    public static Boolean TryParse(String? text, out NInt result) => TryParse(text, null, out result);

    public static Boolean TryParse(String? text, IFormatProvider? provider, out NInt result)
    {
        Int64 value;
        Int32 status = NumberParse.Signed(text, Globalization.NumberFormatInfo.GetInstance(provider), (Int64)MinValue, (Int64)MaxValue, out value);

        result = (NInt)value;
        return status == 0;
    }

    // ---- generic math: made by tools/gen_numerics.py, do not edit it here ----

    // The bits of the type: 32 or 64, known when the program runs.
    private static Int32 __Bits => (Int32)Runtime.NativeMemory.SizeOf<NInt>() * 8;

    public static NInt operator +(NInt left, NInt right) => (NInt)(left + right);

    public static NInt operator -(NInt left, NInt right) => (NInt)(left - right);

    public static NInt operator *(NInt left, NInt right) => (NInt)(left * right);

    public static NInt operator /(NInt left, NInt right) => (NInt)(left / right);

    public static NInt operator %(NInt left, NInt right) => (NInt)(left % right);

    public static NInt operator +(NInt value) => value;

    public static NInt operator -(NInt value) => (NInt)(-value);

    public static NInt operator ++(NInt value) => (NInt)(value + (NInt)1);

    public static NInt operator --(NInt value) => (NInt)(value - (NInt)1);

    public static NInt operator &(NInt left, NInt right) => (NInt)(left & right);

    public static NInt operator |(NInt left, NInt right) => (NInt)(left | right);

    public static NInt operator ^(NInt left, NInt right) => (NInt)(left ^ right);

    public static NInt operator ~(NInt value) => (NInt)(~value);

    public static NInt operator <<(NInt value, Int32 shiftAmount) => (NInt)(value << (shiftAmount & (__Bits - 1)));

    public static NInt operator >>(NInt value, Int32 shiftAmount) => (NInt)(value >> (shiftAmount & (__Bits - 1)));

    public static Boolean operator ==(NInt left, NInt right) => left == right;

    public static Boolean operator !=(NInt left, NInt right) => left != right;

    public static Boolean operator <(NInt left, NInt right) => left < right;

    public static Boolean operator >(NInt left, NInt right) => left > right;

    public static Boolean operator <=(NInt left, NInt right) => left <= right;

    public static Boolean operator >=(NInt left, NInt right) => left >= right;

    public static NInt operator checked +(NInt left, NInt right) => checked((NInt)(left + right));

    public static NInt operator checked -(NInt left, NInt right) => checked((NInt)(left - right));

    public static NInt operator checked *(NInt left, NInt right) => checked((NInt)(left * right));

    public static NInt operator checked /(NInt left, NInt right) => checked((NInt)(left / right));

    public static NInt operator checked -(NInt value) => checked((NInt)(-value));

    public static NInt operator checked ++(NInt value) => checked((NInt)(value + (NInt)1));

    public static NInt operator checked --(NInt value) => checked((NInt)(value - (NInt)1));

    public static NInt MinValue => __Bits == 64? (NInt)(-9223372036854775807 - 1) : (NInt)(-2147483647 - 1);

    public static NInt MaxValue => __Bits == 64? (NInt)9223372036854775807 : (NInt)2147483647;

    public static NInt Zero => (NInt)0;

    public static NInt One => (NInt)1;

    public static Int32 Radix => 2;

    public static NInt AdditiveIdentity => (NInt)0;

    public static NInt MultiplicativeIdentity => (NInt)1;

    public static NInt AllBitsSet => (NInt)(-1);

    public static NInt NegativeOne => (NInt)(-1);

    public static NInt Abs(NInt value)
    {
        if (value < (NInt)0)
        {
            NInt result = (NInt)(-value);
            if (result < (NInt)0)
                throw new OverflowException();

            return result;
        }

        return value;
    }

    public static Boolean IsCanonical(NInt value) => true;

    public static Boolean IsComplexNumber(NInt value) => false;

    public static Boolean IsEvenInteger(NInt value) => (value & (NInt)1) == (NInt)0;

    public static Boolean IsFinite(NInt value) => true;

    public static Boolean IsImaginaryNumber(NInt value) => false;

    public static Boolean IsInfinity(NInt value) => false;

    public static Boolean IsInteger(NInt value) => true;

    public static Boolean IsNaN(NInt value) => false;

    public static Boolean IsNegative(NInt value) => value < (NInt)0;

    public static Boolean IsNegativeInfinity(NInt value) => false;

    public static Boolean IsNormal(NInt value) => value != (NInt)0;

    public static Boolean IsOddInteger(NInt value) => (value & (NInt)1) != (NInt)0;

    public static Boolean IsPositive(NInt value) => value >= (NInt)0;

    public static Boolean IsPositiveInfinity(NInt value) => false;

    public static Boolean IsRealNumber(NInt value) => true;

    public static Boolean IsSubnormal(NInt value) => false;

    public static Boolean IsZero(NInt value) => value == (NInt)0;

    public static NInt MaxMagnitude(NInt x, NInt y)
    {
        NInt ax = x, ay = y;

        if (x < (NInt)0)
        {
            ax = (NInt)(-x);
            if (ax < (NInt)0)
                return x;
        }

        if (y < (NInt)0)
        {
            ay = (NInt)(-y);
            if (ay < (NInt)0)
                return y;
        }

        if (ax > ay)
            return x;

        if (ax == ay)
            return x < (NInt)0? y : x;

        return y;
    }

    public static NInt MaxMagnitudeNumber(NInt x, NInt y) => MaxMagnitude(x, y);

    public static NInt MinMagnitude(NInt x, NInt y)
    {
        NInt ax = x, ay = y;

        if (x < (NInt)0)
        {
            ax = (NInt)(-x);
            if (ax < (NInt)0)
                return y;
        }

        if (y < (NInt)0)
        {
            ay = (NInt)(-y);
            if (ay < (NInt)0)
                return x;
        }

        if (ax < ay)
            return x;

        if (ax == ay)
            return x < (NInt)0? x : y;

        return y;
    }

    public static NInt MinMagnitudeNumber(NInt x, NInt y) => MinMagnitude(x, y);

    public static Int32 Sign(NInt value) => value < (NInt)0? -1 : (value > (NInt)0? 1 : 0);

    public static Boolean IsPow2(NInt value) => value > (NInt)0 && value != (NInt)0 && (value & (value - (NInt)1)) == (NInt)0;

    public static NInt Log2(NInt value)
    {
        if (value < (NInt)0)
            throw new OverflowException();

        return (NInt)(__Bits - 1 - (Int32)LeadingZeroCount((NInt)(value | (NInt)1)));
    }

    public static Tuple<NInt, NInt> DivRem(NInt left, NInt right) =>
        new Tuple<NInt, NInt>((NInt)(left / right), (NInt)(left % right));

    public static NInt LeadingZeroCount(NInt value)
    {
        UInt64 bits = (UInt64)(NUInt)value;
        Int32 count = 0;

        for (Int32 bit = __Bits - 1; bit >= 0; bit--)
        {
            if ((UInt64)((UInt64)(bits >> bit) & (UInt64)1) != (UInt64)0)
                break;

            count++;
        }

        return (NInt)count;
    }

    public static NInt PopCount(NInt value)
    {
        UInt64 bits = (UInt64)(NUInt)value;
        Int32 count = 0;

        while (bits != (UInt64)0)
        {
            bits = (UInt64)(bits & (UInt64)(bits - (UInt64)1));
            count++;
        }

        return (NInt)count;
    }

    public static NInt TrailingZeroCount(NInt value)
    {
        UInt64 bits = (UInt64)(NUInt)value;
        if (bits == (UInt64)0)
            return (NInt)__Bits;

        Int32 count = 0;
        while ((UInt64)((UInt64)(bits >> count) & (UInt64)1) == (UInt64)0)
            count++;

        return (NInt)count;
    }

    public static NInt RotateLeft(NInt value, Int32 rotateAmount)
    {
        Int32 n = rotateAmount & (__Bits - 1);
        if (n == 0)
            return value;

        UInt64 bits = (UInt64)(NUInt)value;
        UInt64 mask = __Bits == 64? (UInt64)18446744073709551615 : (UInt64)4294967295;
        UInt64 rotated = (UInt64)(((UInt64)(bits << n) | (UInt64)(bits >> (__Bits - n))) & mask);

        return (NInt)(Int64)rotated;
    }

    public static NInt RotateRight(NInt value, Int32 rotateAmount)
    {
        Int32 n = rotateAmount & (__Bits - 1);
        if (n == 0)
            return value;

        UInt64 bits = (UInt64)(NUInt)value;
        UInt64 mask = __Bits == 64? (UInt64)18446744073709551615 : (UInt64)4294967295;
        UInt64 rotated = (UInt64)(((UInt64)(bits >> n) | (UInt64)(bits << (__Bits - n))) & mask);

        return (NInt)(Int64)rotated;
    }

    public Int32 GetByteCount() => __Bits / 8;

    public Int32 GetShortestBitLength()
    {
        NInt value = this;

        if (value >= (NInt)0)
            return __Bits - (Int32)LeadingZeroCount(value);

        return __Bits + 1 - (Int32)LeadingZeroCount((NInt)(~value));
    }


    public static Boolean TryConvertFromChecked<TOther>(TOther value, out NInt result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Boolean negative;
        UInt64 magnitude;

        if (!Numerics.IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = (NInt)0;
            return false;
        }

        if (!Numerics.IntegerConversions.Fits(negative, magnitude, __Bits, true))
            throw new OverflowException();

        UInt64 bits = Numerics.IntegerConversions.Truncate(negative, magnitude);

        result = (NInt)(Int64)bits;
        return true;
    }

    public static Boolean TryConvertToChecked<TTarget>(NInt value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => TTarget.TryConvertFromChecked<NInt>(value, out result);

    public static Boolean TryConvertFromSaturating<TOther>(TOther value, out NInt result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Boolean negative;
        UInt64 magnitude;

        if (!Numerics.IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = (NInt)0;
            return false;
        }

        UInt64 bits = Numerics.IntegerConversions.Saturate(negative, magnitude, __Bits, true);

        result = (NInt)(Int64)bits;
        return true;
    }

    public static Boolean TryConvertToSaturating<TTarget>(NInt value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => TTarget.TryConvertFromSaturating<NInt>(value, out result);

    public static Boolean TryConvertFromTruncating<TOther>(TOther value, out NInt result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Boolean negative;
        UInt64 magnitude;

        if (!Numerics.IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = (NInt)0;
            return false;
        }

        UInt64 bits = Numerics.IntegerConversions.Truncate(negative, magnitude);

        result = (NInt)(Int64)bits;
        return true;
    }

    public static Boolean TryConvertToTruncating<TTarget>(NInt value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => TTarget.TryConvertFromTruncating<NInt>(value, out result);

    // ---- end of generic math ----
}
