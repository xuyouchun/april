/*
 *  System.dll
 *
 *  XElement, XDocument: the element and the document of LINQ to XML, their reading (Parse, Load) and their writing (Save, ToString), and the
 *  methods of the sequences of elements (Elements(), Attributes(), Descendants() ... of a sequence).
 */

using Collections;
using IO;
using Text;

namespace Text.Xml.Linq;

////////// ////////// ////////// ////////// //////////

public class XElement : XContainer
{
    internal List<XAttribute> AttributeList = new List<XAttribute>();

    private XName __name;

    // An element and its content: nodes, strings, attributes, sequences of them, any other object (its text).
    public XElement(XName name, params Object[] content)
    {
        if (name == null)
            throw new ArgumentException("name");

        __name = name;

        Int32 at = 0;
        InsertContent(ref at, content);
    }

    // A copy of an element: its name, attributes and content.
    public XElement(XElement other)
    {
        __name = other.__name;

        for (Int32 k = 0; k < other.AttributeList.Count; k++)
        {
            XAttribute copy = new XAttribute(other.AttributeList[k]);
            copy.Owner = this;
            AttributeList.Add(copy);
        }

        for (Int32 k = 0; k < other.Items.Count; k++)
        {
            XNode copy = other.Items[k].CloneNode();
            copy.Owner = this;
            Items.Add(copy);
        }
    }

    public XName Name
    {
        get { return __name; }
        set
        {
            if (value == null)
                throw new ArgumentException("name");

            __name = value;
        }
    }

    public override XmlNodeType NodeType => XmlNodeType.Element;

    // Whether the element has no content (<a/>); an element whose content is an empty text is not empty (<a></a>).
    public Boolean IsEmpty => Items.Count == 0;

    public Boolean HasAttributes => AttributeList.Count > 0;

    public Boolean HasElements
    {
        get
        {
            for (Int32 k = 0; k < Items.Count; k++)
            {
                if (Items[k] is XElement)
                    return true;
            }

            return false;
        }
    }

    // The text of the element and of all the elements under it. A value that is set is the only content.
    public String Value
    {
        get
        {
            StringBuilder text = new StringBuilder();
            __AppendText(text);
            return text.ToString();
        }
        set
        {
            if (value == null)
                throw new ArgumentException("value");

            RemoveNodes();
            Add(value);
        }
    }

    // The content as a text, a number...: the value as the content (SetValue(5) is "5").
    public Void SetValue(Object value)
    {
        if (value == null)
            throw new ArgumentException("value");

        RemoveNodes();
        Add(value);
    }

    private Void __AppendText(StringBuilder text)
    {
        for (Int32 k = 0; k < Items.Count; k++)
        {
            XText? t = Items[k] as XText;
            if (t != null)
            {
                text.Append(t.Value);
                continue;
            }

            XElement? e = Items[k] as XElement;
            if (e != null)
                e.__AppendText(text);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Attributes

    public XAttribute? FirstAttribute => AttributeList.Count > 0? AttributeList[0] : null;

    public XAttribute? LastAttribute => AttributeList.Count > 0? AttributeList[AttributeList.Count - 1] : null;

    public XAttribute? Attribute(XName name)
    {
        for (Int32 k = 0; k < AttributeList.Count; k++)
        {
            if (AttributeList[k].Name == name)
                return AttributeList[k];
        }

        return null;
    }

    public IEnumerable<XAttribute> Attributes()
    {
        List<XAttribute> list = new List<XAttribute>();
        for (Int32 k = 0; k < AttributeList.Count; k++)
            list.Add(AttributeList[k]);

        return list;
    }

    public IEnumerable<XAttribute> Attributes(XName name)
    {
        List<XAttribute> list = new List<XAttribute>();
        for (Int32 k = 0; k < AttributeList.Count; k++)
        {
            if (AttributeList[k].Name == name)
                list.Add(AttributeList[k]);
        }

        return list;
    }

    // Sets an attribute: it is added, changed, or removed when the value is null.
    public Void SetAttributeValue(XName name, Object? value)
    {
        XAttribute? found = Attribute(name);

        if (value == null)
        {
            if (found != null)
                found.Remove();

            return;
        }

        if (found != null)
            found.SetValue(value);
        else
            AddAttributeContent(new XAttribute(name, value));
    }

    // Sets the first child element of the name: it is added, its value changed, or it is removed when the value is null.
    public Void SetElementValue(XName name, Object? value)
    {
        XElement? found = Element(name);

        if (value == null)
        {
            if (found != null)
                found.Remove();

            return;
        }

        if (found != null)
            found.SetValue(value);
        else
            Add(new XElement(name, value));
    }

    public Void RemoveAttributes()
    {
        for (Int32 k = 0; k < AttributeList.Count; k++)
            AttributeList[k].Owner = null;

        AttributeList.Clear();
    }

    // The attributes are the content that has attributes.
    public Void ReplaceAttributes(params Object[] content)
    {
        List<XAttribute> fresh = new List<XAttribute>();
        __CollectAttributes(fresh, content);

        RemoveAttributes();
        for (Int32 k = 0; k < fresh.Count; k++)
            AddAttributeContent(fresh[k]);
    }

    private Void __CollectAttributes(List<XAttribute> list, Object? content)
    {
        if (content == null)
            return;

        XAttribute? a = content as XAttribute;
        if (a != null)
        {
            list.Add(a.Owner != null? new XAttribute(a) : a);
            return;
        }

        Object[]? array = content as Object[];
        if (array != null)
        {
            for (Int32 k = 0; k < array.Length; k++)
                __CollectAttributes(list, array[k]);

            return;
        }

        IEnumerable<Object>? sequence = content as IEnumerable<Object>;
        if (sequence != null)
        {
            foreach (Object item in sequence)
                __CollectAttributes(list, item);
        }
    }

    // The attributes and the nodes are taken out.
    public Void RemoveAll()
    {
        RemoveAttributes();
        RemoveNodes();
    }

    // The attributes and the nodes of the content replace the ones of the element.
    public Void ReplaceAll(params Object[] content)
    {
        List<XAttribute> attributes = new List<XAttribute>();
        __CollectAttributes(attributes, content);

        List<XNode> nodes = new List<XNode>();
        XContainer holder = new XDocumentFragment(true);
        Int32 at = 0;
        holder.InsertContent(ref at, content);
        for (Int32 k = 0; k < holder.Items.Count; k++)
        {
            holder.Items[k].Owner = null;
            nodes.Add(holder.Items[k]);
        }

        RemoveAll();

        for (Int32 k = 0; k < attributes.Count; k++)
            AddAttributeContent(attributes[k]);

        for (Int32 k = 0; k < nodes.Count; k++)
        {
            nodes[k].Owner = this;
            Items.Add(nodes[k]);
        }
    }

    internal Int32 IndexOfAttribute(XAttribute attribute)
    {
        for (Int32 k = 0; k < AttributeList.Count; k++)
        {
            if (Utilities.ObjectUtility.ReferenceEquals(AttributeList[k], attribute))
                return k;
        }

        return -1;
    }

    internal override Void AddAttributeContent(XAttribute attribute)
    {
        if (Attribute(attribute.Name) != null)
            throw new InvalidOperationException("the attribute '" + attribute.Name.ToString() + "' was already added");

        XAttribute added = attribute.Owner != null? new XAttribute(attribute) : attribute;
        added.Owner = this;
        AttributeList.Add(added);
    }

    internal override Void CheckNode(XNode node)
    {
        if (node is XDocumentType)
            throw new ArgumentException("a document type cannot be the content of an element");
    }

    ////////// ////////// ////////// ////////// //////////
    // Namespaces

    // The namespace that a prefix means here ("" is the default namespace; null when it is not declared).
    public XNamespace? GetNamespaceOfPrefix(String prefix)
    {
        if (prefix == "xml")
            return XNamespace.Xml;

        if (prefix == "xmlns")
            return XNamespace.Xmlns;

        XElement? e = this;
        while (e != null)
        {
            for (Int32 k = 0; k < e.AttributeList.Count; k++)
            {
                XAttribute a = e.AttributeList[k];

                if (prefix.Length == 0 && a.Name.NamespaceName.Length == 0 && a.Name.LocalName == "xmlns")
                    return XNamespace.Get(a.Value);

                if (prefix.Length > 0 && a.Name.NamespaceName == "http://www.w3.org/2000/xmlns/" && a.Name.LocalName == prefix)
                    return XNamespace.Get(a.Value);
            }

            e = e.Parent;
        }

        return null;
    }

    // The prefix that this element or an element that holds it declared for the namespace ("" is the default namespace; null when there is none).
    public String? GetPrefixOfNamespace(XNamespace ns)
    {
        if (ns.NamespaceName == "http://www.w3.org/XML/1998/namespace")
            return "xml";

        XElement? e = this;
        while (e != null)
        {
            for (Int32 k = 0; k < e.AttributeList.Count; k++)
            {
                XAttribute a = e.AttributeList[k];

                if (a.Value != ns.NamespaceName)
                    continue;

                if (a.Name.NamespaceName.Length == 0 && a.Name.LocalName == "xmlns")
                    return "";

                if (a.Name.NamespaceName == "http://www.w3.org/2000/xmlns/")
                    return a.Name.LocalName;
            }

            e = e.Parent;
        }

        return null;
    }

    // The namespace that the names without a prefix have here (None when there is none).
    public XNamespace GetDefaultNamespace()
    {
        XNamespace? ns = GetNamespaceOfPrefix("");
        return ns == null? XNamespace.None : ns;
    }

    ////////// ////////// ////////// ////////// //////////
    // Reading

    // The element of a text.
    public static XElement Parse(String text) => Parse(text, LoadOptions.None);

    public static XElement Parse(String text, LoadOptions options) => Load(new StringReader(text), options);

    public static XElement Load(String uri) => Load(uri, LoadOptions.None);

    public static XElement Load(String uri, LoadOptions options) => __Load(XmlReader.Create(uri, XLoader.Settings()), options);

    public static XElement Load(Stream stream) => Load(stream, LoadOptions.None);

    public static XElement Load(Stream stream, LoadOptions options) => __Load(XmlReader.Create(stream, XLoader.Settings()), options);

    public static XElement Load(TextReader reader) => Load(reader, LoadOptions.None);

    public static XElement Load(TextReader reader, LoadOptions options) => __Load(XmlReader.Create(reader, XLoader.Settings()), options);

    // The element that the reader is at (or the first one after); the reader goes to the end of it.
    public static XElement Load(XmlReader reader) => Load(reader, LoadOptions.None);

    public static XElement Load(XmlReader reader, LoadOptions options)
    {
        if (reader.ReadState == Text.Xml.ReadState.Initial)
            reader.Read();

        reader.MoveToContent();
        if (reader.NodeType != XmlNodeType.Element)
            throw new XmlException("the reader is not at an element");

        XDocument holder = new XDocument();
        XLoader.Fill(holder, reader, ((Int32)options & (Int32)LoadOptions.PreserveWhitespace) != 0, true);

        XElement? root = holder.Root;
        if (root == null)
            throw new XmlException("there is no element");

        root.Remove();
        return root;
    }

    private static XElement __Load(XmlReader reader, LoadOptions options)
    {
        XDocument holder = new XDocument();
        XLoader.Fill(holder, reader, ((Int32)options & (Int32)LoadOptions.PreserveWhitespace) != 0, false);
        reader.Close();

        XElement? root = holder.Root;
        if (root == null)
            throw new XmlException("there is no root element");

        root.Remove();
        return root;
    }

    ////////// ////////// ////////// ////////// //////////
    // Writing

    public Void Save(String fileName) => Save(fileName, SaveOptions.None);

    public Void Save(String fileName, SaveOptions options)
    {
        XmlWriter writer = XmlWriter.Create(fileName, XDocument.WriterSettings(options, Encoding.UTF8));
        WriteTo(writer);
        writer.Close();
    }

    public Void Save(Stream stream) => Save(stream, SaveOptions.None);

    public Void Save(Stream stream, SaveOptions options)
    {
        XmlWriter writer = XmlWriter.Create(stream, XDocument.WriterSettings(options, Encoding.UTF8));
        WriteTo(writer);
        writer.Flush();
    }

    public Void Save(TextWriter textWriter) => Save(textWriter, SaveOptions.None);

    public Void Save(TextWriter textWriter, SaveOptions options)
    {
        XmlWriter writer = XmlWriter.Create(textWriter, XDocument.WriterSettings(options, Encoding.UTF8));
        WriteTo(writer);
        writer.Flush();
    }

    public Void Save(XmlWriter writer)
    {
        writer.WriteStartDocument();
        WriteTo(writer);
        writer.WriteEndDocument();
    }

    public override Void WriteTo(XmlWriter writer)
    {
        String? prefix = __name.NamespaceName.Length == 0? null : GetPrefixOfNamespace(__name.Namespace);
        writer.WriteStartElement(prefix, __name.LocalName, __name.NamespaceName);

        for (Int32 k = 0; k < AttributeList.Count; k++)
            AttributeList[k].WriteTo(writer);

        for (Int32 k = 0; k < Items.Count; k++)
            Items[k].WriteTo(writer);

        if (Items.Count == 0)
            writer.WriteEndElement();
        else
            writer.WriteFullEndElement();
    }

    internal override XNode CloneNode() => new XElement(this);

    ////////// ////////// ////////// ////////// //////////
    // The value as a number, a boolean, a date (a FormatException when the text is not one); null is a null element for the types that can be null.

    public static explicit operator String(XElement? element) => element == null? null : element.Value;

    public static explicit operator Boolean(XElement element) => XmlConvert.ToBoolean(element.Value);

    public static explicit operator Int32(XElement element) => XmlConvert.ToInt32(element.Value);

    public static explicit operator Int64(XElement element) => XmlConvert.ToInt64(element.Value);

    public static explicit operator Double(XElement element) => XmlConvert.ToDouble(element.Value);

    public static explicit operator Decimal(XElement element) => XmlConvert.ToDecimal(element.Value);

    public static explicit operator DateTime(XElement element) => XmlConvert.ToDateTime(element.Value);

    public static explicit operator Int32?(XElement? element)
    {
        if (element == null)
            return null;

        return XmlConvert.ToInt32(element.Value);
    }

    public static explicit operator Int64?(XElement? element)
    {
        if (element == null)
            return null;

        return XmlConvert.ToInt64(element.Value);
    }

    public static explicit operator Double?(XElement? element)
    {
        if (element == null)
            return null;

        return XmlConvert.ToDouble(element.Value);
    }

    public static explicit operator Boolean?(XElement? element)
    {
        if (element == null)
            return null;

        return XmlConvert.ToBoolean(element.Value);
    }
}

////////// ////////// ////////// ////////// //////////

internal static class XLoader
{
    public static XmlReaderSettings Settings()
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Parse;
        return settings;
    }

    // Reads the nodes of the reader into the container: all of them, or the first element and what it holds (single).
    public static Void Fill(XContainer top, XmlReader reader, Boolean preserve, Boolean single)
    {
        XContainer current = top;
        Int32 depth = 0;
        Boolean more = reader.ReadState == Text.Xml.ReadState.Initial? reader.Read() : reader.ReadState == Text.Xml.ReadState.Interactive;

        if (single)
        {
            reader.MoveToContent();
            more = reader.ReadState == Text.Xml.ReadState.Interactive;
        }

        while (more)
        {
            Boolean finished = false;

            switch (reader.NodeType)
            {
                case XmlNodeType.XmlDeclaration:
                {
                    XDocument? document = top as XDocument;
                    if (document != null && current == top)
                        document.Declaration = new XDeclaration(reader.GetAttribute("version"), reader.GetAttribute("encoding"), reader.GetAttribute("standalone"));

                    break;
                }

                case XmlNodeType.DocumentType:
                    Add(current, new XDocumentType(reader.Name, reader.GetAttribute("PUBLIC"), reader.GetAttribute("SYSTEM"), reader.Value));
                    break;

                case XmlNodeType.Element:
                {
                    XElement e = new XElement(XName.Get(reader.LocalName, reader.NamespaceURI));
                    Boolean empty = reader.IsEmptyElement;

                    if (reader.MoveToFirstAttribute())
                    {
                        do
                        {
                            XName name;
                            if (reader.Prefix == "xmlns")
                                name = XName.Get(reader.LocalName, "http://www.w3.org/2000/xmlns/");
                            else if (reader.Prefix.Length == 0 && reader.LocalName == "xmlns")
                                name = XName.Get("xmlns", "");
                            else
                                name = XName.Get(reader.LocalName, reader.NamespaceURI);

                            XAttribute a = new XAttribute(name, reader.Value);
                            a.Owner = e;
                            e.AttributeList.Add(a);
                        }
                        while (reader.MoveToNextAttribute());

                        reader.MoveToElement();
                    }

                    Add(current, e);

                    if (!empty)
                    {
                        current = e;
                        depth++;
                    }
                    else if (single && depth == 0)
                    {
                        finished = true;
                    }

                    break;
                }

                case XmlNodeType.EndElement:
                    if (current.Owner != null)
                        current = current.Owner;

                    depth--;
                    if (single && depth == 0)
                        finished = true;

                    break;

                case XmlNodeType.Text:
                case XmlNodeType.SignificantWhitespace:
                    Add(current, new XText(reader.Value));
                    break;

                case XmlNodeType.CDATA:
                    Add(current, new XCData(reader.Value));
                    break;

                case XmlNodeType.Comment:
                    Add(current, new XComment(reader.Value));
                    break;

                case XmlNodeType.ProcessingInstruction:
                    Add(current, new XProcessingInstruction(reader.Name, reader.Value));
                    break;

                case XmlNodeType.Whitespace:
                    if (preserve && current != top)
                        Add(current, new XText(reader.Value));

                    break;

                default:
                    break;
            }

            if (finished)
                break;

            more = reader.Read();
        }
    }

    private static Void Add(XContainer container, XNode node)
    {
        node.Owner = container;
        container.Items.Add(node);
    }
}
