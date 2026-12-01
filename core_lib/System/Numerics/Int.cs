/*
 *  System.dll
 *
 *  Int<Size>: a signed integer of Size bits (the two's complement), for any Size from 1 to 65536 (Int<24>, Int<100>, Int<512>). It is made of the
 *  bits of a UInt<Size>: the sum, the difference, the product and the bit operations are the ones of that type; the comparison, the division, the
 *  shift to the right, the text and the conversions use the sign. The arithmetic wraps (the highest value + 1 is the lowest), as the one of
 *  the other integers does; AddWithOverflow and the others tell it.
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public struct Int<Int32 Size> : IComparable<TSelf>, IEquatable<TSelf>, IEquality, IStringable, IFormattable,
        IComparisonOperators<TSelf, TSelf, Boolean>,
        IAdditionOperators<TSelf, TSelf, TSelf>, ISubtractionOperators<TSelf, TSelf, TSelf>,
        IMultiplyOperators<TSelf, TSelf, TSelf>, IDivisionOperators<TSelf, TSelf, TSelf>,
        IModulusOperators<TSelf, TSelf, TSelf>, IBitwiseOperators<TSelf, TSelf, TSelf>,
        IUnaryNegationOperators<TSelf, TSelf>, IMinMaxValue<TSelf>
    where Size >= 1 and Size <= 65536
{
    typedef TSelf = Int<Size>;
    typedef TBits = UInt<Size>;

    private Int(TBits bits)
    {
        __bits = bits;
    }

    // The number that has the bits (the bit of the width - 1 is the sign).
    public static TSelf FromBits(TBits bits) => new TSelf(bits);

    // The bits of the number: the two's complement.
    public TBits ToBits() => __bits;

    public static Int32 Bits => Size;

    public static TSelf Zero => new TSelf(TBits.Zero);

    public static TSelf One => new TSelf(TBits.One);

    public static TSelf NegativeOne => new TSelf(TBits.MaxValue);

    public static TSelf MinValue => new TSelf(TBits.One << (Size - 1));

    public static TSelf MaxValue => new TSelf(TBits.MaxValue >> 1);

    public Boolean IsNegative => BitIntHelper.GetBit(__bits.LimbSpan(), Size - 1);

    public Boolean IsZero => __bits.IsZero;

    public Int32 Sign => IsNegative? -1 : (IsZero? 0 : 1);

    // The absolute value as a number that has no sign (the one of the lowest value fits it).
    public TBits Magnitude => IsNegative? -__bits : __bits;

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static TSelf operator +(TSelf left, TSelf right) => new TSelf(left.__bits + right.__bits);

    public static TSelf operator -(TSelf left, TSelf right) => new TSelf(left.__bits - right.__bits);

    public static TSelf operator -(TSelf value) => new TSelf(-value.__bits);

    public static TSelf operator +(TSelf value) => value;

    public static TSelf operator ++(TSelf value) => value + One;

    public static TSelf operator --(TSelf value) => value - One;

    public static TSelf operator *(TSelf left, TSelf right) => new TSelf(left.__bits * right.__bits);

    // The quotient is cut towards 0, the remainder has the sign of the left value (the lowest value divided by -1 wraps).
    public static TSelf operator /(TSelf left, TSelf right)
    {
        TSelf remainder;
        return DivRem(left, right, out remainder);
    }

    public static TSelf operator %(TSelf left, TSelf right)
    {
        TSelf remainder;
        DivRem(left, right, out remainder);
        return remainder;
    }

    public static TSelf DivRem(TSelf left, TSelf right, out TSelf remainder)
    {
        TBits r;
        TBits q = TBits.DivRem(left.Magnitude, right.Magnitude, out r);

        remainder = new TSelf(left.IsNegative? -r : r);
        return new TSelf(left.IsNegative != right.IsNegative? -q : q);
    }

    public static TSelf operator <<(TSelf value, Int32 shift) => new TSelf(value.__bits << shift);

    // The shift to the right keeps the sign: the bits that come in are the sign. A shift that is as large as the width gives 0 or -1.
    public static TSelf operator >>(TSelf value, Int32 shift)
    {
        if (shift < 0)
            return shift == Int32.MinValue? Zero : value << -shift;

        if (!value.IsNegative)
            return new TSelf(value.__bits >> shift);

        if (shift >= Size)
            return NegativeOne;

        TBits extended = value.__bits;
        BitIntHelper.SignExtend(extended.LimbSpan(), Size);

        TBits result = new TBits();
        BitIntHelper.ShiftRight(result.LimbSpan(), extended.LimbSpan(), shift, UInt64.MaxValue);
        BitIntHelper.Mask(result.LimbSpan(), Size);

        return new TSelf(result);
    }

    public static TSelf operator &(TSelf left, TSelf right) => new TSelf(left.__bits & right.__bits);

    public static TSelf operator |(TSelf left, TSelf right) => new TSelf(left.__bits | right.__bits);

    public static TSelf operator ^(TSelf left, TSelf right) => new TSelf(left.__bits ^ right.__bits);

    public static TSelf operator ~(TSelf value) => new TSelf(~value.__bits);

    public static Boolean operator ==(TSelf left, TSelf right) => left.__bits == right.__bits;

    public static Boolean operator !=(TSelf left, TSelf right) => left.__bits != right.__bits;

    public static Boolean operator <(TSelf left, TSelf right) => __Compare(left, right) < 0;

    public static Boolean operator >(TSelf left, TSelf right) => __Compare(left, right) > 0;

    public static Boolean operator <=(TSelf left, TSelf right) => __Compare(left, right) <= 0;

    public static Boolean operator >=(TSelf left, TSelf right) => __Compare(left, right) >= 0;

    private static Int32 __Compare(TSelf left, TSelf right)
    {
        if (left.IsNegative != right.IsNegative)
            return left.IsNegative? -1 : 1;

        // The numbers that have the same sign are compared by their bits.
        return left.__bits.CompareTo(right.__bits);
    }

    ////////// ////////// ////////// ////////// //////////
    // Overflow

    public static TSelf AddWithOverflow(TSelf left, TSelf right, out Boolean overflow)
    {
        TSelf result = left + right;
        overflow = left.IsNegative == right.IsNegative && result.IsNegative != left.IsNegative;
        return result;
    }

    public static TSelf SubtractWithOverflow(TSelf left, TSelf right, out Boolean overflow)
    {
        TSelf result = left - right;
        overflow = left.IsNegative != right.IsNegative && result.IsNegative != left.IsNegative;
        return result;
    }

    public static TSelf MultiplyWithOverflow(TSelf left, TSelf right, out Boolean overflow)
    {
        TSelf result = left * right;
        overflow = false;

        if (!left.IsZero)
        {
            // The product wrapped when it cannot be divided back to the other number (the lowest value times -1 does not divide either).
            if (left == NegativeOne && right == MinValue)
                overflow = true;
            else if (right == NegativeOne && left == MinValue)
                overflow = true;
            else if (!(left == NegativeOne) && result / left != right)
                overflow = true;
        }

        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    // The number of another type: it must fit the width (OverflowException), as an implicit conversion loses nothing (Int<8> x = -100;).
    // Truncate gives the number that has the lowest bits instead (it wraps; a number that is negative is sign extended).
    public static implicit operator TSelf(Int64 value)
    {
        if (!BitIntHelper.FitsSigned(value, Size))
            throw new OverflowException();

        return Truncate(value);
    }

    public static implicit operator TSelf(Int32 value) => (TSelf)(Int64)value;

    public static implicit operator TSelf(Int16 value) => (TSelf)(Int64)value;

    public static implicit operator TSelf(Int8 value) => (TSelf)(Int64)value;

    public static implicit operator TSelf(UInt64 value)
    {
        if (!BitIntHelper.FitsUnsigned(value, Size - 1))
            throw new OverflowException();

        return Truncate(value);
    }

    public static implicit operator TSelf(UInt32 value) => (TSelf)(UInt64)value;

    public static implicit operator TSelf(UInt16 value) => (TSelf)(UInt64)value;

    public static implicit operator TSelf(UInt8 value) => (TSelf)(UInt64)value;

    public static TSelf Truncate(Int64 value) => new TSelf(TBits.Truncate(value));

    public static TSelf Truncate(UInt64 value) => new TSelf(TBits.Truncate(value));

    public static explicit operator TSelf(Double value)
    {
        if (value != value)
            throw new OverflowException();

        TBits magnitude = (TBits)(value < 0? -value : value);
        TSelf result = new TSelf(value < 0? -magnitude : magnitude);

        // The number must fit the width: its sign is the one of the value.
        if (value != 0 && result.IsNegative != (value < 0) && !(value < 0 && result == MinValue))
            throw new OverflowException();

        return result;
    }

    // The lowest bits, sign extended when the number is shorter than the type.
    public static explicit operator Int64(TSelf value)
    {
        TBits extended = value.__bits;
        BitIntHelper.SignExtend(extended.LimbSpan(), Size);

        return (Int64)extended.LimbSpan()[0];
    }

    public static explicit operator Int32(TSelf value) => (Int32)(Int64)(((Int64)value) & 4294967295);

    public static explicit operator Int16(TSelf value) => (Int16)(Int64)(((Int64)value) & 65535);

    public static explicit operator Int8(TSelf value) => (Int8)(Int64)(((Int64)value) & 255);

    public static explicit operator UInt64(TSelf value) => (UInt64)(Int64)value;

    public static explicit operator UInt32(TSelf value) => (UInt32)(((Int64)value) & 4294967295);

    public static explicit operator Double(TSelf value)
    {
        Double magnitude = (Double)value.Magnitude;
        return value.IsNegative? -magnitude : magnitude;
    }

    // The number of another width: sign extended when it is wider, the upper bits are lost when it is narrower.
    public Int<M> Resize<Int32 M>() where M >= 1 and M <= 65536
    {
        TBits extended = __bits;
        BitIntHelper.SignExtend(extended.LimbSpan(), Size);

        Boolean negative = IsNegative;
        UInt<M> result = new UInt<M>();
        Span<UInt64> target = result.LimbSpan();
        Span<UInt64> source = extended.LimbSpan();

        for (Int32 k = 0; k < target.Length; k++)
            target[k] = k < source.Length? source[k] : (negative? UInt64.MaxValue : (UInt64)0);

        BitIntHelper.Mask(target, M);
        return Int<M>.FromBits(result);
    }

    ////////// ////////// ////////// ////////// //////////
    // Bits

    public Int32 LeadingZeroCount() => __bits.LeadingZeroCount();

    public Int32 TrailingZeroCount() => __bits.TrailingZeroCount();

    public Int32 PopCount() => __bits.PopCount();

    public Boolean GetBit(Int32 index) => __bits.GetBit(index);

    public TSelf WithBit(Int32 index, Boolean value) => new TSelf(__bits.WithBit(index, value));

    public static TSelf RotateLeft(TSelf value, Int32 offset) => new TSelf(TBits.RotateLeft(value.__bits, offset));

    public static TSelf RotateRight(TSelf value, Int32 offset) => new TSelf(TBits.RotateRight(value.__bits, offset));

    ////////// ////////// ////////// ////////// //////////
    // Comparison, text

    public Int32 CompareTo(TSelf other) => __Compare(this, other);

    public Boolean Equals(TSelf other) => this == other;

    public Boolean Equals(Object? obj) => obj is TSelf && this == (TSelf)obj;

    public Int32 GetHashCode() => __bits.GetHashCode();

    public String ToString() => (IsNegative? "-" : "") + Magnitude.ToString();

    // "D" (decimal), "X" or "x" (hexadecimal), "B" (binary): the bits of the width, a number that is negative has them as its two's complement.
    public String ToString(String? format)
    {
        String f = format == null || format.Length == 0? "D" : format;

        if (f[0] == 'X' || f[0] == 'x' || f[0] == 'B' || f[0] == 'b')
            return __bits.ToString(f);

        return ToString();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static TSelf Parse(String text)
    {
        TSelf result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    // The decimal digits with a sign ("-" or "+"), spaces around are allowed; false for the other text and when the number does not fit the width.
    public static Boolean TryParse(String? text, out TSelf result)
    {
        result = Zero;
        if (text == null)
            return false;

        String s = text.Trim();
        Boolean negative = s.Length > 0 && s[0] == '-';

        TBits magnitude;
        if (!TBits.TryParse(s.Length > 0 && (s[0] == '-' || s[0] == '+')? s.Substring(1) : s, out magnitude))
            return false;

        // The number fits when its magnitude is up to the highest value, or the lowest one for a number that is negative.
        TSelf value = new TSelf(negative? -magnitude : magnitude);

        if (!magnitude.IsZero && value.IsNegative != negative)
        {
            if (!(negative && value == MinValue))
                return false;
        }

        result = value;
        return true;
    }

    private TBits __bits;
}

////////// ////////// ////////// ////////// //////////

// The operations that give a number of another width (see UIntExtensions).
public static class IntExtensions
{
    // The full product: twice the width, it does not wrap.
    public static Int<(S * 2)> WideMul<Int32 S>(this Int<S> left, Int<S> right) where S >= 1 and S <= 32768
    {
        return left.Resize<(S * 2)>() * right.Resize<(S * 2)>();
    }

    // The full sum: one bit more, it does not wrap.
    public static Int<(S + 1)> WideAdd<Int32 S>(this Int<S> left, Int<S> right) where S >= 1 and S <= 65535
    {
        return left.Resize<(S + 1)>() + right.Resize<(S + 1)>();
    }
}
