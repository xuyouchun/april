/*
 *  System.dll
 *
 *  XmlWriter: writes the nodes of an XML text, one after the other, and checks that the document is well formed (the names, the
 *  characters, the end tags). The namespaces are declared when they are used.
 */

namespace Text.Xml;

using Collections;
using IO;
using Text;

////////// ////////// ////////// ////////// //////////

public abstract class XmlWriter : IDisposable
{
    // ---- What the writer does

    public abstract Text.Xml.WriteState WriteState { get; }

    // The document, the elements, the attributes.
    public abstract Void WriteStartDocument();

    public abstract Void WriteStartDocument(Boolean standalone);

    // Closes the elements and the attributes that are open.
    public abstract Void WriteEndDocument();

    public abstract Void WriteDocType(String name, String? pubid, String? sysid, String? subset);

    public abstract Void WriteStartElement(String? prefix, String localName, String? ns);

    public abstract Void WriteEndElement();

    // The end tag is written even if the element has no content: <a></a>, not <a />.
    public abstract Void WriteFullEndElement();

    public abstract Void WriteStartAttribute(String? prefix, String localName, String? ns);

    public abstract Void WriteEndAttribute();

    // The content.
    public abstract Void WriteString(String? text);

    public abstract Void WriteCData(String? text);

    public abstract Void WriteComment(String? text);

    public abstract Void WriteProcessingInstruction(String name, String? text);

    // The text as it is, it is not escaped.
    public abstract Void WriteRaw(String data);

    public abstract Void WriteWhitespace(String? ws);

    public abstract Void WriteEntityRef(String name);

    public abstract Void WriteCharEntity(Char ch);

    // The prefix that the namespace has here, null when there is none.
    public abstract String? LookupPrefix(String ns);

    public abstract Void Flush();

    public abstract Void Close();

    public Void Dispose() => Close();

    // The declaration <?xml version="1.0" encoding="..." standalone="..."?> as the document says it (the encoding and the standalone
    // are "" when it says none). It is the first thing that is written.
    internal virtual Void WriteDeclaration(String version, String? encoding, String? standalone)
    {
        String text = "<?xml version=\"" + version + "\"";

        if (encoding != null && encoding.Length > 0)
            text += " encoding=\"" + encoding + "\"";

        if (standalone != null && standalone.Length > 0)
            text += " standalone=\"" + standalone + "\"";

        WriteRaw(text + "?>");
    }

    // ---- The same with less

    public Void WriteStartElement(String localName) => WriteStartElement(null, localName, null);

    public Void WriteStartElement(String localName, String? ns) => WriteStartElement(null, localName, ns);

    public Void WriteStartAttribute(String localName) => WriteStartAttribute(null, localName, null);

    public Void WriteStartAttribute(String localName, String? ns) => WriteStartAttribute(null, localName, ns);

    public Void WriteAttributeString(String localName, String? value)
    {
        WriteStartAttribute(null, localName, null);
        WriteString(value);
        WriteEndAttribute();
    }

    public Void WriteAttributeString(String localName, String? ns, String? value)
    {
        WriteStartAttribute(null, localName, ns);
        WriteString(value);
        WriteEndAttribute();
    }

    public Void WriteAttributeString(String? prefix, String localName, String? ns, String? value)
    {
        WriteStartAttribute(prefix, localName, ns);
        WriteString(value);
        WriteEndAttribute();
    }

    public Void WriteElementString(String localName, String? value)
    {
        WriteStartElement(null, localName, null);

        if (value != null)
            WriteString(value);

        WriteEndElement();
    }

    public Void WriteElementString(String localName, String? ns, String? value)
    {
        WriteStartElement(null, localName, ns);

        if (value != null)
            WriteString(value);

        WriteEndElement();
    }

    public Void WriteElementString(String? prefix, String localName, String? ns, String? value)
    {
        WriteStartElement(prefix, localName, ns);

        if (value != null)
            WriteString(value);

        WriteEndElement();
    }

    public Void WriteChars(Char[] buffer, Int32 index, Int32 count) => WriteString(String.FromChars(buffer).Substring(index, count));

    public Void WriteName(String name) => WriteString(XmlConvert.VerifyName(name));

    public Void WriteNmToken(String name) => WriteString(XmlConvert.VerifyNMTOKEN(name));

    // The values are written as the schema has them (true, 1.5, INF ...).
    public Void WriteValue(Boolean value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(Int32 value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(Int64 value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(Single value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(Double value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(Decimal value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(DateTime value) => WriteString(XmlConvert.ToString(value));

    public Void WriteValue(String? value) => WriteString(value);

    public Void WriteValue(Object value)
    {
        if (value == null)
            throw new ArgumentException("value");

        if (value is String)
            WriteString((String)value);
        else if (value is Boolean)
            WriteValue((Boolean)value);
        else if (value is Int32)
            WriteValue((Int32)value);
        else if (value is Int64)
            WriteValue((Int64)value);
        else if (value is Double)
            WriteValue((Double)value);
        else if (value is Single)
            WriteValue((Single)value);
        else if (value is Decimal)
            WriteValue((Decimal)value);
        else if (value is DateTime)
            WriteValue((DateTime)value);
        else
            WriteString(Utilities.ObjectUtility.ToString(value));
    }

    // The attributes of the element or the declaration that the reader is on (or the attribute and the next ones). The reader is
    // back on the element when it is done. The attributes that the document type gave by default are written when defattr.
    public Void WriteAttributes(XmlReader reader, Boolean defattr)
    {
        if (reader == null)
            throw new ArgumentException("reader");

        if (reader.NodeType == XmlNodeType.Element || reader.NodeType == XmlNodeType.XmlDeclaration)
        {
            if (!reader.MoveToFirstAttribute())
                return;

            WriteAttributes(reader, defattr);
            reader.MoveToElement();
        }
        else if (reader.NodeType != XmlNodeType.Attribute)
        {
            throw new XmlException("The current position on the Reader is neither an element nor an attribute.");
        }
        else
        {
            do
            {
                WriteStartAttribute(reader.Prefix, reader.LocalName, reader.NamespaceURI);

                // The value is the text of the attribute, the entities are those that were read.
                WriteString(reader.Value);
                WriteEndAttribute();
            }
            while (reader.MoveToNextAttribute());
        }
    }

    // The node that the reader is on and everything that is in it (an element is written with its children); the reader is on what
    // follows the node.
    public Void WriteNode(XmlReader reader, Boolean defattr)
    {
        if (reader == null)
            throw new ArgumentException("reader");

        Boolean canRead = true;
        Int32 d = reader.NodeType == XmlNodeType.None ? -1 : reader.Depth;

        if (reader.ReadState == Text.Xml.ReadState.Initial)
            canRead = reader.Read();

        while (canRead)
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.Element:
                    WriteStartElement(reader.Prefix, reader.LocalName, reader.NamespaceURI);
                    WriteAttributes(reader, defattr);

                    if (reader.IsEmptyElement)
                        WriteEndElement();

                    break;

                case XmlNodeType.Text:
                    WriteString(reader.Value);
                    break;

                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace:
                    WriteWhitespace(reader.Value);
                    break;

                case XmlNodeType.CDATA:
                    WriteCData(reader.Value);
                    break;

                case XmlNodeType.EntityReference:
                    WriteEntityRef(reader.Name);
                    break;

                case XmlNodeType.XmlDeclaration:
                    if (WriteState == Text.Xml.WriteState.Start)
                        WriteStartDocument();

                    break;

                case XmlNodeType.ProcessingInstruction:
                    WriteProcessingInstruction(reader.Name, reader.Value);
                    break;

                case XmlNodeType.DocumentType:
                    WriteDocType(reader.Name, reader.GetAttribute("PUBLIC"), reader.GetAttribute("SYSTEM"), reader.Value);
                    break;

                case XmlNodeType.Comment:
                    WriteComment(reader.Value);
                    break;

                case XmlNodeType.EndElement:
                    WriteFullEndElement();
                    break;

                default:
                    break;
            }

            canRead = reader.Read() && (d < reader.Depth || (d == reader.Depth && reader.NodeType == XmlNodeType.EndElement));
        }
    }

    // ---- Makers

    public static XmlWriter Create(TextWriter output) => Create(output, null);

    public static XmlWriter Create(TextWriter output, XmlWriterSettings? settings)
    {
        if (output == null)
            throw new ArgumentException("output");

        XmlWriterSettings s = settings == null ? new XmlWriterSettings() : settings.Clone();

        // A writer of text has no encoding: the text of a string is UTF-16.
        String encoding = output is StringWriter ? "utf-16" : s.Encoding.WebName;
        return new XmlTextWriterImpl(output, s, encoding);
    }

    public static XmlWriter Create(StringBuilder output) => Create(output, null);

    public static XmlWriter Create(StringBuilder output, XmlWriterSettings? settings)
    {
        if (output == null)
            throw new ArgumentException("output");

        return Create(new StringWriter(output), settings);
    }

    public static XmlWriter Create(Stream output) => Create(output, null);

    public static XmlWriter Create(Stream output, XmlWriterSettings? settings)
    {
        if (output == null)
            throw new ArgumentException("output");

        XmlWriterSettings s = settings == null ? new XmlWriterSettings() : settings.Clone();
        return new XmlTextWriterImpl(new StreamWriter(output, s.Encoding), s, s.Encoding.WebName);
    }

    // The writer of a file.
    public static XmlWriter Create(String outputFileName) => Create(outputFileName, null);

    public static XmlWriter Create(String outputFileName, XmlWriterSettings? settings)
    {
        if (outputFileName == null)
            throw new ArgumentException("outputFileName");

        XmlWriterSettings s = settings == null ? new XmlWriterSettings() : settings.Clone();
        s.CloseOutput = true;
        return new XmlTextWriterImpl(new StreamWriter(new FileStream(outputFileName, FileMode.Create, FileAccess.Write), s.Encoding), s, s.Encoding.WebName);
    }
}

////////// ////////// ////////// ////////// //////////

internal class XmlWriterElement
{
    public String Name = "";
    public Int32 NsMark;
    public Boolean HasChild;
    public Boolean Mixed;
}

internal class XmlWriterAttr
{
    public String Name = "";
    public String Value = "";
}

// The writer of text: the start tag is kept until its content or its end comes, so that the namespaces that the element needs are
// declared in it, once.
internal class XmlTextWriterImpl : XmlWriter
{
    public XmlTextWriterImpl(TextWriter output, XmlWriterSettings settings, String encodingName)
    {
        __out = output;
        __settings = settings;
        __encodingName = encodingName;
        __stack = new List<XmlWriterElement>();
        __nsPrefix = new List<String>();
        __nsUri = new List<String>();
        __attrs = new List<XmlWriterAttr>();
        __decls = new List<String>();
        __declUris = new List<String>();

        __nsPrefix.Add("xml");
        __nsUri.Add(XmlNames.Xml);
    }

    public override Text.Xml.WriteState WriteState => (Text.Xml.WriteState)__state;

    // ---- The document

    public override Void WriteStartDocument() => __StartDocument("");

    public override Void WriteStartDocument(Boolean standalone) => __StartDocument(standalone ? " standalone=\"yes\"" : " standalone=\"no\"");

    private Void __StartDocument(String standalone)
    {
        if (__state != 0)
            throw new InvalidOperationException("WriteStartDocument needs to be the first call.");

        __state = 1;

        if (!__settings.OmitXmlDeclaration)
        {
            __out.Write("<?xml version=\"1.0\" encoding=\"" + __encodingName + "\"" + standalone + "?>");
            __wrote = true;
        }
    }

    internal override Void WriteDeclaration(String version, String? encoding, String? standalone)
    {
        __CheckOpen();

        if (__state != 0)
            throw new InvalidOperationException("The declaration needs to be the first thing that is written.");

        __state = 1;

        if (__settings.OmitXmlDeclaration)
            return;

        String text = "<?xml version=\"" + version + "\"";

        if (encoding != null && encoding.Length > 0)
            text += " encoding=\"" + encoding + "\"";

        if (standalone != null && standalone.Length > 0)
            text += " standalone=\"" + standalone + "\"";

        __out.Write(text + "?>");
        __wrote = true;
    }

    public override Void WriteEndDocument()
    {
        __CheckOpen();

        if (__inAttribute)
            WriteEndAttribute();

        while (__stack.Count > 0)
            WriteEndElement();

        __out.Flush();
        __state = 0;
        __wrote = false;
    }

    public override Void WriteDocType(String name, String? pubid, String? sysid, String? subset)
    {
        __CheckOpen();

        if (__state > 1 || __stack.Count > 0 || __rootWritten)
            throw new InvalidOperationException("WriteDocType cannot be called here: it comes before the root element.");

        XmlConvert.VerifyName(name);
        __BeforeNode();

        String text = "<!DOCTYPE " + name;

        if (pubid != null)
            text += " PUBLIC \"" + pubid + "\" \"" + (sysid == null ? "" : sysid) + "\"";
        else if (sysid != null)
            text += " SYSTEM \"" + sysid + "\"";

        if (subset != null && subset.Length > 0)
            text += " [" + subset + "]";

        __out.Write(text + ">");
        __state = 1;
    }

    // ---- The elements

    public override Void WriteStartElement(String? prefix, String localName, String? ns)
    {
        __CheckOpen();

        if (__inAttribute)
            throw new InvalidOperationException("WriteStartElement cannot be called inside an attribute.");

        if (localName == null || localName.Length == 0)
            throw new ArgumentException("The local name of an element cannot be empty.");

        if (!XmlConvert.IsNCName(localName))
            throw new ArgumentException("The '" + localName + "' name is not a valid local name.");

        if (prefix != null && prefix.Length > 0 && !XmlConvert.IsNCName(prefix))
            throw new ArgumentException("The '" + prefix + "' name is not a valid prefix.");

        if (__stack.Count == 0 && __rootWritten && !__settings.ConformanceFragment)
            throw new InvalidOperationException("This operation would create an incorrectly structured document: there is a root element already.");

        __FlushTag(false);
        __BeforeNode();

        XmlWriterElement parent = __stack.Count > 0 ? __stack[__stack.Count - 1] : null;

        if (parent != null)
            parent.HasChild = true;

        XmlWriterElement e = new XmlWriterElement();
        e.NsMark = __nsPrefix.Count;
        e.Mixed = parent != null && parent.Mixed;

        // The prefix and the namespace of the element: the declaration that it needs is made now.
        String p = prefix == null ? "" : prefix;
        String uri = ns;

        if (uri == null)
        {
            if (p.Length > 0)
            {
                String? bound = __Lookup(p);

                if (bound == null)
                    throw new ArgumentException("An undefined prefix '" + p + "' is used.");
            }
        }
        else if (prefix == null)
        {
            String? found = __FindPrefix(uri, true);

            if (found != null)
            {
                p = found;
            }
            else if (uri.Length > 0 || (__Lookup("") != null && __Lookup("").Length > 0))
            {
                p = "";
                __Declare("", uri);
            }
        }
        else
        {
            if (p.Length > 0 && uri.Length == 0)
                throw new ArgumentException("Cannot use a prefix with an empty namespace.");

            String? bound = __Lookup(p);

            if (bound == null)
            {
                // Nothing is declared for a name that is in no namespace and has no prefix.
                if (p.Length > 0 || uri.Length > 0)
                    __Declare(p, uri);
            }
            else if (bound != uri)
            {
                __Declare(p, uri);
            }
        }

        e.Name = p.Length > 0 ? p + ":" + localName : localName;
        __stack.Add(e);

        __tagOpen = true;
        __tagName = e.Name;
        __attrs.Clear();
        __state = 2;
        __rootWritten = true;
    }

    public override Void WriteEndElement() => __EndElement(false);

    public override Void WriteFullEndElement() => __EndElement(true);

    private Void __EndElement(Boolean full)
    {
        __CheckOpen();

        if (__stack.Count == 0)
            throw new InvalidOperationException("There was no XML start tag open.");

        if (__inAttribute)
            WriteEndAttribute();

        XmlWriterElement e = __stack[__stack.Count - 1];

        if (__tagOpen)
        {
            if (full)
            {
                __FlushTag(false);
                __out.Write("</" + e.Name + ">");
            }
            else
            {
                __FlushTag(true);
            }
        }
        else
        {
            if (__settings.Indent && e.HasChild && !e.Mixed)
                __NewLine(__stack.Count - 1);

            __out.Write("</" + e.Name + ">");
        }

        __stack.RemoveAt(__stack.Count - 1);
        __nsPrefix.RemoveRange(e.NsMark, __nsPrefix.Count - e.NsMark);
        __nsUri.RemoveRange(e.NsMark, __nsUri.Count - e.NsMark);
        __state = __stack.Count > 0 ? 4 : 1;
    }

    // ---- The attributes

    public override Void WriteStartAttribute(String? prefix, String localName, String? ns)
    {
        __CheckOpen();

        if (!__tagOpen)
            throw new InvalidOperationException("WriteStartAttribute needs an open element: an attribute is written before the content of the element.");

        if (__inAttribute)
            throw new InvalidOperationException("WriteStartAttribute cannot be called inside an attribute.");

        if (localName == null || localName.Length == 0)
            throw new ArgumentException("The local name of an attribute cannot be empty.");

        String p = prefix == null ? "" : prefix;
        __attrKind = 0;

        if (p == "xmlns" || (p.Length == 0 && localName == "xmlns" && (ns == null || ns == XmlNames.Xmlns)))
        {
            // The declaration of a namespace, that the document has to say.
            __attrKind = 1;
            __attrPrefix = p == "xmlns" ? localName : "";
            __attrName = p == "xmlns" ? "xmlns:" + localName : "xmlns";
        }
        else
        {
            if (!XmlConvert.IsNCName(localName))
                throw new ArgumentException("The '" + localName + "' name is not a valid local name.");

            if (ns != null && ns.Length > 0)
            {
                if (p.Length == 0 || __Lookup(p) != ns)
                {
                    String? found = p.Length == 0 ? __FindPrefix(ns, false) : null;

                    if (found != null)
                    {
                        p = found;
                    }
                    else
                    {
                        if (p.Length == 0)
                            p = __NewPrefix();

                        __Declare(p, ns);
                    }
                }
            }
            else if (p.Length > 0 && __Lookup(p) == null)
            {
                throw new ArgumentException("An undefined prefix '" + p + "' is used.");
            }

            __attrName = p.Length > 0 ? p + ":" + localName : localName;
        }

        __attrValue = new StringBuilder();
        __inAttribute = true;
        __state = 3;
    }

    public override Void WriteEndAttribute()
    {
        if (!__inAttribute)
            throw new InvalidOperationException("WriteEndAttribute was called without WriteStartAttribute.");

        __inAttribute = false;
        __state = 2;

        String value = __attrValue.ToString();

        if (__attrKind == 1)
        {
            // xmlns="uri" : the declaration is in the element once.
            String? bound = __Lookup(__attrPrefix);
            Int32 mark = __stack[__stack.Count - 1].NsMark;
            Boolean declaredHere = false;

            for (Int32 k = mark; k < __nsPrefix.Count; k++)
            {
                if (__nsPrefix[k] == __attrPrefix)
                    declaredHere = true;
            }

            if (!declaredHere)
            {
                // The declaration is written where the author put it, among the attributes.
                __nsPrefix.Add(__attrPrefix);
                __nsUri.Add(__UnescapeForScope(value));

                XmlWriterAttr d = new XmlWriterAttr();
                d.Name = __attrName;
                d.Value = value;
                __attrs.Add(d);
            }

            return;
        }

        for (Int32 k = 0; k < __attrs.Count; k++)
        {
            if (__attrs[k].Name == __attrName)
                throw new XmlException("'" + __attrName + "' is a duplicate attribute name.");
        }

        XmlWriterAttr a = new XmlWriterAttr();
        a.Name = __attrName;
        a.Value = value;
        __attrs.Add(a);
    }

    // ---- The content

    public override Void WriteString(String? text)
    {
        __CheckOpen();

        if (text == null || text.Length == 0)
        {
            if (!__inAttribute)
            {
                __Content(true);
            }

            return;
        }

        if (__inAttribute)
        {
            __attrValue.Append(__Escape(text, true));
            return;
        }

        __Content(true);
        __out.Write(__Escape(text, false));
    }

    public override Void WriteCData(String? text)
    {
        __CheckOpen();
        __InContent("CDATA");
        __Content(true);

        String t = text == null ? "" : text;

        if (__settings.CheckCharacters && XmlConvert.FindInvalidChar(t) >= 0)
            throw new ArgumentException("Invalid XML character: '" + __Hex(t[XmlConvert.FindInvalidChar(t)]) + "'.");

        __out.Write("<![CDATA[" + t.Replace("]]>", "]]]]><![CDATA[>") + "]]>");
    }

    public override Void WriteComment(String? text)
    {
        __CheckOpen();
        __InContent("Comment");

        String t = text == null ? "" : text;

        if (t.IndexOf("--") >= 0 || (t.Length > 0 && t[t.Length - 1] == '-'))
            throw new ArgumentException("An XML comment cannot contain '--', and '-' cannot be the last character.");

        if (__settings.CheckCharacters && XmlConvert.FindInvalidChar(t) >= 0)
            throw new ArgumentException("Invalid XML character: '" + __Hex(t[XmlConvert.FindInvalidChar(t)]) + "'.");

        __FlushTag(false);
        __BeforeNode();
        __Touch();
        __out.Write("<!--" + t + "-->");
    }

    public override Void WriteProcessingInstruction(String name, String? text)
    {
        __CheckOpen();
        __InContent("ProcessingInstruction");

        if (name == null || !XmlConvert.IsNCName(name))
            throw new ArgumentException("Cannot write a processing instruction: '" + name + "' is not a valid name.");

        if (name.Length == 3 && name.ToLower() == "xml")
            throw new ArgumentException("Cannot write XML declaration. WriteStartDocument method has already written it.");

        String t = text == null ? "" : text;

        if (t.IndexOf("?>") >= 0)
            throw new ArgumentException("The text of a processing instruction cannot contain '?>'.");

        __FlushTag(false);
        __BeforeNode();
        __Touch();
        __out.Write("<?" + name + (t.Length > 0 ? " " + t : "") + "?>");
    }

    public override Void WriteRaw(String data)
    {
        __CheckOpen();

        if (__inAttribute)
        {
            __attrValue.Append(data);
            return;
        }

        __Content(true);
        __out.Write(data);
    }

    public override Void WriteWhitespace(String? ws)
    {
        __CheckOpen();

        String t = ws == null ? "" : ws;

        if (!XmlConvert.IsWhitespace(t))
            throw new ArgumentException("Only white space characters should be used.");

        if (__inAttribute)
        {
            __attrValue.Append(__Escape(t, true));
            return;
        }

        __FlushTag(false);
        __out.Write(t);
    }

    public override Void WriteEntityRef(String name)
    {
        __CheckOpen();
        XmlConvert.VerifyName(name);

        if (__inAttribute)
        {
            __attrValue.Append("&" + name + ";");
            return;
        }

        __Content(true);
        __out.Write("&" + name + ";");
    }

    public override Void WriteCharEntity(Char ch)
    {
        __CheckOpen();

        if (Char.IsSurrogate(ch))
            throw new ArgumentException("Invalid surrogate pair: a character entity is a character of the basic plane.");

        String text = "&#x" + ((Int32)ch).ToString("X") + ";";

        if (__inAttribute)
        {
            __attrValue.Append(text);
            return;
        }

        __Content(true);
        __out.Write(text);
    }

    // ---- The namespaces

    public override String? LookupPrefix(String ns)
    {
        if (ns == null)
            throw new ArgumentException("ns");

        return __FindPrefix(ns, true);
    }

    // The innermost binding of the prefix.
    private String? __Lookup(String prefix)
    {
        for (Int32 k = __nsPrefix.Count - 1; k >= 0; k--)
        {
            if (__nsPrefix[k] == prefix)
                return __nsUri[k];
        }

        return null;
    }

    // A prefix that is bound to the namespace and not hidden by another binding.
    private String? __FindPrefix(String ns, Boolean allowDefault)
    {
        for (Int32 k = __nsPrefix.Count - 1; k >= 0; k--)
        {
            if (__nsUri[k] == ns && (allowDefault || __nsPrefix[k].Length > 0) && __Lookup(__nsPrefix[k]) == ns)
                return __nsPrefix[k];
        }

        return null;
    }

    // The declaration is made in the start tag, and is known by the elements that are inside.
    private Void __Declare(String prefix, String ns)
    {
        __nsPrefix.Add(prefix);
        __nsUri.Add(ns);
        __decls.Add(prefix);
        __declUris.Add(ns);
    }

    private String __NewPrefix()
    {
        while (true)
        {
            __prefixCounter++;
            String p = "p" + __prefixCounter;

            if (__Lookup(p) == null)
                return p;
        }

        return "p";
    }

    // The text of an attribute that was escaped is the namespace.
    private String __UnescapeForScope(String escaped)
    {
        return escaped.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&#xD;", "\r").Replace("&#xA;", "\n")
            .Replace("&#x9;", "\t").Replace("&amp;", "&");
    }

    // ---- The text of the tags

    // The start tag that is kept is written.
    private Void __FlushTag(Boolean empty)
    {
        if (!__tagOpen)
            return;

        __tagOpen = false;
        StringBuilder sb = new StringBuilder();
        sb.Append('<').Append(__tagName);
        Int32 depth = __stack.Count;

        // The declarations come first.
        for (Int32 k = 0; k < __decls.Count; k++)
        {
            __AppendAttr(sb, __decls[k].Length > 0 ? "xmlns:" + __decls[k] : "xmlns", __Escape(__declUris[k], true), depth);
        }

        for (Int32 k = 0; k < __attrs.Count; k++)
            __AppendAttr(sb, __attrs[k].Name, __attrs[k].Value, depth);

        __decls.Clear();
        __declUris.Clear();
        __attrs.Clear();

        sb.Append(empty ? " />" : ">");
        __out.Write(sb.ToString());
    }

    private Void __AppendAttr(StringBuilder sb, String name, String value, Int32 depth)
    {
        if (__settings.Indent && __settings.NewLineOnAttributes)
        {
            sb.Append(__settings.NewLineChars);

            for (Int32 k = 0; k < depth; k++)
                sb.Append(__settings.IndentChars);
        }
        else
        {
            sb.Append(' ');
        }

        sb.Append(name).Append("=\"").Append(value).Append('"');
    }

    // The text is in an element (else the document has text outside of its root).
    private Void __Content(Boolean text)
    {
        __FlushTag(false);

        if (__stack.Count == 0)
        {
            if (!__settings.ConformanceFragment && __state <= 1 && text)
                throw new InvalidOperationException("Token Text in state " + (__state == 0 ? "Start" : "Prolog") + " would result in an invalid XML document.");

            return;
        }

        __stack[__stack.Count - 1].Mixed = true;
    }

    // A comment, an instruction or CDATA is not in an attribute.
    private Void __InContent(String what)
    {
        if (__inAttribute)
            throw new InvalidOperationException("Token " + what + " in state Attribute would result in an invalid XML document.");
    }

    // Before a node that is not text: its line, when the document is indented.
    private Void __BeforeNode()
    {
        if (__settings.Indent && __wrote)
        {
            if (__stack.Count == 0)
            {
                __NewLine(0);
            }
            else if (!__stack[__stack.Count - 1].Mixed)
            {
                __NewLine(__stack.Count);
            }
        }

        __wrote = true;
    }

    // The node is a child of the element (a comment is one).
    private Void __Touch()
    {
        if (__stack.Count > 0)
            __stack[__stack.Count - 1].HasChild = true;
    }

    private Void __NewLine(Int32 depth)
    {
        __out.Write(__settings.NewLineChars);

        for (Int32 k = 0; k < depth; k++)
            __out.Write(__settings.IndentChars);
    }

    // ---- Escaping

    private String __Escape(String text, Boolean attr)
    {
        StringBuilder sb = null;

        for (Int32 k = 0; k < text.Length; k++)
        {
            Char c = text[k];
            String? rep = null;

            switch (c)
            {
                case '&':
                    rep = "&amp;";
                    break;

                case '<':
                    rep = "&lt;";
                    break;

                case '>':
                    rep = "&gt;";
                    break;

                case '"':
                    if (attr)
                        rep = "&quot;";

                    break;

                case '\r':
                    rep = "&#xD;";
                    break;

                case '\n':
                    if (attr)
                        rep = "&#xA;";

                    break;

                case '\t':
                    if (attr)
                        rep = "&#x9;";

                    break;

                default:
                    if (__settings.CheckCharacters)
                    {
                        if (Char.IsHighSurrogate(c) && k + 1 < text.Length && Char.IsLowSurrogate(text[k + 1]))
                        {
                            if (sb != null)
                                sb.Append(c).Append(text[k + 1]);

                            k++;
                            continue;
                        }

                        if (Char.IsSurrogate(c) || !XmlConvert.IsXmlChar(c))
                            throw new ArgumentException("Invalid XML character: '" + __Hex(c) + "'.");
                    }

                    break;
            }

            if (rep != null)
            {
                if (sb == null)
                {
                    sb = new StringBuilder();
                    sb.Append(text, 0, k);
                }

                sb.Append(rep);
            }
            else if (sb != null)
            {
                sb.Append(c);
            }
        }

        return sb == null ? text : sb.ToString();
    }

    private static String __Hex(Char c)
    {
        String digits = "0123456789ABCDEF";
        Int32 n = (Int32)c;
        return "0x" + digits[(n >> 12) & 15].ToString() + digits[(n >> 8) & 15] + digits[(n >> 4) & 15] + digits[n & 15];
    }

    // ---- Closing

    private Void __CheckOpen()
    {
        if (__state == 5)
            throw new InvalidOperationException("The XmlWriter is closed.");
    }

    public override Void Flush()
    {
        if (__state != 5)
            __out.Flush();
    }

    public override Void Close()
    {
        if (__state == 5)
            return;

        if (__inAttribute)
            WriteEndAttribute();

        while (__stack.Count > 0)
            WriteEndElement();

        __out.Flush();
        __state = 5;

        if (__settings.CloseOutput)
            __out.Close();
    }

    private TextWriter __out;
    private XmlWriterSettings __settings;
    private String __encodingName;

    // 0 start, 1 prolog, 2 element (a start tag is open), 3 attribute, 4 content, 5 closed (the values of WriteState).
    private Int32 __state;

    private List<XmlWriterElement> __stack;
    private List<String> __nsPrefix;
    private List<String> __nsUri;
    private Int32 __prefixCounter;

    // The start tag that is kept.
    private Boolean __tagOpen;
    private String __tagName = "";
    private List<XmlWriterAttr> __attrs;
    private List<String> __decls;
    private List<String> __declUris;

    private Boolean __inAttribute;
    private Int32 __attrKind;
    private String __attrName = "";
    private String __attrPrefix = "";
    private StringBuilder __attrValue;

    private Boolean __wrote;
    private Boolean __rootWritten;
}
