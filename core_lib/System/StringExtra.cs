/*
 *  System.dll
 *
 *  More members of String and Char: the comparison that ignores the case, the split with options, the search of any of the
 *  characters, the trim of a character, the join of a collection. (The text is compared by the code of its characters (ordinal): the
 *  library has no cultures.)
 */

////////// ////////// ////////// ////////// //////////

// How two strings are compared.
public enum StringComparison : Int32
{
    // By the code of the characters.
    Ordinal = 0,

    // By the code of the characters, the upper case letters are the lower case ones.
    OrdinalIgnoreCase = 1;
}

// What Split does with the parts.
[Flags]
public enum StringSplitOptions : Int32
{
    None = 0,

    // The parts that are empty are not in the result.
    RemoveEmptyEntries = 1,

    // The spaces around a part are cut.
    TrimEntries = 2;
}

////////// ////////// ////////// ////////// //////////

public partial struct String
{
    // A Half is a number of its own for a text (it has conversions to Single and to Double: the operators of them are both fit).
    public static String operator +(String? a, Half b) => Internal.String_Concat(a, b.ToString());

    public static String operator +(Half a, String? b) => Internal.String_Concat(a.ToString(), b);

    // The order of two strings (a negative number if the first is before the second, 0 if they are equal, a positive number otherwise).
    public static Int32 Compare(String? a, String? b, StringComparison comparison)
    {
        if (a == null || b == null)
            return a == null? (b == null? 0 : -1) : 1;

        if (comparison == StringComparison.OrdinalIgnoreCase)
            return Internal.String_Compare(Internal.String_ToLower(a), Internal.String_ToLower(b));

        return Internal.String_Compare(a, b);
    }

    public static Int32 Compare(String? a, String? b) => Compare(a, b, StringComparison.Ordinal);

    public static Int32 CompareOrdinal(String? a, String? b) => Compare(a, b, StringComparison.Ordinal);

    public Boolean Equals(String? other, StringComparison comparison) => Compare(this, other, comparison) == 0;

    public static Boolean Equals(String? a, String? b, StringComparison comparison) => Compare(a, b, comparison) == 0;

    public Boolean Contains(String value, StringComparison comparison)
        => comparison == StringComparison.Ordinal? Contains(value) : Internal.String_ToLower(this).Contains(Internal.String_ToLower(value));

    public Boolean StartsWith(String value, StringComparison comparison)
        => comparison == StringComparison.Ordinal? StartsWith(value) : Internal.String_ToLower(this).StartsWith(Internal.String_ToLower(value));

    public Boolean EndsWith(String value, StringComparison comparison)
        => comparison == StringComparison.Ordinal? EndsWith(value) : Internal.String_ToLower(this).EndsWith(Internal.String_ToLower(value));

    public Int32 IndexOf(String value, StringComparison comparison)
        => comparison == StringComparison.Ordinal? IndexOf(value) : Internal.String_ToLower(this).IndexOf(Internal.String_ToLower(value));

    public String ToUpperInvariant() => ToUpper();

    public String ToLowerInvariant() => ToLower();

    // The index of the first (last) character that is one of the characters, -1 if there is none.
    public Int32 IndexOfAny(Char[] anyOf)
    {
        for (Int32 k = 0; k < Length; k++)
        {
            if (__IsOneOf(this[k], anyOf))
                return k;
        }

        return -1;
    }

    public Int32 LastIndexOfAny(Char[] anyOf)
    {
        for (Int32 k = Length - 1; k >= 0; k--)
        {
            if (__IsOneOf(this[k], anyOf))
                return k;
        }

        return -1;
    }

    // The index of the last character (string) that is at the start index, or before it.
    public Int32 LastIndexOf(Char value, Int32 startIndex)
    {
        for (Int32 k = (startIndex < Length? startIndex : Length - 1); k >= 0; k--)
        {
            if (this[k] == value)
                return k;
        }

        return -1;
    }

    // The number of the characters that equal the value.
    public Int32 Count(Char value)
    {
        Int32 count = 0;
        for (Int32 k = 0; k < Length; k++)
        {
            if (this[k] == value)
                count++;
        }

        return count;
    }

    // The string without the character at the start (the end, both).
    public String Trim(Char c) => TrimStart(c).TrimEnd(c);

    public String TrimStart(Char c)
    {
        Int32 k = 0;
        while (k < Length && this[k] == c)
            k++;

        return Substring(k);
    }

    public String TrimEnd(Char c)
    {
        Int32 n = Length;
        while (n > 0 && this[n - 1] == c)
            n--;

        return Substring(0, n);
    }

    // The string without the characters of the array at the start (the end, both).
    public String Trim(Char[] trimChars) => TrimStart(trimChars).TrimEnd(trimChars);

    public String TrimStart(Char[] trimChars)
    {
        Int32 k = 0;
        while (k < Length && __IsOneOf(this[k], trimChars))
            k++;

        return Substring(k);
    }

    public String TrimEnd(Char[] trimChars)
    {
        Int32 n = Length;
        while (n > 0 && __IsOneOf(this[n - 1], trimChars))
            n--;

        return Substring(0, n);
    }

    // The parts that the separators (each of the characters) split the string into.
    public String[] Split(Char[] separators) => Split(separators, StringSplitOptions.None);

    public String[] Split(Char[] separators, StringSplitOptions options)
    {
        Collections.List<String> parts = new Collections.List<String>();
        Int32 begin = 0;

        for (Int32 k = 0; k <= Length; k++)
        {
            if (k == Length || __IsOneOf(this[k], separators))
            {
                __AddPart(parts, Substring(begin, k - begin), options);
                begin = k + 1;
            }
        }

        return parts.ToArray();
    }

    public String[] Split(Char separator, StringSplitOptions options) => Split(new Char[] { separator }, options);

    public String[] Split(String separator, StringSplitOptions options)
    {
        String[] raw = Split(separator);
        if (options == StringSplitOptions.None)
            return raw;

        Collections.List<String> parts = new Collections.List<String>();
        for (Int32 k = 0; k < raw.Length; k++)
            __AddPart(parts, raw[k], options);

        return parts.ToArray();
    }

    // The strings of a collection, with the separator between them.
    public static String Join(String separator, Collections.IEnumerable<String> values)
    {
        Text.StringBuilder result = new Text.StringBuilder();
        Collections.IEnumerator<String> enumerator = values.GetEnumerator();
        Boolean first = true;

        while (enumerator.MoveNext())
        {
            if (!first)
                result.Append(separator);

            result.Append(enumerator.Current);
            first = false;
        }

        return result.ToString();
    }

    public static String Join(Char separator, String[] values) => Join(separator.ToString(), values);

    // The strings one after the other.
    public static String Concat(String[] values) => Join("", values);

    private static Boolean __IsOneOf(Char c, Char[] chars)
    {
        for (Int32 k = 0; k < chars.Length; k++)
        {
            if (chars[k] == c)
                return true;
        }

        return false;
    }

    private static Void __AddPart(Collections.List<String> parts, String part, StringSplitOptions options)
    {
        String value = (((Int32)options) & 2) != 0? part.Trim() : part;

        if ((((Int32)options) & 1) != 0 && value.Length == 0)
            return;

        parts.Add(value);
    }
}

////////// ////////// ////////// ////////// //////////

public partial struct Char
{
    public static Boolean IsControl(Char c) => c < ' ' || (c >= '\u007F' && c < ' ');

    public static Boolean IsAscii(Char c) => c < '\u0080';

    public static Boolean IsAsciiDigit(Char c) => c >= '0' && c <= '9';

    public static Boolean IsAsciiLetter(Char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

    public static Boolean IsAsciiHexDigit(Char c) => IsAsciiDigit(c) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

    public static Boolean IsNumber(Char c)
    {
        Globalization.UnicodeCategory category = GetUnicodeCategory(c);
        return category == Globalization.UnicodeCategory.DecimalDigitNumber || category == Globalization.UnicodeCategory.LetterNumber
            || category == Globalization.UnicodeCategory.OtherNumber;
    }

    public static Boolean IsPunctuation(Char c)
    {
        Int32 category = (Int32)GetUnicodeCategory(c);
        return category >= 18 && category <= 24;
    }

    public static Boolean IsSymbol(Char c)
    {
        Int32 category = (Int32)GetUnicodeCategory(c);
        return category >= 25 && category <= 28;
    }

    public static Boolean IsSeparator(Char c)
    {
        Int32 category = (Int32)GetUnicodeCategory(c);
        return category >= 11 && category <= 13;
    }

    // Whether the character is in the range, the limits are in it.
    public static Boolean IsBetween(Char c, Char minInclusive, Char maxInclusive) => c >= minInclusive && c <= maxInclusive;

    // The value of a digit (0 to 9), -1 if the character is not one of the digits '0' to '9'.
    public static Double GetNumericValue(Char c) => c >= '0' && c <= '9'? (Double)((Int32)c - (Int32)'0') : -1.0;

    // The value of a hexadecimal digit (0 to 15), -1 for a character that is not one.
    public static Int32 HexValue(Char c)
    {
        if (c >= '0' && c <= '9')
            return (Int32)c - (Int32)'0';

        if (c >= 'a' && c <= 'f')
            return (Int32)c - (Int32)'a' + 10;

        if (c >= 'A' && c <= 'F')
            return (Int32)c - (Int32)'A' + 10;

        return -1;
    }

    // The code point of a pair of surrogates (the high one first).
    public static Int32 ConvertToUtf32(Char highSurrogate, Char lowSurrogate)
    {
        if (!IsHighSurrogate(highSurrogate) || !IsLowSurrogate(lowSurrogate))
            throw new ArgumentException();

        return (((Int32)highSurrogate - 0xD800) << 10) + ((Int32)lowSurrogate - 0xDC00) + 0x10000;
    }

    // The text of a code point: one character, or the pair of surrogates when it is over 0xFFFF.
    public static String ConvertFromUtf32(Int32 utf32)
    {
        if (utf32 < 0 || utf32 > 0x10FFFF || (utf32 >= 0xD800 && utf32 <= 0xDFFF))
            throw new OutOfRangeException();

        if (utf32 < 0x10000)
            return ((Char)utf32).ToString();

        Int32 offset = utf32 - 0x10000;
        Char high = (Char)(0xD800 + (offset >> 10));
        Char low = (Char)(0xDC00 + (offset & 0x3FF));

        return high.ToString() + low.ToString();
    }
}
