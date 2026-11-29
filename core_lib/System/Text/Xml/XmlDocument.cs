/*
 *  System.dll
 *
 *  XmlDocument: the document that is a tree of nodes in memory (the DOM) that is loaded from a text and saved to one, and the
 *  helpers: the name table and the manager of the namespaces (for the paths).
 */

namespace Text.Xml;

using Collections;
using IO;
using Text;

////////// ////////// ////////// ////////// //////////

// The names (the strings) that a document has, one of each.
public class XmlNameTable
{
    public XmlNameTable()
    {
        __names = new Dictionary<String, String>();
    }

    // The string that the table has for the name, or the name that is added.
    public String Add(String name)
    {
        String? found;

        if (__names.TryGetValue(name, out found))
            return found;

        __names.Add(name, name);
        return name;
    }

    // The string of the table, null when it has none.
    public String? Get(String name)
    {
        String? found;
        return __names.TryGetValue(name, out found) ? found : null;
    }

    private Dictionary<String, String> __names;
}

////////// ////////// ////////// ////////// //////////

// The prefixes of the names of a path (the prefixes of the document are not those that the path has) and the scopes of them.
public class XmlNamespaceManager
{
    public XmlNamespaceManager(XmlNameTable nameTable)
    {
        __table = nameTable;
        __prefixes = new List<String>();
        __uris = new List<String>();
        __marks = new List<Int32>();
    }

    public XmlNameTable NameTable => __table;

    // The namespace of the names that have no prefix.
    public String DefaultNamespace
    {
        get
        {
            String? uri = LookupNamespace("");
            return uri == null ? "" : uri;
        }
    }

    public Void AddNamespace(String prefix, String uri)
    {
        if (prefix == null || uri == null)
            throw new ArgumentException("prefix");

        if (prefix == "xml" || prefix == "xmlns")
            throw new ArgumentException("Prefix \"" + prefix + "\" is reserved for use by XML.");

        __prefixes.Add(prefix);
        __uris.Add(uri);
    }

    public Void RemoveNamespace(String prefix, String uri)
    {
        for (Int32 k = __prefixes.Count - 1; k >= 0; k--)
        {
            if (__prefixes[k] == prefix && __uris[k] == uri)
            {
                __prefixes.RemoveAt(k);
                __uris.RemoveAt(k);
                return;
            }
        }
    }

    // The namespace of the prefix: null when there is none.
    public String? LookupNamespace(String prefix)
    {
        if (prefix == "xml")
            return XmlNames.Xml;

        if (prefix == "xmlns")
            return XmlNames.Xmlns;

        for (Int32 k = __prefixes.Count - 1; k >= 0; k--)
        {
            if (__prefixes[k] == prefix)
                return __uris[k];
        }

        return null;
    }

    public String? LookupPrefix(String uri)
    {
        if (uri == XmlNames.Xml)
            return "xml";

        if (uri == XmlNames.Xmlns)
            return "xmlns";

        for (Int32 k = __prefixes.Count - 1; k >= 0; k--)
        {
            if (__uris[k] == uri && LookupNamespace(__prefixes[k]) == uri)
                return __prefixes[k];
        }

        return null;
    }

    public Boolean HasNamespace(String prefix)
    {
        for (Int32 k = __prefixes.Count - 1; k >= 0; k--)
        {
            if (__prefixes[k] == prefix)
                return true;
        }

        return false;
    }

    // The declarations that follow belong to a new scope, that PopScope ends.
    public Void PushScope()
    {
        __marks.Add(__prefixes.Count);
    }

    public Boolean PopScope()
    {
        if (__marks.Count == 0)
            return false;

        Int32 mark = __marks[__marks.Count - 1];
        __marks.RemoveAt(__marks.Count - 1);
        __prefixes.RemoveRange(mark, __prefixes.Count - mark);
        __uris.RemoveRange(mark, __uris.Count - mark);
        return true;
    }

    private XmlNameTable __table;
    private List<String> __prefixes;
    private List<String> __uris;
    private List<Int32> __marks;
}

////////// ////////// ////////// ////////// //////////

public class XmlDocument : XmlNode
{
    public XmlDocument() : base(null)
    {
        __nameTable = new XmlNameTable();
    }

    public XmlDocument(XmlNameTable nameTable) : base(null)
    {
        __nameTable = nameTable;
    }

    public override XmlNodeType NodeType => XmlNodeType.Document;

    public override String Name => "#document";

    internal override XmlDocument Doc => this;

    public override XmlDocument? OwnerDocument => null;

    public XmlNameTable NameTable => __nameTable;

    // The white space between the elements is nodes of the document (it is not when the document is loaded, the default).
    public Boolean PreserveWhitespace { get; set; }

    // The root element.
    public XmlElement? DocumentElement
    {
        get
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            {
                if (n.NodeType == XmlNodeType.Element)
                    return (XmlElement)n;
            }

            return null;
        }
    }

    public XmlDocumentType? DocumentType
    {
        get
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            {
                if (n.NodeType == XmlNodeType.DocumentType)
                    return (XmlDocumentType)n;
            }

            return null;
        }
    }

    internal override Boolean CanContain(XmlNode child)
    {
        switch (child.NodeType)
        {
            case XmlNodeType.Element:
            case XmlNodeType.Comment:
            case XmlNodeType.ProcessingInstruction:
            case XmlNodeType.XmlDeclaration:
            case XmlNodeType.DocumentType:
                return true;

            default:
                return false;
        }
    }

    // One root element, the declaration is the first node, the type is before the root element.
    internal override Void __Check(XmlNode newChild, XmlNode? refChild)
    {
        switch (newChild.NodeType)
        {
            case XmlNodeType.Element:
                if (DocumentElement != null)
                    throw new InvalidOperationException("This document already has a 'DocumentElement' node.");

                for (XmlNode? n = refChild; n != null; n = n.NodeNext)
                {
                    if (n.NodeType == XmlNodeType.DocumentType || n.NodeType == XmlNodeType.XmlDeclaration)
                        throw new InvalidOperationException("The root element cannot be before the document type or the declaration.");
                }

                break;

            case XmlNodeType.XmlDeclaration:
                if (NodeFirst != null)
                    throw new InvalidOperationException("The XML declaration is the first node of the document.");

                break;

            case XmlNodeType.DocumentType:
                if (DocumentType != null)
                    throw new InvalidOperationException("This document already has a 'DocumentType' node.");

                for (XmlNode? n = NodeFirst; n != null && n != refChild; n = n.NodeNext)
                {
                    if (n.NodeType == XmlNodeType.Element)
                        throw new InvalidOperationException("The document type must be before the root element.");
                }

                break;

            default:
                break;
        }
    }

    public override String InnerXml
    {
        get => base.InnerXml;
        set
        {
            RemoveAll();

            if (value != null && value.Length > 0)
            {
                XmlDocument tmp = new XmlDocument();
                tmp.PreserveWhitespace = PreserveWhitespace;
                tmp.LoadXml(value);

                XmlNode? n = tmp.NodeFirst;

                while (n != null)
                {
                    XmlNode? next = n.NodeNext;
                    AppendChild(__Import(n, true));
                    n = next;
                }
            }
        }
    }

    // ---- Making the nodes (they are not in the document until they are inserted)

    private String __Prefix(String qualifiedName, out String local)
    {
        if (qualifiedName == null)
            throw new ArgumentException("name");

        Int32 colon = qualifiedName.IndexOf(':');

        if (colon < 0)
        {
            local = qualifiedName;
            return "";
        }

        local = qualifiedName.Substring(colon + 1);
        return qualifiedName.Substring(0, colon);
    }

    private Void __VerifyName(String prefix, String local, String full)
    {
        if (local.Length == 0 || !XmlConvert.IsNCName(local) || (prefix.Length > 0 && !XmlConvert.IsNCName(prefix)))
            throw new XmlException("The '" + full + "' name is not valid.");
    }

    public XmlElement CreateElement(String name)
    {
        String local = "";
        String prefix = __Prefix(name, out local);
        __VerifyName(prefix, local, name);
        return new XmlElement(prefix, local, "", this);
    }

    public XmlElement CreateElement(String qualifiedName, String? namespaceURI)
    {
        String local = "";
        String prefix = __Prefix(qualifiedName, out local);
        __VerifyName(prefix, local, qualifiedName);
        return new XmlElement(prefix, local, namespaceURI == null ? "" : namespaceURI, this);
    }

    public XmlElement CreateElement(String? prefix, String localName, String? namespaceURI)
    {
        String p = prefix == null ? "" : prefix;
        __VerifyName(p, localName, p.Length > 0 ? p + ":" + localName : localName);
        return new XmlElement(p, localName, namespaceURI == null ? "" : namespaceURI, this);
    }

    public XmlAttribute CreateAttribute(String name)
    {
        String local = "";
        String prefix = __Prefix(name, out local);

        // The declarations of the namespaces and the attributes xml: have their namespaces.
        if (prefix == "xmlns" || (prefix.Length == 0 && local == "xmlns"))
            return new XmlAttribute(prefix, local, XmlNames.Xmlns, this);

        __VerifyName(prefix, local, name);
        return new XmlAttribute(prefix, local, prefix == "xml" ? XmlNames.Xml : "", this);
    }

    public XmlAttribute CreateAttribute(String qualifiedName, String? namespaceURI)
    {
        String local = "";
        String prefix = __Prefix(qualifiedName, out local);

        if (prefix == "xmlns" || (prefix.Length == 0 && local == "xmlns"))
            return new XmlAttribute(prefix, local, XmlNames.Xmlns, this);

        __VerifyName(prefix, local, qualifiedName);
        return new XmlAttribute(prefix, local, namespaceURI == null ? "" : namespaceURI, this);
    }

    public XmlAttribute CreateAttribute(String? prefix, String localName, String? namespaceURI)
    {
        String p = prefix == null ? "" : prefix;

        if (p == "xmlns" || (p.Length == 0 && localName == "xmlns"))
            return new XmlAttribute(p, localName, XmlNames.Xmlns, this);

        __VerifyName(p, localName, p.Length > 0 ? p + ":" + localName : localName);
        return new XmlAttribute(p, localName, namespaceURI == null ? "" : namespaceURI, this);
    }

    public XmlText CreateTextNode(String? text) => new XmlText(text, this);

    public XmlCDataSection CreateCDataSection(String? data) => new XmlCDataSection(data, this);

    public XmlComment CreateComment(String? data) => new XmlComment(data, this);

    public XmlWhitespace CreateWhitespace(String? text)
    {
        if (!XmlConvert.IsWhitespace(text))
            throw new ArgumentException("Only white space characters should be used.");

        return new XmlWhitespace(text, this);
    }

    public XmlSignificantWhitespace CreateSignificantWhitespace(String? text)
    {
        if (!XmlConvert.IsWhitespace(text))
            throw new ArgumentException("Only white space characters should be used.");

        return new XmlSignificantWhitespace(text, this);
    }

    public XmlProcessingInstruction CreateProcessingInstruction(String target, String? data)
    {
        if (target == null || !XmlConvert.IsNCName(target))
            throw new XmlException("The '" + target + "' name is not valid.");

        return new XmlProcessingInstruction(target, data == null ? "" : data, this);
    }

    public XmlDeclaration CreateXmlDeclaration(String version, String? encoding, String? standalone)
    {
        if (version != "1.0")
            throw new ArgumentException("Wrong XML version information. The XML must match the production: VersionNum ::= '1.' [0-9]+.");

        XmlDeclaration d = new XmlDeclaration(version, encoding, null, this);
        d.Standalone = standalone;
        return d;
    }

    public XmlDocumentType CreateDocumentType(String name, String? publicId, String? systemId, String? internalSubset)
    {
        XmlConvert.VerifyName(name);
        return new XmlDocumentType(name, publicId, systemId, internalSubset, this);
    }

    public XmlDocumentFragment CreateDocumentFragment() => new XmlDocumentFragment(this);

    // A node of the type; the name is the name of an element or an attribute, the target of an instruction.
    public XmlNode CreateNode(XmlNodeType type, String name, String? namespaceURI)
    {
        switch (type)
        {
            case XmlNodeType.Element:
                return CreateElement(name, namespaceURI);

            case XmlNodeType.Attribute:
                return CreateAttribute(name, namespaceURI);

            case XmlNodeType.Text:
                return CreateTextNode("");

            case XmlNodeType.CDATA:
                return CreateCDataSection("");

            case XmlNodeType.Comment:
                return CreateComment("");

            case XmlNodeType.ProcessingInstruction:
                return CreateProcessingInstruction(name, "");

            case XmlNodeType.DocumentFragment:
                return CreateDocumentFragment();

            case XmlNodeType.Whitespace:
                return CreateWhitespace("");

            case XmlNodeType.SignificantWhitespace:
                return CreateSignificantWhitespace("");

            default:
                throw new ArgumentException("Cannot create a node of the type '" + type + "'.");
        }
    }

    // ---- Importing and copying

    // A copy of the node (of another document) that is a node of this one.
    public XmlNode ImportNode(XmlNode node, Boolean deep)
    {
        if (node == null)
            throw new ArgumentException("node");

        return __Import(node, deep);
    }

    internal XmlNode __Import(XmlNode node, Boolean deep)
    {
        switch (node.NodeType)
        {
            case XmlNodeType.Element:
            {
                XmlElement e = new XmlElement(node.Prefix, node.LocalName, node.NamespaceURI, this);
                XmlAttributeCollection? attrs = node.Attributes;

                for (Int32 k = 0; attrs != null && k < attrs.Count; k++)
                    e.Attributes.Append((XmlAttribute)__Import(attrs[k], true));

                if (deep)
                {
                    for (XmlNode? n = node.NodeFirst; n != null; n = n.NodeNext)
                        e.AppendChild(__Import(n, true));
                }

                e.IsEmpty = ((XmlElement)node).IsEmpty && e.NodeFirst == null;
                return e;
            }

            case XmlNodeType.Attribute:
            {
                XmlAttribute a = new XmlAttribute(node.Prefix, node.LocalName, node.NamespaceURI, this);
                a.Value = node.Value;
                return a;
            }

            case XmlNodeType.Text:
                return new XmlText(node.Value, this);

            case XmlNodeType.CDATA:
                return new XmlCDataSection(node.Value, this);

            case XmlNodeType.Comment:
                return new XmlComment(node.Value, this);

            case XmlNodeType.Whitespace:
                return new XmlWhitespace(node.Value, this);

            case XmlNodeType.SignificantWhitespace:
                return new XmlSignificantWhitespace(node.Value, this);

            case XmlNodeType.ProcessingInstruction:
                return new XmlProcessingInstruction(node.Name, node.Value, this);

            case XmlNodeType.XmlDeclaration:
            {
                XmlDeclaration d = (XmlDeclaration)node;
                return new XmlDeclaration(d.Version, d.Encoding, d.Standalone, this);
            }

            case XmlNodeType.DocumentType:
            {
                XmlDocumentType t = (XmlDocumentType)node;
                return new XmlDocumentType(t.Name, t.PublicId, t.SystemId, t.InternalSubset, this);
            }

            case XmlNodeType.DocumentFragment:
            {
                XmlDocumentFragment f = new XmlDocumentFragment(this);

                if (deep)
                {
                    for (XmlNode? n = node.NodeFirst; n != null; n = n.NodeNext)
                        f.AppendChild(__Import(n, true));
                }

                return f;
            }

            default:
                throw new InvalidOperationException("Cannot import a node of the type '" + node.NodeType + "'.");
        }
    }

    public override XmlNode CloneNode(Boolean deep)
    {
        XmlDocument copy = new XmlDocument();
        copy.PreserveWhitespace = PreserveWhitespace;

        if (deep)
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
                copy.AppendChild(copy.__Import(n, true));
        }

        return copy;
    }

    // The nodes of a text, the content of an element or a fragment: the namespaces that the context has are those of the text.
    internal XmlNode __ParseFragment(String xml, XmlNode context)
    {
        StringBuilder wrapper = new StringBuilder();
        List<String> seen = new List<String>();
        wrapper.Append("<__fragment__");

        for (XmlNode? n = context; n != null; n = n.NodeParent)
        {
            XmlAttributeCollection? attrs = n.Attributes;

            for (Int32 k = 0; attrs != null && k < attrs.Count; k++)
            {
                XmlAttribute a = attrs[k];

                if (a.NamespaceURI == XmlNames.Xmlns && !seen.Contains(a.Name))
                {
                    seen.Add(a.Name);
                    wrapper.Append(" " + a.Name + "=\"" + XmlReader.__Escape(a.Value) + "\"");
                }
            }
        }

        wrapper.Append(">").Append(xml).Append("</__fragment__>");

        XmlDocument tmp = new XmlDocument();
        tmp.PreserveWhitespace = PreserveWhitespace;
        tmp.LoadXml(wrapper.ToString());

        XmlDocumentFragment fragment = new XmlDocumentFragment(this);

        for (XmlNode? n = tmp.DocumentElement.NodeFirst; n != null; n = n.NodeNext)
            fragment.AppendChild(__Import(n, true));

        return fragment;
    }

    // ---- The elements of a name

    // All the elements of the name ("*" is any), in the order of the document.
    public XmlNodeList GetElementsByTagName(String name)
    {
        List<XmlNode> found = new List<XmlNode>();
        CollectElements(name, null, null, found);
        return new XmlArrayNodeList(found);
    }

    public XmlNodeList GetElementsByTagName(String localName, String namespaceURI)
    {
        List<XmlNode> found = new List<XmlNode>();
        CollectElements("", localName, namespaceURI, found);
        return new XmlArrayNodeList(found);
    }

    // ---- Loading

    public Void LoadXml(String xml)
    {
        if (xml == null)
            throw new ArgumentException("xml");

        Load(XmlReader.Create(new StringReader(xml), __ReaderSettings()));
    }

    // Loads the file.
    public Void Load(String filename)
    {
        Load(XmlReader.Create(filename, __ReaderSettings()));
    }

    public Void Load(Stream inStream)
    {
        Load(XmlReader.Create(inStream, __ReaderSettings()));
    }

    public Void Load(TextReader txtReader)
    {
        Load(XmlReader.Create(txtReader, __ReaderSettings()));
    }

    private XmlReaderSettings __ReaderSettings()
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Parse;
        return settings;
    }

    // Loads the nodes that the reader reads (to the end), the nodes that the document has are removed.
    public Void Load(XmlReader reader)
    {
        if (reader == null)
            throw new ArgumentException("reader");

        RemoveAll();

        XmlNode current = this;
        Boolean more = reader.ReadState == Text.Xml.ReadState.Initial ? reader.Read() : reader.ReadState == Text.Xml.ReadState.Interactive;

        while (more)
        {
            switch (reader.NodeType)
            {
                case XmlNodeType.XmlDeclaration:
                    current.AppendChild(CreateXmlDeclaration(reader.GetAttribute("version"), reader.GetAttribute("encoding"), reader.GetAttribute("standalone")));
                    break;

                case XmlNodeType.DocumentType:
                    current.AppendChild(new XmlDocumentType(reader.Name, reader.GetAttribute("PUBLIC"), reader.GetAttribute("SYSTEM"), reader.Value, this));
                    break;

                case XmlNodeType.Element:
                {
                    XmlElement e = new XmlElement(reader.Prefix, reader.LocalName, reader.NamespaceURI, this);
                    Boolean empty = reader.IsEmptyElement;

                    if (reader.MoveToFirstAttribute())
                    {
                        do
                        {
                            XmlAttribute a = new XmlAttribute(reader.Prefix, reader.LocalName, reader.NamespaceURI, this);
                            a.Value = reader.Value;
                            e.Attributes.Append(a);
                        }
                        while (reader.MoveToNextAttribute());

                        reader.MoveToElement();
                    }

                    current.AppendChild(e);
                    e.IsEmpty = empty;

                    if (!empty)
                        current = e;

                    break;
                }

                case XmlNodeType.EndElement:
                    if (current.NodeParent != null)
                        current = current.NodeParent;

                    break;

                case XmlNodeType.Text:
                    current.AppendChild(new XmlText(reader.Value, this));
                    break;

                case XmlNodeType.CDATA:
                    current.AppendChild(new XmlCDataSection(reader.Value, this));
                    break;

                case XmlNodeType.Comment:
                    current.AppendChild(new XmlComment(reader.Value, this));
                    break;

                case XmlNodeType.ProcessingInstruction:
                    current.AppendChild(new XmlProcessingInstruction(reader.Name, reader.Value, this));
                    break;

                case XmlNodeType.Whitespace:
                    if (PreserveWhitespace)
                        current.AppendChild(new XmlWhitespace(reader.Value, this));

                    break;

                case XmlNodeType.SignificantWhitespace:
                    current.AppendChild(new XmlSignificantWhitespace(reader.Value, this));
                    break;

                default:
                    break;
            }

            more = reader.Read();
        }

        reader.Close();
    }

    // ---- Saving

    // The declaration says the encoding of the file; UTF-8 when it says none.
    private Encoding __Encoding()
    {
        XmlNode? first = NodeFirst;

        if (first != null && first.NodeType == XmlNodeType.XmlDeclaration && ((XmlDeclaration)first).Encoding.Length > 0)
            return Encoding.GetEncoding(((XmlDeclaration)first).Encoding);

        return Encoding.UTF8;
    }

    public Void Save(String filename)
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.Encoding = __Encoding();
        XmlWriter writer = XmlWriter.Create(filename, settings);
        WriteTo(writer);
        writer.Close();
    }

    public Void Save(Stream outStream)
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.Encoding = __Encoding();
        XmlWriter writer = XmlWriter.Create(outStream, settings);
        WriteTo(writer);
        writer.Flush();
    }

    public Void Save(TextWriter writer)
    {
        XmlWriter w = XmlWriter.Create(writer);
        WriteTo(w);
        w.Flush();
    }

    public Void Save(XmlWriter w)
    {
        WriteTo(w);
        w.Flush();
    }

    public override Void WriteTo(XmlWriter w)
    {
        WriteContentTo(w);
    }

    public override Void WriteContentTo(XmlWriter w)
    {
        for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            n.WriteTo(w);
    }

    private XmlNameTable __nameTable;
}
