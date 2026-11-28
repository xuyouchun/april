/*
 *  System.dll
 *
 *  BigInteger: an integer of any size (System.Numerics.BigInteger): the sign, and the magnitude as 32 bit words, the least
 *  significant first, without a word of zeros at the end. Multiplication is the schoolbook one, and the one of Karatsuba for the big
 *  numbers; division is the one of Knuth (algorithm D). The bit operations and the shifts are those of the two's complement with an
 *  endless sign, as for the other integers.
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public struct BigInteger : IComparable<BigInteger>, IEquatable<BigInteger>, IEquality, IStringable, IFormattable,
        IComparisonOperators<BigInteger, BigInteger, Boolean>,
        IAdditionOperators<BigInteger, BigInteger, BigInteger>, ISubtractionOperators<BigInteger, BigInteger, BigInteger>,
        IMultiplyOperators<BigInteger, BigInteger, BigInteger>, IDivisionOperators<BigInteger, BigInteger, BigInteger>,
        IModulusOperators<BigInteger, BigInteger, BigInteger>, IUnaryNegationOperators<BigInteger, BigInteger>
{
    ////////// ////////// ////////// ////////// //////////
    // Making a number

    public BigInteger(Int32 value)
    {
        __sign = value < 0? -1 : (value > 0? 1 : 0);
        __mag = BigInteger.__FromMagnitude(value < 0? (UInt64)0 - (UInt64)(Int64)value : (UInt64)value);
    }

    public BigInteger(UInt32 value)
    {
        __sign = value == 0? 0 : 1;
        __mag = BigInteger.__FromMagnitude((UInt64)value);
    }

    public BigInteger(Int64 value)
    {
        __sign = value < 0? -1 : (value > 0? 1 : 0);
        __mag = BigInteger.__FromMagnitude(value < 0? (UInt64)0 - (UInt64)value : (UInt64)value);
    }

    public BigInteger(UInt64 value)
    {
        __sign = value == 0? 0 : 1;
        __mag = BigInteger.__FromMagnitude(value);
    }

    // The integer part of a Double (OverflowException for a NaN and an infinity).
    public BigInteger(Double value)
    {
        if (value != value || Double.IsInfinity(value))
            throw new OverflowException();

        Double whole = Math.Truncate(value);
        if (whole == 0)
        {
            __sign = 0;
            __mag = new UInt32[0];
            return;
        }

        Boolean negative = whole < 0;
        Double a = negative? -whole : whole;

        Int32 e = Double.ILogB(a);
        UInt32[] mag;

        if (e < 63)
        {
            mag = BigInteger.__FromMagnitude((UInt64)a);
        }
        else
        {
            // The 53 bits of the number as an integer, shifted left.
            UInt64 bits = (UInt64)Double.ScaleB(a, 52 - e);
            mag = BigInteger.__Shl(BigInteger.__FromMagnitude(bits), e - 52);
        }

        __sign = negative? -1 : 1;
        __mag = mag;
    }

    // The number of the bytes (the least significant first, the two's complement: the last byte has the sign).
    public BigInteger(UInt8[] value)
    {
        if (value == null)
            throw new ArgumentException();

        Int32 n = value.Length;
        if (n == 0)
        {
            __sign = 0;
            __mag = new UInt32[0];
            return;
        }

        Boolean negative = (value[n - 1] & 128) != 0;
        UInt32[] words = new UInt32[(n + 3) / 4];

        for (Int32 k = 0; k < words.Length * 4; k++)
        {
            UInt32 b = k < n? (UInt32)value[k] : (negative? (UInt32)255 : (UInt32)0);
            words[k / 4] = words[k / 4] | (b << (8 * (k % 4)));
        }

        BigInteger r = BigInteger.__FromTwos(words, negative);
        __sign = r.__sign;
        __mag = r.__mag;
    }

    private BigInteger(Int32 sign, UInt32[] mag)
    {
        __sign = sign;
        __mag = mag;
    }

    public static BigInteger Zero => new BigInteger(0, new UInt32[0]);

    public static BigInteger One => new BigInteger(1);

    public static BigInteger MinusOne => new BigInteger(-1);

    ////////// ////////// ////////// ////////// //////////
    // Properties

    // -1, 0 or 1.
    public Int32 Sign => __sign;

    public Boolean IsZero => __sign == 0;

    public Boolean IsOne => __sign == 1 && __Mag.Length == 1 && __Mag[0] == 1;

    public Boolean IsEven => __sign == 0 || (__Mag[0] & 1) == 0;

    public Boolean IsPowerOfTwo
    {
        get
        {
            if (__sign <= 0)
                return false;

            UInt32[] m = __Mag;
            for (Int32 k = 0; k < m.Length - 1; k++)
            {
                if (m[k] != 0)
                    return false;
            }

            UInt32 top = m[m.Length - 1];
            return (top & (top - 1)) == 0;
        }
    }

    // The number of the bits of the magnitude (0 for 0).
    public Int64 GetBitLength()
    {
        UInt32[] m = __Mag;
        if (m.Length == 0)
            return 0;

        return (Int64)(m.Length - 1) * 32 + (32 - BitOperations.LeadingZeroCount(m[m.Length - 1]));
    }

    ////////// ////////// ////////// ////////// //////////
    // Operators

    public static BigInteger operator +(BigInteger left, BigInteger right)
    {
        if (left.__sign == 0)
            return right;

        if (right.__sign == 0)
            return left;

        if (left.__sign == right.__sign)
            return new BigInteger(left.__sign, __AddMag(left.__Mag, right.__Mag));

        Int32 c = __CmpMag(left.__Mag, right.__Mag);
        if (c == 0)
            return Zero;

        if (c > 0)
            return new BigInteger(left.__sign, __SubMag(left.__Mag, right.__Mag));

        return new BigInteger(right.__sign, __SubMag(right.__Mag, left.__Mag));
    }

    public static BigInteger operator -(BigInteger left, BigInteger right) => left + (-right);

    public static BigInteger operator -(BigInteger value) => new BigInteger(-value.__sign, value.__Mag);

    public static BigInteger operator +(BigInteger value) => value;

    public static BigInteger operator ++(BigInteger value) => value + One;

    public static BigInteger operator --(BigInteger value) => value - One;

    public static BigInteger operator *(BigInteger left, BigInteger right)
    {
        if (left.__sign == 0 || right.__sign == 0)
            return Zero;

        return new BigInteger(left.__sign * right.__sign, __MulMag(left.__Mag, right.__Mag));
    }

    // The quotient is cut towards 0 (as the other integers do); a DivideByZeroException for 0.
    public static BigInteger operator /(BigInteger left, BigInteger right)
    {
        BigInteger remainder;
        return DivRem(left, right, out remainder);
    }

    // The sign of the remainder is the sign of the left value.
    public static BigInteger operator %(BigInteger left, BigInteger right)
    {
        BigInteger remainder;
        DivRem(left, right, out remainder);
        return remainder;
    }

    public static BigInteger DivRem(BigInteger left, BigInteger right, out BigInteger remainder)
    {
        if (right.__sign == 0)
            throw new DivideByZeroException();

        if (left.__sign == 0)
        {
            remainder = Zero;
            return Zero;
        }

        UInt32[] q, r;
        __DivRemMag(left.__Mag, right.__Mag, out q, out r);

        remainder = r.Length == 0? Zero : new BigInteger(left.__sign, r);
        return q.Length == 0? Zero : new BigInteger(left.__sign * right.__sign, q);
    }

    public static Tuple<BigInteger, BigInteger> DivRem(BigInteger left, BigInteger right)
    {
        BigInteger remainder;
        BigInteger quotient = DivRem(left, right, out remainder);
        return new Tuple<BigInteger, BigInteger>(quotient, remainder);
    }

    // Shifts: the number is multiplied (divided, rounded towards minus infinity) by a power of 2.
    public static BigInteger operator <<(BigInteger value, Int32 shift)
    {
        if (shift < 0)
            return value >> (-shift);

        if (value.__sign == 0 || shift == 0)
            return value;

        return new BigInteger(value.__sign, __Shl(value.__Mag, shift));
    }

    public static BigInteger operator >>(BigInteger value, Int32 shift)
    {
        if (shift < 0)
            return value << (-shift);

        if (value.__sign == 0 || shift == 0)
            return value;

        UInt32[] shifted = __Shr(value.__Mag, shift);

        if (value.__sign > 0)
            return shifted.Length == 0? Zero : new BigInteger(1, shifted);

        // A negative number is rounded towards minus infinity: one is added to the magnitude when a bit that is lost is set.
        Boolean lost = false;
        Int32 words = shift / 32;
        UInt32[] m = value.__Mag;

        for (Int32 k = 0; k < words && k < m.Length && !lost; k++)
            lost = m[k] != 0;

        if (!lost && words < m.Length && (shift % 32) != 0)
            lost = (m[words] & (((UInt32)1 << (shift % 32)) - 1)) != 0;

        if (lost)
            shifted = __AddMag(shifted, new UInt32[] { 1 });

        return shifted.Length == 0? new BigInteger(-1) : new BigInteger(-1, shifted);
    }

    public static BigInteger operator &(BigInteger left, BigInteger right) => __Bitwise(left, right, 0);

    public static BigInteger operator |(BigInteger left, BigInteger right) => __Bitwise(left, right, 1);

    public static BigInteger operator ^(BigInteger left, BigInteger right) => __Bitwise(left, right, 2);

    public static BigInteger operator ~(BigInteger value) => -value - One;

    public static Boolean operator ==(BigInteger left, BigInteger right) => left.CompareTo(right) == 0;

    public static Boolean operator !=(BigInteger left, BigInteger right) => left.CompareTo(right) != 0;

    public static Boolean operator <(BigInteger left, BigInteger right) => left.CompareTo(right) < 0;

    public static Boolean operator >(BigInteger left, BigInteger right) => left.CompareTo(right) > 0;

    public static Boolean operator <=(BigInteger left, BigInteger right) => left.CompareTo(right) <= 0;

    public static Boolean operator >=(BigInteger left, BigInteger right) => left.CompareTo(right) >= 0;

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static implicit operator BigInteger(Int32 value) => new BigInteger(value);

    public static implicit operator BigInteger(UInt32 value) => new BigInteger(value);

    public static implicit operator BigInteger(Int64 value) => new BigInteger(value);

    public static implicit operator BigInteger(UInt64 value) => new BigInteger(value);

    public static explicit operator BigInteger(Double value) => new BigInteger(value);

    public static explicit operator Int64(BigInteger value)
    {
        UInt64 m = value.__Magnitude64();

        if (value.__sign >= 0)
        {
            if (m > 9223372036854775807)
                throw new OverflowException();

            return (Int64)m;
        }

        if (m > 9223372036854775808)
            throw new OverflowException();

        return (Int64)((UInt64)0 - m);
    }

    public static explicit operator Int32(BigInteger value)
    {
        Int64 v = (Int64)value;
        if (v < -2147483648 || v > 2147483647)
            throw new OverflowException();

        return (Int32)v;
    }

    public static explicit operator UInt64(BigInteger value)
    {
        if (value.__sign < 0)
            throw new OverflowException();

        return value.__Magnitude64();
    }

    public static explicit operator UInt32(BigInteger value)
    {
        UInt64 v = (UInt64)value;
        if (v > 4294967295)
            throw new OverflowException();

        return (UInt32)v;
    }

    // The nearest Double (Infinity when the number is too large).
    public static explicit operator Double(BigInteger value)
    {
        if (value.__sign == 0)
            return 0.0;

        Int64 bits = value.GetBitLength();
        Double magnitude;

        if (bits <= 64)
        {
            magnitude = (Double)value.__Magnitude64();
        }
        else
        {
            // The 64 bits at the top, scaled.
            BigInteger top = new BigInteger(1, value.__Mag) >> (Int32)(bits - 64);
            magnitude = (bits > 1100)? Double.PositiveInfinity : Double.ScaleB((Double)top.__Magnitude64(), (Int32)(bits - 64));
        }

        return value.__sign < 0? -magnitude : magnitude;
    }

    ////////// ////////// ////////// ////////// //////////
    // Functions

    public static BigInteger Abs(BigInteger value) => value.__sign < 0? -value : value;

    public static BigInteger Negate(BigInteger value) => -value;

    public static BigInteger Add(BigInteger left, BigInteger right) => left + right;

    public static BigInteger Subtract(BigInteger left, BigInteger right) => left - right;

    public static BigInteger Multiply(BigInteger left, BigInteger right) => left * right;

    public static BigInteger Divide(BigInteger left, BigInteger right) => left / right;

    public static BigInteger Remainder(BigInteger left, BigInteger right) => left % right;

    public static BigInteger Max(BigInteger left, BigInteger right) => left >= right? left : right;

    public static BigInteger Min(BigInteger left, BigInteger right) => left <= right? left : right;

    // The greatest common divisor (not negative).
    public static BigInteger GreatestCommonDivisor(BigInteger left, BigInteger right)
    {
        BigInteger a = Abs(left), b = Abs(right);

        while (b.__sign != 0)
        {
            BigInteger t = a % b;
            a = b;
            b = t;
        }

        return a;
    }

    // value to the power of exponent (an ArgumentException for a negative exponent).
    public static BigInteger Pow(BigInteger value, Int32 exponent)
    {
        if (exponent < 0)
            throw new ArgumentException();

        BigInteger result = One, factor = value;
        Int32 e = exponent;

        while (e > 0)
        {
            if ((e & 1) != 0)
                result = result * factor;

            e = e >> 1;
            if (e > 0)
                factor = factor * factor;
        }

        return result;
    }

    // (value ^ exponent) mod modulus: the sign of the result is that of value.
    public static BigInteger ModPow(BigInteger value, BigInteger exponent, BigInteger modulus)
    {
        if (modulus.__sign == 0)
            throw new DivideByZeroException();

        if (exponent.__sign < 0)
            throw new ArgumentException();

        BigInteger result = One % modulus, factor = value % modulus;
        BigInteger e = exponent;

        while (e.__sign != 0)
        {
            if (!e.IsEven)
                result = (result * factor) % modulus;

            e = e >> 1;
            if (e.__sign != 0)
                factor = (factor * factor) % modulus;
        }

        return result;
    }

    // The natural logarithm (NaN for a negative number, -Infinity for 0).
    public static Double Log(BigInteger value)
    {
        if (value.__sign < 0)
            return Double.NaN;

        if (value.__sign == 0)
            return Double.NegativeInfinity;

        Int64 bits = value.GetBitLength();
        if (bits <= 1000)
            return Math.Log((Double)value);

        // The top 64 bits, and the power of 2 that they were shifted by.
        Int32 shift = (Int32)(bits - 64);
        Double top = (Double)(value >> shift);

        return Math.Log(top) + (Double)shift * Math.Log(2.0);
    }

    public static Double Log(BigInteger value, Double baseValue) => Log(value) / Math.Log(baseValue);

    public static Double Log10(BigInteger value) => Log(value) / Math.Log(10.0);

    public static Double Log2(BigInteger value) => Log(value) / Math.Log(2.0);

    ////////// ////////// ////////// ////////// //////////
    // Comparison, text

    public Int32 CompareTo(BigInteger other)
    {
        if (__sign != other.__sign)
            return __sign < other.__sign? -1 : 1;

        Int32 c = __CmpMag(__Mag, other.__Mag);
        return __sign < 0? -c : c;
    }

    public Boolean Equals(BigInteger other) => CompareTo(other) == 0;

    public Boolean Equals(Object? obj) => obj is BigInteger && CompareTo((BigInteger)obj) == 0;

    public Int32 GetHashCode()
    {
        Int32 hash = __sign;
        UInt32[] m = __Mag;

        for (Int32 k = 0; k < m.Length; k++)
            hash = hash * 31 + (Int32)m[k];

        return hash;
    }

    public String ToString() => ToString("D");

    // "D" (decimal, the default), "X" or "x" (hexadecimal, the digits of the magnitude: a negative number has a "-").
    public String ToString(String? format)
    {
        String f = format == null || format.Length == 0? "D" : format;
        Char kind = f[0];

        if (kind == 'D' || kind == 'd' || kind == 'G' || kind == 'g')
            return __ToDecimal();

        if (kind == 'X' || kind == 'x')
            return __ToHex(kind == 'x');

        throw new FormatException();
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    // The number of a text: spaces, a sign, and decimal digits (FormatException, and OverflowException is not raised).
    public static BigInteger Parse(String text)
    {
        BigInteger result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out BigInteger result)
    {
        result = Zero;
        if (text == null)
            return false;

        String s = text.Trim();
        Boolean negative = false;
        Int32 start = 0;

        if (s.Length > 0 && (s[0] == '-' || s[0] == '+'))
        {
            negative = s[0] == '-';
            start = 1;
        }

        if (start >= s.Length)
            return false;

        UInt32[] mag = new UInt32[0];

        for (Int32 k = start; k < s.Length; )
        {
            Int32 count = s.Length - k < 9? s.Length - k : 9;
            UInt32 chunk = 0, scale = 1;

            for (Int32 j = 0; j < count; j++)
            {
                Char c = s[k + j];
                if (c < '0' || c > '9')
                    return false;

                chunk = chunk * 10 + (UInt32)((Int32)c - (Int32)'0');
                scale = scale * 10;
            }

            mag = __MulAddSmall(mag, scale, chunk);
            k += count;
        }

        result = mag.Length == 0? Zero : new BigInteger(negative? -1 : 1, mag);
        return true;
    }

    // The bytes (the least significant first, the two's complement, the shortest that has the sign).
    public UInt8[] ToByteArray()
    {
        if (__sign == 0)
            return new UInt8[] { 0 };

        Int32 words = __Mag.Length + 1;
        UInt32[] two = __ToTwos(words);

        // The bytes, without the ones that only repeat the sign.
        Int32 n = words * 4;
        UInt32 fill = __sign < 0? (UInt32)255 : (UInt32)0;

        while (n > 1)
        {
            UInt32 last = (UInt32)((two[(n - 1) / 4] >> (8 * ((n - 1) % 4))) & 255);
            UInt32 before = (UInt32)((two[(n - 2) / 4] >> (8 * ((n - 2) % 4))) & 255);

            if (last == fill && ((before & 128) != 0) == (__sign < 0))
                n--;
            else
                break;
        }

        UInt8[] bytes = new UInt8[n];
        for (Int32 k = 0; k < n; k++)
            bytes[k] = (UInt8)((two[k / 4] >> (8 * (k % 4))) & 255);

        return bytes;
    }

    ////////// ////////// ////////// ////////// //////////
    // The magnitude (the words, the least significant first)

    private UInt32[] __Mag => __mag == null? new UInt32[0] : __mag;

    // The low 64 bits of the magnitude (OverflowException when it has more).
    private UInt64 __Magnitude64()
    {
        UInt32[] m = __Mag;
        if (m.Length > 2)
            throw new OverflowException();

        UInt64 v = 0;
        for (Int32 k = m.Length - 1; k >= 0; k--)
            v = (v << 32) | (UInt64)m[k];

        return v;
    }

    private static UInt32[] __FromMagnitude(UInt64 value)
    {
        if (value == 0)
            return new UInt32[0];

        if ((value >> 32) == 0)
            return new UInt32[] { (UInt32)value };

        return new UInt32[] { (UInt32)(value & 4294967295), (UInt32)(value >> 32) };
    }

    private static UInt32[] __Trim(UInt32[] a, Int32 n)
    {
        while (n > 0 && a[n - 1] == 0)
            n--;

        if (n == a.Length)
            return a;

        UInt32[] r = new UInt32[n];
        for (Int32 k = 0; k < n; k++)
            r[k] = a[k];

        return r;
    }

    private static Int32 __CmpMag(UInt32[] a, UInt32[] b)
    {
        if (a.Length != b.Length)
            return a.Length < b.Length? -1 : 1;

        for (Int32 k = a.Length - 1; k >= 0; k--)
        {
            if (a[k] != b[k])
                return a[k] < b[k]? -1 : 1;
        }

        return 0;
    }

    private static UInt32[] __AddMag(UInt32[] a, UInt32[] b)
    {
        if (a.Length < b.Length)
        {
            UInt32[] t = a;
            a = b;
            b = t;
        }

        UInt32[] r = new UInt32[a.Length + 1];
        UInt64 carry = 0;

        for (Int32 k = 0; k < a.Length; k++)
        {
            UInt64 sum = (UInt64)a[k] + (k < b.Length? (UInt64)b[k] : (UInt64)0) + carry;
            r[k] = (UInt32)(sum & 4294967295);
            carry = sum >> 32;
        }

        r[a.Length] = (UInt32)carry;
        return __Trim(r, r.Length);
    }

    // a - b, where a is not smaller than b.
    private static UInt32[] __SubMag(UInt32[] a, UInt32[] b)
    {
        UInt32[] r = new UInt32[a.Length];
        Int64 borrow = 0;

        for (Int32 k = 0; k < a.Length; k++)
        {
            Int64 diff = (Int64)a[k] - (k < b.Length? (Int64)b[k] : (Int64)0) - borrow;
            if (diff < 0)
            {
                diff += 4294967296;
                borrow = 1;
            }
            else
            {
                borrow = 0;
            }

            r[k] = (UInt32)diff;
        }

        return __Trim(r, r.Length);
    }

    // The magnitude times a number of 32 bits plus a number of 32 bits.
    private static UInt32[] __MulAddSmall(UInt32[] a, UInt32 factor, UInt32 add)
    {
        UInt32[] r = new UInt32[a.Length + 1];
        UInt64 carry = (UInt64)add;

        for (Int32 k = 0; k < a.Length; k++)
        {
            UInt64 p = (UInt64)a[k] * (UInt64)factor + carry;
            r[k] = (UInt32)(p & 4294967295);
            carry = p >> 32;
        }

        r[a.Length] = (UInt32)carry;
        return __Trim(r, r.Length);
    }

    private static UInt32[] __MulMag(UInt32[] a, UInt32[] b)
    {
        if (a.Length == 0 || b.Length == 0)
            return new UInt32[0];

        if (a.Length >= 40 && b.Length >= 40)
            return __Karatsuba(a, b);

        UInt32[] r = new UInt32[a.Length + b.Length];

        for (Int32 i = 0; i < a.Length; i++)
        {
            UInt64 carry = 0, x = (UInt64)a[i];
            if (x == 0)
                continue;

            for (Int32 j = 0; j < b.Length; j++)
            {
                UInt64 p = x * (UInt64)b[j] + (UInt64)r[i + j] + carry;
                r[i + j] = (UInt32)(p & 4294967295);
                carry = p >> 32;
            }

            r[i + b.Length] = (UInt32)carry;
        }

        return __Trim(r, r.Length);
    }

    private static UInt32[] __Slice(UInt32[] a, Int32 start, Int32 end)
    {
        if (start >= a.Length)
            return new UInt32[0];

        if (end > a.Length)
            end = a.Length;

        UInt32[] r = new UInt32[end - start];
        for (Int32 k = start; k < end; k++)
            r[k - start] = a[k];

        return __Trim(r, r.Length);
    }

    // a * b = (a1 B + a0) (b1 B + b0) = a1 b1 B2 + ((a0 + a1) (b0 + b1) - a0 b0 - a1 b1) B + a0 b0.
    private static UInt32[] __Karatsuba(UInt32[] a, UInt32[] b)
    {
        Int32 half = (a.Length > b.Length? a.Length : b.Length) / 2;

        UInt32[] a0 = __Slice(a, 0, half), a1 = __Slice(a, half, a.Length);
        UInt32[] b0 = __Slice(b, 0, half), b1 = __Slice(b, half, b.Length);

        UInt32[] z0 = __MulMag(a0, b0);
        UInt32[] z2 = __MulMag(a1, b1);
        UInt32[] z1 = __SubMag(__SubMag(__MulMag(__AddMag(a0, a1), __AddMag(b0, b1)), z0), z2);

        UInt32[] r = __AddMag(__AddMag(__ShlWords(z2, 2 * half), __ShlWords(z1, half)), z0);
        return r;
    }

    private static UInt32[] __ShlWords(UInt32[] a, Int32 words)
    {
        if (a.Length == 0 || words == 0)
            return a;

        UInt32[] r = new UInt32[a.Length + words];
        for (Int32 k = 0; k < a.Length; k++)
            r[k + words] = a[k];

        return r;
    }

    private static UInt32[] __Shl(UInt32[] a, Int32 shift)
    {
        if (a.Length == 0)
            return a;

        Int32 words = shift / 32, bits = shift % 32;
        UInt32[] r = new UInt32[a.Length + words + 1];

        for (Int32 k = 0; k < a.Length; k++)
        {
            UInt64 v = (UInt64)a[k] << bits;
            r[k + words] = r[k + words] | (UInt32)(v & 4294967295);
            r[k + words + 1] = (UInt32)(v >> 32);
        }

        return __Trim(r, r.Length);
    }

    private static UInt32[] __Shr(UInt32[] a, Int32 shift)
    {
        Int32 words = shift / 32, bits = shift % 32;
        if (words >= a.Length)
            return new UInt32[0];

        UInt32[] r = new UInt32[a.Length - words];

        for (Int32 k = 0; k < r.Length; k++)
        {
            UInt64 v = (UInt64)a[k + words];
            if (k + words + 1 < a.Length)
                v = v | ((UInt64)a[k + words + 1] << 32);

            r[k] = (UInt32)((v >> bits) & 4294967295);
        }

        return __Trim(r, r.Length);
    }

    // The quotient and the remainder of two magnitudes (b is not 0): the algorithm D of Knuth.
    private static Void __DivRemMag(UInt32[] a, UInt32[] b, out UInt32[] quotient, out UInt32[] remainder)
    {
        if (__CmpMag(a, b) < 0)
        {
            quotient = new UInt32[0];
            remainder = a;
            return;
        }

        // One word: the short division.
        if (b.Length == 1)
        {
            UInt32[] q = new UInt32[a.Length];
            UInt64 rest = 0, d = (UInt64)b[0];

            for (Int32 k = a.Length - 1; k >= 0; k--)
            {
                UInt64 cur = (rest << 32) | (UInt64)a[k];
                q[k] = (UInt32)(cur / d);
                rest = cur % d;
            }

            quotient = __Trim(q, q.Length);
            remainder = __FromMagnitude(rest);
            return;
        }

        // The divisor is shifted so that its top bit is set; the dividend by the same count of bits.
        Int32 shift = BitOperations.LeadingZeroCount(b[b.Length - 1]);
        UInt32[] v = __Shl(b, shift);
        UInt32[] un = __Shl(a, shift);

        // The dividend has one word more than a (a word that can be 0).
        UInt32[] u = new UInt32[a.Length + 1];
        for (Int32 k = 0; k < un.Length; k++)
            u[k] = un[k];

        Int32 n = v.Length, m = a.Length - n;
        UInt32[] qq = new UInt32[m + 1];
        UInt64 baseValue = 4294967296;

        for (Int32 j = m; j >= 0; j--)
        {
            UInt64 top = ((UInt64)u[j + n] << 32) | (UInt64)u[j + n - 1];
            UInt64 qhat = top / (UInt64)v[n - 1];
            UInt64 rhat = top % (UInt64)v[n - 1];

            while (qhat >= baseValue || qhat * (UInt64)v[n - 2] > ((rhat << 32) | (UInt64)u[j + n - 2]))
            {
                qhat--;
                rhat += (UInt64)v[n - 1];
                if (rhat >= baseValue)
                    break;
            }

            // u[j .. j + n] -= qhat * v.
            Int64 borrow = 0;
            UInt64 carry = 0;

            for (Int32 i = 0; i < n; i++)
            {
                UInt64 p = qhat * (UInt64)v[i] + carry;
                carry = p >> 32;

                Int64 diff = (Int64)u[i + j] - borrow - (Int64)(p & 4294967295);
                if (diff < 0)
                {
                    diff += 4294967296;
                    borrow = 1;
                }
                else
                {
                    borrow = 0;
                }

                u[i + j] = (UInt32)diff;
            }

            Int64 last = (Int64)u[j + n] - borrow - (Int64)carry;
            if (last < 0)
            {
                last += 4294967296;

                // qhat was one too large: the divisor is added back.
                qhat--;
                UInt64 c = 0;
                for (Int32 i = 0; i < n; i++)
                {
                    UInt64 s = (UInt64)u[i + j] + (UInt64)v[i] + c;
                    u[i + j] = (UInt32)(s & 4294967295);
                    c = s >> 32;
                }

                last = (Int64)(((UInt64)last + c) & 4294967295);
            }

            u[j + n] = (UInt32)last;
            qq[j] = (UInt32)qhat;
        }

        quotient = __Trim(qq, qq.Length);

        // The remainder is the low n words of u, shifted back.
        UInt32[] rem = __Trim(u, n);
        remainder = shift == 0? rem : __Shr(rem, shift);
    }

    ////////// ////////// ////////// ////////// //////////
    // The two's complement, for the bits

    // The words of the number as a two's complement of the count of words.
    private UInt32[] __ToTwos(Int32 words)
    {
        UInt32[] m = __Mag;
        UInt32[] r = new UInt32[words];

        for (Int32 k = 0; k < m.Length && k < words; k++)
            r[k] = m[k];

        if (__sign < 0)
        {
            // Not, and one.
            UInt64 carry = 1;
            for (Int32 k = 0; k < words; k++)
            {
                UInt64 v = (UInt64)(~r[k]) + carry;
                r[k] = (UInt32)(v & 4294967295);
                carry = v >> 32;
            }
        }

        return r;
    }

    private static BigInteger __FromTwos(UInt32[] words, Boolean negative)
    {
        UInt32[] m = new UInt32[words.Length];
        for (Int32 k = 0; k < words.Length; k++)
            m[k] = words[k];

        if (negative)
        {
            UInt64 carry = 1;
            for (Int32 k = 0; k < m.Length; k++)
            {
                UInt64 v = (UInt64)(~m[k]) + carry;
                m[k] = (UInt32)(v & 4294967295);
                carry = v >> 32;
            }
        }

        UInt32[] trimmed = __Trim(m, m.Length);
        if (trimmed.Length == 0)
            return Zero;

        return new BigInteger(negative? -1 : 1, trimmed);
    }

    // kind: 0 and, 1 or, 2 xor.
    private static BigInteger __Bitwise(BigInteger left, BigInteger right, Int32 kind)
    {
        Int32 words = (left.__Mag.Length > right.__Mag.Length? left.__Mag.Length : right.__Mag.Length) + 1;
        UInt32[] a = left.__ToTwos(words), b = right.__ToTwos(words);
        UInt32[] r = new UInt32[words];

        for (Int32 k = 0; k < words; k++)
            r[k] = kind == 0? (a[k] & b[k]) : (kind == 1? (a[k] | b[k]) : (a[k] ^ b[k]));

        Boolean negative = (r[words - 1] & 2147483648) != 0;
        return __FromTwos(r, negative);
    }

    ////////// ////////// ////////// ////////// //////////
    // Text

    private String __ToDecimal()
    {
        if (__sign == 0)
            return "0";

        UInt32[] m = __Mag;
        UInt32[] work = new UInt32[m.Length];
        for (Int32 k = 0; k < m.Length; k++)
            work[k] = m[k];

        Int32 length = work.Length;
        Collections.List<UInt32> chunks = new Collections.List<UInt32>();

        // Divide by 10^9 until nothing is left: the remainders are the chunks of 9 digits.
        while (length > 0)
        {
            UInt64 rest = 0;
            for (Int32 k = length - 1; k >= 0; k--)
            {
                UInt64 cur = (rest << 32) | (UInt64)work[k];
                work[k] = (UInt32)(cur / 1000000000);
                rest = cur % 1000000000;
            }

            chunks.Add((UInt32)rest);

            while (length > 0 && work[length - 1] == 0)
                length--;
        }

        Text.StringBuilder sb = new Text.StringBuilder();
        if (__sign < 0)
            sb.Append("-");

        sb.Append(chunks[chunks.Count - 1].ToString());

        for (Int32 k = chunks.Count - 2; k >= 0; k--)
            sb.Append(chunks[k].ToString().PadLeft(9, '0'));

        return sb.ToString();
    }

    private String __ToHex(Boolean lower)
    {
        if (__sign == 0)
            return "0";

        String digits = lower? "0123456789abcdef" : "0123456789ABCDEF";
        UInt32[] m = __Mag;
        Text.StringBuilder sb = new Text.StringBuilder();

        if (__sign < 0)
            sb.Append("-");

        Boolean started = false;
        for (Int32 k = m.Length - 1; k >= 0; k--)
        {
            for (Int32 d = 7; d >= 0; d--)
            {
                Int32 digit = (Int32)((m[k] >> (4 * d)) & 15);
                if (digit != 0 || started)
                {
                    sb.Append(digits[digit].ToString());
                    started = true;
                }
            }
        }

        return sb.ToString();
    }

    private Int32 __sign;
    private UInt32[] __mag;
}
