/*
 *  System.dll
 *
 *  WebUtility: the encoding of the text for the addresses and for HTML. Uri.EscapeDataString and Uri.UnescapeDataString are the same
 *  percent encoding as UrlEncode (a space is %20, not +).
 */

namespace Net;

using Collections;
using Text;

////////// ////////// ////////// ////////// //////////

public static class WebUtility
{
    // ---- The addresses

    // The text with the characters that an address does not take as %XX of their UTF-8 bytes; a space is +. The letters, the digits and - _ . ! * ( )
    // are kept.
    public static String UrlEncode(String? value)
    {
        if (value == null)
            return null;

        return __PercentEncode(value, "-_.!*()", true);
    }

    // The bytes as %XX (the same characters are kept).
    public static UInt8[] UrlEncodeToBytes(UInt8[] value, Int32 offset, Int32 count)
    {
        String text = Encoding.UTF8.GetString(value, offset, count);
        return Encoding.UTF8.GetBytes(UrlEncode(text));
    }

    // The text that the %XX (and +, a space) of the encoded one say.
    public static String UrlDecode(String? encoded)
    {
        if (encoded == null)
            return null;

        return __PercentDecode(encoded, true);
    }

    // ---- HTML

    // The text with & < > " ' as the entities that HTML has for them.
    public static String HtmlEncode(String? value)
    {
        if (value == null)
            return null;

        StringBuilder builder = new StringBuilder();

        for (Int32 i = 0; i < value.Length; i++)
        {
            Char c = value[i];

            switch (c)
            {
                case '&':
                    builder.Append("&amp;");
                    break;

                case '<':
                    builder.Append("&lt;");
                    break;

                case '>':
                    builder.Append("&gt;");
                    break;

                case '"':
                    builder.Append("&quot;");
                    break;

                case '\'':
                    builder.Append("&#39;");
                    break;

                default:
                    builder.Append(c);
                    break;
            }
        }

        return builder.ToString();
    }

    // The text with the entities (&amp; &lt; &gt; &quot; &apos; &nbsp; and the numbers &#65; &#x41;) as the characters that they are. An
    // entity that is not known is left as it is.
    public static String HtmlDecode(String? value)
    {
        if (value == null)
            return null;

        if (value.IndexOf('&') < 0)
            return value;

        StringBuilder builder = new StringBuilder();
        Int32 i = 0;

        while (i < value.Length)
        {
            Char c = value[i];
            Int32 end;

            if (c != '&' || (end = value.IndexOf(';', i + 1)) < 0 || end - i > 10)
            {
                builder.Append(c);
                i++;
                continue;
            }

            String name = value.Substring(i + 1, end - i - 1);
            String? decoded = __Entity(name);

            if (decoded == null)
            {
                builder.Append(c);
                i++;
                continue;
            }

            builder.Append(decoded);
            i = end + 1;
        }

        return builder.ToString();
    }

    private static String? __Entity(String name)
    {
        switch (name)
        {
            case "amp":
                return "&";

            case "lt":
                return "<";

            case "gt":
                return ">";

            case "quot":
                return "\"";

            case "apos":
                return "'";

            case "nbsp":
                return " ";

            default:
                break;
        }

        if (name.Length < 2 || name[0] != '#')
            return null;

        Int64 code = 0;
        Int32 start = 1;
        Int64 radix = 10;

        if (name[1] == 'x' || name[1] == 'X')
        {
            start = 2;
            radix = 16;
        }

        if (start >= name.Length)
            return null;

        for (Int32 k = start; k < name.Length; k++)
        {
            Int32 digit = __Digit(name[k]);
            if (digit < 0 || digit >= radix)
                return null;

            code = code * radix + digit;
        }

        if (code <= 0 || code > 0x10FFFF || (code >= 0xD800 && code <= 0xDFFF))
            return null;

        return Char.ConvertFromUtf32((Int32)code);
    }

    // ---- The percent encoding (Uri and WebUtility)

    // The text, the characters that are not the letters, the digits, `keep` (and ~ when it is not a form) as %XX of their UTF-8 bytes.
    internal static String __PercentEncode(String value, String keep, Boolean space_is_plus)
    {
        StringBuilder builder = new StringBuilder();
        UInt8[] bytes = Encoding.UTF8.GetBytes(value);

        for (Int32 i = 0; i < bytes.Length; i++)
        {
            Int32 b = bytes[i];
            Boolean safe = (b >= 'a' && b <= 'z') || (b >= 'A' && b <= 'Z') || (b >= '0' && b <= '9')
                            || (b < 128 && keep.IndexOf((Char)b) >= 0);

            if (safe)
            {
                builder.Append((Char)b);
            }
            else if (b == ' ' && space_is_plus)
            {
                builder.Append('+');
            }
            else
            {
                builder.Append('%');
                builder.Append("0123456789ABCDEF"[b >> 4]);
                builder.Append("0123456789ABCDEF"[b & 15]);
            }
        }

        return builder.ToString();
    }

    // The text that the %XX say (the bytes are UTF-8); + is a space when `plus_is_space`. A % that is not followed by two hexadecimal digits is
    // left as it is.
    internal static String __PercentDecode(String value, Boolean plus_is_space)
    {
        if (value.IndexOf('%') < 0 && (!plus_is_space || value.IndexOf('+') < 0))
            return value;

        List<UInt8> bytes = new List<UInt8>();

        for (Int32 i = 0; i < value.Length; i++)
        {
            Char c = value[i];

            if (c == '%' && i + 2 < value.Length && __Digit(value[i + 1]) >= 0 && __Digit(value[i + 1]) < 16
                    && __Digit(value[i + 2]) >= 0 && __Digit(value[i + 2]) < 16)
            {
                bytes.Add((UInt8)(__Digit(value[i + 1]) * 16 + __Digit(value[i + 2])));
                i += 2;
            }
            else if (c == '+' && plus_is_space)
            {
                bytes.Add((UInt8)' ');
            }
            else
            {
                UInt8[] encoded = Encoding.UTF8.GetBytes(c.ToString());

                // A surrogate pair is one character of four bytes.
                if (Char.IsHighSurrogate(c) && i + 1 < value.Length && Char.IsLowSurrogate(value[i + 1]))
                {
                    encoded = Encoding.UTF8.GetBytes(value.Substring(i, 2));
                    i++;
                }

                for (Int32 k = 0; k < encoded.Length; k++)
                    bytes.Add(encoded[k]);
            }
        }

        return Encoding.UTF8.GetString(bytes.ToArray());
    }

    // The value of a hexadecimal digit, -1 when it is not one.
    internal static Int32 __Digit(Char c)
    {
        if (c >= '0' && c <= '9')
            return c - '0';

        if (c >= 'a' && c <= 'f')
            return c - 'a' + 10;

        if (c >= 'A' && c <= 'F')
            return c - 'A' + 10;

        return -1;
    }
}
