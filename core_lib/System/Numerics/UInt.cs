/*
 *  System.dll
 *
 *  UInt<Size>: an unsigned integer of Size bits, for any Size from 1 to 65536 (UInt<24>, UInt<100>, UInt<512>). It is made of the limbs of 64 bits
 *  (the lowest first) that an inline array has; the bits of the last limb that are over the width are always 0. The arithmetic wraps (it is the
 *  one of the other integers, the checked one is not here: AddWithOverflow and the others tell it). The algorithms are in BitIntHelper: one copy of them
 *  serves all the widths. The conversions of the numbers of other types are explicit, because they lose bits for some widths.
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public struct UInt<Int32 Size> : IComparable<TSelf>, IEquatable<TSelf>, IEquality, IStringable, IFormattable,
        IComparisonOperators<TSelf, TSelf, Boolean>,
        IAdditionOperators<TSelf, TSelf, TSelf>, ISubtractionOperators<TSelf, TSelf, TSelf>,
        IMultiplyOperators<TSelf, TSelf, TSelf>, IDivisionOperators<TSelf, TSelf, TSelf>,
        IModulusOperators<TSelf, TSelf, TSelf>, IBitwiseOperators<TSelf, TSelf, TSelf>,
        IUnaryNegationOperators<TSelf, TSelf>, IMinMaxValue<TSelf>
    where Size >= 1 and Size <= 65536
{
    typedef TSelf = UInt<Size>;

    // The number of bits.
    public static Int32 Bits => Size;

    public static TSelf Zero => new TSelf();

    public static TSelf One
    {
        get
        {
            TSelf result = new TSelf();
            result.__limbs[0] = (UInt64)1;
            BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
            return result;
        }
    }

    public static TSelf MinValue => Zero;

    public static TSelf MaxValue
    {
        get
        {
            TSelf result = new TSelf();
            Span<UInt64> limbs = result.__limbs.AsSpan();

            for (Int32 k = 0; k < limbs.Length; k++)
                limbs[k] = UInt64.MaxValue;

            BitIntHelper.Mask(limbs, Size);
            return result;
        }
    }

    public Boolean IsZero => BitIntHelper.IsZero(__limbs.AsSpan());

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static TSelf operator +(TSelf left, TSelf right)
    {
        TSelf result = new TSelf();

        BitIntHelper.Add(result.__limbs.AsSpan(), left.__limbs.AsSpan(), right.__limbs.AsSpan());
        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    public static TSelf operator -(TSelf left, TSelf right)
    {
        TSelf result = new TSelf();

        BitIntHelper.Sub(result.__limbs.AsSpan(), left.__limbs.AsSpan(), right.__limbs.AsSpan());
        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    // The number that makes zero with the value (it wraps).
    public static TSelf operator -(TSelf value)
    {
        TSelf result = new TSelf();

        BitIntHelper.Negate(result.__limbs.AsSpan(), value.__limbs.AsSpan());
        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    public static TSelf operator +(TSelf value) => value;

    public static TSelf operator ++(TSelf value) => value + One;

    public static TSelf operator --(TSelf value) => value - One;

    public static TSelf operator *(TSelf left, TSelf right)
    {
        TSelf result = new TSelf();

        if ((Size + 63) / 64 == 1)
        {
            result.__limbs[0] = left.__limbs[0] * right.__limbs[0];
        }
        else
        {
            BitIntHelper.Mul(result.__limbs.AsSpan(), left.__limbs.AsSpan(), right.__limbs.AsSpan());
        }

        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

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
        TSelf quotient = new TSelf();
        remainder = new TSelf();

        if ((Size + 63) / 64 == 1)
        {
            UInt64 divisor = right.__limbs[0];
            if (divisor == 0)
                throw new DivideByZeroException();

            quotient.__limbs[0] = left.__limbs[0] / divisor;
            remainder.__limbs[0] = left.__limbs[0] % divisor;
            return quotient;
        }

        BitIntHelper.DivRem(quotient.__limbs.AsSpan(), remainder.__limbs.AsSpan(), left.__limbs.AsSpan(), right.__limbs.AsSpan());
        return quotient;
    }

    // A shift that is as large as the width gives 0; a negative shift is a shift to the other side.
    public static TSelf operator <<(TSelf value, Int32 shift)
    {
        if (shift < 0)
            return shift == Int32.MinValue? new TSelf() : value >> -shift;

        TSelf result = new TSelf();
        if (shift >= Size)
            return result;

        BitIntHelper.ShiftLeft(result.__limbs.AsSpan(), value.__limbs.AsSpan(), shift);
        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    public static TSelf operator >>(TSelf value, Int32 shift)
    {
        if (shift < 0)
            return shift == Int32.MinValue? new TSelf() : value << -shift;

        TSelf result = new TSelf();
        if (shift >= Size)
            return result;

        BitIntHelper.ShiftRight(result.__limbs.AsSpan(), value.__limbs.AsSpan(), shift, 0);
        return result;
    }

    public static TSelf operator &(TSelf left, TSelf right)
    {
        TSelf result = new TSelf();
        Span<UInt64> r = result.__limbs.AsSpan();

        for (Int32 k = 0; k < r.Length; k++)
            r[k] = left.__limbs[k] & right.__limbs[k];

        return result;
    }

    public static TSelf operator |(TSelf left, TSelf right)
    {
        TSelf result = new TSelf();
        Span<UInt64> r = result.__limbs.AsSpan();

        for (Int32 k = 0; k < r.Length; k++)
            r[k] = left.__limbs[k] | right.__limbs[k];

        return result;
    }

    public static TSelf operator ^(TSelf left, TSelf right)
    {
        TSelf result = new TSelf();
        Span<UInt64> r = result.__limbs.AsSpan();

        for (Int32 k = 0; k < r.Length; k++)
            r[k] = left.__limbs[k] ^ right.__limbs[k];

        return result;
    }

    public static TSelf operator ~(TSelf value)
    {
        TSelf result = new TSelf();
        Span<UInt64> r = result.__limbs.AsSpan();

        for (Int32 k = 0; k < r.Length; k++)
            r[k] = ~value.__limbs[k];

        BitIntHelper.Mask(r, Size);
        return result;
    }

    public static Boolean operator ==(TSelf left, TSelf right) => BitIntHelper.Compare(left.__limbs.AsSpan(), right.__limbs.AsSpan()) == 0;

    public static Boolean operator !=(TSelf left, TSelf right) => BitIntHelper.Compare(left.__limbs.AsSpan(), right.__limbs.AsSpan()) != 0;

    public static Boolean operator <(TSelf left, TSelf right) => BitIntHelper.Compare(left.__limbs.AsSpan(), right.__limbs.AsSpan()) < 0;

    public static Boolean operator >(TSelf left, TSelf right) => BitIntHelper.Compare(left.__limbs.AsSpan(), right.__limbs.AsSpan()) > 0;

    public static Boolean operator <=(TSelf left, TSelf right) => BitIntHelper.Compare(left.__limbs.AsSpan(), right.__limbs.AsSpan()) <= 0;

    public static Boolean operator >=(TSelf left, TSelf right) => BitIntHelper.Compare(left.__limbs.AsSpan(), right.__limbs.AsSpan()) >= 0;

    ////////// ////////// ////////// ////////// //////////
    // Overflow

    // The sum, and whether it does not fit the width.
    public static TSelf AddWithOverflow(TSelf left, TSelf right, out Boolean overflow)
    {
        TSelf result = new TSelf();

        UInt64 carry = BitIntHelper.Add(result.__limbs.AsSpan(), left.__limbs.AsSpan(), right.__limbs.AsSpan());
        overflow = carry != 0 || __OverWidth(result);

        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    public static TSelf SubtractWithOverflow(TSelf left, TSelf right, out Boolean overflow)
    {
        overflow = left < right;
        return left - right;
    }

    public static TSelf MultiplyWithOverflow(TSelf left, TSelf right, out Boolean overflow)
    {
        UInt64[] wide = new UInt64[(Size + 63) / 64 * 2];
        BitIntHelper.Mul(new Span<UInt64>(wide), left.__limbs.AsSpan(), right.__limbs.AsSpan());

        TSelf result = new TSelf();
        Int32 count = (Size + 63) / 64;
        overflow = false;

        for (Int32 k = 0; k < count; k++)
        {
            result.__limbs[k] = wide[k];

            if (wide[count + k] != 0)
                overflow = true;
        }

        if (__OverWidth(result))
            overflow = true;

        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    // Whether there is a bit that is over the width.
    private static Boolean __OverWidth(TSelf value)
    {
        Int32 count = (Size + 63) / 64;
        Int32 keep = Size - (count - 1) * 64;

        return keep < 64 && (value.__limbs[count - 1] >> keep) != 0;
    }

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    // The number of another type: it must fit the width (OverflowException), as an implicit conversion loses nothing (UInt<8> x = 200;).
    // Truncate gives the number that has the lowest bits instead (it wraps).
    public static implicit operator TSelf(UInt64 value)
    {
        if (!BitIntHelper.FitsUnsigned(value, Size))
            throw new OverflowException();

        return Truncate(value);
    }

    public static implicit operator TSelf(UInt32 value) => (TSelf)(UInt64)value;

    public static implicit operator TSelf(UInt16 value) => (TSelf)(UInt64)value;

    public static implicit operator TSelf(UInt8 value) => (TSelf)(UInt64)value;

    public static implicit operator TSelf(Int64 value)
    {
        if (value < 0 || !BitIntHelper.FitsUnsigned((UInt64)value, Size))
            throw new OverflowException();

        return Truncate(value);
    }

    public static implicit operator TSelf(Int32 value) => (TSelf)(Int64)value;

    public static implicit operator TSelf(Int16 value) => (TSelf)(Int64)value;

    public static implicit operator TSelf(Int8 value) => (TSelf)(Int64)value;

    public static implicit operator TSelf(UInt128 value)
    {
        Boolean fits = value.Upper == 0? BitIntHelper.FitsUnsigned(value.Lower, Size) : Size > 64 && BitIntHelper.FitsUnsigned(value.Upper, Size - 64);
        if (!fits)
            throw new OverflowException();

        TSelf result = new TSelf();
        result.__limbs[0] = value.Lower;

        if ((Size + 63) / 64 > 1)
            result.__limbs[1] = value.Upper;

        return result;
    }

    // The number that has the lowest bits of the value: the upper bits are lost.
    public static TSelf Truncate(UInt64 value)
    {
        TSelf result = new TSelf();
        result.__limbs[0] = value;

        BitIntHelper.Mask(result.__limbs.AsSpan(), Size);
        return result;
    }

    // The number that has the bits of the two's complement of the value (a negative number is the number that has the same bits: it wraps).
    public static TSelf Truncate(Int64 value)
    {
        TSelf result = new TSelf();
        Span<UInt64> limbs = result.__limbs.AsSpan();

        limbs[0] = (UInt64)value;
        for (Int32 k = 1; k < limbs.Length; k++)
            limbs[k] = value < 0? UInt64.MaxValue : (UInt64)0;

        BitIntHelper.Mask(limbs, Size);
        return result;
    }

    public static explicit operator TSelf(Double value)
    {
        if (value != value || value < 0)
            throw new OverflowException();

        Double whole = Math.Truncate(value);
        TSelf result = new TSelf();
        Span<UInt64> limbs = result.__limbs.AsSpan();

        // The limbs from the top: whole = sum of limb * 2^(64 * k).
        Double scale = 18446744073709551616.0;
        for (Int32 k = 0; k < limbs.Length; k++)
        {
            Double part = whole - Math.Floor(whole / scale) * scale;
            limbs[k] = (UInt64)part;
            whole = Math.Floor(whole / scale);
        }

        if (whole != 0)
            throw new OverflowException();

        if (__OverWidth(result))
            throw new OverflowException();

        return result;
    }

    // The lowest bits (the number loses its upper bits).
    public static explicit operator UInt64(TSelf value) => value.__limbs[0];

    public static explicit operator UInt32(TSelf value) => (UInt32)(value.__limbs[0] & 4294967295);

    public static explicit operator UInt16(TSelf value) => (UInt16)(value.__limbs[0] & 65535);

    public static explicit operator UInt8(TSelf value) => (UInt8)(value.__limbs[0] & 255);

    public static explicit operator Int64(TSelf value) => (Int64)value.__limbs[0];

    public static explicit operator Int32(TSelf value) => (Int32)(Int64)(value.__limbs[0] & 4294967295);

    public static explicit operator UInt128(TSelf value) => new UInt128((Size + 63) / 64 > 1? value.__limbs[1] : (UInt64)0, value.__limbs[0]);

    public static explicit operator Double(TSelf value)
    {
        Double result = 0;
        Double scale = 18446744073709551616.0;

        for (Int32 k = (Size + 63) / 64 - 1; k >= 0; k--)
            result = result * scale + (Double)value.__limbs[k];

        return result;
    }

    // The number of another width: the upper bits are lost, or they are 0.
    public UInt<M> Resize<Int32 M>() where M >= 1 and M <= 65536
    {
        UInt<M> result = new UInt<M>();
        Span<UInt64> target = result.__limbs.AsSpan();
        Int32 count = Math.Min(target.Length, (Size + 63) / 64);

        for (Int32 k = 0; k < count; k++)
            target[k] = __limbs[k];

        BitIntHelper.Mask(target, M);
        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // Bits

    public Int32 LeadingZeroCount() => BitIntHelper.LeadingZeroCount(__limbs.AsSpan(), Size);

    public Int32 TrailingZeroCount() => BitIntHelper.TrailingZeroCount(__limbs.AsSpan(), Size);

    public Int32 PopCount() => BitIntHelper.PopCount(__limbs.AsSpan());

    public Boolean IsPowerOfTwo => PopCount() == 1;

    // The length of the number in bits (0 for the number 0).
    public Int32 GetBitLength() => Size - LeadingZeroCount();

    public Boolean GetBit(Int32 index)
    {
        if (index < 0 || index >= Size)
            throw new OutOfRangeException();

        return BitIntHelper.GetBit(__limbs.AsSpan(), index);
    }

    public TSelf WithBit(Int32 index, Boolean value)
    {
        if (index < 0 || index >= Size)
            throw new OutOfRangeException();

        TSelf result = this;
        BitIntHelper.SetBit(result.__limbs.AsSpan(), index, value);
        return result;
    }

    // The bits turn round the width.
    public static TSelf RotateLeft(TSelf value, Int32 offset)
    {
        Int32 n = ((offset % Size) + Size) % Size;
        return n == 0? value : (value << n) | (value >> (Size - n));
    }

    public static TSelf RotateRight(TSelf value, Int32 offset)
    {
        Int32 n = ((offset % Size) + Size) % Size;
        return n == 0? value : (value >> n) | (value << (Size - n));
    }

    ////////// ////////// ////////// ////////// //////////
    // Comparison, text

    public Int32 CompareTo(TSelf other) => BitIntHelper.Compare(__limbs.AsSpan(), other.__limbs.AsSpan());

    public Boolean Equals(TSelf other) => this == other;

    public Boolean Equals(Object? obj) => obj is TSelf && this == (TSelf)obj;

    public Int32 GetHashCode()
    {
        Int32 hash = Size;
        Span<UInt64> limbs = __limbs.AsSpan();

        for (Int32 k = 0; k < limbs.Length; k++)
            hash = hash * 31 + (Int32)((limbs[k] ^ (limbs[k] >> 32)) & 2147483647);

        return hash;
    }

    public String ToString()
    {
        TSelf copy = this;
        return BitIntHelper.ToDecimal(copy.__limbs.AsSpan());
    }

    // "D" (decimal), "X" or "x" (hexadecimal), "B" (binary).
    public String ToString(String? format)
    {
        String f = format == null || format.Length == 0? "D" : format;

        if (f[0] == 'X' || f[0] == 'x')
            return BitIntHelper.ToHex(__limbs.AsSpan(), f[0] == 'X');

        if (f[0] == 'B' || f[0] == 'b')
            return BitIntHelper.ToBinary(__limbs.AsSpan());

        return ToString();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static TSelf Parse(String text)
    {
        TSelf result;
        if (!TryParse(text, 10, out result))
            throw new FormatException();

        return result;
    }

    public static TSelf Parse(String text, Int32 radix)
    {
        TSelf result;
        if (!TryParse(text, radix, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out TSelf result) => TryParse(text, 10, out result);

    // The digits of the radix (10 or 16; a hexadecimal number can start with 0x), spaces around and a "+" are allowed; false for the other text
    // and when the number does not fit the width.
    public static Boolean TryParse(String? text, Int32 radix, out TSelf result)
    {
        result = new TSelf();
        if (text == null || (radix != 10 && radix != 16))
            return false;

        String s = text.Trim();
        Int32 start = s.Length > 0 && s[0] == '+'? 1 : 0;

        if (radix == 16 && s.Length >= start + 2 && s[start] == '0' && (s[start + 1] == 'x' || s[start + 1] == 'X'))
            start += 2;

        TSelf value = new TSelf();
        if (!BitIntHelper.Parse(value.__limbs.AsSpan(), Size, s, start, radix))
            return false;

        result = value;
        return true;
    }

    // The limbs, for the types that are made of this one (Int<Size>).
    internal Span<UInt64> LimbSpan() => __limbs.AsSpan();

    private UInt64 __limbs[(Size + 63) / 64];
}

////////// ////////// ////////// ////////// //////////

// The operations that give a number of another width than the ones that they have (the width of the result is an expression of theirs: they are
// methods that have their own params, the conditions keep the result in the widths that exist).
public static class UIntExtensions
{
    // The full product: twice the width, it does not wrap.
    public static UInt<(S * 2)> WideMul<Int32 S>(this UInt<S> left, UInt<S> right) where S >= 1 and S <= 32768
    {
        return left.Resize<(S * 2)>() * right.Resize<(S * 2)>();
    }

    // The full sum: one bit more, it does not wrap.
    public static UInt<(S + 1)> WideAdd<Int32 S>(this UInt<S> left, UInt<S> right) where S >= 1 and S <= 65535
    {
        return left.Resize<(S + 1)>() + right.Resize<(S + 1)>();
    }

    // The number that has the bits of the first as its upper bits and the bits of the second as its lower ones.
    public static UInt<(A + B)> Concat<Int32 A, Int32 B>(this UInt<A> upper, UInt<B> lower) where A >= 1 and B >= 1 and A + B <= 65536
    {
        return (upper.Resize<(A + B)>() << B) | lower.Resize<(A + B)>();
    }
}
