/*
 *  System.dll
 *
 *  Guid: a 128 bit identifier.
 */

////////// ////////// ////////// ////////// //////////

// A 128 bit identifier, written as 32 hexadecimal digits: "6f9619ff-8b86-d011-b42d-00c04fc964ff" (the format "D", the default),
// "N" (no hyphens), "B" (in braces), "P" (in parentheses). NewGuid makes a random one (version 4); the numbers are not for security.
public struct Guid : IComparable<Guid>, IEquatable<Guid>, IEquality, IStringable, Numerics.IComparisonOperators<Guid, Guid, Boolean>
{
    // The guid of 16 bytes, in the order of the text (the first four are the first group, big endian).
    public Guid(UInt8[] bytes)
    {
        if (bytes == null || bytes.Length != 16)
            throw new ArgumentException();

        UInt64 high = 0, low = 0;
        for (Int32 k = 0; k < 8; k++)
        {
            high = (high << 8) | (UInt64)bytes[k];
            low = (low << 8) | (UInt64)bytes[8 + k];
        }

        __high = high;
        __low = low;
    }

    private Guid(UInt64 high, UInt64 low)
    {
        __high = high;
        __low = low;
    }

    // The guid of all zeros.
    public static Guid Empty => new Guid((UInt64)0, (UInt64)0);

    // A new random guid.
    public static Guid NewGuid()
    {
        Random random = __Random();
        UInt64 high = random.NextUInt64(), low = random.NextUInt64();

        // The version 4 (random), and the variant of the standard.
        high = (high & 18446744073709490175) | 16384;
        low = (low & 4611686018427387903) | 9223372036854775808;

        return new Guid(high, low);
    }

    public Boolean IsEmpty => __high == 0 && __low == 0;

    public UInt8[] ToByteArray()
    {
        UInt8[] bytes = new UInt8[16];

        for (Int32 k = 0; k < 8; k++)
        {
            bytes[k] = (UInt8)((__high >> (56 - 8 * k)) & 255);
            bytes[8 + k] = (UInt8)((__low >> (56 - 8 * k)) & 255);
        }

        return bytes;
    }

    public Int32 CompareTo(Guid other)
    {
        if (__high != other.__high)
            return __high < other.__high? -1 : 1;

        return __low < other.__low? -1 : (__low > other.__low? 1 : 0);
    }

    public Boolean Equals(Guid other) => __high == other.__high && __low == other.__low;

    public Boolean Equals(Object? obj) => obj is Guid && Equals((Guid)obj);

    public Int32 GetHashCode() => (Int32)(__high ^ (__high >> 32) ^ __low ^ (__low >> 32));

    public static Boolean operator ==(Guid left, Guid right) => left.__high == right.__high && left.__low == right.__low;

    public static Boolean operator !=(Guid left, Guid right) => !(left == right);

    public static Boolean operator <(Guid left, Guid right) => left.CompareTo(right) < 0;

    public static Boolean operator >(Guid left, Guid right) => left.CompareTo(right) > 0;

    public static Boolean operator <=(Guid left, Guid right) => left.CompareTo(right) <= 0;

    public static Boolean operator >=(Guid left, Guid right) => left.CompareTo(right) >= 0;

    public String ToString() => ToString("D");

    // The text in the format: "D" (the default), "N", "B" or "P" (the digits are lower case).
    public String ToString(String? format)
    {
        String digits = __Hex(__high, 16) + __Hex(__low, 16);
        String f = format == null || format.Length == 0? "D" : format.ToUpper();

        if (f == "N")
            return digits;

        String grouped = digits.Substring(0, 8) + "-" + digits.Substring(8, 4) + "-" + digits.Substring(12, 4) + "-"
                       + digits.Substring(16, 4) + "-" + digits.Substring(20, 12);

        if (f == "D")
            return grouped;

        if (f == "B")
            return "{" + grouped + "}";

        if (f == "P")
            return "(" + grouped + ")";

        throw new FormatException();
    }

    // The guid of a text in the format "D", "N", "B" or "P": FormatException.
    public static Guid Parse(String text)
    {
        Guid result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out Guid result)
    {
        result = Empty;
        if (text == null)
            return false;

        String s = text.Trim();

        if (s.Length >= 2 && ((s[0] == '{' && s[s.Length - 1] == '}') || (s[0] == '(' && s[s.Length - 1] == ')')))
            s = s.Substring(1, s.Length - 2);

        // The groups of the format D, or nothing.
        if (s.Length == 36)
        {
            if (s[8] != '-' || s[13] != '-' || s[18] != '-' || s[23] != '-')
                return false;

            s = s.Substring(0, 8) + s.Substring(9, 4) + s.Substring(14, 4) + s.Substring(19, 4) + s.Substring(24, 12);
        }

        if (s.Length != 32)
            return false;

        UInt64 high = 0, low = 0;
        for (Int32 k = 0; k < 32; k++)
        {
            Int32 digit = __DigitOf(s[k]);
            if (digit < 0)
                return false;

            if (k < 16)
                high = (high << 4) | (UInt64)digit;
            else
                low = (low << 4) | (UInt64)digit;
        }

        result = new Guid(high, low);
        return true;
    }

    private static Int32 __DigitOf(Char c)
    {
        if (c >= '0' && c <= '9')
            return (Int32)c - (Int32)'0';

        if (c >= 'a' && c <= 'f')
            return (Int32)c - (Int32)'a' + 10;

        if (c >= 'A' && c <= 'F')
            return (Int32)c - (Int32)'A' + 10;

        return -1;
    }

    private static String __Hex(UInt64 value, Int32 count)
    {
        String digits = "0123456789abcdef";
        String result = "";

        for (Int32 k = count - 1; k >= 0; k--)
            result += digits[(Int32)((value >> (4 * k)) & 15)];

        return result;
    }

    // The generator of NewGuid: seeded by the time, and by the number of the guids that were made.
    private static Random __Random()
    {
        if (__random == null)
            __random = new Random();

        return __random;
    }

    private static Random? __random;

    private UInt64 __high;
    private UInt64 __low;
}
