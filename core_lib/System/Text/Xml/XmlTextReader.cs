/*
 *  System.dll
 *
 *  XmlTextReaderImpl: the XmlReader of an XML text (the parser).
 */

namespace Text.Xml;

using Collections;

////////// ////////// ////////// ////////// //////////

internal class XmlAttrInfo
{
    public String Name = "";
    public String Prefix = "";
    public String Local = "";
    public String Ns = "";
    public String Value = "";
    public Int32 Start;
}

internal class XmlOpenElement
{
    public String Name = "";
    public String Prefix = "";
    public String Local = "";
    public String Ns = "";
    public Int32 Start;
    public Int32 NsMark;
    public Boolean Preserve;
}

////////// ////////// ////////// ////////// //////////

internal class XmlTextReaderImpl : XmlReader
{
    public XmlTextReaderImpl(String text, XmlReaderSettings? settings)
    {
        __settings = settings == null ? new XmlReaderSettings() : settings.Clone();
        __nsPrefix = new List<String>();
        __nsUri = new List<String>();
        __stack = new List<XmlOpenElement>();
        __attrs = new List<XmlAttrInfo>();
        __entities = new Dictionary<String, String>();

        __nsPrefix.Add("xml");
        __nsUri.Add(XmlNames.Xml);

        // The byte order mark, if the text still has it.
        if (text.Length > 0 && text[0] == '﻿')
            text = text.Substring(1);

        __s = __NormalizeNewLines(text);
        __len = __s.Length;
        __invalidAt = XmlConvert.FindInvalidChar(__s);

        if (__settings.MaxCharactersInDocument > 0 && __len > __settings.MaxCharactersInDocument)
            __invalidAt = -2;
    }

    // ---- The bytes of a file or a stream

    // The text of the bytes: the byte order mark, the declaration, or UTF-8.
    public static String DecodeBytes(UInt8[] bytes)
    {
        Int32 n = bytes.Length;
        Encoding encoding = Encoding.UTF8;
        Int32 skip = 0;

        if (n >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            skip = 3;
        }
        else if (n >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0 && bytes[3] == 0)
        {
            encoding = Encoding.UTF32;
            skip = 4;
        }
        else if (n >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            encoding = Encoding.Unicode;
            skip = 2;
        }
        else if (n >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            encoding = Encoding.BigEndianUnicode;
            skip = 2;
        }
        else if (n >= 2 && bytes[0] == 0x3C && bytes[1] == 0)
        {
            encoding = Encoding.Unicode;
        }
        else if (n >= 2 && bytes[0] == 0 && bytes[1] == 0x3C)
        {
            encoding = Encoding.BigEndianUnicode;
        }
        else if (n >= 5 && bytes[0] == 0x3C && bytes[1] == 0x3F && bytes[2] == 0x78 && bytes[3] == 0x6D && bytes[4] == 0x6C)
        {
            // <?xml ... encoding="name" ...?>: the declaration is ASCII.
            Int32 end = n < 200 ? n : 200;
            StringBuilder head = new StringBuilder();

            for (Int32 k = 0; k < end; k++)
            {
                if (bytes[k] == 0x3E)
                    break;

                head.Append((Char)bytes[k]);
            }

            String declaration = head.ToString();
            Int32 at = declaration.IndexOf("encoding");

            if (at >= 0)
            {
                Int32 q1 = at + 8;
                while (q1 < declaration.Length && (declaration[q1] == ' ' || declaration[q1] == '='))
                    q1++;

                if (q1 < declaration.Length && (declaration[q1] == '"' || declaration[q1] == '\''))
                {
                    Int32 q2 = declaration.IndexOf(declaration[q1], q1 + 1);

                    if (q2 > q1)
                    {
                        String name = declaration.Substring(q1 + 1, q2 - q1 - 1);

                        try
                        {
                            encoding = Encoding.GetEncoding(name);
                        }
                        catch (SystemException)
                        {
                            throw new XmlException("System does not support '" + name + "' encoding. Line 1, position " + (at + 1) + ".");
                        }
                    }
                }
            }
        }

        return encoding.GetString(bytes, skip, n - skip);
    }

    private static String __NormalizeNewLines(String text)
    {
        if (text.IndexOf('\r') < 0)
            return text;

        StringBuilder sb = new StringBuilder();

        for (Int32 k = 0; k < text.Length; k++)
        {
            Char c = text[k];

            if (c == '\r')
            {
                sb.Append('\n');

                if (k + 1 < text.Length && text[k + 1] == '\n')
                    k++;
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    // ---- The current node

    // The attribute that the reader is on, or null.
    private XmlAttrInfo? __CurrentAttr => __attrIndex >= 0 ? __attrs[__attrIndex] : null;

    public override XmlNodeType NodeType
    {
        get
        {
            if (__inAttrValue)
                return XmlNodeType.Text;

            return __attrIndex >= 0 ? XmlNodeType.Attribute : __type;
        }
    }

    public override String Name
    {
        get
        {
            if (__inAttrValue)
                return "";

            XmlAttrInfo? a = __CurrentAttr;
            return a != null ? a.Name : __name;
        }
    }

    public override String LocalName
    {
        get
        {
            if (__inAttrValue)
                return "";

            XmlAttrInfo? a = __CurrentAttr;
            return a != null ? a.Local : __local;
        }
    }

    public override String Prefix
    {
        get
        {
            if (__inAttrValue)
                return "";

            XmlAttrInfo? a = __CurrentAttr;
            return a != null ? a.Prefix : __prefix;
        }
    }

    public override String NamespaceURI
    {
        get
        {
            if (__inAttrValue)
                return "";

            XmlAttrInfo? a = __CurrentAttr;
            return a != null ? a.Ns : __ns;
        }
    }

    public override String Value
    {
        get
        {
            XmlAttrInfo? a = __CurrentAttr;
            return a != null ? a.Value : __value;
        }
    }

    public override Int32 Depth
    {
        get
        {
            if (__inAttrValue)
                return __depth + 2;

            return __attrIndex >= 0 ? __depth + 1 : __depth;
        }
    }

    public override Boolean IsEmptyElement => __attrIndex < 0 && __type == XmlNodeType.Element && __isEmpty;

    public override Int32 AttributeCount => __attrs.Count;

    public override Boolean EOF => __state == 3;

    public override Text.Xml.ReadState ReadState => (Text.Xml.ReadState)__state;

    public override Int32 LineNumber
    {
        get
        {
            __Locate(__CurrentStart());
            return __locLine;
        }
    }

    public override Int32 LinePosition
    {
        get
        {
            __Locate(__CurrentStart());
            return __locCol;
        }
    }

    private Int32 __CurrentStart()
    {
        XmlAttrInfo? a = __CurrentAttr;
        return a != null ? a.Start : __nodeStart;
    }

    // ---- The attributes

    public override String? GetAttribute(String name)
    {
        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            if (__attrs[k].Name == name)
                return __attrs[k].Value;
        }

        return null;
    }

    public override String? GetAttribute(String name, String namespaceURI)
    {
        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            if (__attrs[k].Local == name && __attrs[k].Ns == namespaceURI)
                return __attrs[k].Value;
        }

        return null;
    }

    public override String GetAttribute(Int32 index)
    {
        if (index < 0 || index >= __attrs.Count)
            throw new OutOfRangeException();

        return __attrs[index].Value;
    }

    public override Boolean MoveToAttribute(String name)
    {
        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            if (__attrs[k].Name == name)
            {
                __attrIndex = k;
                __inAttrValue = false;
                return true;
            }
        }

        return false;
    }

    public override Boolean MoveToAttribute(String name, String namespaceURI)
    {
        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            if (__attrs[k].Local == name && __attrs[k].Ns == namespaceURI)
            {
                __attrIndex = k;
                __inAttrValue = false;
                return true;
            }
        }

        return false;
    }

    public override Void MoveToAttribute(Int32 index)
    {
        if (index < 0 || index >= __attrs.Count)
            throw new OutOfRangeException();

        __attrIndex = index;
        __inAttrValue = false;
    }

    public override Boolean MoveToFirstAttribute()
    {
        if (__attrs.Count == 0)
            return false;

        __attrIndex = 0;
        __inAttrValue = false;
        return true;
    }

    public override Boolean MoveToNextAttribute()
    {
        if (__attrIndex + 1 >= __attrs.Count)
            return false;

        __attrIndex++;
        __inAttrValue = false;
        return true;
    }

    public override Boolean MoveToElement()
    {
        if (__attrIndex < 0)
            return false;

        __attrIndex = -1;
        __inAttrValue = false;
        return true;
    }

    public override Boolean ReadAttributeValue()
    {
        if (__attrIndex < 0 || __inAttrValue)
            return false;

        __inAttrValue = true;
        return true;
    }

    public override String? LookupNamespace(String prefix)
    {
        if (prefix == "xmlns")
            return XmlNames.Xmlns;

        return __Lookup(prefix);
    }

    // ---- Reading

    public override Void Close()
    {
        __state = 4;
        __type = XmlNodeType.None;
        __attrIndex = -1;
        __attrs.Clear();
    }

    public override Boolean Read()
    {
        if (__state == 4 || __state == 2 || __state == 3)
            return false;

        __state = 1;
        __attrIndex = -1;
        __inAttrValue = false;

        // The names of an element that is closed (or empty) are those of the scope that ends now.
        if (__popMark >= 0)
        {
            __nsPrefix.RemoveRange(__popMark, __nsPrefix.Count - __popMark);
            __nsUri.RemoveRange(__popMark, __nsUri.Count - __popMark);
            __popMark = -1;
        }

        while (true)
        {
            if (!__ReadNode())
                return false;

            if (__invalidAt != -1 && (__invalidAt == -2 || __pos > __invalidAt))
            {
                if (__invalidAt == -2)
                    throw __Fail("The input document has exceeded a limit set by MaxCharactersInDocument.", 0);

                Int32 at = __invalidAt;
                Char c = __s[at];
                throw __Fail(__InvalidCharMessage(c), at);
            }

            if (__IsFiltered())
            {
                __attrs.Clear();
                continue;
            }

            return true;
        }

        return true;
    }

    private Boolean __IsFiltered()
    {
        switch (__type)
        {
            case XmlNodeType.Comment:
                return __settings.IgnoreComments;

            case XmlNodeType.ProcessingInstruction:
                return __settings.IgnoreProcessingInstructions;

            case XmlNodeType.Whitespace:
            case XmlNodeType.SignificantWhitespace:
                return __settings.IgnoreWhitespace;

            default:
                return false;
        }
    }

    private static String __InvalidCharMessage(Char c)
    {
        String digits = "0123456789ABCDEF";
        Int32 n = (Int32)c;
        String hex = digits[(n >> 4) & 15].ToString() + digits[n & 15];

        if (n > 255)
            hex = digits[(n >> 12) & 15].ToString() + digits[(n >> 8) & 15] + hex;

        return "'" + (n < 32 ? "" : c.ToString()) + "', hexadecimal value 0x" + hex + ", is an invalid character.";
    }

    // Reads the node at the position: false at the end of the text.
    private Boolean __ReadNode()
    {
        __attrs = new List<XmlAttrInfo>();
        __name = "";
        __prefix = "";
        __local = "";
        __ns = "";
        __value = "";
        __isEmpty = false;

        while (true)
        {
            if (__pos >= __len)
            {
                if (__stack.Count > 0)
                    throw __Eof();

                if (!__rootSeen)
                    throw __Fail("Root element is missing.", __pos);

                __state = 3;
                __type = XmlNodeType.None;
                __depth = 0;
                return false;
            }

            Char c = __s[__pos];
            __nodeStart = __pos;
            __depth = __stack.Count;

            if (c == '<')
            {
                if (__Starts("<?"))
                {
                    __ReadProcessingInstruction();
                    return true;
                }

                if (__Starts("<!--"))
                {
                    __ReadComment();
                    return true;
                }

                if (__Starts("<![CDATA["))
                {
                    if (__stack.Count == 0)
                        throw __Fail("Data at the root level is invalid.", __pos);

                    __ReadCData();
                    return true;
                }

                if (__Starts("<!DOCTYPE"))
                {
                    __ReadDocType();
                    return true;
                }

                if (__Starts("</"))
                {
                    __ReadEndTag();
                    return true;
                }

                if (__Starts("<!"))
                    throw __Fail("Unexpected token '<!'.", __pos);

                __ReadStartTag();
                return true;
            }

            if (__stack.Count == 0)
            {
                // Outside of the root element: white space between the nodes, nothing else.
                if (XmlConvert.IsWhitespaceChar(c))
                {
                    __pos++;
                    continue;
                }

                throw __Fail("Data at the root level is invalid.", __pos);
            }

            __ReadText();
            return true;
        }

        return false;
    }

    private Boolean __Starts(String text)
    {
        if (__pos + text.Length > __len)
            return false;

        for (Int32 k = 0; k < text.Length; k++)
        {
            if (__s[__pos + k] != text[k])
                return false;
        }

        return true;
    }

    private Boolean __SkipSpaces()
    {
        Int32 start = __pos;

        while (__pos < __len && XmlConvert.IsWhitespaceChar(__s[__pos]))
            __pos++;

        return __pos > start;
    }

    private String? __ReadName()
    {
        Int32 start = __pos;

        if (start >= __len || !XmlConvert.IsStartNameChar(__s[start]))
            return null;

        Int32 p = start + 1;

        while (p < __len && XmlConvert.IsNameChar(__s[p]))
            p++;

        __pos = p;
        return __s.Substring(start, p - start);
    }

    // ---- Text

    private Void __ReadText()
    {
        StringBuilder sb = new StringBuilder();
        Boolean white = true;
        Int32 start = __pos;

        while (__pos < __len)
        {
            Char c = __s[__pos];

            if (c == '<')
                break;

            if (c == '&')
            {
                __ParseReference(sb, false);
                white = false;
                continue;
            }

            if (c == ']' && __Starts("]]>"))
                throw __Fail("']]>' is not allowed in character data.", __pos);

            if (white && !XmlConvert.IsWhitespaceChar(c))
                white = false;

            sb.Append(c);
            __pos++;
        }

        __value = sb.ToString();

        if (white)
            __type = __stack[__stack.Count - 1].Preserve ? XmlNodeType.SignificantWhitespace : XmlNodeType.Whitespace;
        else
            __type = XmlNodeType.Text;
    }

    // At a &: the character or the text that the reference is, appended to the builder.
    private Void __ParseReference(StringBuilder sb, Boolean inAttr)
    {
        Int32 start = __pos;
        Int32 end = __s.IndexOf(';', start + 1);

        if (end < 0)
            throw __Fail("Unexpected end of file while parsing Name has occurred.", __len);

        String name = __s.Substring(start + 1, end - start - 1);
        __AppendReference(name, sb, inAttr, 0, start);
        __pos = end + 1;
    }

    // The text of &name; : a character, a predefined entity, or an entity of the document type.
    private Void __AppendReference(String name, StringBuilder sb, Boolean inAttr, Int32 level, Int32 at)
    {
        if (name.Length > 0 && name[0] == '#')
        {
            Int32 value = 0;
            Boolean ok = name.Length > 1;

            if (name.Length > 1 && name[1] == 'x')
            {
                ok = name.Length > 2;

                for (Int32 k = 2; k < name.Length && ok; k++)
                {
                    Char c = name[k];
                    Int32 d = c >= '0' && c <= '9' ? c - '0' : (c >= 'a' && c <= 'f' ? c - 'a' + 10 : (c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1));

                    if (d < 0 || value > 0x10FFFF)
                        ok = false;
                    else
                        value = value * 16 + d;
                }
            }
            else
            {
                for (Int32 k = 1; k < name.Length && ok; k++)
                {
                    Char c = name[k];

                    if (c < '0' || c > '9' || value > 0x10FFFF)
                        ok = false;
                    else
                        value = value * 10 + (c - '0');
                }
            }

            if (!ok)
                throw __Fail("Invalid syntax for a decimal numeric entity reference.", at);

            if (value > 0xFFFF)
            {
                if (value > 0x10FFFF)
                    throw __Fail("'0x" + value.ToString("X") + "' is an invalid character.", at);

                Int32 v = value - 0x10000;
                sb.Append((Char)(0xD800 + (v >> 10)));
                sb.Append((Char)(0xDC00 + (v & 0x3FF)));
                return;
            }

            if ((value >= 0xD800 && value <= 0xDFFF) || !XmlConvert.IsXmlChar((Char)value))
                throw __Fail("'0x" + value.ToString("X") + "' is an invalid character.", at);

            sb.Append((Char)value);
            return;
        }

        String? basic = __Predefined(name);

        if (basic != null)
        {
            sb.Append(basic);
            return;
        }

        String? replacement;
        if (!__entities.TryGetValue(name, out replacement))
            throw __Fail("Reference to undeclared entity '" + name + "'.", at);

        if (level >= 32)
            throw __Fail("Entity '" + name + "' references itself, directly or indirectly.", at);

        __entityChars += replacement.Length;

        if (__settings.MaxCharactersFromEntities > 0 && __entityChars > __settings.MaxCharactersFromEntities)
            throw __Fail("The input document has exceeded a limit set by MaxCharactersFromEntities.", at);

        for (Int32 k = 0; k < replacement.Length; k++)
        {
            Char c = replacement[k];

            if (c == '&')
            {
                Int32 end = replacement.IndexOf(';', k + 1);

                if (end < 0)
                    throw __Fail("Unexpected end of file while parsing Name has occurred.", at);

                __AppendReference(replacement.Substring(k + 1, end - k - 1), sb, inAttr, level + 1, at);
                k = end;
            }
            else if (c == '<')
            {
                throw __Fail("The entity '" + name + "' has markup: it is not supported.", at);
            }
            else if (inAttr && (c == '\n' || c == '\t'))
            {
                sb.Append(' ');
            }
            else
            {
                sb.Append(c);
            }
        }
    }

    private static String? __Predefined(String name)
    {
        switch (name)
        {
            case "lt":
                return "<";

            case "gt":
                return ">";

            case "amp":
                return "&";

            case "quot":
                return "\"";

            case "apos":
                return "'";

            default:
                return null;
        }
    }

    // ---- Markup

    private Void __ReadComment()
    {
        Int32 start = __pos + 4;
        Int32 end = __s.IndexOf("-->", start);

        if (end < 0)
            throw __Eof();

        String text = __s.Substring(start, end - start);
        Int32 dash = text.IndexOf("--");

        if (dash >= 0 || (text.Length > 0 && text[text.Length - 1] == '-'))
            throw __Fail("An XML comment cannot contain '--', and '-' cannot be the last character.", start + (dash >= 0 ? dash : text.Length - 1));

        __pos = end + 3;
        __type = XmlNodeType.Comment;
        __value = text;
    }

    private Void __ReadCData()
    {
        Int32 start = __pos + 9;
        Int32 end = __s.IndexOf("]]>", start);

        if (end < 0)
            throw __Eof();

        __pos = end + 3;
        __type = XmlNodeType.CDATA;
        __value = __s.Substring(start, end - start);
    }

    private Void __ReadProcessingInstruction()
    {
        Int32 tagStart = __pos;
        __pos += 2;

        String? target = __ReadName();

        if (target == null)
            throw __Fail("Unexpected end of file or a name is missing after '<?'.", __pos);

        if (target == "xml")
        {
            if (tagStart != 0 || __declSeen)
                throw __Fail("Unexpected XML declaration. The XML declaration must be the first node in the document, and no white space characters are allowed to appear before it.", tagStart + 2);

            __ReadDeclaration();
            return;
        }

        if (target.IndexOf(':') >= 0)
            throw __Fail("':' is not allowed in the name of a processing instruction.", tagStart + 2);

        Int32 data = __pos;

        if (!__Starts("?>"))
        {
            if (!__SkipSpaces())
                throw __Fail("Unexpected token in the processing instruction.", __pos);

            data = __pos;
        }

        Int32 end = __s.IndexOf("?>", data);

        if (end < 0)
            throw __Eof();

        __type = XmlNodeType.ProcessingInstruction;
        __name = target;
        __local = target;
        __value = __s.Substring(data, end - data);
        __pos = end + 2;
    }

    // <?xml version="1.0" encoding="utf-8" standalone="yes"?> : the pseudo attributes are the attributes of the node.
    private Void __ReadDeclaration()
    {
        __declSeen = true;
        Int32 contentStart = __pos;
        Int32 end = __s.IndexOf("?>", __pos);

        if (end < 0)
            throw __Eof();

        if (!__SkipSpaces())
            throw __Fail("Unexpected token in the XML declaration.", __pos);

        contentStart = __pos;

        while (true)
        {
            __SkipSpaces();

            if (__pos >= end)
                break;

            Int32 aStart = __pos;
            String? an = __ReadName();

            if (an == null || (an != "version" && an != "encoding" && an != "standalone"))
                throw __Fail("Syntax for XML declaration is invalid.", aStart);

            __SkipSpaces();

            if (__pos >= end || __s[__pos] != '=')
                throw __Fail("Syntax for XML declaration is invalid.", __pos);

            __pos++;
            __SkipSpaces();

            if (__pos >= end || (__s[__pos] != '"' && __s[__pos] != '\''))
                throw __Fail("Syntax for XML declaration is invalid.", __pos);

            Char q = __s[__pos];
            Int32 close = __s.IndexOf(q, __pos + 1);

            if (close < 0 || close > end)
                throw __Fail("Syntax for XML declaration is invalid.", __pos);

            XmlAttrInfo a = new XmlAttrInfo();
            a.Name = an;
            a.Local = an;
            a.Value = __s.Substring(__pos + 1, close - __pos - 1);
            a.Start = aStart;
            __attrs.Add(a);
            __pos = close + 1;
        }

        String version = GetAttribute("version");

        if (version == null)
            throw __Fail("Syntax for XML declaration is invalid.", contentStart);

        if (!version.StartsWith("1."))
            throw __Fail("Version number '" + version + "' is invalid.", contentStart);

        String standalone = GetAttribute("standalone");

        if (standalone != null && standalone != "yes" && standalone != "no")
            throw __Fail("'" + standalone + "' is an invalid standalone value; it must be 'yes' or 'no'.", contentStart);

        __type = XmlNodeType.XmlDeclaration;
        __name = "xml";
        __local = "xml";
        __value = __s.Substring(contentStart, end - contentStart).TrimEnd();
        __pos = end + 2;
    }

    private Void __ReadDocType()
    {
        if (__settings.DtdProcessing == DtdProcessing.Prohibit)
            throw __Fail("For security reasons DTD is prohibited in this XML document. To enable DTD processing set the DtdProcessing property on XmlReaderSettings to Parse and pass the settings into XmlReader.Create method.", __pos);

        if (__rootSeen || __dtdSeen)
            throw __Fail("Unexpected DTD declaration.", __pos);

        __dtdSeen = true;
        __pos += 9;

        if (!__SkipSpaces())
            throw __Fail("Unexpected token in the DTD.", __pos);

        String? dn = __ReadName();

        if (dn == null)
            throw __Fail("Unexpected token in the DTD: a name was expected.", __pos);

        __SkipSpaces();

        String pubid = null;
        String sysid = null;

        if (__Starts("SYSTEM"))
        {
            __pos += 6;
            __SkipSpaces();
            sysid = __ReadLiteral();
        }
        else if (__Starts("PUBLIC"))
        {
            __pos += 6;
            __SkipSpaces();
            pubid = __ReadLiteral();
            __SkipSpaces();
            sysid = __ReadLiteral();
        }

        __SkipSpaces();

        String subset = "";

        if (__pos < __len && __s[__pos] == '[')
        {
            Int32 start = __pos + 1;
            Int32 end = __FindSubsetEnd(start);
            subset = __s.Substring(start, end - start);
            __pos = end + 1;
            __SkipSpaces();

            if (__settings.DtdProcessing == DtdProcessing.Parse)
                __ParseEntities(subset);
        }

        if (__pos >= __len)
            throw __Eof();

        if (__s[__pos] != '>')
            throw __Fail("Unexpected token in the DTD: '>' was expected.", __pos);

        __pos++;

        if (pubid != null)
            __AddAttr("PUBLIC", pubid);

        if (sysid != null)
            __AddAttr("SYSTEM", sysid);

        __type = XmlNodeType.DocumentType;
        __name = dn;
        __local = dn;
        __value = subset;
    }

    private Void __AddAttr(String name, String value)
    {
        XmlAttrInfo a = new XmlAttrInfo();
        a.Name = name;
        a.Local = name;
        a.Value = value;
        a.Start = __nodeStart;
        __attrs.Add(a);
    }

    private String __ReadLiteral()
    {
        if (__pos >= __len || (__s[__pos] != '"' && __s[__pos] != '\''))
            throw __Fail("Unexpected token in the DTD: a quoted string was expected.", __pos);

        Char q = __s[__pos];
        Int32 end = __s.IndexOf(q, __pos + 1);

        if (end < 0)
            throw __Eof();

        String text = __s.Substring(__pos + 1, end - __pos - 1);
        __pos = end + 1;
        return text;
    }

    // The ] that ends the internal subset: the quoted strings and the comments may have one.
    private Int32 __FindSubsetEnd(Int32 start)
    {
        Int32 p = start;

        while (p < __len)
        {
            Char c = __s[p];

            if (c == ']')
                return p;

            if (c == '"' || c == '\'')
            {
                Int32 close = __s.IndexOf(c, p + 1);

                if (close < 0)
                    throw __Eof();

                p = close + 1;
                continue;
            }

            if (c == '<' && p + 3 < __len && __s[p + 1] == '!' && __s[p + 2] == '-' && __s[p + 3] == '-')
            {
                Int32 close = __s.IndexOf("-->", p + 4);

                if (close < 0)
                    throw __Eof();

                p = close + 3;
                continue;
            }

            p++;
        }

        throw __Eof();
    }

    // The entities <!ENTITY name "value"> of the internal subset (the parameter entities and the external ones are not used).
    private Void __ParseEntities(String subset)
    {
        Int32 p = 0;

        while (p < subset.Length)
        {
            Char c = subset[p];

            if (c == '"' || c == '\'')
            {
                Int32 close = subset.IndexOf(c, p + 1);
                p = close < 0 ? subset.Length : close + 1;
                continue;
            }

            if (c == '<' && p + 3 < subset.Length && subset[p + 1] == '!' && subset[p + 2] == '-' && subset[p + 3] == '-')
            {
                Int32 close = subset.IndexOf("-->", p + 4);
                p = close < 0 ? subset.Length : close + 3;
                continue;
            }

            if (c == '<' && subset.Length - p >= 8 && subset.Substring(p, 8) == "<!ENTITY")
            {
                p += 8;

                while (p < subset.Length && XmlConvert.IsWhitespaceChar(subset[p]))
                    p++;

                Boolean parameter = p < subset.Length && subset[p] == '%';

                if (parameter)
                {
                    p++;

                    while (p < subset.Length && XmlConvert.IsWhitespaceChar(subset[p]))
                        p++;
                }

                Int32 ns = p;

                while (p < subset.Length && XmlConvert.IsNameChar(subset[p]))
                    p++;

                String name = subset.Substring(ns, p - ns);

                while (p < subset.Length && XmlConvert.IsWhitespaceChar(subset[p]))
                    p++;

                if (p < subset.Length && (subset[p] == '"' || subset[p] == '\''))
                {
                    Char q = subset[p];
                    Int32 close = subset.IndexOf(q, p + 1);

                    if (close < 0)
                        throw __Eof();

                    // The first declaration of an entity is the one that counts; the references to a character are made when it is declared.
                    if (!parameter && name.Length > 0 && !__entities.ContainsKey(name))
                        __entities.Add(name, __ExpandCharRefs(subset.Substring(p + 1, close - p - 1)));

                    p = close + 1;
                }

                continue;
            }

            p++;
        }
    }

    private String __ExpandCharRefs(String text)
    {
        if (text.IndexOf("&#") < 0)
            return text;

        StringBuilder sb = new StringBuilder();

        for (Int32 k = 0; k < text.Length; k++)
        {
            if (text[k] == '&' && k + 1 < text.Length && text[k + 1] == '#')
            {
                Int32 end = text.IndexOf(';', k);

                if (end > 0)
                {
                    __AppendReference(text.Substring(k + 1, end - k - 1), sb, false, 0, __pos);
                    k = end;
                    continue;
                }
            }

            sb.Append(text[k]);
        }

        return sb.ToString();
    }

    // ---- Elements

    // The attributes of a start tag and its end: true when the tag is empty (/>).
    private Boolean __ReadAttributes()
    {
        Boolean empty = false;

        while (true)
        {
            Boolean spaced = __SkipSpaces();

            if (__pos >= __len)
                throw __Eof();

            Char c = __s[__pos];

            if (c == '>')
            {
                __pos++;
                break;
            }

            if (c == '/')
            {
                if (__pos + 1 < __len && __s[__pos + 1] == '>')
                {
                    __pos += 2;
                    empty = true;
                    break;
                }

                throw __Fail("Unexpected token '/'. The expected token is '>'.", __pos);
            }

            if (!spaced)
                throw __Fail("'" + c + "' is an unexpected token. The expected token is '>' or '/'.", __pos);


            Int32 aStart = __pos;
            String? an = __ReadName();

            if (an == null)
                throw __Fail("'" + c + "' is an unexpected token. The expected token is '>' or '/'.", __pos);

            __SkipSpaces();

            if (__pos >= __len)
                throw __Eof();

            if (__s[__pos] != '=')
                throw __Fail("'" + __s[__pos] + "' is an unexpected token. The expected token is '='.", __pos);

            __pos++;
            __SkipSpaces();

            XmlAttrInfo a = new XmlAttrInfo();
            a.Name = an;
            a.Start = aStart;
            a.Value = __ReadAttrValue();
            __attrs.Add(a);
        }

        return empty;
    }

    private Void __ReadStartTag()
    {
        Int32 tagStart = __pos;
        __pos++;

        Int32 nameStart = __pos;
        String? qname = __ReadName();

        if (qname == null)
        {
            String found = __pos < __len ? __s[__pos].ToString() : "";
            throw __Fail("Name cannot begin with the '" + found + "' character, hexadecimal value 0x" + (__pos < __len ? ((Int32)__s[__pos]).ToString("X2") : "00") + ".", __pos);
        }

        if (__stack.Count == 0)
        {
            if (__rootSeen)
                throw __Fail("There are multiple root elements.", tagStart);

            __rootSeen = true;
        }

        Boolean empty = __ReadAttributes();

        // The namespaces that the attributes declare.
        Int32 mark = __nsPrefix.Count;
        Boolean preserve = __stack.Count > 0 ? __stack[__stack.Count - 1].Preserve : false;

        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            XmlAttrInfo a = __attrs[k];

            if (a.Name == "xmlns")
            {
                a.Prefix = "";
                a.Local = "xmlns";
                a.Ns = XmlNames.Xmlns;

                if (a.Value == XmlNames.Xml || a.Value == XmlNames.Xmlns)
                    throw __Fail("Reserved namespace '" + a.Value + "' cannot be declared as the default namespace.", a.Start);

                __nsPrefix.Add("");
                __nsUri.Add(a.Value);
            }
            else if (a.Name.StartsWith("xmlns:"))
            {
                String p = a.Name.Substring(6);

                if (p.Length == 0 || p.IndexOf(':') >= 0)
                    throw __Fail("The '" + a.Name + "' name is not valid.", a.Start);

                if (p == "xmlns")
                    throw __Fail("Prefix \"xmlns\" is reserved for use by XML.", a.Start);

                if (p == "xml" && a.Value != XmlNames.Xml)
                    throw __Fail("Prefix \"xml\" is reserved for use by XML and can be mapped only to namespace name \"" + XmlNames.Xml + "\".", a.Start);

                if (a.Value.Length == 0)
                    throw __Fail("Invalid namespace declaration: the prefix '" + p + "' cannot be undeclared.", a.Start);

                a.Prefix = "xmlns";
                a.Local = p;
                a.Ns = XmlNames.Xmlns;

                __nsPrefix.Add(p);
                __nsUri.Add(a.Value);
            }
        }

        // The names of the element and of the attributes.
        String prefix = "";
        String local = qname;
        __Split(qname, nameStart, out prefix, out local);

        String ns = "";

        if (prefix.Length > 0)
        {
            String? found = __Lookup(prefix);

            if (found == null)
                throw __Fail("'" + prefix + "' is an undeclared prefix.", nameStart);

            ns = found;
        }
        else
        {
            String? found = __Lookup("");

            if (found != null)
                ns = found;
        }

        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            XmlAttrInfo a = __attrs[k];

            if (a.Ns.Length == 0)
            {
                String ap = "";
                String al = a.Name;
                __Split(a.Name, a.Start, out ap, out al);
                a.Prefix = ap;
                a.Local = al;

                if (ap.Length > 0)
                {
                    String? found = __Lookup(ap);

                    if (found == null)
                        throw __Fail("'" + ap + "' is an undeclared prefix.", a.Start);

                    a.Ns = found;
                }
            }

            if (a.Name == "xml:space")
                preserve = a.Value == "preserve";
        }

        // An attribute that is there twice, with the same name or the same name in the namespace.
        for (Int32 k = 1; k < __attrs.Count; k++)
        {
            for (Int32 j = 0; j < k; j++)
            {
                if (__attrs[j].Name == __attrs[k].Name || (__attrs[k].Ns.Length > 0 && __attrs[j].Ns == __attrs[k].Ns && __attrs[j].Local == __attrs[k].Local))
                    throw __Fail("'" + __attrs[k].Name + "' is a duplicate attribute name.", __attrs[k].Start);
            }
        }

        __type = XmlNodeType.Element;
        __name = qname;
        __prefix = prefix;
        __local = local;
        __ns = ns;
        __nodeStart = nameStart;
        __isEmpty = empty;
        __depth = __stack.Count;

        if (empty)
        {
            __popMark = mark;
        }
        else
        {
            XmlOpenElement open = new XmlOpenElement();
            open.Name = qname;
            open.Prefix = prefix;
            open.Local = local;
            open.Ns = ns;
            open.Start = nameStart;
            open.NsMark = mark;
            open.Preserve = preserve;
            __stack.Add(open);
        }
    }

    // "a:b" is the prefix a and the local name b.
    private Void __Split(String qname, Int32 at, out String prefix, out String local)
    {
        Int32 colon = qname.IndexOf(':');

        if (colon < 0)
        {
            prefix = "";
            local = qname;
            return;
        }

        if (colon == 0 || colon == qname.Length - 1 || qname.IndexOf(':', colon + 1) >= 0)
            throw __Fail("The '" + qname + "' name is not valid: the colon is not used to separate a prefix and a local name.", at);

        prefix = qname.Substring(0, colon);
        local = qname.Substring(colon + 1);
    }

    private String __ReadAttrValue()
    {
        if (__pos >= __len)
            throw __Eof();

        Char q = __s[__pos];

        if (q != '"' && q != '\'')
            throw __Fail("'" + q + "' is an unexpected token. The expected token is '\"' or '''.", __pos);

        __pos++;
        StringBuilder sb = new StringBuilder();

        while (true)
        {
            if (__pos >= __len)
                throw __Eof();

            Char c = __s[__pos];

            if (c == q)
            {
                __pos++;
                break;
            }

            if (c == '<')
                throw __Fail("'<', hexadecimal value 0x3C, is an invalid attribute character.", __pos);

            if (c == '&')
            {
                __ParseReference(sb, true);
                continue;
            }

            sb.Append(c == '\n' || c == '\t' ? ' ' : c);
            __pos++;
        }

        return sb.ToString();
    }

    private Void __ReadEndTag()
    {
        Int32 tagStart = __pos;
        __pos += 2;

        if (__stack.Count == 0)
            throw __Fail("Unexpected end tag.", tagStart);

        XmlOpenElement top = __stack[__stack.Count - 1];
        String? name = __ReadName();

        if (name == null)
            throw __Fail("Name cannot begin with the '" + (__pos < __len ? __s[__pos].ToString() : "") + "' character.", __pos);

        __SkipSpaces();

        if (name != top.Name)
        {
            __Locate(top.Start);
            throw __Fail("The '" + top.Name + "' start tag on line " + __locLine + " position " + (__locCol - 1) + " does not match the end tag of '" + name + "'.", tagStart + 2);
        }

        if (__pos >= __len)
            throw __Eof();

        if (__s[__pos] != '>')
            throw __Fail("'" + __s[__pos] + "' is an unexpected token. The expected token is '>'.", __pos);

        __pos++;
        __stack.RemoveAt(__stack.Count - 1);

        __type = XmlNodeType.EndElement;
        __name = top.Name;
        __prefix = top.Prefix;
        __local = top.Local;
        __ns = top.Ns;
        __depth = __stack.Count;
        __popMark = top.NsMark;
    }

    // ---- Names of the prefixes

    private String? __Lookup(String prefix)
    {
        for (Int32 k = __nsPrefix.Count - 1; k >= 0; k--)
        {
            if (__nsPrefix[k] == prefix)
                return __nsUri[k];
        }

        return null;
    }

    // ---- Errors

    private Void __Locate(Int32 pos)
    {
        if (pos < __lcPos)
        {
            __lcPos = 0;
            __lcLine = 1;
            __lcLineStart = 0;
        }

        Int32 limit = pos < __len ? pos : __len;

        while (__lcPos < limit)
        {
            if (__s[__lcPos] == '\n')
            {
                __lcLine++;
                __lcLineStart = __lcPos + 1;
            }

            __lcPos++;
        }

        __locLine = __lcLine;
        __locCol = pos - __lcLineStart + 1;
    }

    private XmlException __Fail(String message, Int32 pos)
    {
        __state = 2;
        __Locate(pos);
        return new XmlException(message, __locLine, __locCol);
    }

    private XmlException __Eof()
    {
        if (__stack.Count > 0)
        {
            String open = "";

            for (Int32 k = __stack.Count - 1; k >= 0; k--)
                open += (open.Length > 0 ? ", " : "") + __stack[k].Name;

            return __Fail("Unexpected end of file has occurred. The following elements are not closed: " + open + ".", __len);
        }

        return __Fail("Unexpected end of file has occurred.", __len);
    }

    // ---- The state

    private XmlReaderSettings __settings;
    private String __s;
    private Int32 __len;
    private Int32 __pos;
    private Int32 __invalidAt;

    // 0 initial, 1 interactive, 2 error, 3 end of the file, 4 closed (the values of ReadState).
    private Int32 __state;

    private XmlNodeType __type;
    private String __name = "";
    private String __prefix = "";
    private String __local = "";
    private String __ns = "";
    private String __value = "";
    private Int32 __depth;
    private Boolean __isEmpty;
    private Int32 __nodeStart;

    private List<XmlAttrInfo> __attrs;
    private Int32 __attrIndex = -1;
    private Boolean __inAttrValue;

    private List<XmlOpenElement> __stack;
    private List<String> __nsPrefix;
    private List<String> __nsUri;
    private Int32 __popMark = -1;

    private Boolean __rootSeen;
    private Boolean __declSeen;
    private Boolean __dtdSeen;

    private Dictionary<String, String> __entities;
    private Int64 __entityChars;

    private Int32 __lcPos;
    private Int32 __lcLine = 1;
    private Int32 __lcLineStart;
    private Int32 __locLine;
    private Int32 __locCol;
}
