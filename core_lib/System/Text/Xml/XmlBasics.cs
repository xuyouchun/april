/*
 *  System.dll
 *
 *  The enums, the exception and the settings of System.Text.Xml.
 */

namespace Text.Xml;

using Text;

////////// ////////// ////////// ////////// //////////

// The kind of a node that a reader reads or a document holds (the numbers are those of .NET).
public enum XmlNodeType
{
    None = 0,
    Element = 1,
    Attribute = 2,
    Text = 3,
    CDATA = 4,
    EntityReference = 5,
    Entity = 6,
    ProcessingInstruction = 7,
    Comment = 8,
    Document = 9,
    DocumentType = 10,
    DocumentFragment = 11,
    Notation = 12,
    Whitespace = 13,
    SignificantWhitespace = 14,
    EndElement = 15,
    EndEntity = 16,
    XmlDeclaration = 17
}

// Where a reader is.
public enum ReadState
{
    Initial = 0,
    Interactive = 1,
    Error = 2,
    EndOfFile = 3,
    Closed = 4
}

// Where a writer is.
public enum WriteState
{
    Start = 0,
    Prolog = 1,
    Element = 2,
    Attribute = 3,
    Content = 4,
    Closed = 5,
    Error = 6
}

// What a reader does with a document type declaration: it is an error (the default), it is skipped, or its entities are used.
public enum DtdProcessing
{
    Prohibit = 0,
    Ignore = 1,
    Parse = 2
}

// How the white space is handled by a document (xml:space).
public enum XmlSpace
{
    None = 0,
    Default = 1,
    Preserve = 2
}

////////// ////////// ////////// ////////// //////////

// A text is not well formed XML, or an XML operation is not valid. The message has the line and the position when they are known.
public class XmlException : SystemException
{
    public XmlException() : base("An XML error occurred.") { }

    public XmlException(String? message) : base(message) { }

    public XmlException(String message, Int32 lineNumber, Int32 linePosition)
        : base(message + " Line " + lineNumber + ", position " + linePosition + ".")
    {
        __lineNumber = lineNumber;
        __linePosition = linePosition;
    }

    // The line of the error, 0 when it is not known (the first line is 1).
    public Int32 LineNumber => __lineNumber;

    // The position in the line of the error, 0 when it is not known (the first character is 1).
    public Int32 LinePosition => __linePosition;

    private Int32 __lineNumber;
    private Int32 __linePosition;
}

////////// ////////// ////////// ////////// //////////

// The conversions between the XML names and values and the types: the names are checked and encoded, the values are those of the schema
// (true/false, INF, NaN ...).
public static class XmlConvert
{
    // Whether the character is one of those that a name starts with (the surrogates are those of the characters of the planes
    // 1 to 14 that are names, a pair of them is accepted).
    public static Boolean IsStartNameChar(Char c)
    {
        Int32 n = (Int32)c;

        if (n < 0x80)
            return (n >= 97 && n <= 122) || (n >= 65 && n <= 90) || n == 95 || n == 58;

        return (n >= 0xC0 && n <= 0xD6) || (n >= 0xD8 && n <= 0xF6) || (n >= 0xF8 && n <= 0x2FF) || (n >= 0x370 && n <= 0x37D)
            || (n >= 0x37F && n <= 0x1FFF) || (n >= 0x200C && n <= 0x200D) || (n >= 0x2070 && n <= 0x218F) || (n >= 0x2C00 && n <= 0x2FEF)
            || (n >= 0x3001 && n <= 0xD7FF) || (n >= 0xD800 && n <= 0xDFFF) || (n >= 0xF900 && n <= 0xFDCF) || (n >= 0xFDF0 && n <= 0xFFFD);
    }

    // Whether the character is one of those that a name has.
    public static Boolean IsNameChar(Char c)
    {
        Int32 n = (Int32)c;

        if (n < 0x80)
            return (n >= 97 && n <= 122) || (n >= 65 && n <= 90) || (n >= 48 && n <= 57) || n == 95 || n == 58 || n == 45 || n == 46;

        return n == 0xB7 || (n >= 0x300 && n <= 0x36F) || (n >= 0x203F && n <= 0x2040) || IsStartNameChar(c);
    }

    // The same without the colon (the name has no prefix).
    public static Boolean IsStartNCNameChar(Char c) => c != ':' && IsStartNameChar(c);

    public static Boolean IsNCNameChar(Char c) => c != ':' && IsNameChar(c);

    // Whether the character is allowed in a document (the surrogates are checked by the pair, see VerifyXmlChars).
    public static Boolean IsXmlChar(Char c)
    {
        Int32 n = (Int32)c;
        return n >= 0x20 ? (n != 0xFFFE && n != 0xFFFF) : (n == 9 || n == 10 || n == 13);
    }

    public static Boolean IsWhitespaceChar(Char c) => c == ' ' || c == '\t' || c == '\n' || c == '\r';

    public static Boolean IsWhitespace(String? text)
    {
        if (text == null)
            return true;

        for (Int32 k = 0; k < text.Length; k++)
        {
            if (!IsWhitespaceChar(text[k]))
                return false;
        }

        return true;
    }

    // Whether the text is a name (a name is an XML name, it may have colons), with no colon, or the token of the names.
    public static Boolean IsName(String? text)
    {
        if (text == null || text.Length == 0 || !IsStartNameChar(text[0]))
            return false;

        for (Int32 k = 1; k < text.Length; k++)
        {
            if (!IsNameChar(text[k]))
                return false;
        }

        return true;
    }

    public static Boolean IsNCName(String? text)
    {
        if (!IsName(text))
            return false;

        return text.IndexOf(':') < 0;
    }

    public static Boolean IsNmToken(String? text)
    {
        if (text == null || text.Length == 0)
            return false;

        for (Int32 k = 0; k < text.Length; k++)
        {
            if (!IsNameChar(text[k]))
                return false;
        }

        return true;
    }

    // The name or an exception: XmlException.
    public static String VerifyName(String name)
    {
        if (name == null)
            throw new ArgumentException("name");

        if (name.Length == 0)
            throw new XmlException("The empty string '' is not a valid name.");

        if (!IsName(name))
            throw new XmlException("The '" + name + "' name is not valid.");

        return name;
    }

    public static String VerifyNCName(String name)
    {
        if (name == null)
            throw new ArgumentException("name");

        if (name.Length == 0)
            throw new XmlException("The empty string '' is not a valid local name.");

        if (!IsNCName(name))
            throw new XmlException("The '" + name + "' name is not valid.");

        return name;
    }

    public static String VerifyNMTOKEN(String name)
    {
        if (name == null)
            throw new ArgumentException("name");

        if (!IsNmToken(name))
            throw new XmlException("The '" + name + "' name is not valid.");

        return name;
    }

    // The text, when all its characters are allowed (a pair of surrogates is one character); else an XmlException.
    public static String VerifyXmlChars(String content)
    {
        if (content == null)
            throw new ArgumentException("content");

        Int32 bad = FindInvalidChar(content);
        if (bad >= 0)
            throw new XmlException("'" + __Hex(content[bad]) + "' is an invalid character.");

        return content;
    }

    public static String VerifyWhitespace(String content)
    {
        if (content == null)
            throw new ArgumentException("content");

        if (!IsWhitespace(content))
            throw new XmlException("The string contains an invalid white space character.");

        return content;
    }

    // The index of the first character that a document does not allow (a lone surrogate, a control, U+FFFE, U+FFFF), or -1.
    public static Int32 FindInvalidChar(String text)
    {
        for (Int32 k = 0; k < text.Length; k++)
        {
            Char c = text[k];

            if (Char.IsHighSurrogate(c))
            {
                if (k + 1 < text.Length && Char.IsLowSurrogate(text[k + 1]))
                {
                    k++;
                    continue;
                }

                return k;
            }

            if (Char.IsLowSurrogate(c) || !IsXmlChar(c))
                return k;
        }

        return -1;
    }

    // ---- Names

    // A name made of any text: the characters that a name cannot have are _xHHHH_ (the colon is a character of the name).
    public static String EncodeName(String? name) => __Encode(name, true, false);

    // The same, and the colon is encoded.
    public static String EncodeLocalName(String? name) => __Encode(name, false, false);

    public static String EncodeNmToken(String? name) => __Encode(name, true, true);

    // The text that EncodeName made, back.
    public static String DecodeName(String? name)
    {
        if (name == null || name.IndexOf("_x") < 0)
            return name;

        StringBuilder sb = new StringBuilder();
        Int32 k = 0;

        while (k < name.Length)
        {
            if (name[k] == '_' && k + 1 < name.Length && name[k + 1] == 'x')
            {
                Int32 end = name.IndexOf('_', k + 2);

                if (end == k + 6 || end == k + 10)
                {
                    Int32 value = __ParseHex(name, k + 2, end - k - 2);
                    if (value >= 0)
                    {
                        if (value >= 0x10000)
                        {
                            Int32 v = value - 0x10000;
                            sb.Append((Char)(0xD800 + (v >> 10)));
                            sb.Append((Char)(0xDC00 + (v & 0x3FF)));
                        }
                        else
                        {
                            sb.Append((Char)value);
                        }

                        k = end + 1;
                        continue;
                    }
                }
            }

            sb.Append(name[k]);
            k++;
        }

        return sb.ToString();
    }

    private static String __Encode(String? name, Boolean colon, Boolean token)
    {
        if (name == null || name.Length == 0)
            return name;

        StringBuilder sb = new StringBuilder();

        for (Int32 k = 0; k < name.Length; k++)
        {
            Char c = name[k];

            // A literal _xHHHH_ is encoded too, or it would be decoded.
            if (c == '_' && k + 6 < name.Length && name[k + 1] == 'x' && name[k + 6] == '_' && __ParseHex(name, k + 2, 4) >= 0)
            {
                sb.Append("_x005F_");
                continue;
            }

            Boolean valid = k == 0 && !token ? (colon ? IsStartNameChar(c) : IsStartNCNameChar(c)) : (colon ? IsNameChar(c) : IsNCNameChar(c));

            if (Char.IsHighSurrogate(c) && k + 1 < name.Length && Char.IsLowSurrogate(name[k + 1]))
            {
                // The two characters of a pair are a name character.
                sb.Append(c);
                k++;
                sb.Append(name[k]);
                continue;
            }

            if (valid)
                sb.Append(c);
            else
                sb.Append("_x" + __Hex4((Int32)c) + "_");
        }

        return sb.ToString();
    }

    private static Int32 __ParseHex(String text, Int32 start, Int32 count)
    {
        Int32 value = 0;

        for (Int32 k = 0; k < count; k++)
        {
            Char c = text[start + k];
            Int32 d = c >= '0' && c <= '9' ? c - '0' : (c >= 'a' && c <= 'f' ? c - 'a' + 10 : (c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1));

            if (d < 0)
                return -1;

            value = value * 16 + d;
        }

        return value;
    }

    private static String __Hex4(Int32 value)
    {
        String digits = "0123456789ABCDEF";
        return digits[(value >> 12) & 15].ToString() + digits[(value >> 8) & 15] + digits[(value >> 4) & 15] + digits[value & 15];
    }

    private static String __Hex(Char c) => "0x" + __Hex4((Int32)c);

    // ---- Values

    public static String ToString(Boolean value) => value ? "true" : "false";

    public static String ToString(Int8 value) => value.ToString();

    public static String ToString(UInt8 value) => value.ToString();

    public static String ToString(Int16 value) => value.ToString();

    public static String ToString(UInt16 value) => value.ToString();

    public static String ToString(Int32 value) => value.ToString();

    public static String ToString(UInt32 value) => value.ToString();

    public static String ToString(Int64 value) => value.ToString();

    public static String ToString(UInt64 value) => value.ToString();

    public static String ToString(Char value) => value.ToString();

    public static String ToString(Decimal value) => value.ToString();

    public static String ToString(Single value)
    {
        if (Single.IsNaN(value))
            return "NaN";

        if (Single.IsPositiveInfinity(value))
            return "INF";

        if (Single.IsNegativeInfinity(value))
            return "-INF";

        return value.ToString().Replace("E+", "E");
    }

    public static String ToString(Double value)
    {
        if (Double.IsNaN(value))
            return "NaN";

        if (Double.IsPositiveInfinity(value))
            return "INF";

        if (Double.IsNegativeInfinity(value))
            return "-INF";

        return value.ToString().Replace("E+", "E");
    }

    public static String ToString(DateTime value) => value.ToString("O");

    public static String ToString(TimeSpan value) => value.ToString();

    public static String ToString(Guid value) => value.ToString();

    public static Boolean ToBoolean(String s)
    {
        String t = s.Trim();

        if (t == "true" || t == "1")
            return true;

        if (t == "false" || t == "0")
            return false;

        throw new FormatException("The string '" + s + "' is not a valid Boolean value.");
    }

    public static Int8 ToSByte(String s) => Int8.Parse(s.Trim());

    public static UInt8 ToByte(String s) => UInt8.Parse(s.Trim());

    public static Int16 ToInt16(String s) => Int16.Parse(s.Trim());

    public static UInt16 ToUInt16(String s) => UInt16.Parse(s.Trim());

    public static Int32 ToInt32(String s) => Int32.Parse(s.Trim());

    public static UInt32 ToUInt32(String s) => UInt32.Parse(s.Trim());

    public static Int64 ToInt64(String s) => Int64.Parse(s.Trim());

    public static UInt64 ToUInt64(String s) => UInt64.Parse(s.Trim());

    public static Decimal ToDecimal(String s) => Decimal.Parse(s.Trim());

    public static Char ToChar(String s)
    {
        if (s == null || s.Length != 1)
            throw new FormatException("The string '" + s + "' is not a valid Char value.");

        return s[0];
    }

    public static Double ToDouble(String s)
    {
        String t = s.Trim();

        if (t == "INF")
            return Double.PositiveInfinity;

        if (t == "-INF")
            return Double.NegativeInfinity;

        if (t == "NaN")
            return Double.NaN;

        return Double.Parse(t);
    }

    public static Single ToSingle(String s) => (Single)ToDouble(s);

    public static DateTime ToDateTime(String s) => DateTime.Parse(s.Trim());

    public static Guid ToGuid(String s) => Guid.Parse(s.Trim());
}

////////// ////////// ////////// ////////// //////////

// What a reader of XML does (see XmlReader.Create).
public class XmlReaderSettings
{
    public XmlReaderSettings() { }

    // The white space between the elements is not read (the text that has only white space is skipped).
    public Boolean IgnoreWhitespace { get; set; }

    public Boolean IgnoreComments { get; set; }

    public Boolean IgnoreProcessingInstructions { get; set; }

    // A document type declaration is an error unless it is ignored or parsed (its entities are known).
    public DtdProcessing DtdProcessing { get; set; }

    // The reader that was given to the XmlReader is closed with it.
    public Boolean CloseInput { get; set; }

    // The characters that the entities of the document may make in all, 0 is no limit (the default is 10 million).
    public Int64 MaxCharactersFromEntities { get; set; } = 10000000;

    // The characters of the document, 0 is no limit.
    public Int64 MaxCharactersInDocument { get; set; }

    public XmlReaderSettings Clone()
    {
        XmlReaderSettings copy = new XmlReaderSettings();
        copy.IgnoreWhitespace = IgnoreWhitespace;
        copy.IgnoreComments = IgnoreComments;
        copy.IgnoreProcessingInstructions = IgnoreProcessingInstructions;
        copy.DtdProcessing = DtdProcessing;
        copy.CloseInput = CloseInput;
        copy.MaxCharactersFromEntities = MaxCharactersFromEntities;
        copy.MaxCharactersInDocument = MaxCharactersInDocument;
        return copy;
    }
}

////////// ////////// ////////// ////////// //////////

// What a writer of XML does (see XmlWriter.Create).
public class XmlWriterSettings
{
    public XmlWriterSettings() { }

    // The elements are on their own lines, indented by their depth (an element that has text is not changed).
    public Boolean Indent { get; set; }

    public String IndentChars { get; set; } = "  ";

    public String NewLineChars { get; set; } = "\n";

    // Each attribute is on its own line.
    public Boolean NewLineOnAttributes { get; set; }

    // The declaration <?xml ...?> is not written.
    public Boolean OmitXmlDeclaration { get; set; }

    // The encoding of the declaration, and of the bytes of a stream.
    public Encoding Encoding { get; set; } = Text.Encoding.UTF8;

    // The writer that was given to the XmlWriter is closed with it.
    public Boolean CloseOutput { get; set; }

    // The characters of the text are checked: a character that XML does not allow is an ArgumentException.
    public Boolean CheckCharacters { get; set; } = true;

    // A document that has more than one root is written as it is (a fragment).
    public Boolean ConformanceFragment { get; set; }

    public XmlWriterSettings Clone()
    {
        XmlWriterSettings copy = new XmlWriterSettings();
        copy.Indent = Indent;
        copy.IndentChars = IndentChars;
        copy.NewLineChars = NewLineChars;
        copy.NewLineOnAttributes = NewLineOnAttributes;
        copy.OmitXmlDeclaration = OmitXmlDeclaration;
        copy.Encoding = Encoding;
        copy.CloseOutput = CloseOutput;
        copy.CheckCharacters = CheckCharacters;
        copy.ConformanceFragment = ConformanceFragment;
        return copy;
    }
}
