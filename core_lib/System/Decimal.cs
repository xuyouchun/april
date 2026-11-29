/*
 *  System.dll
 *
 *  Decimal: the numbers that have a decimal point and are exact (1.5m, money), as .NET has them: a mantissa of 96 bits that has no sign, a
 *  sign, and a scale from 0 to 28 (the value is the mantissa / 10 ^ scale; 1.50m has the scale 2, it is written as it is).
 *
 *  The operations are made in 256 bits (the product of two mantissas, and the scaled dividend, fit), then the result is brought back to
 *  the mantissa of 96 bits and the scale 28: the digits that do not fit are rounded to the nearest, the half to the even
 *  (MidpointRounding.ToEven, as .NET does); the digits are taken away from the end only as many as it is needed (the scale is the one of
 *  the operands: 1.5m * 1.0m is 1.50m, 0.1m + 0.20m is 0.30m). A division gives the digits until the remainder is 0, the scale is 28 or
 *  the mantissa has no room for another digit (1m / 3m is 0.3333333333333333333333333333m). OverflowException when the integer part does
 *  not fit.
 *
 *  The literal 1.5m is DecimalLiteral.Of("1.5") (the compiler writes the call).
 */

////////// ////////// ////////// ////////// //////////

// How a number that is in the middle of two others is rounded.
public enum MidpointRounding
{
    ToEven = 0,                 // To the nearest even number: 2.5 is 2, 3.5 is 4 (what Round does when it is not told).
    AwayFromZero = 1,           // To the number that is farther from 0: 2.5 is 3, -2.5 is -3.
    ToZero = 2,                 // The digits that do not fit are cut (the number is not larger).
    ToNegativeInfinity = 3,     // To the lower number: the floor.
    ToPositiveInfinity = 4,     // To the higher number: the ceiling.
}

////////// ////////// ////////// ////////// //////////

public struct Decimal : IStringable, IFormattable, IEquality, IComparable<Decimal>, IEquatable<Decimal>, IMinMaxValue<Decimal>,
        Numerics.IComparisonOperators<Decimal, Decimal, Boolean>,
        Numerics.IAdditionOperators<Decimal, Decimal, Decimal>, Numerics.ISubtractionOperators<Decimal, Decimal, Decimal>,
        Numerics.IMultiplyOperators<Decimal, Decimal, Decimal>, Numerics.IDivisionOperators<Decimal, Decimal, Decimal>,
        Numerics.IModulusOperators<Decimal, Decimal, Decimal>, Numerics.IUnaryNegationOperators<Decimal, Decimal>
{
    private UInt32 __lo;
    private UInt32 __mid;
    private UInt32 __hi;
    private Int32 __flags;      // The scale in the bits 16 to 23, the sign in the bit 31.

    ////////// ////////// ////////// ////////// //////////
    // Constructors

    public Decimal(Int32 value)
    {
        __lo = (UInt32)(value < 0? -(Int64)value : (Int64)value);
        __mid = 0;
        __hi = 0;
        __flags = value < 0? -2147483648 : 0;
    }

    public Decimal(UInt32 value)
    {
        __lo = value;
        __mid = 0;
        __hi = 0;
        __flags = 0;
    }

    public Decimal(Int64 value)
    {
        UInt64 magnitude = value < 0? (UInt64)(-(value + 1)) + 1 : (UInt64)value;

        __lo = (UInt32)(magnitude & 4294967295);
        __mid = (UInt32)(magnitude >> 32);
        __hi = 0;
        __flags = value < 0? -2147483648 : 0;
    }

    public Decimal(UInt64 value)
    {
        __lo = (UInt32)(value & 4294967295);
        __mid = (UInt32)(value >> 32);
        __hi = 0;
        __flags = 0;
    }

    public Decimal(Double value)
    {
        Decimal d = (Decimal)value;
        __lo = d.__lo;
        __mid = d.__mid;
        __hi = d.__hi;
        __flags = d.__flags;
    }

    public Decimal(Single value)
    {
        Decimal d = (Decimal)value;
        __lo = d.__lo;
        __mid = d.__mid;
        __hi = d.__hi;
        __flags = d.__flags;
    }

    // The parts of the number: the bits of the mantissa, the sign, the scale (0 to 28).
    public Decimal(Int32 lo, Int32 mid, Int32 hi, Boolean isNegative, UInt8 scale)
    {
        if (scale > 28)
            throw new ArgumentException("The scale of a decimal is from 0 to 28.");

        __lo = (UInt32)lo;
        __mid = (UInt32)mid;
        __hi = (UInt32)hi;
        __flags = ((Int32)scale << 16) | (isNegative? -2147483648 : 0);
    }

    // The four numbers that GetBits gives: the bits of the mantissa, and the flags (the scale in the bits 16 to 23, the sign in the bit 31).
    public Decimal(Int32[] bits)
    {
        if (bits == null || bits.Length != 4)
            throw new ArgumentException("A decimal is made of 4 numbers.");

        Int32 flags = bits[3];
        if ((flags & 2130771967) != 0 || ((flags >> 16) & 255) > 28)
            throw new ArgumentException("The flags are not those of a decimal.");

        __lo = (UInt32)bits[0];
        __mid = (UInt32)bits[1];
        __hi = (UInt32)bits[2];
        __flags = flags;
    }

    private static Decimal __Make(UInt32 lo, UInt32 mid, UInt32 hi, Boolean negative, Int32 scale)
    {
        Decimal d = new Decimal();
        d.__lo = lo;
        d.__mid = mid;
        d.__hi = hi;
        d.__flags = (scale << 16) | (negative? -2147483648 : 0);
        return d;
    }

    ////////// ////////// ////////// ////////// //////////
    // The constants

    public static Decimal Zero => new Decimal();

    public static Decimal One => __Make(1, 0, 0, false, 0);

    public static Decimal MinusOne => __Make(1, 0, 0, true, 0);

    // 79228162514264337593543950335.
    public static Decimal MaxValue => __Make(4294967295, 4294967295, 4294967295, false, 0);

    public static Decimal MinValue => __Make(4294967295, 4294967295, 4294967295, true, 0);

    // The digits after the point (0 to 28).
    public Int32 Scale => (__flags >> 16) & 255;

    public Boolean IsZero => __lo == 0 && __mid == 0 && __hi == 0;

    public Boolean IsNegative => __flags < 0;

    public Int32 Sign => IsZero? 0 : (__flags < 0? -1 : 1);

    ////////// ////////// ////////// ////////// //////////
    // The tables of the powers of 10, and the numbers of 256 bits that the operations are made with

    private static UInt256[] __pow10 = __MakePow10();

    private static UInt256[] __MakePow10()
    {
        UInt256[] table = new UInt256[58];
        UInt256 ten = (UInt256)(UInt64)10;

        table[0] = UInt256.One;
        for (Int32 k = 1; k < 58; k++)
            table[k] = table[k - 1] * ten;

        return table;
    }

    // 2 ^ 96: the mantissa is lower.
    private static UInt256 __Limit => UInt256.One << 96;

    private UInt256 __Magnitude() => new UInt256(UInt128.Zero, new UInt128((UInt64)__hi, ((UInt64)__mid << 32) | (UInt64)__lo));

    // The decimal that has the magnitude (it is lower than 2 ^ 96), the sign and the scale. A zero has no sign.
    private static Decimal __Pack96(UInt256 magnitude, Boolean negative, Int32 scale)
    {
        UInt64 lower = magnitude.Lower.Lower;
        UInt64 upper = magnitude.Lower.Upper;

        Boolean zero = lower == 0 && upper == 0;

        return __Make((UInt32)(lower & 4294967295), (UInt32)(lower >> 32), (UInt32)upper, negative && !zero, scale);
    }

    // The value divided by 10 ^ digits, rounded as the mode tells (the sign is the one of the value: for the modes that depend on it).
    private static UInt256 __DivideRounded(UInt256 value, Int32 digits, Boolean negative, MidpointRounding mode)
    {
        if (digits == 0)
            return value;

        UInt256 divisor = __pow10[digits];
        UInt256 remainder;
        UInt256 quotient = UInt256.DivRem(value, divisor, out remainder);

        if (remainder.IsZero)
            return quotient;

        Boolean up = false;

        switch (mode)
        {
            case MidpointRounding.ToEven: {
                UInt256 twice = remainder + remainder;
                up = twice > divisor || (twice == divisor && ((quotient.Lower.Lower & 1) != 0));
            }   break;

            case MidpointRounding.AwayFromZero: {
                UInt256 twice = remainder + remainder;
                up = twice >= divisor;
            }   break;

            case MidpointRounding.ToZero:
                up = false;
                break;

            case MidpointRounding.ToNegativeInfinity:
                up = negative;
                break;

            default:
                up = !negative;
                break;
        }

        return up? quotient + UInt256.One : quotient;
    }

    // The number that has the magnitude (of 256 bits), the sign and the scale of the exact value, made fit: the scale is brought to 28 or less
    // and the mantissa below 2 ^ 96, taking away the fewest digits, rounded to the even. OverflowException if there is no room for the integer part.
    private static Decimal __Pack(UInt256 magnitude, Boolean negative, Int32 scale)
    {
        Int32 drop = scale > 28? scale - 28 : 0;
        UInt256 limit = __Limit;

        UInt256 value = magnitude;
        if (drop > 0)
        {
            if (drop > 57)
                return __Pack96(UInt256.Zero, negative, 28);

            value = __DivideRounded(magnitude, drop, negative, MidpointRounding.ToEven);
        }

        while (value >= limit)
        {
            drop++;
            if (drop > scale || drop > 57)
                throw new OverflowException("The value is too large or too small for a decimal.");

            value = __DivideRounded(magnitude, drop, negative, MidpointRounding.ToEven);
        }

        return __Pack96(value, negative, scale - drop);
    }

    ////////// ////////// ////////// ////////// //////////
    // The arithmetic

    public static Decimal operator +(Decimal left, Decimal right) => __Add(left, right, false);

    public static Decimal operator -(Decimal left, Decimal right) => __Add(left, right, true);

    private static Decimal __Add(Decimal left, Decimal right, Boolean subtract)
    {
        Int32 leftScale = left.Scale, rightScale = right.Scale;
        Int32 scale = leftScale > rightScale? leftScale : rightScale;

        // The magnitudes at the same scale.
        UInt256 a = left.__Magnitude() * __pow10[scale - leftScale];
        UInt256 b = right.__Magnitude() * __pow10[scale - rightScale];

        Boolean aNegative = left.IsNegative && !left.IsZero;
        Boolean bNegative = (right.IsNegative && !right.IsZero) != subtract;

        if (right.IsZero)
            bNegative = false;

        if (aNegative == bNegative)
            return __Pack(a + b, aNegative, scale);

        if (a >= b)
            return __Pack(a - b, aNegative, scale);

        return __Pack(b - a, bNegative, scale);
    }

    public static Decimal operator -(Decimal value) => value.IsZero? value : __Make(value.__lo, value.__mid, value.__hi, !value.IsNegative, value.Scale);

    public static Decimal operator +(Decimal value) => value;

    public static Decimal operator ++(Decimal value) => value + One;

    public static Decimal operator --(Decimal value) => value - One;

    public static Decimal operator *(Decimal left, Decimal right)
    {
        UInt256 product = left.__Magnitude() * right.__Magnitude();
        return __Pack(product, left.IsNegative != right.IsNegative, left.Scale + right.Scale);
    }

    public static Decimal operator /(Decimal left, Decimal right)
    {
        if (right.IsZero)
            throw new DivideByZeroException();

        Boolean negative = left.IsNegative != right.IsNegative;
        Int32 target = left.Scale - right.Scale;

        // The scale of the result begins as the one that the scales have; the digits of the quotient are made until the remainder is 0.
        Int32 scale = target > 0? target : 0;

        UInt256 divisor = right.__Magnitude();
        UInt256 dividend = left.__Magnitude() * __pow10[scale - target];

        UInt256 remainder;
        UInt256 quotient = UInt256.DivRem(dividend, divisor, out remainder);

        // One digit more while there is a remainder, the scale is below 28, and the mantissa has room for it.
        UInt256 room = __Limit / (UInt256)(UInt64)10;
        UInt256 ten = (UInt256)(UInt64)10;

        while (!remainder.IsZero && scale < 28 && quotient < room)
        {
            remainder = remainder * ten;

            UInt256 next;
            UInt256 digit = UInt256.DivRem(remainder, divisor, out next);

            remainder = next;
            quotient = quotient * ten + digit;
            scale++;
        }

        // The remainder that is left rounds the last digit.
        if (!remainder.IsZero)
        {
            UInt256 twice = remainder + remainder;
            if (twice > divisor || (twice == divisor && ((quotient.Lower.Lower & 1) != 0)))
                quotient = quotient + UInt256.One;
        }

        return __Pack(quotient, negative, scale);
    }

    // The remainder of the division, cut towards 0: it has the sign of the left value and the scale of the larger one.
    public static Decimal operator %(Decimal left, Decimal right)
    {
        if (right.IsZero)
            throw new DivideByZeroException();

        Int32 leftScale = left.Scale, rightScale = right.Scale;
        Int32 scale = leftScale > rightScale? leftScale : rightScale;

        UInt256 a = left.__Magnitude() * __pow10[scale - leftScale];
        UInt256 b = right.__Magnitude() * __pow10[scale - rightScale];

        return __Pack(a % b, left.IsNegative, scale);
    }

    public static Decimal Add(Decimal left, Decimal right) => left + right;

    public static Decimal Subtract(Decimal left, Decimal right) => left - right;

    public static Decimal Multiply(Decimal left, Decimal right) => left * right;

    public static Decimal Divide(Decimal left, Decimal right) => left / right;

    public static Decimal Remainder(Decimal left, Decimal right) => left % right;

    public static Decimal Negate(Decimal value) => -value;

    public static Decimal Abs(Decimal value) => value.IsNegative? -value : value;

    public static Decimal Min(Decimal left, Decimal right) => left <= right? left : right;

    public static Decimal Max(Decimal left, Decimal right) => left >= right? left : right;

    ////////// ////////// ////////// ////////// //////////
    // Comparison

    public Int32 CompareTo(Decimal other)
    {
        Boolean aNegative = IsNegative && !IsZero, bNegative = other.IsNegative && !other.IsZero;

        if (IsZero && other.IsZero)
            return 0;

        if (aNegative != bNegative)
            return aNegative? -1 : 1;

        Int32 leftScale = Scale, rightScale = other.Scale;
        Int32 scale = leftScale > rightScale? leftScale : rightScale;

        UInt256 a = __Magnitude() * __pow10[scale - leftScale];
        UInt256 b = other.__Magnitude() * __pow10[scale - rightScale];

        Int32 magnitude = a < b? -1 : (a > b? 1 : 0);
        return aNegative? -magnitude : magnitude;
    }

    public static Int32 Compare(Decimal left, Decimal right) => left.CompareTo(right);

    public Boolean Equals(Decimal other) => CompareTo(other) == 0;

    public Boolean Equals(Object? obj) => obj is Decimal && CompareTo((Decimal)obj) == 0;

    public static Boolean Equals(Decimal left, Decimal right) => left.CompareTo(right) == 0;

    // 1.0 and 1.00 are the same value: the same hash code.
    public Int32 GetHashCode()
    {
        if (IsZero)
            return 0;

        UInt256 magnitude = __Magnitude();
        Int32 scale = Scale;
        UInt256 ten = (UInt256)(UInt64)10;

        while (scale > 0)
        {
            UInt256 remainder;
            UInt256 quotient = UInt256.DivRem(magnitude, ten, out remainder);

            if (!remainder.IsZero)
                break;

            magnitude = quotient;
            scale--;
        }

        Int32 hash = magnitude.GetHashCode() * 31 + scale;
        return IsNegative? ~hash : hash;
    }

    public static Boolean operator ==(Decimal left, Decimal right) => left.CompareTo(right) == 0;

    public static Boolean operator !=(Decimal left, Decimal right) => left.CompareTo(right) != 0;

    public static Boolean operator <(Decimal left, Decimal right) => left.CompareTo(right) < 0;

    public static Boolean operator <=(Decimal left, Decimal right) => left.CompareTo(right) <= 0;

    public static Boolean operator >(Decimal left, Decimal right) => left.CompareTo(right) > 0;

    public static Boolean operator >=(Decimal left, Decimal right) => left.CompareTo(right) >= 0;

    ////////// ////////// ////////// ////////// //////////
    // Rounding

    // The number without its fraction (towards 0).
    public static Decimal Truncate(Decimal value) => Round(value, 0, MidpointRounding.ToZero);

    public static Decimal Floor(Decimal value) => Round(value, 0, MidpointRounding.ToNegativeInfinity);

    public static Decimal Ceiling(Decimal value) => Round(value, 0, MidpointRounding.ToPositiveInfinity);

    // To the even number when it is in the middle (2.5 is 2, 3.5 is 4), as .NET does.
    public static Decimal Round(Decimal value) => Round(value, 0, MidpointRounding.ToEven);

    public static Decimal Round(Decimal value, Int32 decimals) => Round(value, decimals, MidpointRounding.ToEven);

    public static Decimal Round(Decimal value, MidpointRounding mode) => Round(value, 0, mode);

    // The number with the digits after the point (0 to 28): a number that has fewer is not changed; the scale of the result is the one
    // that was asked for (Round(2.345m, 2) is 2.34m, Round(5.5m) is 6).
    public static Decimal Round(Decimal value, Int32 decimals, MidpointRounding mode)
    {
        if (decimals < 0 || decimals > 28)
            throw new ArgumentException("The digits of a decimal after the point are from 0 to 28.");

        Int32 scale = value.Scale;
        if (decimals >= scale)
            return value;

        Boolean negative = value.IsNegative && !value.IsZero;
        UInt256 rounded = __DivideRounded(value.__Magnitude(), scale - decimals, negative, mode);

        return __Pack96(rounded, negative, decimals);
    }

    // The bits of the number: the three parts of the mantissa, and the flags (the scale in the bits 16 to 23, the sign in the bit 31).
    public static Int32[] GetBits(Decimal value) => new Int32[] { (Int32)value.__lo, (Int32)value.__mid, (Int32)value.__hi, value.__flags };

    ////////// ////////// ////////// ////////// //////////
    // Conversions

    public static implicit operator Decimal(Int8 value) => new Decimal((Int32)value);

    public static implicit operator Decimal(UInt8 value) => new Decimal((UInt32)value);

    public static implicit operator Decimal(Int16 value) => new Decimal((Int32)value);

    public static implicit operator Decimal(UInt16 value) => new Decimal((UInt32)value);

    public static implicit operator Decimal(Int32 value) => new Decimal(value);

    public static implicit operator Decimal(UInt32 value) => new Decimal(value);

    public static implicit operator Decimal(Int64 value) => new Decimal(value);

    public static implicit operator Decimal(UInt64 value) => new Decimal(value);

    // A Double has 15 digits that are significant for a decimal (0.1 + 0.2 is 0.3), a Single 7: the number is rounded to them.
    public static explicit operator Decimal(Double value) => __FromFloat(value, 14);

    public static explicit operator Decimal(Single value) => __FromFloat((Double)value, 6);

    private static Decimal __FromFloat(Double value, Int32 digits)
    {
        if (value != value || value >= 79228162514264337593543950336.0 || value <= -79228162514264337593543950336.0)
            throw new OverflowException("The number is too large or too small for a decimal.");

        // A number that is lower than 10 ^ -28 is 0.
        if (value == 0 || (value < 1e-28 && value > -1e-28))
            return Zero;

        // The text of the number with the digits that are significant: d.ddddE+xxx.
        String text = Math.Abs(value).ToString("E" + digits.ToString());
        Int32 e = text.IndexOf('E');

        UInt256 mantissa = UInt256.Zero;
        UInt256 ten = (UInt256)(UInt64)10;

        for (Int32 k = 0; k < e; k++)
        {
            if (text[k] == '.')
                continue;

            mantissa = mantissa * ten + (UInt256)(UInt64)(text[k] - '0');
        }

        Int32 exponent = Int32.Parse(text.Substring(e + 1));

        // The mantissa has digits + 1 digits, the first one is before the point: the value is the mantissa * 10 ^ (exponent - digits).
        Int32 scale = digits - exponent;
        if (scale < 0)
        {
            mantissa = mantissa * __pow10[-scale];
            scale = 0;
        }

        // The zeros at the end of the digits are not kept: (Decimal)0.1 is 0.1, not 0.100000000000000.
        while (scale > 0)
        {
            UInt256 remainder;
            UInt256 quotient = UInt256.DivRem(mantissa, ten, out remainder);

            if (!remainder.IsZero)
                break;

            mantissa = quotient;
            scale--;
        }

        return __Pack(mantissa, value < 0, scale);
    }

    public static explicit operator Double(Decimal value)
    {
        Double magnitude = (Double)value.__Magnitude();
        Double result = magnitude / Math.Pow(10, (Double)value.Scale);

        return value.IsNegative? -result : result;
    }

    public static explicit operator Single(Decimal value) => (Single)(Double)value;

    // The integer part (towards 0); OverflowException when it does not fit.
    public static explicit operator Int64(Decimal value)
    {
        UInt256 whole = __Integer(value);
        Boolean negative = value.IsNegative && !value.IsZero;

        if (whole.Upper != UInt128.Zero || whole.Lower.Upper != 0)
            throw new OverflowException();

        UInt64 magnitude = whole.Lower.Lower;
        if (negative)
        {
            if (magnitude > 9223372036854775808)
                throw new OverflowException();

            return magnitude == 9223372036854775808? -9223372036854775807 - 1 : -(Int64)magnitude;
        }

        if (magnitude > 9223372036854775807)
            throw new OverflowException();

        return (Int64)magnitude;
    }

    public static explicit operator Int32(Decimal value)
    {
        Int64 number = (Int64)value;
        if (number < -2147483648 || number > 2147483647)
            throw new OverflowException();

        return (Int32)number;
    }

    public static explicit operator Int16(Decimal value)
    {
        Int64 number = (Int64)value;
        if (number < -32768 || number > 32767)
            throw new OverflowException();

        return (Int16)number;
    }

    public static explicit operator Int8(Decimal value)
    {
        Int64 number = (Int64)value;
        if (number < -128 || number > 127)
            throw new OverflowException();

        return (Int8)number;
    }

    public static explicit operator UInt64(Decimal value)
    {
        UInt256 whole = __Integer(value);

        if ((value.IsNegative && !value.IsZero && !whole.IsZero) || whole.Upper != UInt128.Zero || whole.Lower.Upper != 0)
            throw new OverflowException();

        return whole.Lower.Lower;
    }

    public static explicit operator UInt32(Decimal value)
    {
        UInt64 number = (UInt64)value;
        if (number > 4294967295)
            throw new OverflowException();

        return (UInt32)number;
    }

    public static explicit operator UInt16(Decimal value)
    {
        UInt64 number = (UInt64)value;
        if (number > 65535)
            throw new OverflowException();

        return (UInt16)number;
    }

    public static explicit operator UInt8(Decimal value)
    {
        UInt64 number = (UInt64)value;
        if (number > 255)
            throw new OverflowException();

        return (UInt8)number;
    }

    // The magnitude of the integer part.
    private static UInt256 __Integer(Decimal value) => value.__Magnitude() / __pow10[value.Scale];

    public static Double ToDouble(Decimal value) => (Double)value;

    public static Single ToSingle(Decimal value) => (Single)value;

    public static Int32 ToInt32(Decimal value) => (Int32)Round(value);

    public static Int64 ToInt64(Decimal value) => (Int64)Round(value);

    ////////// ////////// ////////// ////////// //////////
    // The text

    // 12.50: the digits, the point at the scale.
    public String ToString()
    {
        String digits = __Magnitude().ToString();
        Int32 scale = Scale;

        if (scale > 0)
        {
            digits = digits.PadLeft(scale + 1, '0');
            digits = digits.Substring(0, digits.Length - scale) + "." + digits.Substring(digits.Length - scale);
        }

        return IsNegative && !IsZero? "-" + digits : digits;
    }

    // "G" (as ToString), "F" and "N" with the digits after the point (F2: 1234.50, N2: 1,234.50); the number is rounded away from zero.
    public String ToString(String? format)
    {
        if (format == null || format.Length == 0 || format == "G" || format == "g")
            return ToString();

        Char kind = format[0];
        if (kind != 'F' && kind != 'f' && kind != 'N' && kind != 'n')
            throw new FormatException("The format of a decimal is G, F or N.");

        Int32 decimals = 2;
        if (format.Length > 1)
        {
            if (!Int32.TryParse(format.Substring(1), out decimals) || decimals < 0 || decimals > 99)
                throw new FormatException("The format of a decimal is G, F or N.");
        }

        // The digits that are after the point: the number is rounded to them (away from zero), or zeros are added.
        Decimal value = this;
        if (decimals < value.Scale)
        {
            Int32 limited = decimals > 28? 28 : decimals;
            value = Round(value, limited, MidpointRounding.AwayFromZero);
        }

        String text = value.ToString();
        String integer = text, fraction = "";
        Int32 point = text.IndexOf('.');

        if (point >= 0)
        {
            integer = text.Substring(0, point);
            fraction = text.Substring(point + 1);
        }

        fraction = fraction.PadRight(decimals, '0');

        Boolean negative = integer.Length > 0 && integer[0] == '-';
        if (negative)
            integer = integer.Substring(1);

        if (kind == 'N' || kind == 'n')
        {
            String grouped = "";
            Int32 count = 0;

            for (Int32 k = integer.Length - 1; k >= 0; k--)
            {
                if (count > 0 && count % 3 == 0)
                    grouped = "," + grouped;

                grouped = integer[k].ToString() + grouped;
                count++;
            }

            integer = grouped;
        }

        String result = decimals > 0? integer + "." + fraction : integer;
        return negative? "-" + result : result;
    }

    public String ToString(String? format, IFormatProvider? provider) => ToString(format);

    public static Decimal Parse(String text)
    {
        Decimal result;
        if (!TryParse(text, out result))
            throw new FormatException("The text is not a decimal number.");

        return result;
    }

    // The digits with a point, a sign, white spaces around, and an exponent (1.5e3); false for the others and when the number does not fit.
    // The digits after the 28th place of the point are rounded.
    public static Boolean TryParse(String? text, out Decimal result)
    {
        result = Zero;
        if (text == null)
            return false;

        Int32 position = 0, length = text.Length;
        while (position < length && Char.IsWhiteSpace(text[position]))
            position++;

        Boolean negative = false;
        if (position < length && (text[position] == '-' || text[position] == '+'))
        {
            negative = text[position] == '-';
            position++;
        }

        UInt256 mantissa = UInt256.Zero;
        UInt256 ten = (UInt256)(UInt64)10;
        Int32 scale = 0, digits = 0;
        Boolean point = false;

        while (position < length)
        {
            Char c = text[position];

            if (c == '.' && !point)
            {
                point = true;
            }
            else if (c >= '0' && c <= '9')
            {
                // The digits that cannot be in the number: the integer part is too large, or the fraction has more than 57 digits.
                if (digits >= 75)
                    return false;

                mantissa = mantissa * ten + (UInt256)(UInt64)(c - '0');
                digits++;

                if (point)
                    scale++;
            }
            else
            {
                break;
            }

            position++;
        }

        if (digits == 0)
            return false;

        // The exponent: 1.5e3.
        Int32 exponent = 0;
        if (position < length && (text[position] == 'e' || text[position] == 'E'))
        {
            position++;

            Boolean exponentNegative = false;
            if (position < length && (text[position] == '-' || text[position] == '+'))
            {
                exponentNegative = text[position] == '-';
                position++;
            }

            Int32 exponentDigits = 0;
            while (position < length && text[position] >= '0' && text[position] <= '9' && exponent < 1000)
            {
                exponent = exponent * 10 + (text[position] - '0');
                exponentDigits++;
                position++;
            }

            if (exponentDigits == 0)
                return false;

            if (exponentNegative)
                exponent = -exponent;
        }

        while (position < length && Char.IsWhiteSpace(text[position]))
            position++;

        if (position != length)
            return false;

        scale = scale - exponent;

        // A negative scale: the number is multiplied by 10 ^ -scale.
        if (scale < 0)
        {
            if (-scale > 57 || mantissa.IsZero)
            {
                if (!mantissa.IsZero)
                    return false;

                scale = 0;
            }
            else
            {
                UInt256 factor = __pow10[-scale];
                UInt256 scaled = mantissa * factor;

                if (scaled / factor != mantissa)
                    return false;

                mantissa = scaled;
                scale = 0;
            }
        }

        // A scale that is too large: the number is zero (more than 28 places) or it is rounded.
        if (scale > 85)
        {
            result = Zero;
            return true;
        }

        try
        {
            result = __Pack(mantissa, negative, scale);
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }
}

////////// ////////// ////////// ////////// //////////

/// <summary>The literal 1.5m: the compiler writes DecimalLiteral.Of("1.5").</summary>
public static class DecimalLiteral
{
    public static Decimal Of(String text) => Decimal.Parse(text);
}
