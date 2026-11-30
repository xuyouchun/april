/*
 *  System.dll
 *
 *  LINQ to XML: the tree of nodes (XObject, XNode, XContainer, XText, XCData, XComment, XProcessingInstruction, XDocumentType, XDeclaration) and
 *  the attributes (XAttribute). The elements and the documents are in XElement.cs and XDocument.cs. The names and the members are those of .NET
 *  (System.Xml.Linq); the reading and the writing are those of XmlReader and XmlWriter.
 *
 *  The sequences that the methods give (Elements(), Descendants() ...) are lists that were made when the method was called (not lazy): a node that is
 *  removed while the sequence is read does not change it. A node that is added to a container that has a parent is a copy of it (as in .NET).
 *  There are no annotations, no events of change and no line information.
 */

using Collections;
using IO;
using Text;

namespace Text.Xml.Linq;

////////// ////////// ////////// ////////// //////////

public enum SaveOptions : Int32
{
    None = 0,
    DisableFormatting = 1,
    OmitDuplicateNamespaces = 2,
}

public enum LoadOptions : Int32
{
    None = 0,
    PreserveWhitespace = 1,
    SetBaseUri = 2,
    SetLineInfo = 4,
}

////////// ////////// ////////// ////////// //////////

// The base of the nodes and of the attributes: the container that holds it.
public abstract class XObject
{
    // The container that holds the object (an element or a document); null when it is alone.
    internal XContainer? Owner;

    // The element that holds the object (null when it is alone, or the container is a document).
    public XElement? Parent => Owner as XElement;

    // The document that the object is in (null when it is in none).
    public XDocument? Document
    {
        get
        {
            XObject current = this;
            while (current.Owner != null)
                current = current.Owner;

            return current as XDocument;
        }
    }

    public abstract XmlNodeType NodeType { get; }
}

////////// ////////// ////////// ////////// //////////

public abstract class XNode : XObject, IStringable
{
    // The node after this one (and before it) in its container, null at the end.
    public XNode? NextNode
    {
        get
        {
            if (Owner == null)
                return null;

            Int32 at = Owner.IndexOfNode(this);
            return at + 1 < Owner.Items.Count? Owner.Items[at + 1] : null;
        }
    }

    public XNode? PreviousNode
    {
        get
        {
            if (Owner == null)
                return null;

            Int32 at = Owner.IndexOfNode(this);
            return at > 0? Owner.Items[at - 1] : null;
        }
    }

    // Takes the node out of its container.
    public Void Remove()
    {
        if (Owner == null)
            throw new InvalidOperationException("the node has no parent");

        Owner.Items.RemoveAt(Owner.IndexOfNode(this));
        Owner = null;
    }

    // Adds the content after the node (the node is in a container).
    public Void AddAfterSelf(params Object[] content)
    {
        if (Owner == null)
            throw new InvalidOperationException("the node has no parent");

        Int32 at = Owner.IndexOfNode(this) + 1;
        Owner.InsertContent(ref at, content);
    }

    public Void AddBeforeSelf(params Object[] content)
    {
        if (Owner == null)
            throw new InvalidOperationException("the node has no parent");

        Int32 at = Owner.IndexOfNode(this);
        Owner.InsertContent(ref at, content);
    }

    // Puts the content in the place of the node.
    public Void ReplaceWith(params Object[] content)
    {
        if (Owner == null)
            throw new InvalidOperationException("the node has no parent");

        XContainer owner = Owner;
        Int32 at = owner.IndexOfNode(this);
        owner.Items.RemoveAt(at);
        Owner = null;
        owner.InsertContent(ref at, content);
    }

    // The elements that hold the node, the nearest first.
    public IEnumerable<XElement> Ancestors()
    {
        List<XElement> list = new List<XElement>();
        XElement? p = Parent;
        while (p != null)
        {
            list.Add(p);
            p = p.Parent;
        }

        return list;
    }

    public IEnumerable<XElement> Ancestors(XName name)
    {
        List<XElement> list = new List<XElement>();
        XElement? p = Parent;
        while (p != null)
        {
            if (p.Name == name)
                list.Add(p);

            p = p.Parent;
        }

        return list;
    }

    public IEnumerable<XNode> NodesAfterSelf()
    {
        List<XNode> list = new List<XNode>();
        if (Owner != null)
        {
            for (Int32 k = Owner.IndexOfNode(this) + 1; k < Owner.Items.Count; k++)
                list.Add(Owner.Items[k]);
        }

        return list;
    }

    public IEnumerable<XNode> NodesBeforeSelf()
    {
        List<XNode> list = new List<XNode>();
        if (Owner != null)
        {
            Int32 at = Owner.IndexOfNode(this);
            for (Int32 k = 0; k < at; k++)
                list.Add(Owner.Items[k]);
        }

        return list;
    }

    public IEnumerable<XElement> ElementsAfterSelf()
    {
        List<XElement> list = new List<XElement>();
        foreach (XNode node in NodesAfterSelf())
        {
            XElement? e = node as XElement;
            if (e != null)
                list.Add(e);
        }

        return list;
    }

    public IEnumerable<XElement> ElementsAfterSelf(XName name)
    {
        List<XElement> list = new List<XElement>();
        foreach (XElement e in ElementsAfterSelf())
        {
            if (e.Name == name)
                list.Add(e);
        }

        return list;
    }

    public IEnumerable<XElement> ElementsBeforeSelf()
    {
        List<XElement> list = new List<XElement>();
        foreach (XNode node in NodesBeforeSelf())
        {
            XElement? e = node as XElement;
            if (e != null)
                list.Add(e);
        }

        return list;
    }

    public IEnumerable<XElement> ElementsBeforeSelf(XName name)
    {
        List<XElement> list = new List<XElement>();
        foreach (XElement e in ElementsBeforeSelf())
        {
            if (e.Name == name)
                list.Add(e);
        }

        return list;
    }

    // Writes the node.
    public abstract Void WriteTo(XmlWriter writer);

    // A node that has the same content and no parent.
    internal abstract XNode CloneNode();

    // The text of the node, indented (the declaration of a document is not written). DisableFormatting writes it as it is.
    public String ToString() => ToString(SaveOptions.None);

    public String ToString(SaveOptions options)
    {
        StringBuilder text = new StringBuilder();
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.OmitXmlDeclaration = true;
        settings.Indent = ((Int32)options & (Int32)SaveOptions.DisableFormatting) == 0;
        settings.ConformanceFragment = true;

        XmlWriter writer = XmlWriter.Create(text, settings);
        WriteTo(writer);
        writer.Flush();
        writer.Close();

        return text.ToString();
    }

    // Whether two nodes have the same content (the names, the attributes in order, the text).
    public static Boolean DeepEquals(XNode? a, XNode? b)
    {
        if (a == null || b == null)
            return a == null && b == null;

        return a.ToString(SaveOptions.DisableFormatting) == b.ToString(SaveOptions.DisableFormatting);
    }
}

////////// ////////// ////////// ////////// //////////

// Text; XCData is a text that is written as <![CDATA[ ]]>.
public class XText : XNode
{
    public XText(String value)
    {
        if (value == null)
            throw new ArgumentException("value");

        __value = value;
    }

    public XText(XText other)
    {
        __value = other.__value;
    }

    public String Value
    {
        get { return __value; }
        set
        {
            if (value == null)
                throw new ArgumentException("value");

            __value = value;
        }
    }

    public override XmlNodeType NodeType => XmlNodeType.Text;

    public override Void WriteTo(XmlWriter writer)
    {
        writer.WriteString(__value);
    }

    internal override XNode CloneNode() => new XText(__value);

    private String __value;
}

public class XCData : XText
{
    public XCData(String value) : base(value)
    {
    }

    public XCData(XCData other) : base(other.Value)
    {
    }

    public override XmlNodeType NodeType => XmlNodeType.CDATA;

    public override Void WriteTo(XmlWriter writer)
    {
        writer.WriteCData(Value);
    }

    internal override XNode CloneNode() => new XCData(Value);
}

public class XComment : XNode
{
    public XComment(String value)
    {
        if (value == null)
            throw new ArgumentException("value");

        __value = value;
    }

    public XComment(XComment other)
    {
        __value = other.__value;
    }

    public String Value
    {
        get { return __value; }
        set
        {
            if (value == null)
                throw new ArgumentException("value");

            __value = value;
        }
    }

    public override XmlNodeType NodeType => XmlNodeType.Comment;

    public override Void WriteTo(XmlWriter writer)
    {
        writer.WriteComment(__value);
    }

    internal override XNode CloneNode() => new XComment(__value);

    private String __value;
}

public class XProcessingInstruction : XNode
{
    public XProcessingInstruction(String target, String data)
    {
        if (target == null || data == null)
            throw new ArgumentException("target");

        __target = target;
        __data = data;
    }

    public XProcessingInstruction(XProcessingInstruction other)
    {
        __target = other.__target;
        __data = other.__data;
    }

    public String Target
    {
        get { return __target; }
        set { __target = value; }
    }

    public String Data
    {
        get { return __data; }
        set { __data = value; }
    }

    public override XmlNodeType NodeType => XmlNodeType.ProcessingInstruction;

    public override Void WriteTo(XmlWriter writer)
    {
        writer.WriteProcessingInstruction(__target, __data);
    }

    internal override XNode CloneNode() => new XProcessingInstruction(__target, __data);

    private String __target;
    private String __data;
}

public class XDocumentType : XNode
{
    public XDocumentType(String name, String? publicId, String? systemId, String? internalSubset)
    {
        __name = name;
        __publicId = publicId;
        __systemId = systemId;
        __subset = internalSubset;
    }

    public XDocumentType(XDocumentType other)
    {
        __name = other.__name;
        __publicId = other.__publicId;
        __systemId = other.__systemId;
        __subset = other.__subset;
    }

    public String Name
    {
        get { return __name; }
        set { __name = value; }
    }

    public String? PublicId
    {
        get { return __publicId; }
        set { __publicId = value; }
    }

    public String? SystemId
    {
        get { return __systemId; }
        set { __systemId = value; }
    }

    public String? InternalSubset
    {
        get { return __subset; }
        set { __subset = value; }
    }

    public override XmlNodeType NodeType => XmlNodeType.DocumentType;

    public override Void WriteTo(XmlWriter writer)
    {
        writer.WriteDocType(__name, __publicId, __systemId, __subset);
    }

    internal override XNode CloneNode() => new XDocumentType(__name, __publicId, __systemId, __subset);

    private String __name;
    private String? __publicId;
    private String? __systemId;
    private String? __subset;
}

// The declaration of a document <?xml version="1.0" encoding="utf-8" standalone="yes"?>: it is not a node.
public class XDeclaration : IStringable
{
    public XDeclaration(String? version, String? encoding, String? standalone)
    {
        __version = version;
        __encoding = encoding;
        __standalone = standalone;
    }

    public XDeclaration(XDeclaration other)
    {
        __version = other.__version;
        __encoding = other.__encoding;
        __standalone = other.__standalone;
    }

    public String? Version
    {
        get { return __version; }
        set { __version = value; }
    }

    public String? Encoding
    {
        get { return __encoding; }
        set { __encoding = value; }
    }

    // "yes" or "no", or null.
    public String? Standalone
    {
        get { return __standalone; }
        set { __standalone = value; }
    }

    public String ToString()
    {
        String text = "<?xml";

        if (__version != null)
            text = text + " version=\"" + __version + "\"";

        if (__encoding != null)
            text = text + " encoding=\"" + __encoding + "\"";

        if (__standalone != null)
            text = text + " standalone=\"" + __standalone + "\"";

        return text + "?>";
    }

    private String? __version;
    private String? __encoding;
    private String? __standalone;
}

////////// ////////// ////////// ////////// //////////

// The base of the documents and of the elements: the nodes that they hold.
public abstract class XContainer : XNode
{
    internal List<XNode> Items = new List<XNode>();

    public XNode? FirstNode => Items.Count > 0? Items[0] : null;

    public XNode? LastNode => Items.Count > 0? Items[Items.Count - 1] : null;

    // Adds the content at the end: a node, a string (a text), an attribute (to an element), a sequence of them, or any other object (its text). A
    // node that has a parent is copied.
    public Void Add(params Object[] content)
    {
        Int32 at = Items.Count;
        InsertContent(ref at, content);
    }

    // Adds the content at the beginning.
    public Void AddFirst(params Object[] content)
    {
        Int32 at = 0;
        InsertContent(ref at, content);
    }

    // The nodes, the elements (all, or of a name), the first element of a name.
    public IEnumerable<XNode> Nodes()
    {
        List<XNode> list = new List<XNode>();
        for (Int32 k = 0; k < Items.Count; k++)
            list.Add(Items[k]);

        return list;
    }

    public IEnumerable<XElement> Elements()
    {
        List<XElement> list = new List<XElement>();
        for (Int32 k = 0; k < Items.Count; k++)
        {
            XElement? e = Items[k] as XElement;
            if (e != null)
                list.Add(e);
        }

        return list;
    }

    public IEnumerable<XElement> Elements(XName name)
    {
        List<XElement> list = new List<XElement>();
        for (Int32 k = 0; k < Items.Count; k++)
        {
            XElement? e = Items[k] as XElement;
            if (e != null && e.Name == name)
                list.Add(e);
        }

        return list;
    }

    public XElement? Element(XName name)
    {
        for (Int32 k = 0; k < Items.Count; k++)
        {
            XElement? e = Items[k] as XElement;
            if (e != null && e.Name == name)
                return e;
        }

        return null;
    }

    // All the nodes under the container, in the order of the document.
    public IEnumerable<XNode> DescendantNodes()
    {
        List<XNode> list = new List<XNode>();
        CollectNodes(list);
        return list;
    }

    public IEnumerable<XElement> Descendants()
    {
        List<XElement> list = new List<XElement>();
        CollectElements(list, null);
        return list;
    }

    public IEnumerable<XElement> Descendants(XName name)
    {
        List<XElement> list = new List<XElement>();
        CollectElements(list, name);
        return list;
    }

    // Takes all the nodes out.
    public Void RemoveNodes()
    {
        for (Int32 k = 0; k < Items.Count; k++)
            Items[k].Owner = null;

        Items.Clear();
    }

    // The nodes are the content.
    public Void ReplaceNodes(params Object[] content)
    {
        List<XNode> old = new List<XNode>();
        for (Int32 k = 0; k < Items.Count; k++)
            old.Add(Items[k]);

        // The content may be made of the nodes that are replaced: it is copied before they go.
        List<XNode> fresh = new List<XNode>();
        __Collect(fresh, content);

        RemoveNodes();
        for (Int32 k = 0; k < fresh.Count; k++)
        {
            fresh[k].Owner = this;
            Items.Add(fresh[k]);
        }
    }

    internal Int32 IndexOfNode(XNode node)
    {
        for (Int32 k = 0; k < Items.Count; k++)
        {
            if (Utilities.ObjectUtility.ReferenceEquals(Items[k], node))
                return k;
        }

        return -1;
    }

    internal Void CollectNodes(List<XNode> list)
    {
        for (Int32 k = 0; k < Items.Count; k++)
        {
            list.Add(Items[k]);

            XContainer? inner = Items[k] as XContainer;
            if (inner != null)
                inner.CollectNodes(list);
        }
    }

    internal Void CollectElements(List<XElement> list, XName? name)
    {
        for (Int32 k = 0; k < Items.Count; k++)
        {
            XElement? e = Items[k] as XElement;
            if (e == null)
                continue;

            if (name == null || e.Name == name)
                list.Add(e);

            e.CollectElements(list, name);
        }
    }

    // What an element or a document can hold: the exception tells why not.
    internal abstract Void CheckNode(XNode node);

    // An attribute is content of an element only.
    internal virtual Void AddAttributeContent(XAttribute attribute)
    {
        throw new ArgumentException("an attribute cannot be added to a " + (this is XDocument? "document" : "container"));
    }

    // Puts the content at the place (it is the place after the last node that was added when it returns).
    internal Void InsertContent(ref Int32 at, Object? content)
    {
        if (content == null)
            return;

        XNode? node = content as XNode;
        if (node != null)
        {
            __InsertNode(ref at, node);
            return;
        }

        String? text = content as String;
        if (text != null)
        {
            __InsertText(ref at, text);
            return;
        }

        XAttribute? attribute = content as XAttribute;
        if (attribute != null)
        {
            AddAttributeContent(attribute);
            return;
        }

        XDeclaration? declaration = content as XDeclaration;
        if (declaration != null)
            throw new ArgumentException("a declaration is the property of a document");

        // A sequence of content.
        Object[]? array = content as Object[];
        if (array != null)
        {
            for (Int32 k = 0; k < array.Length; k++)
                InsertContent(ref at, array[k]);

            return;
        }

        IEnumerable<Object>? sequence = content as IEnumerable<Object>;
        if (sequence != null)
        {
            foreach (Object item in sequence)
                InsertContent(ref at, item);

            return;
        }

        // An array of another type (String[], Int32[]): the items are boxed.
        Array? other = content as Array;
        if (other != null)
        {
            for (Int32 k = 0; k < other.Length; k++)
                InsertContent(ref at, other.GetValue(k));

            return;
        }

        __InsertText(ref at, XContent.ValueToString(content));
    }

    // The nodes that the content makes (copies when they have a parent), for ReplaceNodes.
    private Void __Collect(List<XNode> nodes, Object? content)
    {
        XContainer holder = new XDocumentFragment();
        Int32 at = 0;
        holder.InsertContent(ref at, content);

        for (Int32 k = 0; k < holder.Items.Count; k++)
        {
            XNode n = holder.Items[k];
            n.Owner = null;
            nodes.Add(n);
        }
    }

    private Void __InsertNode(ref Int32 at, XNode node)
    {
        if (node is XDocument)
            throw new ArgumentException("a document cannot be the content of a node");

        CheckNode(node);

        XNode added = node.Owner != null? node.CloneNode() : node;
        added.Owner = this;
        Items.Insert(at, added);
        at = at + 1;
    }

    // A string is added to the text that is before it (the same text node), else it is a new one.
    private Void __InsertText(ref Int32 at, String text)
    {
        if (at > 0)
        {
            XText? previous = Items[at - 1] as XText;
            if (previous != null && !(previous is XCData))
            {
                previous.Value = previous.Value + text;
                return;
            }
        }

        __InsertNode(ref at, new XText(text));
    }
}

////////// ////////// ////////// ////////// //////////

// A container that is the holder of the content that is made of objects (it is not seen).
internal class XDocumentFragment : XContainer
{
    public XDocumentFragment()
    {
    }

    // `ignoreAttributes`: the attributes of the content are dropped (they are not an error).
    public XDocumentFragment(Boolean ignoreAttributes)
    {
        __ignoreAttributes = ignoreAttributes;
    }

    private Boolean __ignoreAttributes;

    public override XmlNodeType NodeType => XmlNodeType.DocumentFragment;

    internal override Void CheckNode(XNode node)
    {
    }

    internal override Void AddAttributeContent(XAttribute attribute)
    {
        if (!__ignoreAttributes)
            throw new ArgumentException("an attribute cannot be part of this content");
    }

    public override Void WriteTo(XmlWriter writer)
    {
        for (Int32 k = 0; k < Items.Count; k++)
            Items[k].WriteTo(writer);
    }

    internal override XNode CloneNode() => new XDocumentFragment();
}

////////// ////////// ////////// ////////// //////////

internal static class XContent
{
    // The text of a value of the content: the numbers and the dates as XML writes them (true, 1.5, 2024-03-09T14:05:07.0000000).
    public static String ValueToString(Object value)
    {
        if (value is Boolean)
            return XmlConvert.ToString((Boolean)value);

        if (value is Int32)
            return XmlConvert.ToString((Int32)value);

        if (value is Int64)
            return XmlConvert.ToString((Int64)value);

        if (value is Double)
            return XmlConvert.ToString((Double)value);

        if (value is Single)
            return XmlConvert.ToString((Single)value);

        if (value is Decimal)
            return XmlConvert.ToString((Decimal)value);

        if (value is DateTime)
            return XmlConvert.ToString((DateTime)value);

        if (value is UInt32)
            return XmlConvert.ToString((UInt32)value);

        if (value is UInt64)
            return XmlConvert.ToString((UInt64)value);

        if (value is Int16)
            return XmlConvert.ToString((Int16)value);

        if (value is UInt16)
            return XmlConvert.ToString((UInt16)value);

        if (value is Int8)
            return XmlConvert.ToString((Int8)value);

        if (value is UInt8)
            return XmlConvert.ToString((UInt8)value);

        if (value is TimeSpan)
            return XmlConvert.ToString((TimeSpan)value);

        if (value is Guid)
            return XmlConvert.ToString((Guid)value);

        return Utilities.ObjectUtility.ToString(value);
    }
}

////////// ////////// ////////// ////////// //////////

// An attribute of an element. A declaration of a namespace is an attribute too: xmlns="uri" is the name xmlns, xmlns:p="uri" is the name
// {http://www.w3.org/2000/xmlns/}p.
public class XAttribute : XObject, IStringable
{
    public XAttribute(XName name, Object value)
    {
        if (name == null)
            throw new ArgumentException("name");

        if (value == null)
            throw new ArgumentException("value");

        __name = name;
        __value = value is String? (String)value : XContent.ValueToString(value);
    }

    public XAttribute(XAttribute other)
    {
        __name = other.__name;
        __value = other.__value;
    }

    public XName Name => __name;

    public String Value
    {
        get { return __value; }
        set
        {
            if (value == null)
                throw new ArgumentException("value");

            __value = value;
        }
    }

    public Void SetValue(Object value)
    {
        if (value == null)
            throw new ArgumentException("value");

        __value = value is String? (String)value : XContent.ValueToString(value);
    }

    public override XmlNodeType NodeType => XmlNodeType.Attribute;

    // Whether the attribute is xmlns="uri" or xmlns:p="uri".
    public Boolean IsNamespaceDeclaration => __name.NamespaceName == "http://www.w3.org/2000/xmlns/" || (__name.NamespaceName.Length == 0 && __name.LocalName == "xmlns");

    // The attribute after this one (and before it) in its element.
    public XAttribute? NextAttribute
    {
        get
        {
            XElement? e = Parent;
            if (e == null)
                return null;

            Int32 at = e.IndexOfAttribute(this);
            return at + 1 < e.AttributeList.Count? e.AttributeList[at + 1] : null;
        }
    }

    public XAttribute? PreviousAttribute
    {
        get
        {
            XElement? e = Parent;
            if (e == null)
                return null;

            Int32 at = e.IndexOfAttribute(this);
            return at > 0? e.AttributeList[at - 1] : null;
        }
    }

    // Takes the attribute out of its element.
    public Void Remove()
    {
        XElement? e = Parent;
        if (e == null)
            throw new InvalidOperationException("the attribute has no parent");

        e.AttributeList.RemoveAt(e.IndexOfAttribute(this));
        Owner = null;
    }

    // Writes the attribute (the prefix of its namespace is the one that the element has).
    public Void WriteTo(XmlWriter writer)
    {
        if (__name.NamespaceName == "http://www.w3.org/2000/xmlns/")
        {
            writer.WriteAttributeString("xmlns", __name.LocalName, null, __value);
            return;
        }

        if (__name.NamespaceName.Length == 0)
        {
            if (__name.LocalName == "xmlns")
                writer.WriteAttributeString(null, "xmlns", null, __value);
            else
                writer.WriteAttributeString(null, __name.LocalName, null, __value);

            return;
        }

        XElement? e = Parent;
        String? prefix = e == null? null : e.GetPrefixOfNamespace(__name.Namespace);
        if (prefix != null && prefix.Length == 0)
            prefix = null;

        writer.WriteAttributeString(prefix, __name.LocalName, __name.NamespaceName, __value);
    }

    // name="value" (the value is escaped).
    public String ToString()
    {
        StringBuilder text = new StringBuilder();
        text.Append(__name.ToString());
        text.Append("=\"");

        for (Int32 k = 0; k < __value.Length; k++)
        {
            Char c = __value[k];

            if (c == '&')
                text.Append("&amp;");
            else if (c == '<')
                text.Append("&lt;");
            else if (c == '"')
                text.Append("&quot;");
            else
                text.Append(c.ToString());
        }

        text.Append("\"");
        return text.ToString();
    }

    // The value as a number, a boolean, a date: a FormatException when the text is not one. null is a null attribute (for the types that can be null).
    public static explicit operator String(XAttribute? attribute) => attribute == null? null : attribute.__value;

    public static explicit operator Boolean(XAttribute attribute) => XmlConvert.ToBoolean(attribute.__value);

    public static explicit operator Int32(XAttribute attribute) => XmlConvert.ToInt32(attribute.__value);

    public static explicit operator Int64(XAttribute attribute) => XmlConvert.ToInt64(attribute.__value);

    public static explicit operator Double(XAttribute attribute) => XmlConvert.ToDouble(attribute.__value);

    public static explicit operator Decimal(XAttribute attribute) => XmlConvert.ToDecimal(attribute.__value);

    public static explicit operator DateTime(XAttribute attribute) => XmlConvert.ToDateTime(attribute.__value);

    public static explicit operator Int32?(XAttribute? attribute)
    {
        if (attribute == null)
            return null;

        return XmlConvert.ToInt32(attribute.__value);
    }

    public static explicit operator Int64?(XAttribute? attribute)
    {
        if (attribute == null)
            return null;

        return XmlConvert.ToInt64(attribute.__value);
    }

    public static explicit operator Double?(XAttribute? attribute)
    {
        if (attribute == null)
            return null;

        return XmlConvert.ToDouble(attribute.__value);
    }

    public static explicit operator Boolean?(XAttribute? attribute)
    {
        if (attribute == null)
            return null;

        return XmlConvert.ToBoolean(attribute.__value);
    }

    private XName __name;
    private String __value;
}
