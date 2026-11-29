/*
 *  System.dll
 *
 *  JavaScriptEncoder: what the JSON writers escape in a string.
 */

namespace Text.Encodings.Web;

////////// ////////// ////////// ////////// //////////

// The escapes of a string of JSON. The control characters, the quotation mark and the backslash are always escaped; the encoder says which of the
// others are (\uXXXX). Default: everything that is not ASCII, and the characters that HTML cares about (< > & ' + ` "). UnsafeRelaxedJsonEscaping:
// only what JSON needs.
public abstract class JavaScriptEncoder
{
    // Whether the character (a code point) is written as an escape.
    public abstract Boolean WillEncode(Int32 codePoint);

    // The most characters that a character is written as: \uXXXX\uXXXX of a pair of surrogates, 12.
    public Int32 MaxOutputCharactersPerInputCharacter => 12;

    // The escaped string (no quotation marks around it).
    public String Encode(String value)
    {
        StringBuilder sb = new StringBuilder();
        EncodeTo(value, sb);
        return sb.ToString();
    }

    public static JavaScriptEncoder Default => new JsonDefaultEncoder();

    public static JavaScriptEncoder UnsafeRelaxedJsonEscaping => new JsonRelaxedEncoder();

    // ---- The text

    // Where the quotation mark is the short escape \" (the relaxed encoder) or " (the default one, that is safe in HTML).
    internal abstract Boolean ShortQuote { get; }

    internal Void EncodeTo(String value, StringBuilder sb)
    {
        for (Int32 k = 0; k < value.Length; k++)
        {
            Char c = value[k];

            switch (c)
            {
                case '"':
                    sb.Append(ShortQuote ? "\\\"" : "\\u0022");
                    continue;

                case '\\':
                    sb.Append("\\\\");
                    continue;

                case '\n':
                    sb.Append("\\n");
                    continue;

                case '\r':
                    sb.Append("\\r");
                    continue;

                case '\t':
                    sb.Append("\\t");
                    continue;

                case '\b':
                    sb.Append("\\b");
                    continue;

                case '\f':
                    sb.Append("\\f");
                    continue;

                default:
                    break;
            }

            if (c < ' ')
            {
                __AppendUnicode(sb, c);
                continue;
            }

            if (Char.IsHighSurrogate(c) && k + 1 < value.Length && Char.IsLowSurrogate(value[k + 1]))
            {
                Int32 point = 0x10000 + (((Int32)c - 0xD800) << 10) + ((Int32)value[k + 1] - 0xDC00);

                if (WillEncode(point))
                {
                    __AppendUnicode(sb, c);
                    __AppendUnicode(sb, value[k + 1]);
                }
                else
                {
                    sb.Append(c);
                    sb.Append(value[k + 1]);
                }

                k++;
                continue;
            }

            if (Char.IsSurrogate(c) || WillEncode((Int32)c))
                __AppendUnicode(sb, c);
            else
                sb.Append(c);
        }
    }

    private static Void __AppendUnicode(StringBuilder sb, Char c)
    {
        String digits = "0123456789ABCDEF";
        Int32 n = (Int32)c;
        sb.Append("\\u");
        sb.Append(digits[(n >> 12) & 15]);
        sb.Append(digits[(n >> 8) & 15]);
        sb.Append(digits[(n >> 4) & 15]);
        sb.Append(digits[n & 15]);
    }
}

internal class JsonDefaultEncoder : JavaScriptEncoder
{
    internal override Boolean ShortQuote => false;

    public override Boolean WillEncode(Int32 codePoint)
    {
        if (codePoint < 0x20 || codePoint > 0x7E)
            return true;

        switch ((Char)codePoint)
        {
            case '"':
            case '&':
            case '\'':
            case '+':
            case '<':
            case '>':
            case '\\':
            case '`':
                return true;

            default:
                return false;
        }
    }
}

internal class JsonRelaxedEncoder : JavaScriptEncoder
{
    internal override Boolean ShortQuote => true;

    // The characters that JSON has to escape are written by the encoder; the others are as they are (the control characters are escaped
    // there; the 0x7F and the line separators U+2028 and U+2029 are escaped too).
    public override Boolean WillEncode(Int32 codePoint)
    {
        return codePoint < 0x20 || codePoint == 0x7F || codePoint == 0x2028 || codePoint == 0x2029 || codePoint == '"' || codePoint == '\\';
    }
}
