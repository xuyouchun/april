/*
 *  System.dll
 *
 *  Convert: the conversions of the numbers and of the text (the numbers in a base, base 64, hexadecimal).
 */

////////// ////////// ////////// ////////// //////////

public static class Convert
{
    ////////// ////////// ////////// ////////// //////////
    // Text to a number, and the other way (the Parse of the types)

    public static Boolean ToBoolean(String value) => Boolean.Parse(value);

    public static Int32 ToInt32(String value) => Int32.Parse(value);

    public static Int64 ToInt64(String value) => Int64.Parse(value);

    public static UInt32 ToUInt32(String value) => UInt32.Parse(value);

    public static UInt64 ToUInt64(String value) => UInt64.Parse(value);

    public static Double ToDouble(String value) => Double.Parse(value);

    public static Single ToSingle(String value) => Single.Parse(value);

    public static String ToString(Int32 value) => value.ToString();

    public static String ToString(Int64 value) => value.ToString();

    public static String ToString(Double value) => value.ToString();

    public static String ToString(Boolean value) => value.ToString();

    ////////// ////////// ////////// ////////// //////////
    // The number of a double: it is rounded to the nearest integer (the middle of two integers goes to the even one); an
    // OverflowException when it does not fit.

    public static Int32 ToInt32(Double value)
    {
        Double rounded = Internal.Math_Round(value);
        if (rounded != rounded || rounded < -2147483648.0 || rounded > 2147483647.0)
            throw new OverflowException();

        return (Int32)rounded;
    }

    public static Int64 ToInt64(Double value)
    {
        Double rounded = Internal.Math_Round(value);
        if (rounded != rounded || rounded < -9223372036854775808.0 || rounded >= 9223372036854775808.0)
            throw new OverflowException();

        return (Int64)rounded;
    }

    public static Int32 ToInt32(Boolean value) => value? 1 : 0;

    ////////// ////////// ////////// ////////// //////////
    // The numbers in a base (2 to 36)

    // The digits of the number in the base: "ff" is 255 in the base 16; a negative number has a "-".
    public static String ToString(Int64 value, Int32 toBase)
    {
        if (toBase < 2 || toBase > 36)
            throw new ArgumentException();

        if (value == 0)
            return "0";

        Boolean negative = value < 0;
        UInt64 rest = negative? (UInt64)0 - (UInt64)value : (UInt64)value;
        String digits = "0123456789abcdefghijklmnopqrstuvwxyz";
        String result = "";

        while (rest != 0)
        {
            result = digits[(Int32)(rest % (UInt64)toBase)] + result;
            rest = rest / (UInt64)toBase;
        }

        return negative? "-" + result : result;
    }

    // The number of the digits in the base (the case does not matter); a FormatException for a character that is not a digit.
    public static Int64 ToInt64(String value, Int32 fromBase)
    {
        if (fromBase < 2 || fromBase > 36)
            throw new ArgumentException();

        String text = value.Trim();
        Boolean negative = text.StartsWith('-');
        Int32 start = (negative || text.StartsWith('+'))? 1 : 0;

        if (text.Length == start)
            throw new FormatException();

        UInt64 result = 0;
        for (Int32 k = start; k < text.Length; k++)
        {
            Int32 digit = __DigitOf(text[k]);
            if (digit < 0 || digit >= fromBase)
                throw new FormatException();

            UInt64 next = result * (UInt64)fromBase + (UInt64)digit;
            if (next / (UInt64)fromBase != result && result != 0)
                throw new OverflowException();

            result = next;
        }

        if (negative)
        {
            if (result > 9223372036854775808)
                throw new OverflowException();

            return (Int64)((UInt64)0 - result);
        }

        if (result > 9223372036854775807)
            throw new OverflowException();

        return (Int64)result;
    }

    public static Int32 ToInt32(String value, Int32 fromBase)
    {
        Int64 number = ToInt64(value, fromBase);
        if (number < -2147483648 || number > 2147483647)
            throw new OverflowException();

        return (Int32)number;
    }

    ////////// ////////// ////////// ////////// //////////
    // Hexadecimal and base 64

    // The bytes as two hexadecimal digits each: "0AFF10".
    public static String ToHexString(UInt8[] bytes)
    {
        String digits = "0123456789ABCDEF";
        Char[] chars = new Char[bytes.Length * 2];

        // (the characters are put in an array: `result +=` per byte copies all that is made before, which is quadratic)
        for (Int32 k = 0; k < bytes.Length; k++)
        {
            chars[2 * k] = digits[(Int32)bytes[k] >> 4];
            chars[2 * k + 1] = digits[(Int32)bytes[k] & 15];
        }

        return Internal.String_FromChars(chars, 0, chars.Length);
    }

    // The bytes of the hexadecimal digits (an even count of them).
    public static UInt8[] FromHexString(String text)
    {
        if ((text.Length & 1) != 0)
            throw new FormatException();

        UInt8[] bytes = new UInt8[text.Length / 2];
        for (Int32 k = 0; k < bytes.Length; k++)
        {
            Int32 high = __DigitOf(text[2 * k]), low = __DigitOf(text[2 * k + 1]);
            if (high < 0 || high > 15 || low < 0 || low > 15)
                throw new FormatException();

            bytes[k] = (UInt8)(high * 16 + low);
        }

        return bytes;
    }

    private const String Base64Digits = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

    public static String ToBase64String(UInt8[] bytes)
    {
        // (the characters are put in an array: `result +=` per character copies all that is made before, which is quadratic: a picture of 5 MB took hours)
        Char[] chars = new Char[(bytes.Length + 2) / 3 * 4];
        Int32 n = 0;

        for (Int32 k = 0; k < bytes.Length; k += 3)
        {
            Int32 b0 = (Int32)bytes[k];
            Int32 b1 = k + 1 < bytes.Length? (Int32)bytes[k + 1] : 0;
            Int32 b2 = k + 2 < bytes.Length? (Int32)bytes[k + 2] : 0;
            Int32 group = (b0 << 16) | (b1 << 8) | b2;

            chars[n++] = Base64Digits[(group >> 18) & 63];
            chars[n++] = Base64Digits[(group >> 12) & 63];
            chars[n++] = k + 1 < bytes.Length? Base64Digits[(group >> 6) & 63] : '=';
            chars[n++] = k + 2 < bytes.Length? Base64Digits[group & 63] : '=';
        }

        return Internal.String_FromChars(chars, 0, chars.Length);
    }

    public static UInt8[] FromBase64String(String text)
    {
        if ((text.Length & 3) != 0)
            throw new FormatException();

        Int32 padding = 0;
        if (text.Length > 0 && text[text.Length - 1] == '=')
            padding++;

        if (text.Length > 1 && text[text.Length - 2] == '=')
            padding++;

        UInt8[] bytes = new UInt8[text.Length / 4 * 3 - padding];
        Int32 n = 0;

        for (Int32 k = 0; k < text.Length; k += 4)
        {
            Int32 group = 0;
            for (Int32 j = 0; j < 4; j++)
            {
                Char c = text[k + j];
                Int32 digit = c == '='? 0 : Base64Digits.IndexOf(c);
                if (digit < 0)
                    throw new FormatException();

                group = (group << 6) | digit;
            }

            if (n < bytes.Length)
                bytes[n++] = (UInt8)((group >> 16) & 255);

            if (n < bytes.Length)
                bytes[n++] = (UInt8)((group >> 8) & 255);

            if (n < bytes.Length)
                bytes[n++] = (UInt8)(group & 255);
        }

        return bytes;
    }

    // The value of a digit in the bases up to 36, -1 for a character that is not a digit.
    private static Int32 __DigitOf(Char c)
    {
        if (c >= '0' && c <= '9')
            return (Int32)c - (Int32)'0';

        if (c >= 'a' && c <= 'z')
            return (Int32)c - (Int32)'a' + 10;

        if (c >= 'A' && c <= 'Z')
            return (Int32)c - (Int32)'A' + 10;

        return -1;
    }
}
