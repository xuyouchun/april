/*
 *  System.dll
 *
 *  XmlNode: a node of the tree of an XmlDocument (the DOM), the lists of nodes and the attributes of an element.
 */

namespace Text.Xml;

using Collections;
using IO;
using Text;

////////// ////////// ////////// ////////// //////////

public abstract class XmlNode : IEnumerable<XmlNode>, IStringable
{
    internal XmlNode(XmlDocument? document)
    {
        NodeDocument = document;
    }

    // ---- What the node is

    public abstract XmlNodeType NodeType { get; }

    // The name with the prefix: an element is "p:a", the others have a name that tells what they are ("#text", "#comment").
    public abstract String Name { get; }

    public virtual String LocalName => Name;

    public virtual String Prefix
    {
        get => "";
        set { }
    }

    public virtual String NamespaceURI => "";

    // The text of a text, a comment, an instruction, an attribute...; null for an element or a document.
    public virtual String? Value
    {
        get => null;
        set { throw new InvalidOperationException("Cannot set a value on a node of the type '" + NodeType + "'."); }
    }

    // The text of the node and of all its descendants, one after the other.
    public virtual String InnerText
    {
        get
        {
            XmlNode? first = NodeFirst;

            if (first == null)
                return "";

            if (first == NodeLast && __IsText(first))
                return first.Value;

            StringBuilder sb = new StringBuilder();
            __AppendText(sb);
            return sb.ToString();
        }
        set
        {
            XmlNode? first = NodeFirst;

            if (first != null && first == NodeLast && first.NodeType == XmlNodeType.Text)
            {
                first.Value = value;
                return;
            }

            RemoveChildren();

            if (value != null && value.Length > 0)
                AppendChild(Doc.CreateTextNode(value));
        }
    }

    private static Boolean __IsText(XmlNode node)
    {
        XmlNodeType t = node.NodeType;
        return t == XmlNodeType.Text || t == XmlNodeType.CDATA || t == XmlNodeType.Whitespace || t == XmlNodeType.SignificantWhitespace;
    }

    internal Void __AppendText(StringBuilder sb)
    {
        for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
        {
            if (__IsText(n))
                sb.Append(n.Value);
            else if (n.NodeType == XmlNodeType.Element)
                n.__AppendText(sb);
        }
    }

    // The XML of the node and of its descendants.
    public virtual String OuterXml
    {
        get
        {
            StringWriter sw = new StringWriter();
            XmlWriter writer = XmlWriter.Create(sw, __FragmentSettings());
            WriteTo(writer);
            writer.Flush();
            return sw.ToString();
        }
    }

    // The XML of the content of the node (its children).
    public virtual String InnerXml
    {
        get
        {
            StringWriter sw = new StringWriter();
            XmlWriter writer = XmlWriter.Create(sw, __FragmentSettings());
            WriteContentTo(writer);
            writer.Flush();
            return sw.ToString();
        }
        set { throw new InvalidOperationException("The InnerXml of a node of the type '" + NodeType + "' cannot be set."); }
    }

    private static XmlWriterSettings __FragmentSettings()
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.ConformanceFragment = true;
        return settings;
    }

    // ---- The tree

    internal XmlDocument? NodeDocument;
    internal XmlNode? NodeParent;
    internal XmlNode? NodeFirst;
    internal XmlNode? NodeLast;
    internal XmlNode? NodePrev;
    internal XmlNode? NodeNext;

    // The document that the node belongs to (the document itself for a document).
    internal virtual XmlDocument Doc => NodeDocument;

    // The document of the node, null for the document.
    public virtual XmlDocument? OwnerDocument => NodeDocument;

    public virtual XmlNode? ParentNode => NodeParent;

    public virtual XmlNode? FirstChild => NodeFirst;

    public virtual XmlNode? LastChild => NodeLast;

    public virtual XmlNode? PreviousSibling => NodePrev;

    public virtual XmlNode? NextSibling => NodeNext;

    public virtual Boolean HasChildNodes => NodeFirst != null;

    public virtual XmlNodeList ChildNodes => new XmlChildNodes(this);

    // The attributes: null for a node that is not an element.
    public virtual XmlAttributeCollection? Attributes => null;

    public virtual Boolean IsReadOnly => false;

    // The first child that is an element of the name.
    public virtual XmlElement? this[String name]
    {
        get
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            {
                if (n.NodeType == XmlNodeType.Element && n.Name == name)
                    return (XmlElement)n;
            }

            return null;
        }
    }

    public virtual XmlElement? this[String localName, String namespaceURI]
    {
        get
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            {
                if (n.NodeType == XmlNodeType.Element && n.LocalName == localName && n.NamespaceURI == namespaceURI)
                    return (XmlElement)n;
            }

            return null;
        }
    }

    // ---- Changing the tree

    // Whether the node may be a child of this one.
    internal virtual Boolean CanContain(XmlNode child) => false;

    public virtual XmlNode AppendChild(XmlNode newChild) => InsertBefore(newChild, null);

    public virtual XmlNode PrependChild(XmlNode newChild) => InsertBefore(newChild, NodeFirst);

    public virtual XmlNode InsertAfter(XmlNode newChild, XmlNode? refChild)
    {
        if (refChild == null)
            return PrependChild(newChild);

        XmlNode? owner = refChild.NodeParent;

        if (owner == null || owner != this)
            throw new ArgumentException("The reference node is not a child of this node.");

        return InsertBefore(newChild, refChild.NodeNext);
    }

    public virtual XmlNode InsertBefore(XmlNode newChild, XmlNode? refChild)
    {
        if (newChild == null)
            throw new ArgumentException("newChild");

        if (refChild != null && refChild.NodeParent != this)
            throw new ArgumentException("The reference node is not a child of this node.");

        // A fragment is replaced by its children.
        if (newChild.NodeType == XmlNodeType.DocumentFragment)
        {
            if (newChild.Doc != Doc)
                throw new ArgumentException("The node to be inserted is from a different document context.");

            XmlNode? child = newChild.NodeFirst;

            while (child != null)
            {
                XmlNode? next = child.NodeNext;
                InsertBefore(child, refChild);
                child = next;
            }

            return newChild;
        }

        if (newChild == this || __IsInside(newChild))
            throw new ArgumentException("Cannot insert the node in the specified location: the node is an ancestor of this node.");

        if (newChild.Doc != Doc)
            throw new ArgumentException("The node to be inserted is from a different document context.");

        if (!CanContain(newChild))
            throw new InvalidOperationException("This node of the type '" + NodeType + "' cannot have a child of the type '" + newChild.NodeType + "'.");

        // The node moves: it is not where it was.
        if (refChild == newChild)
            return newChild;

        if (newChild.NodeParent != null)
            newChild.NodeParent.RemoveChild(newChild);

        __Check(newChild, refChild);

        newChild.NodeParent = this;
        newChild.NodePrev = refChild == null ? NodeLast : refChild.NodePrev;
        newChild.NodeNext = refChild;

        if (newChild.NodePrev == null)
            NodeFirst = newChild;
        else
            newChild.NodePrev.NodeNext = newChild;

        if (refChild == null)
            NodeLast = newChild;
        else
            refChild.NodePrev = newChild;

        OnContentChanged();
        return newChild;
    }

    // The rules of a document: one root element, one declaration at the start, one document type before the root.
    internal virtual Void __Check(XmlNode newChild, XmlNode? refChild) { }

    // The node is this node or one of its ancestors.
    private Boolean __IsInside(XmlNode node)
    {
        for (XmlNode? n = this; n != null; n = n.NodeParent)
        {
            if (n == node)
                return true;
        }

        return false;
    }

    // An element that has a child is not written as <a/>.
    internal virtual Void OnContentChanged() { }

    public virtual XmlNode RemoveChild(XmlNode oldChild)
    {
        if (oldChild == null)
            throw new ArgumentException("oldChild");

        if (oldChild.NodeParent != this)
            throw new ArgumentException("The node to be removed is not a child of this node.");

        if (oldChild.NodePrev == null)
            NodeFirst = oldChild.NodeNext;
        else
            oldChild.NodePrev.NodeNext = oldChild.NodeNext;

        if (oldChild.NodeNext == null)
            NodeLast = oldChild.NodePrev;
        else
            oldChild.NodeNext.NodePrev = oldChild.NodePrev;

        oldChild.NodeParent = null;
        oldChild.NodePrev = null;
        oldChild.NodeNext = null;
        return oldChild;
    }

    public virtual XmlNode ReplaceChild(XmlNode newChild, XmlNode oldChild)
    {
        if (oldChild == null || oldChild.NodeParent != this)
            throw new ArgumentException("The node to be replaced is not a child of this node.");

        if (newChild == oldChild)
            return oldChild;

        XmlNode? next = oldChild.NodeNext;
        RemoveChild(oldChild);
        InsertBefore(newChild, next);
        return oldChild;
    }

    // Removes the children (and the attributes of an element).
    public virtual Void RemoveAll()
    {
        RemoveChildren();
    }

    // Removes the children.
    internal Void RemoveChildren()
    {
        XmlNode? n = NodeFirst;

        while (n != null)
        {
            XmlNode? next = n.NodeNext;
            RemoveChild(n);
            n = next;
        }
    }

    // A copy of the node (not in a tree): of the node alone, or with all its descendants.
    public abstract XmlNode CloneNode(Boolean deep);

    public Object Clone() => CloneNode(true);

    // The adjacent text nodes are one node, the empty ones are removed.
    public virtual Void Normalize()
    {
        XmlNode? n = NodeFirst;

        while (n != null)
        {
            XmlNode? next = n.NodeNext;

            if (n.NodeType == XmlNodeType.Text)
            {
                String text = n.Value;

                while (next != null && next.NodeType == XmlNodeType.Text)
                {
                    text += next.Value;
                    XmlNode? after = next.NodeNext;
                    RemoveChild(next);
                    next = after;
                }

                if (text.Length == 0)
                    RemoveChild(n);
                else if (text != n.Value)
                    n.Value = text;
            }
            else if (n.NodeType == XmlNodeType.Element)
            {
                n.Normalize();
            }

            n = next;
        }
    }

    // ---- Writing

    public abstract Void WriteTo(XmlWriter w);

    public abstract Void WriteContentTo(XmlWriter w);

    // ---- The namespaces

    // The namespace of the prefix here ("" when it has none).
    public virtual String GetNamespaceOfPrefix(String prefix)
    {
        if (prefix == null)
            throw new ArgumentException("prefix");

        if (prefix == "xml")
            return XmlNames.Xml;

        if (prefix == "xmlns")
            return XmlNames.Xmlns;

        for (XmlNode? n = this; n != null; n = n.NodeParent)
        {
            if (n.NodeType == XmlNodeType.Element)
            {
                XmlAttributeCollection? attrs = n.Attributes;
                String declared = prefix.Length == 0 ? "xmlns" : "xmlns:" + prefix;

                if (attrs != null)
                {
                    XmlAttribute? a = attrs[declared];

                    if (a != null)
                        return a.Value;
                }

                if (n.Prefix == prefix && n.NamespaceURI.Length > 0)
                    return n.NamespaceURI;
            }
            else if (n.NodeType == XmlNodeType.Attribute)
            {
                XmlNode? owner = ((XmlAttribute)n).OwnerElement;

                if (owner != null)
                    return owner.GetNamespaceOfPrefix(prefix);
            }
        }

        return "";
    }

    // The prefix of the namespace here ("" when it has none).
    public virtual String GetPrefixOfNamespace(String namespaceURI)
    {
        if (namespaceURI == null)
            throw new ArgumentException("namespaceURI");

        if (namespaceURI == XmlNames.Xml)
            return "xml";

        if (namespaceURI == XmlNames.Xmlns)
            return "xmlns";

        for (XmlNode? n = this; n != null; n = n.NodeParent)
        {
            if (n.NodeType == XmlNodeType.Element)
            {
                if (n.NamespaceURI == namespaceURI && n.Prefix.Length > 0 && GetNamespaceOfPrefix(n.Prefix) == namespaceURI)
                    return n.Prefix;

                XmlAttributeCollection? attrs = n.Attributes;

                if (attrs != null)
                {
                    for (Int32 k = 0; k < attrs.Count; k++)
                    {
                        XmlAttribute a = attrs[k];

                        if (a.Prefix == "xmlns" && a.Value == namespaceURI && GetNamespaceOfPrefix(a.LocalName) == namespaceURI)
                            return a.LocalName;
                    }
                }
            }
        }

        return "";
    }

    // ---- The paths (XPath 1.0)

    // The nodes that the path selects (in the order of the document). A name that has a prefix needs the manager that knows it.
    public XmlNodeList SelectNodes(String xpath) => SelectNodes(xpath, null);

    public XmlNodeList SelectNodes(String xpath, XmlNamespaceManager? nsmgr)
    {
        Object v = Evaluate(xpath, nsmgr);

        if (!(v is XmlNodeList))
            throw new XmlException("The expression '" + xpath + "' does not select nodes.");

        return (XmlNodeList)v;
    }

    // The first node that the path selects, null when there is none.
    public XmlNode? SelectSingleNode(String xpath) => SelectSingleNode(xpath, null);

    public XmlNode? SelectSingleNode(String xpath, XmlNamespaceManager? nsmgr)
    {
        XmlNodeList list = SelectNodes(xpath, nsmgr);
        return list.Count == 0 ? null : list[0];
    }

    // The value of the expression for the node: an XmlNodeList, a Double, a String or a Boolean.
    public Object Evaluate(String xpath) => Evaluate(xpath, null);

    public Object Evaluate(String xpath, XmlNamespaceManager? nsmgr)
    {
        XPathExpr expression = XPathParser.Parse(xpath);

        XPathContext context = new XPathContext();
        context.Node = this;
        context.Position = 1;
        context.Size = 1;
        context.Manager = nsmgr;

        Object v = expression.Eval(context);

        if (v is List<XmlNode>)
            return new XmlArrayNodeList(XPathValue.Sorted((List<XmlNode>)v));

        return v;
    }

    // ---- The nodes that are inside

    public IEnumerator<XmlNode> GetEnumerator()
    {
        List<XmlNode> list = new List<XmlNode>();

        for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            list.Add(n);

        return list.GetEnumerator();
    }

    // The elements that are inside the node (at any depth) and have the name ("*" is any name), in the order of the document.
    internal Void CollectElements(String name, String? localName, String? ns, List<XmlNode> into)
    {
        for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
        {
            if (n.NodeType != XmlNodeType.Element)
                continue;

            Boolean match = localName == null
                ? (name == "*" || n.Name == name)
                : ((localName == "*" || n.LocalName == localName) && (ns == "*" || n.NamespaceURI == ns));

            if (match)
                into.Add(n);

            n.CollectElements(name, localName, ns, into);
        }
    }

    // The text of a node that is a path to it, for the messages.
    public String ToString() => OuterXml;
}

////////// ////////// ////////// ////////// //////////

// A list of nodes: the children of a node, the elements of a name, the nodes that an XPath selects.
public abstract class XmlNodeList : IReadOnlyList<XmlNode>
{
    internal XmlNodeList() { }

    public abstract Int32 Count { get; }

    public XmlNode this[Int32 index] => GetItem(index);

    internal abstract XmlNode GetItem(Int32 index);

    public IEnumerator<XmlNode> GetEnumerator()
    {
        List<XmlNode> list = new List<XmlNode>();

        for (Int32 k = 0; k < Count; k++)
            list.Add(this[k]);

        return list.GetEnumerator();
    }
}

// The children of a node: the list is the children that the node has now.
internal class XmlChildNodes : XmlNodeList
{
    internal XmlChildNodes(XmlNode parent)
    {
        __parent = parent;
    }

    public override Int32 Count
    {
        get
        {
            Int32 count = 0;

            for (XmlNode? n = __parent.NodeFirst; n != null; n = n.NodeNext)
                count++;

            return count;
        }
    }

    internal override XmlNode GetItem(Int32 index)
    {
        if (index >= 0)
        {
            Int32 k = 0;

            for (XmlNode? n = __parent.NodeFirst; n != null; n = n.NodeNext)
            {
                if (k == index)
                    return n;

                k++;
            }
        }

        throw new OutOfRangeException();
    }

    private XmlNode __parent;
}

// The nodes that were found.
internal class XmlArrayNodeList : XmlNodeList
{
    internal XmlArrayNodeList(List<XmlNode> nodes)
    {
        __nodes = nodes;
    }

    public override Int32 Count => __nodes.Count;

    internal override XmlNode GetItem(Int32 index)
    {
        if (index < 0 || index >= __nodes.Count)
            throw new OutOfRangeException();

        return __nodes[index];
    }

    private List<XmlNode> __nodes;
}

////////// ////////// ////////// ////////// //////////

// The attributes of an element, in the order they were written.
public class XmlAttributeCollection : IReadOnlyList<XmlAttribute>
{
    internal XmlAttributeCollection(XmlElement owner)
    {
        __owner = owner;
        __items = new List<XmlAttribute>();
    }

    public Int32 Count => __items.Count;

    public XmlAttribute this[Int32 i]
    {
        get
        {
            if (i < 0 || i >= __items.Count)
                throw new OutOfRangeException();

            return __items[i];
        }
    }

    // The attribute of the name, null when there is none.
    public XmlAttribute? this[String name]
    {
        get
        {
            for (Int32 k = 0; k < __items.Count; k++)
            {
                if (__items[k].Name == name)
                    return __items[k];
            }

            return null;
        }
    }

    public XmlAttribute? this[String localName, String namespaceURI]
    {
        get
        {
            for (Int32 k = 0; k < __items.Count; k++)
            {
                if (__items[k].LocalName == localName && __items[k].NamespaceURI == namespaceURI)
                    return __items[k];
            }

            return null;
        }
    }

    public XmlAttribute? GetNamedItem(String name) => this[name];

    public XmlAttribute? GetNamedItem(String localName, String namespaceURI) => this[localName, namespaceURI];

    // Adds the attribute, an attribute of the same name is replaced (and returned).
    public XmlAttribute? SetNamedItem(XmlAttribute node)
    {
        if (node == null)
            throw new ArgumentException("node");

        XmlAttribute? old = this[node.LocalName, node.NamespaceURI];

        if (old == null && node.NamespaceURI.Length == 0)
            old = this[node.Name];

        if (old == node)
            return node;

        __Attach(node);

        if (old != null)
        {
            Int32 at = __items.IndexOf(old);
            __items[at] = node;
            old.OwnerElementInternal = null;
        }
        else
        {
            __items.Add(node);
        }

        return old;
    }

    public XmlAttribute? RemoveNamedItem(String name)
    {
        XmlAttribute? a = this[name];
        return a == null ? null : Remove(a);
    }

    public XmlAttribute? RemoveNamedItem(String localName, String namespaceURI)
    {
        XmlAttribute? a = this[localName, namespaceURI];
        return a == null ? null : Remove(a);
    }

    public XmlAttribute Append(XmlAttribute node)
    {
        __AttachNew(node);
        __items.Add(node);
        return node;
    }

    public XmlAttribute Prepend(XmlAttribute node)
    {
        __AttachNew(node);
        __items.Insert(0, node);
        return node;
    }

    public XmlAttribute InsertBefore(XmlAttribute newNode, XmlAttribute? refNode)
    {
        if (refNode == null)
            return Append(newNode);

        Int32 at = __items.IndexOf(refNode);

        if (at < 0)
            throw new ArgumentException("The reference node is not an attribute of the element.");

        __AttachNew(newNode);
        __items.Insert(at, newNode);
        return newNode;
    }

    public XmlAttribute InsertAfter(XmlAttribute newNode, XmlAttribute? refNode)
    {
        if (refNode == null)
            return Prepend(newNode);

        Int32 at = __items.IndexOf(refNode);

        if (at < 0)
            throw new ArgumentException("The reference node is not an attribute of the element.");

        __AttachNew(newNode);
        __items.Insert(at + 1, newNode);
        return newNode;
    }

    public XmlAttribute Remove(XmlAttribute node)
    {
        Int32 at = __items.IndexOf(node);

        if (at < 0)
            return null;

        __items.RemoveAt(at);
        node.OwnerElementInternal = null;
        return node;
    }

    public XmlAttribute? RemoveAt(Int32 i)
    {
        if (i < 0 || i >= __items.Count)
            return null;

        XmlAttribute node = __items[i];
        __items.RemoveAt(i);
        node.OwnerElementInternal = null;
        return node;
    }

    public Void RemoveAll()
    {
        for (Int32 k = 0; k < __items.Count; k++)
            __items[k].OwnerElementInternal = null;

        __items.Clear();
    }

    public Void CopyTo(XmlAttribute[] array, Int32 index)
    {
        for (Int32 k = 0; k < __items.Count; k++)
            array[index + k] = __items[k];
    }

    public IEnumerator<XmlAttribute> GetEnumerator()
    {
        List<XmlAttribute> copy = new List<XmlAttribute>();

        for (Int32 k = 0; k < __items.Count; k++)
            copy.Add(__items[k]);

        return copy.GetEnumerator();
    }

    // The attribute is of this document and not in another element; it is not there already.
    private Void __AttachNew(XmlAttribute node)
    {
        if (node == null)
            throw new ArgumentException("node");

        if (this[node.LocalName, node.NamespaceURI] != null || (node.NamespaceURI.Length == 0 && this[node.Name] != null))
            throw new InvalidOperationException("The attribute '" + node.Name + "' is in the element already.");

        __Attach(node);
    }

    private Void __Attach(XmlAttribute node)
    {
        if (node.Doc != __owner.Doc)
            throw new ArgumentException("The node to be inserted is from a different document context.");

        if (node.OwnerElementInternal != null && node.OwnerElementInternal != __owner)
            throw new InvalidOperationException("The attribute is an attribute of another element.");

        node.OwnerElementInternal = __owner;
    }

    private XmlElement __owner;
    private List<XmlAttribute> __items;
}
