/*
 *  System.dll
 *
 *  Half: a floating point number of 16 bits (1 bit of the sign, 5 of the exponent, 10 of the fraction). The calculations are made as
 *  Single numbers and rounded to the nearest Half (the middle goes to the even one).
 */

////////// ////////// ////////// ////////// //////////

public struct Half : IComparable<Half>, IEquatable<Half>, IEquality, IStringable, Numerics.IComparisonOperators<Half, Half, Boolean>,
        Numerics.IAdditionOperators<Half, Half, Half>, Numerics.ISubtractionOperators<Half, Half, Half>,
        Numerics.IMultiplyOperators<Half, Half, Half>, Numerics.IDivisionOperators<Half, Half, Half>,
        Numerics.IUnaryNegationOperators<Half, Half>
{
    private Half(UInt16 bits, Boolean raw)
    {
        __bits = bits;
    }

    // The Half that has the bits.
    public static Half FromBits(Int32 bits) => new Half((UInt16)bits, true);

    public UInt16 ToBits() => __bits;

    public static Half MaxValue => FromBits(0x7BFF);

    public static Half MinValue => FromBits(0xFBFF);

    // The smallest number that is larger than 0 (2^-24).
    public static Half Epsilon => FromBits(0x0001);

    public static Half NaN => FromBits(0xFE00);

    public static Half PositiveInfinity => FromBits(0x7C00);

    public static Half NegativeInfinity => FromBits(0xFC00);

    public static Half Zero => FromBits(0);

    public static Half One => FromBits(0x3C00);

    public static Boolean IsNaN(Half value) => (value.__bits & 0x7C00) == 0x7C00 && (value.__bits & 0x03FF) != 0;

    public static Boolean IsInfinity(Half value) => (value.__bits & 0x7FFF) == 0x7C00;

    public static Boolean IsFinite(Half value) => (value.__bits & 0x7C00) != 0x7C00;

    public static Boolean IsNegative(Half value) => (value.__bits & 0x8000) != 0;

    public static Boolean IsZero(Half value) => (value.__bits & 0x7FFF) == 0;

    public static Half Abs(Half value) => FromBits(value.__bits & 0x7FFF);

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static explicit operator Half(Single value)
    {
        Int32 b = BitConverter.SingleToInt32Bits(value);
        Int32 sign = (b >> 16) & 0x8000;
        Int32 exponent = (b >> 23) & 0xFF;
        Int32 fraction = b & 0x7FFFFF;

        // Infinity, NaN.
        if (exponent == 0xFF)
            return FromBits(sign | 0x7C00 | (fraction != 0? 0x200 | (fraction >> 13) : 0));

        Int32 e = exponent - 127 + 15;

        // Too large: infinity.
        if (e >= 31)
            return FromBits(sign | 0x7C00);

        // Subnormal, or zero.
        if (e <= 0)
        {
            if (e < -10)
                return FromBits(sign);

            Int32 m = fraction | 0x800000;
            Int32 shift = 14 - e;
            Int32 half = m >> shift;
            Int32 rest = m & ((1 << shift) - 1);
            Int32 middle = 1 << (shift - 1);

            if (rest > middle || (rest == middle && (half & 1) != 0))
                half++;

            return FromBits(sign | half);
        }

        Int32 result = (e << 10) | (fraction >> 13);
        Int32 remainder = fraction & 0x1FFF;

        // The carry of the rounding goes to the exponent (it can be the infinity).
        if (remainder > 0x1000 || (remainder == 0x1000 && (result & 1) != 0))
            result++;

        return FromBits(sign | result);
    }

    public static explicit operator Half(Double value) => (Half)(Single)value;

    public static explicit operator Half(Int32 value) => (Half)(Single)value;

    public static implicit operator Single(Half value)
    {
        Int32 sign = (value.__bits & 0x8000) << 16;
        Int32 exponent = (value.__bits >> 10) & 0x1F;
        Int32 fraction = value.__bits & 0x3FF;

        if (exponent == 0)
        {
            // Zero, or a subnormal number: fraction * 2^-24.
            Single magnitude = (Single)((Double)fraction * 5.9604644775390625e-8);
            return sign != 0? -magnitude : magnitude;
        }

        if (exponent == 31)
            return BitConverter.Int32BitsToSingle(sign | 0x7F800000 | (fraction << 13));

        return BitConverter.Int32BitsToSingle(sign | ((exponent - 15 + 127) << 23) | (fraction << 13));
    }

    public static implicit operator Double(Half value) => (Double)(Single)value;

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static Half operator +(Half left, Half right) => (Half)((Single)left + (Single)right);

    public static Half operator -(Half left, Half right) => (Half)((Single)left - (Single)right);

    public static Half operator *(Half left, Half right) => (Half)((Single)left * (Single)right);

    public static Half operator /(Half left, Half right) => (Half)((Single)left / (Single)right);

    public static Half operator -(Half value) => FromBits(value.__bits ^ 0x8000);

    public static Boolean operator ==(Half left, Half right) => (Single)left == (Single)right;

    public static Boolean operator !=(Half left, Half right) => (Single)left != (Single)right;

    public static Boolean operator <(Half left, Half right) => (Single)left < (Single)right;

    public static Boolean operator >(Half left, Half right) => (Single)left > (Single)right;

    public static Boolean operator <=(Half left, Half right) => (Single)left <= (Single)right;

    public static Boolean operator >=(Half left, Half right) => (Single)left >= (Single)right;

    public Int32 CompareTo(Half other) => ((Single)this).CompareTo((Single)other);

    public Boolean Equals(Half other) => ((Single)this).Equals((Single)other);

    public Boolean Equals(Object? obj) => obj is Half && Equals((Half)obj);

    public Int32 GetHashCode() => IsNaN(this)? 0x7E00 : (IsZero(this)? 0 : (Int32)__bits);

    public String ToString() => ((Single)this).ToString();

    public String ToString(String? format) => ((Single)this).ToString(format);

    public static Half Parse(String text) => (Half)Single.Parse(text);

    public static Boolean TryParse(String? text, out Half result)
    {
        Single value;
        Boolean ok = Single.TryParse(text, out value);

        result = ok? (Half)value : Zero;
        return ok;
    }

    private UInt16 __bits;
}
