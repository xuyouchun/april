/*
 *  System.dll
 *
 *  NUInt: the members of the type (the declaration is in +types.cs).
 *
 *  An integer of the width of the machine that runs the program: 32 bits on a machine of 32 bits, 64 bits on one of 64 bits
 *  (the size of the type is not a constant: it is known when the program runs, Runtime.NativeMemory.SizeOf<NUInt>() is the number of its bytes).
 */

////////// ////////// ////////// ////////// //////////

public partial struct NUInt
{
    // The number of the bytes of the type: 4 or 8.
    public static Int32 Size => (Int32)Runtime.NativeMemory.SizeOf<NUInt>();

    public Int32 CompareTo(NUInt other) => Primitives.Compare(this, other);

    public Boolean Equals(NUInt other) => Primitives.Same(this, other);

    public Boolean Equals(Object? obj) => obj is NUInt && Primitives.Same(this, (NUInt)obj);

    public Int32 GetHashCode() => Primitives.Hash(this);

    public String ToString() => ((UInt64)this).ToString();

    public String ToString(String? format) => NumberFormat.FormatUnsigned((UInt64)this, __Bits, format, Globalization.NumberFormatInfo.CurrentInfo);

    public String ToString(String? format, IFormatProvider? provider)
        => NumberFormat.FormatUnsigned((UInt64)this, __Bits, format, Globalization.NumberFormatInfo.GetInstance(provider));

    // The number of a text: spaces, a sign and digits (see NumberParse). FormatException, OverflowException.
    public static NUInt Parse(String text) => Parse(text, null);

    public static NUInt Parse(String text, IFormatProvider? provider)
    {
        UInt64 value;
        Int32 status = NumberParse.Unsigned(text, Globalization.NumberFormatInfo.GetInstance(provider), (UInt64)MaxValue, out value);
        if (status != 0)
            NumberParse.Throw(status, text, "NUInt");

        return (NUInt)value;
    }

    public static Boolean TryParse(String? text, out NUInt result) => TryParse(text, null, out result);

    public static Boolean TryParse(String? text, IFormatProvider? provider, out NUInt result)
    {
        UInt64 value;
        Int32 status = NumberParse.Unsigned(text, Globalization.NumberFormatInfo.GetInstance(provider), (UInt64)MaxValue, out value);

        result = (NUInt)value;
        return status == 0;
    }

    // ---- generic math: made by tools/gen_numerics.py, do not edit it here ----

    // The bits of the type: 32 or 64, known when the program runs.
    private static Int32 __Bits => (Int32)Runtime.NativeMemory.SizeOf<NUInt>() * 8;

    public static NUInt operator +(NUInt left, NUInt right) => (NUInt)(left + right);

    public static NUInt operator -(NUInt left, NUInt right) => (NUInt)(left - right);

    public static NUInt operator *(NUInt left, NUInt right) => (NUInt)(left * right);

    public static NUInt operator /(NUInt left, NUInt right) => (NUInt)(left / right);

    public static NUInt operator %(NUInt left, NUInt right) => (NUInt)(left % right);

    public static NUInt operator +(NUInt value) => value;

    public static NUInt operator -(NUInt value) => (NUInt)(~value + (NUInt)1);

    public static NUInt operator ++(NUInt value) => (NUInt)(value + (NUInt)1);

    public static NUInt operator --(NUInt value) => (NUInt)(value - (NUInt)1);

    public static NUInt operator &(NUInt left, NUInt right) => (NUInt)(left & right);

    public static NUInt operator |(NUInt left, NUInt right) => (NUInt)(left | right);

    public static NUInt operator ^(NUInt left, NUInt right) => (NUInt)(left ^ right);

    public static NUInt operator ~(NUInt value) => (NUInt)(~value);

    public static NUInt operator <<(NUInt value, Int32 shiftAmount) => (NUInt)(value << (shiftAmount & (__Bits - 1)));

    public static NUInt operator >>(NUInt value, Int32 shiftAmount) => (NUInt)(value >> (shiftAmount & (__Bits - 1)));

    public static Boolean operator ==(NUInt left, NUInt right) => left == right;

    public static Boolean operator !=(NUInt left, NUInt right) => left != right;

    public static Boolean operator <(NUInt left, NUInt right) => left < right;

    public static Boolean operator >(NUInt left, NUInt right) => left > right;

    public static Boolean operator <=(NUInt left, NUInt right) => left <= right;

    public static Boolean operator >=(NUInt left, NUInt right) => left >= right;

    public static NUInt operator checked +(NUInt left, NUInt right) => checked((NUInt)(left + right));

    public static NUInt operator checked -(NUInt left, NUInt right) => checked((NUInt)(left - right));

    public static NUInt operator checked *(NUInt left, NUInt right) => checked((NUInt)(left * right));

    public static NUInt operator checked /(NUInt left, NUInt right) => checked((NUInt)(left / right));

    public static NUInt operator checked -(NUInt value) => checked((NUInt)((NUInt)0 - value));

    public static NUInt operator checked ++(NUInt value) => checked((NUInt)(value + (NUInt)1));

    public static NUInt operator checked --(NUInt value) => checked((NUInt)(value - (NUInt)1));

    public static NUInt MinValue => (NUInt)0;

    public static NUInt MaxValue => __Bits == 64? (NUInt)18446744073709551615 : (NUInt)4294967295;

    public static NUInt Zero => (NUInt)0;

    public static NUInt One => (NUInt)1;

    public static Int32 Radix => 2;

    public static NUInt AdditiveIdentity => (NUInt)0;

    public static NUInt MultiplicativeIdentity => (NUInt)1;

    public static NUInt AllBitsSet => __Bits == 64? (NUInt)18446744073709551615 : (NUInt)4294967295;

    public static NUInt Abs(NUInt value) => value;

    public static Boolean IsCanonical(NUInt value) => true;

    public static Boolean IsComplexNumber(NUInt value) => false;

    public static Boolean IsEvenInteger(NUInt value) => (value & (NUInt)1) == (NUInt)0;

    public static Boolean IsFinite(NUInt value) => true;

    public static Boolean IsImaginaryNumber(NUInt value) => false;

    public static Boolean IsInfinity(NUInt value) => false;

    public static Boolean IsInteger(NUInt value) => true;

    public static Boolean IsNaN(NUInt value) => false;

    public static Boolean IsNegative(NUInt value) => false;

    public static Boolean IsNegativeInfinity(NUInt value) => false;

    public static Boolean IsNormal(NUInt value) => value != (NUInt)0;

    public static Boolean IsOddInteger(NUInt value) => (value & (NUInt)1) != (NUInt)0;

    public static Boolean IsPositive(NUInt value) => true;

    public static Boolean IsPositiveInfinity(NUInt value) => false;

    public static Boolean IsRealNumber(NUInt value) => true;

    public static Boolean IsSubnormal(NUInt value) => false;

    public static Boolean IsZero(NUInt value) => value == (NUInt)0;

    public static NUInt MaxMagnitude(NUInt x, NUInt y) => x > y? x : y;

    public static NUInt MaxMagnitudeNumber(NUInt x, NUInt y) => x > y? x : y;

    public static NUInt MinMagnitude(NUInt x, NUInt y) => x < y? x : y;

    public static NUInt MinMagnitudeNumber(NUInt x, NUInt y) => x < y? x : y;

    public static Int32 Sign(NUInt value) => value == (NUInt)0? 0 : 1;

    public static Boolean IsPow2(NUInt value) => value != (NUInt)0 && (value & (value - (NUInt)1)) == (NUInt)0;

    public static NUInt Log2(NUInt value) => (NUInt)(__Bits - 1 - (Int32)LeadingZeroCount((NUInt)(value | (NUInt)1)));

    public static Tuple<NUInt, NUInt> DivRem(NUInt left, NUInt right) =>
        new Tuple<NUInt, NUInt>((NUInt)(left / right), (NUInt)(left % right));

    public static NUInt LeadingZeroCount(NUInt value)
    {
        UInt64 bits = (UInt64)value;
        Int32 count = 0;

        for (Int32 bit = __Bits - 1; bit >= 0; bit--)
        {
            if ((UInt64)((UInt64)(bits >> bit) & (UInt64)1) != (UInt64)0)
                break;

            count++;
        }

        return (NUInt)count;
    }

    public static NUInt PopCount(NUInt value)
    {
        UInt64 bits = (UInt64)value;
        Int32 count = 0;

        while (bits != (UInt64)0)
        {
            bits = (UInt64)(bits & (UInt64)(bits - (UInt64)1));
            count++;
        }

        return (NUInt)count;
    }

    public static NUInt TrailingZeroCount(NUInt value)
    {
        UInt64 bits = (UInt64)value;
        if (bits == (UInt64)0)
            return (NUInt)__Bits;

        Int32 count = 0;
        while ((UInt64)((UInt64)(bits >> count) & (UInt64)1) == (UInt64)0)
            count++;

        return (NUInt)count;
    }

    public static NUInt RotateLeft(NUInt value, Int32 rotateAmount)
    {
        Int32 n = rotateAmount & (__Bits - 1);
        if (n == 0)
            return value;

        UInt64 bits = (UInt64)value;
        UInt64 mask = __Bits == 64? (UInt64)18446744073709551615 : (UInt64)4294967295;
        UInt64 rotated = (UInt64)(((UInt64)(bits << n) | (UInt64)(bits >> (__Bits - n))) & mask);

        return (NUInt)rotated;
    }

    public static NUInt RotateRight(NUInt value, Int32 rotateAmount)
    {
        Int32 n = rotateAmount & (__Bits - 1);
        if (n == 0)
            return value;

        UInt64 bits = (UInt64)value;
        UInt64 mask = __Bits == 64? (UInt64)18446744073709551615 : (UInt64)4294967295;
        UInt64 rotated = (UInt64)(((UInt64)(bits >> n) | (UInt64)(bits << (__Bits - n))) & mask);

        return (NUInt)rotated;
    }

    public Int32 GetByteCount() => __Bits / 8;

    public Int32 GetShortestBitLength() => __Bits - (Int32)LeadingZeroCount(this);


    public static Boolean TryConvertFromChecked<TOther>(TOther value, out NUInt result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Boolean negative;
        UInt64 magnitude;

        if (!Numerics.IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = (NUInt)0;
            return false;
        }

        if (!Numerics.IntegerConversions.Fits(negative, magnitude, __Bits, false))
            throw new OverflowException();

        UInt64 bits = Numerics.IntegerConversions.Truncate(negative, magnitude);

        result = (NUInt)bits;
        return true;
    }

    public static Boolean TryConvertToChecked<TTarget>(NUInt value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => TTarget.TryConvertFromChecked<NUInt>(value, out result);

    public static Boolean TryConvertFromSaturating<TOther>(TOther value, out NUInt result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Boolean negative;
        UInt64 magnitude;

        if (!Numerics.IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = (NUInt)0;
            return false;
        }

        UInt64 bits = Numerics.IntegerConversions.Saturate(negative, magnitude, __Bits, false);

        result = (NUInt)bits;
        return true;
    }

    public static Boolean TryConvertToSaturating<TTarget>(NUInt value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => TTarget.TryConvertFromSaturating<NUInt>(value, out result);

    public static Boolean TryConvertFromTruncating<TOther>(TOther value, out NUInt result)
        where TOther : Numerics.INumberBase<TOther>
    {
        Boolean negative;
        UInt64 magnitude;

        if (!Numerics.IntegerConversions.TryRead(value, out negative, out magnitude))
        {
            result = (NUInt)0;
            return false;
        }

        UInt64 bits = Numerics.IntegerConversions.Truncate(negative, magnitude);

        result = (NUInt)bits;
        return true;
    }

    public static Boolean TryConvertToTruncating<TTarget>(NUInt value, out TTarget result)
        where TTarget : Numerics.INumberBase<TTarget> => TTarget.TryConvertFromTruncating<NUInt>(value, out result);

    // ---- end of generic math ----
}
