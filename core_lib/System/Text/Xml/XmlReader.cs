/*
 *  System.dll
 *
 *  XmlReader: reads the nodes of an XML text one after the other (the pull parser). The text is read when the reader is made: a reader
 *  of a stream or a file decodes the bytes (the byte order mark, or the encoding of the declaration, else UTF-8).
 */

namespace Text.Xml;

using IO;
using Text;

////////// ////////// ////////// ////////// //////////

// The namespaces of XML that have a meaning.
internal static class XmlNames
{
    public static String Xml => "http://www.w3.org/XML/1998/namespace";

    public static String Xmlns => "http://www.w3.org/2000/xmlns/";
}

////////// ////////// ////////// ////////// //////////

public abstract class XmlReader : IDisposable
{
    // ---- The current node

    public abstract XmlNodeType NodeType { get; }

    // The name with the prefix: "a:b".
    public abstract String Name { get; }

    public abstract String LocalName { get; }

    public abstract String Prefix { get; }

    public abstract String NamespaceURI { get; }

    // The text of a text, a comment, a CDATA section, a processing instruction, a declaration or an attribute; "" for the others.
    public abstract String Value { get; }

    // The number of the elements that have the node (an attribute has one more than its element).
    public abstract Int32 Depth { get; }

    // The element is written <a/>: it has no end element.
    public abstract Boolean IsEmptyElement { get; }

    public abstract Int32 AttributeCount { get; }

    public abstract Boolean EOF { get; }

    public abstract Text.Xml.ReadState ReadState { get; }

    // The line (the first is 1) and the position in it (the first is 1) of the current node.
    public abstract Int32 LineNumber { get; }

    public abstract Int32 LinePosition { get; }

    public Boolean HasValue
    {
        get
        {
            switch (NodeType)
            {
                case XmlNodeType.Attribute:
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.ProcessingInstruction:
                case XmlNodeType.Comment:
                case XmlNodeType.DocumentType:
                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace:
                case XmlNodeType.XmlDeclaration:
                    return true;

                default:
                    return false;
            }
        }
    }

    public Boolean HasAttributes => AttributeCount > 0;

    // ---- The attributes

    public abstract String? GetAttribute(String name);

    public abstract String? GetAttribute(String name, String namespaceURI);

    public abstract String GetAttribute(Int32 index);

    public String? this[String name] => GetAttribute(name);

    public String? this[String name, String namespaceURI] => GetAttribute(name, namespaceURI);

    public String this[Int32 index] => GetAttribute(index);

    public abstract Boolean MoveToAttribute(String name);

    public abstract Boolean MoveToAttribute(String name, String namespaceURI);

    public abstract Void MoveToAttribute(Int32 index);

    public abstract Boolean MoveToFirstAttribute();

    public abstract Boolean MoveToNextAttribute();

    // From an attribute back to its element.
    public abstract Boolean MoveToElement();

    // On an attribute: its value is a text node (the first call), then false.
    public abstract Boolean ReadAttributeValue();

    // The namespace that the prefix has here, null when there is none ("" is the default namespace).
    public abstract String? LookupNamespace(String prefix);

    // ---- Moving

    // The next node: false at the end of the text.
    public abstract Boolean Read();

    public abstract Void Close();

    public Void Dispose() => Close();

    // Skips the children of the element, and the element: the reader is on the node that follows.
    public virtual Void Skip()
    {
        if (ReadState != Text.Xml.ReadState.Interactive)
            return;

        if (NodeType == XmlNodeType.Attribute)
            MoveToElement();

        if (NodeType == XmlNodeType.Element && !IsEmptyElement)
        {
            Int32 depth = Depth;

            while (Read() && !(Depth == depth && NodeType == XmlNodeType.EndElement))
            {
            }
        }

        Read();
    }

    // Moves to the next node that is not white space, a comment, an instruction, a declaration or a document type; returns its type.
    public virtual XmlNodeType MoveToContent()
    {
        if (ReadState == Text.Xml.ReadState.Initial)
            Read();

        while (ReadState == Text.Xml.ReadState.Interactive)
        {
            switch (NodeType)
            {
                case XmlNodeType.Attribute:
                    MoveToElement();
                    return NodeType;

                case XmlNodeType.Element:
                case XmlNodeType.EndElement:
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.EntityReference:
                case XmlNodeType.EndEntity:
                    return NodeType;

                default:
                    Read();
                    break;
            }
        }

        return NodeType;
    }

    public Boolean IsStartElement() => MoveToContent() == XmlNodeType.Element;

    public Boolean IsStartElement(String name) => MoveToContent() == XmlNodeType.Element && Name == name;

    public Boolean IsStartElement(String localName, String namespaceURI)
    {
        return MoveToContent() == XmlNodeType.Element && LocalName == localName && NamespaceURI == namespaceURI;
    }

    // The element start tag that is the current node: the reader is on what follows it.
    public Void ReadStartElement()
    {
        if (MoveToContent() != XmlNodeType.Element)
            throw __NotExpected("Element");

        Read();
    }

    public Void ReadStartElement(String name)
    {
        if (MoveToContent() != XmlNodeType.Element)
            throw __NotExpected("Element");

        if (Name != name)
            throw __Error("Element '" + name + "' was not found.");

        Read();
    }

    public Void ReadStartElement(String localName, String namespaceURI)
    {
        if (MoveToContent() != XmlNodeType.Element)
            throw __NotExpected("Element");

        if (LocalName != localName || NamespaceURI != namespaceURI)
            throw __Error("Element '" + localName + "' with namespace name '" + namespaceURI + "' was not found.");

        Read();
    }

    public Void ReadEndElement()
    {
        if (MoveToContent() != XmlNodeType.EndElement)
            throw __NotExpected("EndElement");

        Read();
    }

    // The text of the elements: the reader is on what follows its end.
    public String ReadElementString()
    {
        return ReadElementContentAsString();
    }

    public String ReadElementString(String name)
    {
        if (MoveToContent() != XmlNodeType.Element)
            throw __NotExpected("Element");

        if (Name != name)
            throw __Error("Element '" + name + "' was not found.");

        return ReadElementContentAsString();
    }

    public String ReadElementContentAsString()
    {
        if (MoveToContent() != XmlNodeType.Element)
            throw __NotExpected("Element");

        if (IsEmptyElement)
        {
            Read();
            return "";
        }

        Read();
        String text = ReadContentAsString();

        if (NodeType != XmlNodeType.EndElement)
            throw __Error("ReadElementContentAs() methods cannot be called on an element that has child elements.");

        Read();
        return text;
    }

    public Boolean ReadElementContentAsBoolean() => XmlConvert.ToBoolean(ReadElementContentAsString());

    public Int32 ReadElementContentAsInt() => XmlConvert.ToInt32(ReadElementContentAsString());

    public Int64 ReadElementContentAsLong() => XmlConvert.ToInt64(ReadElementContentAsString());

    public Double ReadElementContentAsDouble() => XmlConvert.ToDouble(ReadElementContentAsString());

    public Decimal ReadElementContentAsDecimal() => XmlConvert.ToDecimal(ReadElementContentAsString());

    public DateTime ReadElementContentAsDateTime() => XmlConvert.ToDateTime(ReadElementContentAsString());

    // The text of the text nodes that are here one after the other (a comment or an instruction between them is skipped), the reader is
    // on the first node that is not one of them.
    public String ReadContentAsString()
    {
        StringBuilder sb = new StringBuilder();

        if (NodeType == XmlNodeType.Attribute)
            return Value;

        while (true)
        {
            switch (NodeType)
            {
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace:
                    sb.Append(Value);
                    break;

                case XmlNodeType.Comment:
                case XmlNodeType.ProcessingInstruction:
                    break;

                default:
                    return sb.ToString();
            }

            if (!Read())
                return sb.ToString();
        }

        return sb.ToString();
    }

    public Boolean ReadContentAsBoolean() => XmlConvert.ToBoolean(ReadContentAsString());

    public Int32 ReadContentAsInt() => XmlConvert.ToInt32(ReadContentAsString());

    public Int64 ReadContentAsLong() => XmlConvert.ToInt64(ReadContentAsString());

    public Double ReadContentAsDouble() => XmlConvert.ToDouble(ReadContentAsString());

    public Decimal ReadContentAsDecimal() => XmlConvert.ToDecimal(ReadContentAsString());

    // Reads on to the next element of the name (the name of an element that is deeper is found too).
    public Boolean ReadToFollowing(String name)
    {
        while (Read())
        {
            if (NodeType == XmlNodeType.Element && Name == name)
                return true;
        }

        return false;
    }

    public Boolean ReadToFollowing(String localName, String namespaceURI)
    {
        while (Read())
        {
            if (NodeType == XmlNodeType.Element && LocalName == localName && NamespaceURI == namespaceURI)
                return true;
        }

        return false;
    }

    // Reads on to a child or a deeper element of the name of the element that is the current node.
    public Boolean ReadToDescendant(String name)
    {
        Int32 depth = Depth;

        if (NodeType != XmlNodeType.Element)
        {
            if (ReadState != Text.Xml.ReadState.Initial)
                return false;

            depth = -1;
        }
        else if (IsEmptyElement)
        {
            return false;
        }

        while (Read() && Depth > depth)
        {
            if (NodeType == XmlNodeType.Element && Name == name)
                return true;
        }

        return false;
    }

    // Reads on to the next sibling element of the name, the children of the current element are skipped.
    public Boolean ReadToNextSibling(String name)
    {
        if (ReadState != Text.Xml.ReadState.Interactive)
            return false;

        if (NodeType == XmlNodeType.Attribute)
            MoveToElement();

        Int32 depth = Depth;

        if (NodeType == XmlNodeType.Element && !IsEmptyElement)
        {
            while (Read() && !(NodeType == XmlNodeType.EndElement && Depth == depth))
            {
            }
        }

        while (Read() && Depth >= depth)
        {
            if (NodeType == XmlNodeType.Element && Depth == depth && Name == name)
                return true;
        }

        return false;
    }

    // The XML of the content of the element (the markup of its children), the reader is on what follows its end tag.
    public String ReadInnerXml()
    {
        if (NodeType == XmlNodeType.Attribute)
            return __Escape(Value);

        if (NodeType != XmlNodeType.Element)
            return "";

        if (IsEmptyElement)
        {
            Read();
            return "";
        }

        Int32 depth = Depth;
        Read();

        StringWriter sw = new StringWriter();
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.OmitXmlDeclaration = true;
        settings.ConformanceFragment = true;
        XmlWriter writer = XmlWriter.Create(sw, settings);

        while (!(NodeType == XmlNodeType.EndElement && Depth == depth) && ReadState == Text.Xml.ReadState.Interactive)
            writer.WriteNode(this, false);

        writer.Flush();
        Read();
        return sw.ToString();
    }

    // The XML of the node, with its children.
    public String ReadOuterXml()
    {
        if (NodeType == XmlNodeType.Attribute)
            return Name + "=\"" + __Escape(Value) + "\"";

        if (ReadState != Text.Xml.ReadState.Interactive)
            return "";

        StringWriter sw = new StringWriter();
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.OmitXmlDeclaration = true;
        settings.ConformanceFragment = true;
        XmlWriter writer = XmlWriter.Create(sw, settings);

        writer.WriteNode(this, false);
        writer.Flush();
        return sw.ToString();
    }

    // ---- Makers

    public static XmlReader Create(TextReader input) => Create(input, null);

    public static XmlReader Create(TextReader input, XmlReaderSettings? settings)
    {
        if (input == null)
            throw new ArgumentException("input");

        String text = input.ReadToEnd();

        if (settings != null && settings.CloseInput)
            input.Close();

        return new XmlTextReaderImpl(text, settings);
    }

    public static XmlReader Create(Stream input) => Create(input, null);

    public static XmlReader Create(Stream input, XmlReaderSettings? settings)
    {
        if (input == null)
            throw new ArgumentException("input");

        MemoryStream copy = new MemoryStream();
        input.CopyTo(copy);

        if (settings != null && settings.CloseInput)
            input.Close();

        return new XmlTextReaderImpl(XmlTextReaderImpl.DecodeBytes(copy.ToArray()), settings);
    }

    // The reader of a file.
    public static XmlReader Create(String inputUri) => Create(inputUri, null);

    public static XmlReader Create(String inputUri, XmlReaderSettings? settings)
    {
        if (inputUri == null)
            throw new ArgumentException("inputUri");

        return new XmlTextReaderImpl(XmlTextReaderImpl.DecodeBytes(File.ReadAllBytes(inputUri)), settings);
    }

    // ---- For the classes that derive

    internal XmlException __Error(String message)
    {
        return new XmlException(message, LineNumber, LinePosition);
    }

    private XmlException __NotExpected(String expected)
    {
        return __Error("'" + NodeType + "' is an invalid XmlNodeType, '" + expected + "' was expected.");
    }

    internal static String __Escape(String text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
