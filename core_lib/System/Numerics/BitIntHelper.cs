/*
 *  System.dll
 *
 *  BitIntHelper: the algorithms of the integers of any width (UInt<Size> and Int<Size>), on the limbs (UInt64, the lowest first) that they are made of.
 *  They are not generic: one copy of the code serves every width. The spans are of the same length (the limbs of the width), unless it is said;
 *  a width that is not a multiple of 64 leaves the upper bits of the last limb to the caller (see Mask, SignExtend).
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

internal static class BitIntHelper
{
    // The limbs of a width.
    public static Int32 LimbCount(Int32 bits) => (bits + 63) / 64;

    ////////// ////////// ////////// ////////// //////////
    // Width

    // Clears the bits from the width up (the number is not negative).
    public static Void Mask(Span<UInt64> a, Int32 bits)
    {
        Int32 keep = bits - (a.Length - 1) * 64;
        if (keep < 64)
            a[a.Length - 1] = a[a.Length - 1] & (((UInt64)1 << keep) - 1);
    }

    // Copies the bit of the width - 1 into the bits from the width up.
    public static Void SignExtend(Span<UInt64> a, Int32 bits)
    {
        Int32 keep = bits - (a.Length - 1) * 64;
        if (keep >= 64)
            return;

        UInt64 low = ((UInt64)1 << keep) - 1;
        UInt64 top = a[a.Length - 1];

        if ((top & ((UInt64)1 << (keep - 1))) != 0)
            a[a.Length - 1] = top | ~low;
        else
            a[a.Length - 1] = top & low;
    }

    // Whether the number fits an unsigned integer of the bits (from 0 to 64 bits; 64 or more: all).
    public static Boolean FitsUnsigned(UInt64 value, Int32 bits) => bits >= 64 || (value >> bits) == 0;

    // Whether the number fits a signed integer of the bits (from 1).
    public static Boolean FitsSigned(Int64 value, Int32 bits)
    {
        if (bits >= 64)
            return true;

        Int64 limit = (Int64)1 << (bits - 1);
        return value >= -limit && value < limit;
    }

    ////////// ////////// ////////// ////////// //////////
    // Compare

    public static Boolean IsZero(ReadOnlySpan<UInt64> a)
    {
        for (Int32 k = 0; k < a.Length; k++)
        {
            if (a[k] != 0)
                return false;
        }

        return true;
    }

    // -1, 0, 1: a number that is not negative.
    public static Int32 Compare(ReadOnlySpan<UInt64> a, ReadOnlySpan<UInt64> b)
    {
        for (Int32 k = a.Length - 1; k >= 0; k--)
        {
            if (a[k] != b[k])
                return a[k] < b[k]? -1 : 1;
        }

        return 0;
    }

    // The numbers that are signed, and sign extended to the limbs.
    public static Int32 CompareSigned(ReadOnlySpan<UInt64> a, ReadOnlySpan<UInt64> b)
    {
        Int32 last = a.Length - 1;
        Int64 x = (Int64)a[last], y = (Int64)b[last];

        if (x != y)
            return x < y? -1 : 1;

        for (Int32 k = last - 1; k >= 0; k--)
        {
            if (a[k] != b[k])
                return a[k] < b[k]? -1 : 1;
        }

        return 0;
    }

    ////////// ////////// ////////// ////////// //////////
    // Add, subtract, multiply

    // r = a + b, the carry out of the last limb. r can be a or b.
    public static UInt64 Add(Span<UInt64> r, ReadOnlySpan<UInt64> a, ReadOnlySpan<UInt64> b)
    {
        UInt64 carry = 0;

        for (Int32 k = 0; k < r.Length; k++)
        {
            UInt64 x = a[k], sum = x + b[k];
            UInt64 c1 = sum < x? (UInt64)1 : (UInt64)0;
            UInt64 total = sum + carry;
            UInt64 c2 = total < sum? (UInt64)1 : (UInt64)0;

            r[k] = total;
            carry = c1 + c2;
        }

        return carry;
    }

    // r = a - b, the borrow out of the last limb. r can be a or b.
    public static UInt64 Sub(Span<UInt64> r, ReadOnlySpan<UInt64> a, ReadOnlySpan<UInt64> b)
    {
        UInt64 borrow = 0;

        for (Int32 k = 0; k < r.Length; k++)
        {
            UInt64 x = a[k], y = b[k];
            UInt64 diff = x - y;
            UInt64 b1 = x < y? (UInt64)1 : (UInt64)0;
            UInt64 total = diff - borrow;
            UInt64 b2 = diff < borrow? (UInt64)1 : (UInt64)0;

            r[k] = total;
            borrow = b1 + b2;
        }

        return borrow;
    }

    // r = the two's complement of a (r can be a).
    public static Void Negate(Span<UInt64> r, ReadOnlySpan<UInt64> a)
    {
        UInt64 carry = 1;

        for (Int32 k = 0; k < r.Length; k++)
        {
            UInt64 value = ~a[k] + carry;
            carry = (value == 0 && carry != 0)? (UInt64)1 : (UInt64)0;
            r[k] = value;
        }
    }

    // The upper 64 bits of the product of two numbers of 64 bits (the lower ones are a * b).
    public static UInt64 MulHigh(UInt64 a, UInt64 b)
    {
        UInt64 mask = 4294967295;
        UInt64 a0 = a & mask, a1 = a >> 32, b0 = b & mask, b1 = b >> 32;

        UInt64 p00 = a0 * b0, p01 = a0 * b1, p10 = a1 * b0, p11 = a1 * b1;
        UInt64 middle = (p00 >> 32) + (p01 & mask) + (p10 & mask);

        return p11 + (p01 >> 32) + (p10 >> 32) + (middle >> 32);
    }

    // r = a * b, the low limbs of the product (r.Length of them): r is not a, and it is not b. The lengths can be different.
    public static Void Mul(Span<UInt64> r, ReadOnlySpan<UInt64> a, ReadOnlySpan<UInt64> b)
    {
        Int32 n = r.Length;

        for (Int32 k = 0; k < n; k++)
            r[k] = 0;

        for (Int32 i = 0; i < a.Length && i < n; i++)
        {
            UInt64 x = a[i];
            if (x == 0)
                continue;

            UInt64 carry = 0;

            for (Int32 j = 0; j < b.Length && i + j < n; j++)
            {
                UInt64 y = b[j];
                UInt64 low = x * y;
                UInt64 high = MulHigh(x, y);

                UInt64 sum = low + r[i + j];
                if (sum < low)
                    high++;

                UInt64 total = sum + carry;
                if (total < sum)
                    high++;

                r[i + j] = total;
                carry = high;
            }

            if (i + b.Length < n)
                r[i + b.Length] = carry;
        }
    }

    // a = a * m + add, the carry out of the last limb (a is a number of limbs).
    public static UInt64 MulAddSmall(Span<UInt64> a, UInt32 m, UInt32 add)
    {
        UInt64 carry = add;

        for (Int32 k = 0; k < a.Length; k++)
        {
            UInt64 value = a[k];
            UInt64 lo = (value & 4294967295) * m + carry;
            UInt64 hi = (value >> 32) * m + (lo >> 32);

            a[k] = (hi << 32) | (lo & 4294967295);
            carry = hi >> 32;
        }

        return carry;
    }

    ////////// ////////// ////////// ////////// //////////
    // Division

    // a = a / d, the remainder (d is a number of 32 bits that is not 0).
    public static UInt32 DivSmall(Span<UInt64> a, UInt32 d)
    {
        UInt64 rem = 0;

        for (Int32 k = a.Length - 1; k >= 0; k--)
        {
            UInt64 cur = (rem << 32) | (a[k] >> 32);
            UInt64 qh = cur / d;
            rem = cur - qh * d;

            cur = (rem << 32) | (a[k] & 4294967295);
            UInt64 ql = cur / d;
            rem = cur - ql * d;

            a[k] = (qh << 32) | ql;
        }

        return (UInt32)rem;
    }

    // The digits of 32 bits of the limbs (the lowest first).
    private static UInt64[] __Digits(ReadOnlySpan<UInt64> a, Int32 extra)
    {
        UInt64[] digits = new UInt64[a.Length * 2 + extra];

        for (Int32 k = 0; k < a.Length; k++)
        {
            digits[2 * k] = a[k] & 4294967295;
            digits[2 * k + 1] = a[k] >> 32;
        }

        return digits;
    }

    private static Int32 __Significant(UInt64[] digits, Int32 count)
    {
        Int32 n = count;
        while (n > 0 && digits[n - 1] == 0)
            n--;

        return n;
    }

    private static Int32 __Nlz32(UInt64 digit) => BitOperations.LeadingZeroCount((UInt32)digit);

    // q = a / b and r = a % b (b is not 0). The four have the length of the limbs; q and r are not a, and they are not b.
    public static Void DivRem(Span<UInt64> q, Span<UInt64> r, ReadOnlySpan<UInt64> a, ReadOnlySpan<UInt64> b)
    {
        for (Int32 k = 0; k < q.Length; k++)
        {
            q[k] = 0;
            r[k] = 0;
        }

        UInt64[] u = __Digits(a, 0);
        UInt64[] v = __Digits(b, 0);
        Int32 m = __Significant(u, u.Length);
        Int32 n = __Significant(v, v.Length);
        UInt64 mask = 4294967295, bas = 4294967296;

        if (n == 0)
            throw new DivideByZeroException();

        UInt64[] qd = new UInt64[u.Length + 1];
        UInt64[] rd = new UInt64[v.Length + 1];

        if (m < n)
        {
            for (Int32 k = 0; k < r.Length; k++)
                r[k] = a[k];

            return;
        }

        if (n == 1)
        {
            UInt64 rem = 0;

            for (Int32 j = m - 1; j >= 0; j--)
            {
                UInt64 cur = (rem << 32) | u[j];
                qd[j] = cur / v[0];
                rem = cur - qd[j] * v[0];
            }

            rd[0] = rem;
        }
        else
        {
            Int32 s = __Nlz32(v[n - 1]);

            UInt64[] vn = new UInt64[n];
            UInt64[] un = new UInt64[m + 1];

            for (Int32 i = n - 1; i > 0; i--)
                vn[i] = ((v[i] << s) | (v[i - 1] >> (32 - s))) & mask;

            vn[0] = (v[0] << s) & mask;

            un[m] = u[m - 1] >> (32 - s);

            for (Int32 i = m - 1; i > 0; i--)
                un[i] = ((u[i] << s) | (u[i - 1] >> (32 - s))) & mask;

            un[0] = (u[0] << s) & mask;

            for (Int32 j = m - n; j >= 0; j--)
            {
                UInt64 num = un[j + n] * bas + un[j + n - 1];
                UInt64 qhat = num / vn[n - 1];
                UInt64 rhat = num - qhat * vn[n - 1];

                while (qhat >= bas || qhat * vn[n - 2] > bas * rhat + un[j + n - 2])
                {
                    qhat--;
                    rhat += vn[n - 1];

                    if (rhat >= bas)
                        break;
                }

                // Multiply and subtract.
                Int64 borrow = 0, t = 0;

                for (Int32 i = 0; i < n; i++)
                {
                    UInt64 p = qhat * vn[i];
                    t = (Int64)un[i + j] - borrow - (Int64)(p & mask);
                    un[i + j] = (UInt64)t & mask;
                    borrow = (Int64)(p >> 32) - (t >> 32);
                }

                t = (Int64)un[j + n] - borrow;
                un[j + n] = (UInt64)t & mask;

                qd[j] = qhat;

                // The estimate was one too much: add the divisor back.
                if (t < 0)
                {
                    qd[j] = qd[j] - 1;
                    UInt64 carry = 0;

                    for (Int32 i = 0; i < n; i++)
                    {
                        UInt64 sum = un[i + j] + vn[i] + carry;
                        un[i + j] = sum & mask;
                        carry = sum >> 32;
                    }

                    un[j + n] = (un[j + n] + carry) & mask;
                }
            }

            for (Int32 i = 0; i < n - 1; i++)
                rd[i] = ((un[i] >> s) | (un[i + 1] << (32 - s))) & mask;

            rd[n - 1] = un[n - 1] >> s;
        }

        for (Int32 k = 0; k < q.Length; k++)
        {
            q[k] = qd[2 * k] | (qd[2 * k + 1] << 32);
            r[k] = rd[2 * k] | (rd[2 * k + 1] << 32);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Shifts, bits

    // r = a << shift (the bits that leave the limbs are lost). r can be a.
    public static Void ShiftLeft(Span<UInt64> r, ReadOnlySpan<UInt64> a, Int32 shift)
    {
        Int32 n = r.Length, limbs = shift / 64, bits = shift % 64;

        for (Int32 k = n - 1; k >= 0; k--)
        {
            UInt64 value = 0;
            Int32 source = k - limbs;

            if (source >= 0)
            {
                value = a[source] << bits;

                if (bits > 0 && source > 0)
                    value = value | (a[source - 1] >> (64 - bits));
            }

            r[k] = value;
        }
    }

    // r = a >> shift: the bits that come in are the fill (0, or all 1 for a number that is negative). r can be a.
    public static Void ShiftRight(Span<UInt64> r, ReadOnlySpan<UInt64> a, Int32 shift, UInt64 fill)
    {
        Int32 n = r.Length, limbs = shift / 64, bits = shift % 64;

        for (Int32 k = 0; k < n; k++)
        {
            Int32 source = k + limbs;
            UInt64 current = source < n? a[source] : fill;

            if (bits == 0)
            {
                r[k] = current;
                continue;
            }

            UInt64 next = source + 1 < n? a[source + 1] : fill;
            r[k] = (current >> bits) | (next << (64 - bits));
        }
    }

    public static Int32 PopCount(ReadOnlySpan<UInt64> a)
    {
        Int32 count = 0;

        for (Int32 k = 0; k < a.Length; k++)
            count += BitOperations.PopCount(a[k]);

        return count;
    }

    // The number of the bits that are 0 from the width - 1 down to the first that is 1 (the width, when the number is 0).
    public static Int32 LeadingZeroCount(ReadOnlySpan<UInt64> a, Int32 bits)
    {
        for (Int32 k = a.Length - 1; k >= 0; k--)
        {
            if (a[k] != 0)
                return bits - (k * 64 + 64 - BitOperations.LeadingZeroCount(a[k]));
        }

        return bits;
    }

    public static Int32 TrailingZeroCount(ReadOnlySpan<UInt64> a, Int32 bits)
    {
        for (Int32 k = 0; k < a.Length; k++)
        {
            if (a[k] != 0)
                return k * 64 + BitOperations.TrailingZeroCount(a[k]);
        }

        return bits;
    }

    public static Boolean GetBit(ReadOnlySpan<UInt64> a, Int32 k) => (a[k / 64] & ((UInt64)1 << (k % 64))) != 0;

    public static Void SetBit(Span<UInt64> a, Int32 k, Boolean value)
    {
        UInt64 bit = (UInt64)1 << (k % 64);

        if (value)
            a[k / 64] = a[k / 64] | bit;
        else
            a[k / 64] = a[k / 64] & ~bit;
    }

    ////////// ////////// ////////// ////////// //////////
    // Text

    // The decimal digits of a number that is not negative (a is changed).
    public static String ToDecimal(Span<UInt64> a)
    {
        if (IsZero(a))
            return "0";

        Collections.List<UInt32> parts = new Collections.List<UInt32>();

        while (!IsZero(a))
            parts.Add(DivSmall(a, 1000000000));

        Text.StringBuilder sb = new Text.StringBuilder();
        sb.Append(parts[parts.Count - 1].ToString());

        for (Int32 k = parts.Count - 2; k >= 0; k--)
            sb.Append(parts[k].ToString().PadLeft(9, '0'));

        return sb.ToString();
    }

    // The hexadecimal digits of a number that is not negative.
    public static String ToHex(ReadOnlySpan<UInt64> a, Boolean upper)
    {
        String digits = upper? "0123456789ABCDEF" : "0123456789abcdef";
        Text.StringBuilder sb = new Text.StringBuilder();
        Boolean started = false;

        for (Int32 k = a.Length * 16 - 1; k >= 0; k--)
        {
            Int32 digit = (Int32)((a[k / 16] >> ((k % 16) * 4)) & 15);

            if (digit != 0 || started)
            {
                sb.Append(digits[digit]);
                started = true;
            }
        }

        return started? sb.ToString() : "0";
    }

    public static String ToBinary(ReadOnlySpan<UInt64> a)
    {
        Text.StringBuilder sb = new Text.StringBuilder();
        Boolean started = false;

        for (Int32 k = a.Length * 64 - 1; k >= 0; k--)
        {
            Boolean bit = GetBit(a, k);

            if (bit || started)
            {
                sb.Append(bit? '1' : '0');
                started = true;
            }
        }

        return started? sb.ToString() : "0";
    }

    // Reads the digits of the radix (10 or 16) into a (zero before): false when there is a character that is not a digit, or the number does not fit
    // the width. The text has no sign.
    public static Boolean Parse(Span<UInt64> a, Int32 bits, String text, Int32 start, Int32 radix)
    {
        for (Int32 k = 0; k < a.Length; k++)
            a[k] = 0;

        if (start >= text.Length)
            return false;

        for (Int32 k = start; k < text.Length; k++)
        {
            Char c = text[k];
            Int32 digit;

            if (c >= '0' && c <= '9')
                digit = (Int32)c - (Int32)'0';
            else if (c >= 'a' && c <= 'f')
                digit = (Int32)c - (Int32)'a' + 10;
            else if (c >= 'A' && c <= 'F')
                digit = (Int32)c - (Int32)'A' + 10;
            else
                return false;

            if (digit >= radix)
                return false;

            if (MulAddSmall(a, (UInt32)radix, (UInt32)digit) != 0)
                return false;

            // The number must fit the width.
            Int32 keep = bits - (a.Length - 1) * 64;
            if (keep < 64 && (a[a.Length - 1] >> keep) != 0)
                return false;
        }

        return true;
    }
}
