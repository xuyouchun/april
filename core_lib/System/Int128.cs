/*
 *  System.dll
 *
 *  UInt128 and Int128: integers of 128 bits, made of two UInt64 (the upper and the lower). The arithmetic is the one of the other
 *  integers (it wraps: the checked one is not here); the multiplication is made of the products of 32 bits, the division
 *  is the one of the bits (the fast way when both numbers fit 64 bits).
 */

////////// ////////// ////////// ////////// //////////

public struct UInt128 : IComparable<UInt128>, IEquatable<UInt128>, IEquality, IStringable, IFormattable,
        Numerics.IComparisonOperators<UInt128, UInt128, Boolean>,
        Numerics.IAdditionOperators<UInt128, UInt128, UInt128>, Numerics.ISubtractionOperators<UInt128, UInt128, UInt128>,
        Numerics.IMultiplyOperators<UInt128, UInt128, UInt128>, Numerics.IDivisionOperators<UInt128, UInt128, UInt128>,
        Numerics.IModulusOperators<UInt128, UInt128, UInt128>, Numerics.IBitwiseOperators<UInt128, UInt128, UInt128>,
        Numerics.IUnaryNegationOperators<UInt128, UInt128>, IMinMaxValue<UInt128>
{
    public UInt128(UInt64 upper, UInt64 lower)
    {
        __hi = upper;
        __lo = lower;
    }

    public UInt64 Upper => __hi;

    public UInt64 Lower => __lo;

    public static UInt128 Zero => new UInt128((UInt64)0, (UInt64)0);

    public static UInt128 One => new UInt128((UInt64)0, (UInt64)1);

    public static UInt128 MinValue => Zero;

    public static UInt128 MaxValue => new UInt128((UInt64)18446744073709551615, (UInt64)18446744073709551615);

    public Boolean IsZero => __hi == 0 && __lo == 0;

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static UInt128 operator +(UInt128 left, UInt128 right)
    {
        UInt64 lo = left.__lo + right.__lo;
        UInt64 carry = lo < left.__lo? (UInt64)1 : (UInt64)0;

        return new UInt128(left.__hi + right.__hi + carry, lo);
    }

    public static UInt128 operator -(UInt128 left, UInt128 right)
    {
        UInt64 lo = left.__lo - right.__lo;
        UInt64 borrow = left.__lo < right.__lo? (UInt64)1 : (UInt64)0;

        return new UInt128(left.__hi - right.__hi - borrow, lo);
    }

    public static UInt128 operator -(UInt128 value) => Zero - value;

    public static UInt128 operator +(UInt128 value) => value;

    public static UInt128 operator ++(UInt128 value) => value + One;

    public static UInt128 operator --(UInt128 value) => value - One;

    public static UInt128 operator *(UInt128 left, UInt128 right)
    {
        UInt64 hi;
        UInt64 lo = __Mul64(left.__lo, right.__lo, out hi);

        // The products of the upper parts only reach the upper 64 bits.
        hi = hi + left.__hi * right.__lo + left.__lo * right.__hi;
        return new UInt128(hi, lo);
    }

    public static UInt128 operator /(UInt128 left, UInt128 right)
    {
        UInt128 remainder;
        return DivRem(left, right, out remainder);
    }

    public static UInt128 operator %(UInt128 left, UInt128 right)
    {
        UInt128 remainder;
        DivRem(left, right, out remainder);
        return remainder;
    }

    public static UInt128 DivRem(UInt128 left, UInt128 right, out UInt128 remainder)
    {
        if (right.IsZero)
            throw new DivideByZeroException();

        // Both fit 64 bits: the division of the machine.
        if (left.__hi == 0 && right.__hi == 0)
        {
            remainder = new UInt128((UInt64)0, left.__lo % right.__lo);
            return new UInt128((UInt64)0, left.__lo / right.__lo);
        }

        if (left < right)
        {
            remainder = left;
            return Zero;
        }

        // The bits of the dividend, from the first that is 1, are shifted into the remainder.
        UInt128 quotient = Zero, rest = Zero;
        Int32 bits = 128 - left.LeadingZeroCount();

        for (Int32 k = bits - 1; k >= 0; k--)
        {
            rest = rest << 1;
            if (left.__GetBit(k))
                rest = new UInt128(rest.__hi, rest.__lo | 1);

            if (rest >= right)
            {
                rest = rest - right;
                quotient = quotient.__SetBit(k);
            }
        }

        remainder = rest;
        return quotient;
    }

    public static UInt128 operator <<(UInt128 value, Int32 shift)
    {
        Int32 n = shift & 127;
        if (n == 0)
            return value;

        if (n >= 64)
            return new UInt128(value.__lo << (n - 64), (UInt64)0);

        return new UInt128((value.__hi << n) | (value.__lo >> (64 - n)), value.__lo << n);
    }

    public static UInt128 operator >>(UInt128 value, Int32 shift)
    {
        Int32 n = shift & 127;
        if (n == 0)
            return value;

        if (n >= 64)
            return new UInt128((UInt64)0, value.__hi >> (n - 64));

        return new UInt128(value.__hi >> n, (value.__lo >> n) | (value.__hi << (64 - n)));
    }

    public static UInt128 operator &(UInt128 left, UInt128 right) => new UInt128(left.__hi & right.__hi, left.__lo & right.__lo);

    public static UInt128 operator |(UInt128 left, UInt128 right) => new UInt128(left.__hi | right.__hi, left.__lo | right.__lo);

    public static UInt128 operator ^(UInt128 left, UInt128 right) => new UInt128(left.__hi ^ right.__hi, left.__lo ^ right.__lo);

    public static UInt128 operator ~(UInt128 value) => new UInt128(~value.__hi, ~value.__lo);

    public static Boolean operator ==(UInt128 left, UInt128 right) => left.__hi == right.__hi && left.__lo == right.__lo;

    public static Boolean operator !=(UInt128 left, UInt128 right) => left.__hi != right.__hi || left.__lo != right.__lo;

    public static Boolean operator <(UInt128 left, UInt128 right) => left.__hi < right.__hi || (left.__hi == right.__hi && left.__lo < right.__lo);

    public static Boolean operator >(UInt128 left, UInt128 right) => right < left;

    public static Boolean operator <=(UInt128 left, UInt128 right) => !(right < left);

    public static Boolean operator >=(UInt128 left, UInt128 right) => !(left < right);

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static implicit operator UInt128(UInt8 value) => new UInt128((UInt64)0, (UInt64)value);

    public static implicit operator UInt128(UInt16 value) => new UInt128((UInt64)0, (UInt64)value);

    public static implicit operator UInt128(UInt32 value) => new UInt128((UInt64)0, (UInt64)value);

    public static implicit operator UInt128(UInt64 value) => new UInt128((UInt64)0, value);

    // A negative number is the number that has the same bits (it wraps).
    public static explicit operator UInt128(Int32 value) => new UInt128(value < 0? (UInt64)18446744073709551615 : (UInt64)0, (UInt64)(Int64)value);

    public static explicit operator UInt128(Int64 value) => new UInt128(value < 0? (UInt64)18446744073709551615 : (UInt64)0, (UInt64)value);

    public static explicit operator UInt128(Double value)
    {
        if (value != value || value < 0 || value >= 340282366920938463463374607431768211456.0)
            throw new OverflowException();

        Double whole = Math.Truncate(value);
        if (whole < 18446744073709551616.0)
            return new UInt128((UInt64)0, (UInt64)whole);

        Double high = Math.Floor(whole / 18446744073709551616.0);
        Double low = whole - high * 18446744073709551616.0;

        return new UInt128((UInt64)high, (UInt64)low);
    }

    public static explicit operator UInt64(UInt128 value) => value.__lo;

    public static explicit operator UInt32(UInt128 value) => (UInt32)(value.__lo & 4294967295);

    public static explicit operator Int64(UInt128 value) => (Int64)value.__lo;

    public static explicit operator Int32(UInt128 value) => (Int32)(Int64)(value.__lo & 4294967295);

    public static explicit operator Double(UInt128 value) => (Double)value.__hi * 18446744073709551616.0 + (Double)value.__lo;

    ////////// ////////// ////////// ////////// //////////
    // Bits

    public Int32 LeadingZeroCount() => __hi != 0? Numerics.BitOperations.LeadingZeroCount(__hi) : 64 + Numerics.BitOperations.LeadingZeroCount(__lo);

    public Int32 TrailingZeroCount() => __lo != 0? Numerics.BitOperations.TrailingZeroCount(__lo) : 64 + Numerics.BitOperations.TrailingZeroCount(__hi);

    public Int32 PopCount() => Numerics.BitOperations.PopCount(__hi) + Numerics.BitOperations.PopCount(__lo);

    public Boolean IsPowerOfTwo => PopCount() == 1;

    public static UInt128 RotateLeft(UInt128 value, Int32 offset)
    {
        Int32 n = offset & 127;
        return n == 0? value : (value << n) | (value >> (128 - n));
    }

    public static UInt128 RotateRight(UInt128 value, Int32 offset)
    {
        Int32 n = offset & 127;
        return n == 0? value : (value >> n) | (value << (128 - n));
    }

    private Boolean __GetBit(Int32 k) => k >= 64? ((__hi >> (k - 64)) & 1) != 0 : ((__lo >> k) & 1) != 0;

    private UInt128 __SetBit(Int32 k)
    {
        if (k >= 64)
            return new UInt128(__hi | ((UInt64)1 << (k - 64)), __lo);

        return new UInt128(__hi, __lo | ((UInt64)1 << k));
    }

    // The full product of two numbers of 64 bits: the low half, and the high half in hi.
    private static UInt64 __Mul64(UInt64 a, UInt64 b, out UInt64 hi)
    {
        UInt64 mask = (UInt64)4294967295;
        UInt64 a0 = a & mask, a1 = a >> 32, b0 = b & mask, b1 = b >> 32;

        UInt64 p00 = a0 * b0, p01 = a0 * b1, p10 = a1 * b0, p11 = a1 * b1;
        UInt64 middle = (p00 >> 32) + (p01 & mask) + (p10 & mask);

        hi = p11 + (p01 >> 32) + (p10 >> 32) + (middle >> 32);
        return (p00 & mask) | (middle << 32);
    }

    ////////// ////////// ////////// ////////// //////////
    // Comparison, text

    public Int32 CompareTo(UInt128 other) => this < other? -1 : (this > other? 1 : 0);

    public Boolean Equals(UInt128 other) => this == other;

    public Boolean Equals(Object? obj) => obj is UInt128 && this == (UInt128)obj;

    public Int32 GetHashCode() => (Int32)(__hi ^ (__hi >> 32) ^ __lo ^ (__lo >> 32));

    public String ToString() => __ToDecimal();

    // "D" (decimal), "X" or "x" (hexadecimal).
    public String ToString(String? format)
    {
        String f = format == null || format.Length == 0? "D" : format;

        if (f[0] == 'X' || f[0] == 'x')
        {
            String digits = f[0] == 'x'? "0123456789abcdef" : "0123456789ABCDEF";
            String text = "";

            for (Int32 k = 31; k >= 0; k--)
            {
                UInt64 part = k >= 16? __hi : __lo;
                Int32 d = (Int32)((part >> (4 * (k % 16))) & 15);

                if (d != 0 || text.Length > 0 || k == 0)
                    text += digits[d].ToString();
            }

            return text;
        }

        return __ToDecimal();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static UInt128 Parse(String text)
    {
        UInt128 result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    // The decimal digits (spaces around, and a "+" are allowed); false for the other text and when the number does not fit.
    public static Boolean TryParse(String? text, out UInt128 result)
    {
        result = Zero;
        if (text == null)
            return false;

        String s = text.Trim();
        Int32 start = s.Length > 0 && s[0] == '+'? 1 : 0;

        if (start >= s.Length)
            return false;

        UInt128 value = Zero, ten = new UInt128((UInt64)0, (UInt64)10);

        for (Int32 k = start; k < s.Length; k++)
        {
            Char c = s[k];
            if (c < '0' || c > '9')
                return false;

            UInt128 next = value * ten + new UInt128((UInt64)0, (UInt64)((Int32)c - (Int32)'0'));
            if (next / ten != value && !value.IsZero)
                return false;

            // The product has not wrapped: the digit is added to a number that is not smaller.
            if (next < value)
                return false;

            value = next;
        }

        result = value;
        return true;
    }

    private String __ToDecimal()
    {
        if (IsZero)
            return "0";

        // The chunks of 19 digits: the division by 10^19.
        UInt128 chunk = new UInt128((UInt64)0, (UInt64)10000000000000000000);
        UInt128 rest = this;
        Collections.List<UInt64> parts = new Collections.List<UInt64>();

        while (!rest.IsZero)
        {
            UInt128 remainder;
            rest = DivRem(rest, chunk, out remainder);
            parts.Add(remainder.__lo);
        }

        Text.StringBuilder sb = new Text.StringBuilder();
        sb.Append(parts[parts.Count - 1].ToString());

        for (Int32 k = parts.Count - 2; k >= 0; k--)
            sb.Append(parts[k].ToString().PadLeft(19, '0'));

        return sb.ToString();
    }

    private UInt64 __hi;
    private UInt64 __lo;
}

////////// ////////// ////////// ////////// //////////

// A signed integer of 128 bits (the two's complement).
public struct Int128 : IComparable<Int128>, IEquatable<Int128>, IEquality, IStringable, IFormattable,
        Numerics.IComparisonOperators<Int128, Int128, Boolean>,
        Numerics.IAdditionOperators<Int128, Int128, Int128>, Numerics.ISubtractionOperators<Int128, Int128, Int128>,
        Numerics.IMultiplyOperators<Int128, Int128, Int128>, Numerics.IDivisionOperators<Int128, Int128, Int128>,
        Numerics.IModulusOperators<Int128, Int128, Int128>, Numerics.IBitwiseOperators<Int128, Int128, Int128>,
        Numerics.IUnaryNegationOperators<Int128, Int128>, IMinMaxValue<Int128>
{
    public Int128(UInt64 upper, UInt64 lower)
    {
        __bits = new UInt128(upper, lower);
    }

    private Int128(UInt128 bits)
    {
        __bits = bits;
    }

    public UInt64 Upper => __bits.Upper;

    public UInt64 Lower => __bits.Lower;

    public static Int128 Zero => new Int128(UInt128.Zero);

    public static Int128 One => new Int128(UInt128.One);

    public static Int128 NegativeOne => new Int128(UInt128.MaxValue);

    public static Int128 MinValue => new Int128(new UInt128((UInt64)9223372036854775808, (UInt64)0));

    public static Int128 MaxValue => new Int128(new UInt128((UInt64)9223372036854775807, (UInt64)18446744073709551615));

    public Boolean IsNegative => (__bits.Upper & 9223372036854775808) != 0;

    public Boolean IsZero => __bits.IsZero;

    public Int32 Sign => IsNegative? -1 : (IsZero? 0 : 1);

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static Int128 operator +(Int128 left, Int128 right) => new Int128(left.__bits + right.__bits);

    public static Int128 operator -(Int128 left, Int128 right) => new Int128(left.__bits - right.__bits);

    public static Int128 operator -(Int128 value) => new Int128(-value.__bits);

    public static Int128 operator +(Int128 value) => value;

    public static Int128 operator ++(Int128 value) => value + One;

    public static Int128 operator --(Int128 value) => value - One;

    public static Int128 operator *(Int128 left, Int128 right) => new Int128(left.__bits * right.__bits);

    // The quotient is cut towards 0, the remainder has the sign of the left value.
    public static Int128 operator /(Int128 left, Int128 right)
    {
        Int128 remainder;
        return DivRem(left, right, out remainder);
    }

    public static Int128 operator %(Int128 left, Int128 right)
    {
        Int128 remainder;
        DivRem(left, right, out remainder);
        return remainder;
    }

    public static Int128 DivRem(Int128 left, Int128 right, out Int128 remainder)
    {
        UInt128 a = left.IsNegative? -left.__bits : left.__bits;
        UInt128 b = right.IsNegative? -right.__bits : right.__bits;

        UInt128 r;
        UInt128 q = UInt128.DivRem(a, b, out r);

        remainder = new Int128(left.IsNegative? -r : r);
        return new Int128(left.IsNegative != right.IsNegative? -q : q);
    }

    public static Int128 operator <<(Int128 value, Int32 shift) => new Int128(value.__bits << shift);

    // The shift to the right keeps the sign.
    public static Int128 operator >>(Int128 value, Int32 shift)
    {
        Int32 n = shift & 127;
        if (n == 0 || !value.IsNegative)
            return new Int128(value.__bits >> n);

        return new Int128((value.__bits >> n) | (UInt128.MaxValue << (128 - n)));
    }

    public static Int128 operator &(Int128 left, Int128 right) => new Int128(left.__bits & right.__bits);

    public static Int128 operator |(Int128 left, Int128 right) => new Int128(left.__bits | right.__bits);

    public static Int128 operator ^(Int128 left, Int128 right) => new Int128(left.__bits ^ right.__bits);

    public static Int128 operator ~(Int128 value) => new Int128(~value.__bits);

    public static Boolean operator ==(Int128 left, Int128 right) => left.__bits == right.__bits;

    public static Boolean operator !=(Int128 left, Int128 right) => left.__bits != right.__bits;

    public static Boolean operator <(Int128 left, Int128 right)
    {
        if (left.IsNegative != right.IsNegative)
            return left.IsNegative;

        return left.__bits < right.__bits;
    }

    public static Boolean operator >(Int128 left, Int128 right) => right < left;

    public static Boolean operator <=(Int128 left, Int128 right) => !(right < left);

    public static Boolean operator >=(Int128 left, Int128 right) => !(left < right);

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static implicit operator Int128(Int8 value) => (Int128)(Int64)value;

    public static implicit operator Int128(Int16 value) => (Int128)(Int64)value;

    public static implicit operator Int128(Int32 value) => (Int128)(Int64)value;

    public static implicit operator Int128(Int64 value) => new Int128(new UInt128(value < 0? (UInt64)18446744073709551615 : (UInt64)0, (UInt64)value));

    public static implicit operator Int128(UInt8 value) => new Int128(new UInt128((UInt64)0, (UInt64)value));

    public static implicit operator Int128(UInt16 value) => new Int128(new UInt128((UInt64)0, (UInt64)value));

    public static implicit operator Int128(UInt32 value) => new Int128(new UInt128((UInt64)0, (UInt64)value));

    public static implicit operator Int128(UInt64 value) => new Int128(new UInt128((UInt64)0, value));

    public static explicit operator Int128(Double value)
    {
        if (value != value || value >= 170141183460469231731687303715884105728.0 || value < -170141183460469231731687303715884105728.0)
            throw new OverflowException();

        if (value < 0)
            return new Int128(-(UInt128)(-value));

        return new Int128((UInt128)value);
    }

    public static explicit operator Int64(Int128 value) => (Int64)value.__bits.Lower;

    public static explicit operator Int32(Int128 value) => (Int32)(Int64)(value.__bits.Lower & 4294967295);

    public static explicit operator UInt64(Int128 value) => value.__bits.Lower;

    public static explicit operator UInt128(Int128 value) => value.__bits;

    public static explicit operator Int128(UInt128 value) => new Int128(value);

    public static explicit operator Double(Int128 value)
    {
        if (value.IsNegative)
            return -(Double)(-value.__bits);

        return (Double)value.__bits;
    }

    ////////// ////////// ////////// ////////// //////////
    // Functions, comparison, text

    public static Int128 Abs(Int128 value)
    {
        if (value == MinValue)
            throw new OverflowException();

        return value.IsNegative? -value : value;
    }

    public Int32 CompareTo(Int128 other) => this < other? -1 : (this > other? 1 : 0);

    public Boolean Equals(Int128 other) => this == other;

    public Boolean Equals(Object? obj) => obj is Int128 && this == (Int128)obj;

    public Int32 GetHashCode() => __bits.GetHashCode();

    public String ToString() => IsNegative? "-" + (-__bits).ToString() : __bits.ToString();

    public String ToString(String? format)
    {
        if (format != null && format.Length > 0 && (format[0] == 'X' || format[0] == 'x'))
            return __bits.ToString(format);

        return ToString();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static Int128 Parse(String text)
    {
        Int128 result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out Int128 result)
    {
        result = Zero;
        if (text == null)
            return false;

        String s = text.Trim();
        Boolean negative = s.Length > 0 && s[0] == '-';
        if (negative)
            s = s.Substring(1);

        UInt128 magnitude;
        if (!UInt128.TryParse(s, out magnitude))
            return false;

        // The magnitude of the lowest number is one more than the highest one.
        if (negative)
        {
            if (magnitude > new UInt128((UInt64)9223372036854775808, (UInt64)0))
                return false;

            result = new Int128(-magnitude);
            return true;
        }

        if (magnitude >= new UInt128((UInt64)9223372036854775808, (UInt64)0))
            return false;

        result = new Int128(magnitude);
        return true;
    }

    private UInt128 __bits;
}
