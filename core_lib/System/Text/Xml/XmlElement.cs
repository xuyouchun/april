/*
 *  System.dll
 *
 *  XmlElement and XmlAttribute.
 */

namespace Text.Xml;

using Collections;

////////// ////////// ////////// ////////// //////////

public class XmlElement : XmlNode
{
    internal XmlElement(String prefix, String localName, String namespaceURI, XmlDocument document) : base(document)
    {
        __prefix = prefix;
        __local = localName;
        __ns = namespaceURI;
        __attributes = new XmlAttributeCollection(this);
        __isEmpty = true;
    }

    public override XmlNodeType NodeType => XmlNodeType.Element;

    public override String Name => __prefix.Length > 0 ? __prefix + ":" + __local : __local;

    public override String LocalName => __local;

    public override String Prefix
    {
        get => __prefix;
        set
        {
            String p = value == null ? "" : value;

            if (p.Length > 0 && !XmlConvert.IsNCName(p))
                throw new ArgumentException("The '" + p + "' name is not a valid prefix.");

            if (p.Length > 0 && __ns.Length == 0)
                throw new ArgumentException("Cannot use a prefix with an empty namespace.");

            __prefix = p;
        }
    }

    public override String NamespaceURI => __ns;

    public override XmlAttributeCollection? Attributes => __attributes;

    public Boolean HasAttributes => __attributes.Count > 0;

    // The element is written <a/>: it has no content, and was empty (an element that was <a></a> is not).
    public Boolean IsEmpty
    {
        get => __isEmpty;
        set
        {
            __isEmpty = value;

            if (value && NodeFirst != null)
                RemoveChildren();
        }
    }

    internal override Boolean CanContain(XmlNode child)
    {
        switch (child.NodeType)
        {
            case XmlNodeType.Element:
            case XmlNodeType.Text:
            case XmlNodeType.CDATA:
            case XmlNodeType.Comment:
            case XmlNodeType.ProcessingInstruction:
            case XmlNodeType.Whitespace:
            case XmlNodeType.SignificantWhitespace:
                return true;

            default:
                return false;
        }
    }

    internal override Void OnContentChanged()
    {
        __isEmpty = false;
    }

    // ---- The text of the element

    public override String InnerXml
    {
        get => base.InnerXml;
        set
        {
            RemoveChildren();

            if (value == null || value.Length == 0)
                return;

            XmlDocument doc = Doc;
            XmlNode fragment = doc.__ParseFragment(value, this);
            AppendChild(fragment);
        }
    }

    // ---- The attributes

    // The value of the attribute of the name; "" when there is none.
    public String GetAttribute(String name)
    {
        XmlAttribute? a = __attributes[name];
        return a == null ? "" : a.Value;
    }

    public String GetAttribute(String localName, String namespaceURI)
    {
        XmlAttribute? a = __attributes[localName, namespaceURI];
        return a == null ? "" : a.Value;
    }

    public Boolean HasAttribute(String name) => __attributes[name] != null;

    public Boolean HasAttribute(String localName, String namespaceURI) => __attributes[localName, namespaceURI] != null;

    // Sets the value of the attribute of the name, the attribute is made when there is none.
    public Void SetAttribute(String name, String value)
    {
        XmlAttribute? a = __attributes[name];

        if (a == null)
        {
            a = Doc.CreateAttribute(name);
            a.Value = value;
            __attributes.Append(a);
        }
        else
        {
            a.Value = value;
        }
    }

    public String SetAttribute(String localName, String namespaceURI, String value)
    {
        XmlAttribute? a = __attributes[localName, namespaceURI];

        if (a == null)
        {
            a = Doc.CreateAttribute(localName, namespaceURI);
            a.Value = value;
            __attributes.Append(a);
        }
        else
        {
            a.Value = value;
        }

        return value;
    }

    public Void RemoveAttribute(String name)
    {
        __attributes.RemoveNamedItem(name);
    }

    public Void RemoveAttribute(String localName, String namespaceURI)
    {
        __attributes.RemoveNamedItem(localName, namespaceURI);
    }

    public Void RemoveAllAttributes()
    {
        __attributes.RemoveAll();
    }

    public XmlAttribute? GetAttributeNode(String name) => __attributes[name];

    public XmlAttribute? GetAttributeNode(String localName, String namespaceURI) => __attributes[localName, namespaceURI];

    public XmlAttribute? SetAttributeNode(XmlAttribute newAttr) => __attributes.SetNamedItem(newAttr);

    public XmlAttribute? RemoveAttributeNode(XmlAttribute oldAttr) => __attributes.Remove(oldAttr);

    public override Void RemoveAll()
    {
        base.RemoveAll();
        __attributes.RemoveAll();
    }

    // The elements inside of the name, at any depth.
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

    // ---- Copy and write

    public override XmlNode CloneNode(Boolean deep)
    {
        XmlElement copy = new XmlElement(__prefix, __local, __ns, Doc);
        copy.__isEmpty = __isEmpty;

        for (Int32 k = 0; k < __attributes.Count; k++)
            copy.__attributes.Append((XmlAttribute)__attributes[k].CloneNode(true));

        if (deep)
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
                copy.AppendChild(n.CloneNode(true));

            copy.__isEmpty = __isEmpty;
        }

        return copy;
    }

    public override Void WriteTo(XmlWriter w)
    {
        w.WriteStartElement(__prefix, __local, __ns);

        for (Int32 k = 0; k < __attributes.Count; k++)
            __attributes[k].WriteTo(w);

        if (NodeFirst != null || !__isEmpty)
        {
            WriteContentTo(w);
            w.WriteFullEndElement();
        }
        else
        {
            w.WriteEndElement();
        }
    }

    public override Void WriteContentTo(XmlWriter w)
    {
        for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            n.WriteTo(w);
    }

    private String __prefix;
    private String __local;
    private String __ns;
    private XmlAttributeCollection __attributes;
    private Boolean __isEmpty;
}

////////// ////////// ////////// ////////// //////////

public class XmlAttribute : XmlNode
{
    internal XmlAttribute(String prefix, String localName, String namespaceURI, XmlDocument document) : base(document)
    {
        __prefix = prefix;
        __local = localName;
        __ns = namespaceURI;
        __value = "";
    }

    public override XmlNodeType NodeType => XmlNodeType.Attribute;

    public override String Name => __prefix.Length > 0 ? __prefix + ":" + __local : __local;

    public override String LocalName => __local;

    public override String Prefix
    {
        get => __prefix;
        set
        {
            String p = value == null ? "" : value;

            if (p.Length > 0 && !XmlConvert.IsNCName(p))
                throw new ArgumentException("The '" + p + "' name is not a valid prefix.");

            __prefix = p;
        }
    }

    public override String NamespaceURI => __ns;

    public override String? Value
    {
        get => __value;
        set { __value = value == null ? "" : value; }
    }

    public override String InnerText
    {
        get => __value;
        set { __value = value == null ? "" : value; }
    }

    public override String InnerXml
    {
        get => XmlReader.__Escape(__value);
        set { __value = value == null ? "" : value; }
    }

    // The attribute was written by the author of the document (always so: there are no default values of a document type).
    public Boolean Specified => true;

    internal XmlElement? OwnerElementInternal;

    public XmlElement? OwnerElement => OwnerElementInternal;

    public override XmlNode? ParentNode => null;

    public override XmlNode CloneNode(Boolean deep)
    {
        XmlAttribute copy = new XmlAttribute(__prefix, __local, __ns, Doc);
        copy.__value = __value;
        return copy;
    }

    public override Void WriteTo(XmlWriter w)
    {
        w.WriteStartAttribute(__prefix, __local, __ns);
        w.WriteString(__value);
        w.WriteEndAttribute();
    }

    public override Void WriteContentTo(XmlWriter w)
    {
        w.WriteString(__value);
    }

    private String __prefix;
    private String __local;
    private String __ns;
    private String __value;
}
