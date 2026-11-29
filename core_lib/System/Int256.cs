/*
 *  System.dll
 *
 *  UInt256 and Int256: integers of 256 bits, made of two UInt128 (the upper and the lower). The arithmetic is the one of the other
 *  integers (it wraps: the checked one is not here); the multiplication is made of the products of 64 bits, the division is the one of
 *  the bits (the fast way when both numbers fit 128 bits, and the division by a number of 64 bits).
 */

////////// ////////// ////////// ////////// //////////

public struct UInt256 : IComparable<UInt256>, IEquatable<UInt256>, IEquality, IStringable, IFormattable,
        Numerics.IComparisonOperators<UInt256, UInt256, Boolean>,
        Numerics.IAdditionOperators<UInt256, UInt256, UInt256>, Numerics.ISubtractionOperators<UInt256, UInt256, UInt256>,
        Numerics.IMultiplyOperators<UInt256, UInt256, UInt256>, Numerics.IDivisionOperators<UInt256, UInt256, UInt256>,
        Numerics.IModulusOperators<UInt256, UInt256, UInt256>, Numerics.IBitwiseOperators<UInt256, UInt256, UInt256>,
        Numerics.IUnaryNegationOperators<UInt256, UInt256>, IMinMaxValue<UInt256>
{
    public UInt256(UInt128 upper, UInt128 lower)
    {
        __hi = upper;
        __lo = lower;
    }

    public UInt128 Upper => __hi;

    public UInt128 Lower => __lo;

    public static UInt256 Zero => new UInt256(UInt128.Zero, UInt128.Zero);

    public static UInt256 One => new UInt256(UInt128.Zero, UInt128.One);

    public static UInt256 MinValue => Zero;

    public static UInt256 MaxValue => new UInt256(UInt128.MaxValue, UInt128.MaxValue);

    public Boolean IsZero => __hi.IsZero && __lo.IsZero;

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static UInt256 operator +(UInt256 left, UInt256 right)
    {
        UInt128 lo = left.__lo + right.__lo;
        UInt128 carry = lo < left.__lo? UInt128.One : UInt128.Zero;

        return new UInt256(left.__hi + right.__hi + carry, lo);
    }

    public static UInt256 operator -(UInt256 left, UInt256 right)
    {
        UInt128 lo = left.__lo - right.__lo;
        UInt128 borrow = left.__lo < right.__lo? UInt128.One : UInt128.Zero;

        return new UInt256(left.__hi - right.__hi - borrow, lo);
    }

    public static UInt256 operator -(UInt256 value) => Zero - value;

    public static UInt256 operator +(UInt256 value) => value;

    public static UInt256 operator ++(UInt256 value) => value + One;

    public static UInt256 operator --(UInt256 value) => value - One;

    public static UInt256 operator *(UInt256 left, UInt256 right)
    {
        UInt128 hi;
        UInt128 lo = __Mul128(left.__lo, right.__lo, out hi);

        // The products of the upper parts only reach the upper 128 bits.
        hi = hi + left.__hi * right.__lo + left.__lo * right.__hi;
        return new UInt256(hi, lo);
    }

    public static UInt256 operator /(UInt256 left, UInt256 right)
    {
        UInt256 remainder;
        return DivRem(left, right, out remainder);
    }

    public static UInt256 operator %(UInt256 left, UInt256 right)
    {
        UInt256 remainder;
        DivRem(left, right, out remainder);
        return remainder;
    }

    public static UInt256 DivRem(UInt256 left, UInt256 right, out UInt256 remainder)
    {
        if (right.IsZero)
            throw new DivideByZeroException();

        // Both fit 128 bits: the division of the type below.
        if (left.__hi.IsZero && right.__hi.IsZero)
        {
            UInt128 r;
            UInt128 q = UInt128.DivRem(left.__lo, right.__lo, out r);

            remainder = new UInt256(UInt128.Zero, r);
            return new UInt256(UInt128.Zero, q);
        }

        if (left < right)
        {
            remainder = left;
            return Zero;
        }

        // The bits of the dividend, from the first that is 1, are shifted into the remainder.
        UInt256 quotient = Zero, rest = Zero;
        Int32 bits = 256 - left.LeadingZeroCount();

        for (Int32 k = bits - 1; k >= 0; k--)
        {
            rest = rest << 1;
            if (left.__GetBit(k))
                rest = new UInt256(rest.__hi, rest.__lo | UInt128.One);

            if (rest >= right)
            {
                rest = rest - right;
                quotient = quotient.__SetBit(k);
            }
        }

        remainder = rest;
        return quotient;
    }

    public static UInt256 operator <<(UInt256 value, Int32 shift)
    {
        Int32 n = shift & 255;
        if (n == 0)
            return value;

        if (n >= 128)
            return new UInt256(value.__lo << (n - 128), UInt128.Zero);

        return new UInt256((value.__hi << n) | (value.__lo >> (128 - n)), value.__lo << n);
    }

    public static UInt256 operator >>(UInt256 value, Int32 shift)
    {
        Int32 n = shift & 255;
        if (n == 0)
            return value;

        if (n >= 128)
            return new UInt256(UInt128.Zero, value.__hi >> (n - 128));

        return new UInt256(value.__hi >> n, (value.__lo >> n) | (value.__hi << (128 - n)));
    }

    public static UInt256 operator &(UInt256 left, UInt256 right) => new UInt256(left.__hi & right.__hi, left.__lo & right.__lo);

    public static UInt256 operator |(UInt256 left, UInt256 right) => new UInt256(left.__hi | right.__hi, left.__lo | right.__lo);

    public static UInt256 operator ^(UInt256 left, UInt256 right) => new UInt256(left.__hi ^ right.__hi, left.__lo ^ right.__lo);

    public static UInt256 operator ~(UInt256 value) => new UInt256(~value.__hi, ~value.__lo);

    public static Boolean operator ==(UInt256 left, UInt256 right) => left.__hi == right.__hi && left.__lo == right.__lo;

    public static Boolean operator !=(UInt256 left, UInt256 right) => left.__hi != right.__hi || left.__lo != right.__lo;

    public static Boolean operator <(UInt256 left, UInt256 right) => left.__hi < right.__hi || (left.__hi == right.__hi && left.__lo < right.__lo);

    public static Boolean operator >(UInt256 left, UInt256 right) => right < left;

    public static Boolean operator <=(UInt256 left, UInt256 right) => !(right < left);

    public static Boolean operator >=(UInt256 left, UInt256 right) => !(left < right);

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static implicit operator UInt256(UInt8 value) => new UInt256(UInt128.Zero, (UInt128)(UInt64)value);

    public static implicit operator UInt256(UInt16 value) => new UInt256(UInt128.Zero, (UInt128)(UInt64)value);

    public static implicit operator UInt256(UInt32 value) => new UInt256(UInt128.Zero, (UInt128)(UInt64)value);

    public static implicit operator UInt256(UInt64 value) => new UInt256(UInt128.Zero, (UInt128)value);

    public static implicit operator UInt256(UInt128 value) => new UInt256(UInt128.Zero, value);

    // A negative number is the number that has the same bits (it wraps).
    public static explicit operator UInt256(Int32 value) => (UInt256)(Int64)value;

    public static explicit operator UInt256(Int64 value) => new UInt256(value < 0? UInt128.MaxValue : UInt128.Zero, (UInt128)(Int128)value);

    public static explicit operator UInt256(Double value)
    {
        if (value != value || value < 0 || value >= 115792089237316195423570985008687907853269984665640564039457584007913129639936.0)
            throw new OverflowException();

        Double whole = Math.Truncate(value);
        if (whole < 340282366920938463463374607431768211456.0)
            return new UInt256(UInt128.Zero, (UInt128)whole);

        Double high = Math.Floor(whole / 340282366920938463463374607431768211456.0);
        Double low = whole - high * 340282366920938463463374607431768211456.0;

        return new UInt256((UInt128)high, (UInt128)low);
    }

    public static explicit operator UInt128(UInt256 value) => value.__lo;

    public static explicit operator UInt64(UInt256 value) => value.__lo.Lower;

    public static explicit operator UInt32(UInt256 value) => (UInt32)(value.__lo.Lower & 4294967295);

    public static explicit operator Int64(UInt256 value) => (Int64)value.__lo.Lower;

    public static explicit operator Int32(UInt256 value) => (Int32)(Int64)(value.__lo.Lower & 4294967295);

    public static explicit operator Double(UInt256 value) => (Double)value.__hi * 340282366920938463463374607431768211456.0 + (Double)value.__lo;

    ////////// ////////// ////////// ////////// //////////
    // Bits

    public Int32 LeadingZeroCount() => !__hi.IsZero? __hi.LeadingZeroCount() : 128 + __lo.LeadingZeroCount();

    public Int32 TrailingZeroCount() => !__lo.IsZero? __lo.TrailingZeroCount() : 128 + __hi.TrailingZeroCount();

    public Int32 PopCount() => __hi.PopCount() + __lo.PopCount();

    public Boolean IsPowerOfTwo => PopCount() == 1;

    public static UInt256 RotateLeft(UInt256 value, Int32 offset)
    {
        Int32 n = offset & 255;
        return n == 0? value : (value << n) | (value >> (256 - n));
    }

    public static UInt256 RotateRight(UInt256 value, Int32 offset)
    {
        Int32 n = offset & 255;
        return n == 0? value : (value >> n) | (value << (256 - n));
    }

    private Boolean __GetBit(Int32 k)
    {
        UInt128 part = k >= 128? __hi : __lo;
        Int32 index = k & 127;

        return !((part >> index) & UInt128.One).IsZero;
    }

    private UInt256 __SetBit(Int32 k)
    {
        UInt128 bit = UInt128.One << (k & 127);

        if (k >= 128)
            return new UInt256(__hi | bit, __lo);

        return new UInt256(__hi, __lo | bit);
    }

    // The full product of two numbers of 128 bits: the low half, and the high half in hi.
    private static UInt128 __Mul128(UInt128 a, UInt128 b, out UInt128 hi)
    {
        UInt128 a0 = (UInt128)a.Lower, a1 = (UInt128)a.Upper, b0 = (UInt128)b.Lower, b1 = (UInt128)b.Upper;

        // The products of two numbers of 64 bits fit 128 bits.
        UInt128 p00 = a0 * b0, p01 = a0 * b1, p10 = a1 * b0, p11 = a1 * b1;

        UInt128 mask = (UInt128)(UInt64)18446744073709551615;
        UInt128 middle = (p00 >> 64) + (p01 & mask) + (p10 & mask);

        hi = p11 + (p01 >> 64) + (p10 >> 64) + (middle >> 64);
        return (p00 & mask) | (middle << 64);
    }

    ////////// ////////// ////////// ////////// //////////
    // Comparison, text

    public Int32 CompareTo(UInt256 other) => this < other? -1 : (this > other? 1 : 0);

    public Boolean Equals(UInt256 other) => this == other;

    public Boolean Equals(Object? obj) => obj is UInt256 && this == (UInt256)obj;

    public Int32 GetHashCode() => __hi.GetHashCode() * 31 + __lo.GetHashCode();

    public String ToString() => __ToDecimal();

    // "D" (decimal), "X" or "x" (hexadecimal).
    public String ToString(String? format)
    {
        String f = format == null || format.Length == 0? "D" : format;

        if (f[0] == 'X' || f[0] == 'x')
        {
            String lower = __lo.ToString(f.Substring(0, 1));
            if (__hi.IsZero)
                return lower;

            return __hi.ToString(f.Substring(0, 1)) + lower.PadLeft(32, '0');
        }

        return __ToDecimal();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static UInt256 Parse(String text)
    {
        UInt256 result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    // The decimal digits (spaces around, and a "+" are allowed); false for the other text and when the number does not fit.
    public static Boolean TryParse(String? text, out UInt256 result)
    {
        result = Zero;
        if (text == null)
            return false;

        String s = text.Trim();
        Int32 start = s.Length > 0 && s[0] == '+'? 1 : 0;

        if (start >= s.Length)
            return false;

        UInt256 value = Zero, ten = (UInt256)(UInt64)10;
        UInt256 limit = MaxValue / ten;

        for (Int32 k = start; k < s.Length; k++)
        {
            Char c = s[k];
            if (c < '0' || c > '9')
                return false;

            UInt256 digit = (UInt256)(UInt64)((Int32)c - (Int32)'0');

            // value * 10 + digit must not pass the highest value.
            if (value > limit)
                return false;

            UInt256 next = value * ten;
            UInt256 sum = next + digit;
            if (sum < next)
                return false;

            value = sum;
        }

        result = value;
        return true;
    }

    private String __ToDecimal()
    {
        if (IsZero)
            return "0";

        // The chunks of 19 digits: the division by 10^19.
        UInt256 chunk = (UInt256)(UInt64)10000000000000000000;
        UInt256 rest = this;
        Collections.List<UInt64> parts = new Collections.List<UInt64>();

        while (!rest.IsZero)
        {
            UInt256 remainder;
            rest = DivRem(rest, chunk, out remainder);
            parts.Add(remainder.__lo.Lower);
        }

        Text.StringBuilder sb = new Text.StringBuilder();
        sb.Append(parts[parts.Count - 1].ToString());

        for (Int32 k = parts.Count - 2; k >= 0; k--)
            sb.Append(parts[k].ToString().PadLeft(19, '0'));

        return sb.ToString();
    }

    private UInt128 __hi;
    private UInt128 __lo;
}

////////// ////////// ////////// ////////// //////////

// A signed integer of 256 bits (the two's complement).
public struct Int256 : IComparable<Int256>, IEquatable<Int256>, IEquality, IStringable, IFormattable,
        Numerics.IComparisonOperators<Int256, Int256, Boolean>,
        Numerics.IAdditionOperators<Int256, Int256, Int256>, Numerics.ISubtractionOperators<Int256, Int256, Int256>,
        Numerics.IMultiplyOperators<Int256, Int256, Int256>, Numerics.IDivisionOperators<Int256, Int256, Int256>,
        Numerics.IModulusOperators<Int256, Int256, Int256>, Numerics.IBitwiseOperators<Int256, Int256, Int256>,
        Numerics.IUnaryNegationOperators<Int256, Int256>, IMinMaxValue<Int256>
{
    public Int256(UInt128 upper, UInt128 lower)
    {
        __bits = new UInt256(upper, lower);
    }

    private Int256(UInt256 bits)
    {
        __bits = bits;
    }

    public UInt128 Upper => __bits.Upper;

    public UInt128 Lower => __bits.Lower;

    public static Int256 Zero => new Int256(UInt256.Zero);

    public static Int256 One => new Int256(UInt256.One);

    public static Int256 NegativeOne => new Int256(UInt256.MaxValue);

    public static Int256 MinValue => new Int256(new UInt256(new UInt128((UInt64)9223372036854775808, (UInt64)0), UInt128.Zero));

    public static Int256 MaxValue => new Int256(new UInt256(new UInt128((UInt64)9223372036854775807, (UInt64)18446744073709551615), UInt128.MaxValue));

    public Boolean IsNegative => (__bits.Upper.Upper & 9223372036854775808) != 0;

    public Boolean IsZero => __bits.IsZero;

    public Int32 Sign => IsNegative? -1 : (IsZero? 0 : 1);

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static Int256 operator +(Int256 left, Int256 right) => new Int256(left.__bits + right.__bits);

    public static Int256 operator -(Int256 left, Int256 right) => new Int256(left.__bits - right.__bits);

    public static Int256 operator -(Int256 value) => new Int256(-value.__bits);

    public static Int256 operator +(Int256 value) => value;

    public static Int256 operator ++(Int256 value) => value + One;

    public static Int256 operator --(Int256 value) => value - One;

    public static Int256 operator *(Int256 left, Int256 right) => new Int256(left.__bits * right.__bits);

    // The quotient is cut towards 0, the remainder has the sign of the left value.
    public static Int256 operator /(Int256 left, Int256 right)
    {
        Int256 remainder;
        return DivRem(left, right, out remainder);
    }

    public static Int256 operator %(Int256 left, Int256 right)
    {
        Int256 remainder;
        DivRem(left, right, out remainder);
        return remainder;
    }

    public static Int256 DivRem(Int256 left, Int256 right, out Int256 remainder)
    {
        UInt256 a = left.IsNegative? -left.__bits : left.__bits;
        UInt256 b = right.IsNegative? -right.__bits : right.__bits;

        UInt256 r;
        UInt256 q = UInt256.DivRem(a, b, out r);

        remainder = new Int256(left.IsNegative? -r : r);
        return new Int256(left.IsNegative != right.IsNegative? -q : q);
    }

    public static Int256 operator <<(Int256 value, Int32 shift) => new Int256(value.__bits << shift);

    // The shift to the right keeps the sign.
    public static Int256 operator >>(Int256 value, Int32 shift)
    {
        Int32 n = shift & 255;
        if (n == 0 || !value.IsNegative)
            return new Int256(value.__bits >> n);

        return new Int256((value.__bits >> n) | (UInt256.MaxValue << (256 - n)));
    }

    public static Int256 operator &(Int256 left, Int256 right) => new Int256(left.__bits & right.__bits);

    public static Int256 operator |(Int256 left, Int256 right) => new Int256(left.__bits | right.__bits);

    public static Int256 operator ^(Int256 left, Int256 right) => new Int256(left.__bits ^ right.__bits);

    public static Int256 operator ~(Int256 value) => new Int256(~value.__bits);

    public static Boolean operator ==(Int256 left, Int256 right) => left.__bits == right.__bits;

    public static Boolean operator !=(Int256 left, Int256 right) => left.__bits != right.__bits;

    public static Boolean operator <(Int256 left, Int256 right)
    {
        if (left.IsNegative != right.IsNegative)
            return left.IsNegative;

        return left.__bits < right.__bits;
    }

    public static Boolean operator >(Int256 left, Int256 right) => right < left;

    public static Boolean operator <=(Int256 left, Int256 right) => !(right < left);

    public static Boolean operator >=(Int256 left, Int256 right) => !(left < right);

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static implicit operator Int256(Int8 value) => (Int256)(Int64)value;

    public static implicit operator Int256(Int16 value) => (Int256)(Int64)value;

    public static implicit operator Int256(Int32 value) => (Int256)(Int64)value;

    public static implicit operator Int256(Int64 value) => new Int256(new UInt256(value < 0? UInt128.MaxValue : UInt128.Zero, (UInt128)(Int128)value));

    public static implicit operator Int256(Int128 value) => new Int256(new UInt256(value.IsNegative? UInt128.MaxValue : UInt128.Zero, (UInt128)value));

    public static implicit operator Int256(UInt8 value) => new Int256((UInt256)value);

    public static implicit operator Int256(UInt16 value) => new Int256((UInt256)value);

    public static implicit operator Int256(UInt32 value) => new Int256((UInt256)value);

    public static implicit operator Int256(UInt64 value) => new Int256((UInt256)value);

    public static implicit operator Int256(UInt128 value) => new Int256((UInt256)value);

    public static explicit operator Int256(Double value)
    {
        if (value != value || value >= 57896044618658097711785492504343953926634992332820282019728792003956564819968.0
                || value < -57896044618658097711785492504343953926634992332820282019728792003956564819968.0)
            throw new OverflowException();

        if (value < 0)
            return new Int256(-(UInt256)(-value));

        return new Int256((UInt256)value);
    }

    public static explicit operator Int128(Int256 value) => (Int128)value.__bits.Lower;

    public static explicit operator Int64(Int256 value) => (Int64)value.__bits.Lower.Lower;

    public static explicit operator Int32(Int256 value) => (Int32)(Int64)(value.__bits.Lower.Lower & 4294967295);

    public static explicit operator UInt64(Int256 value) => value.__bits.Lower.Lower;

    public static explicit operator UInt128(Int256 value) => value.__bits.Lower;

    public static explicit operator UInt256(Int256 value) => value.__bits;

    public static explicit operator Int256(UInt256 value) => new Int256(value);

    public static explicit operator Double(Int256 value)
    {
        if (value.IsNegative)
            return -(Double)(-value.__bits);

        return (Double)value.__bits;
    }

    ////////// ////////// ////////// ////////// //////////
    // Functions, comparison, text

    public static Int256 Abs(Int256 value)
    {
        if (value == MinValue)
            throw new OverflowException();

        return value.IsNegative? -value : value;
    }

    public Int32 CompareTo(Int256 other) => this < other? -1 : (this > other? 1 : 0);

    public Boolean Equals(Int256 other) => this == other;

    public Boolean Equals(Object? obj) => obj is Int256 && this == (Int256)obj;

    public Int32 GetHashCode() => __bits.GetHashCode();

    public String ToString() => IsNegative? "-" + (-__bits).ToString() : __bits.ToString();

    public String ToString(String? format)
    {
        if (format != null && format.Length > 0 && (format[0] == 'X' || format[0] == 'x'))
            return __bits.ToString(format);

        return ToString();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static Int256 Parse(String text)
    {
        Int256 result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out Int256 result)
    {
        result = Zero;
        if (text == null)
            return false;

        String s = text.Trim();
        Boolean negative = s.Length > 0 && s[0] == '-';
        if (negative)
            s = s.Substring(1);

        UInt256 magnitude;
        if (!UInt256.TryParse(s, out magnitude))
            return false;

        // The magnitude of the lowest number is one more than the highest one.
        UInt256 half = new UInt256(new UInt128((UInt64)9223372036854775808, (UInt64)0), UInt128.Zero);

        if (negative)
        {
            if (magnitude > half)
                return false;

            result = new Int256(-magnitude);
            return true;
        }

        if (magnitude >= half)
            return false;

        result = new Int256(magnitude);
        return true;
    }

    private UInt256 __bits;
}
