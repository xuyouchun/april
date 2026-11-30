/*
 *  System.dll
 *
 *  XDocument: a document of LINQ to XML (the declaration, the nodes before and after the root element, the root), and Extensions: the methods of the
 *  sequences of elements, of attributes and of nodes (Elements(), Attributes(), Descendants() ... on the result of a query).
 */

using Collections;
using IO;
using Text;

namespace Text.Xml.Linq;

////////// ////////// ////////// ////////// //////////

public class XDocument : XContainer
{
    private XDeclaration? __declaration;

    public XDocument()
    {
    }

    // A document and its content: the nodes (one element at most), a declaration, a sequence of them.
    public XDocument(params Object[] content)
    {
        Int32 at = 0;
        InsertDocumentContent(ref at, content);
    }

    public XDocument(XDeclaration declaration, params Object[] content)
    {
        __declaration = declaration;

        Int32 at = 0;
        InsertDocumentContent(ref at, content);
    }

    public XDocument(XDocument other)
    {
        __declaration = other.__declaration == null? null : new XDeclaration(other.__declaration);

        for (Int32 k = 0; k < other.Items.Count; k++)
        {
            XNode copy = other.Items[k].CloneNode();
            copy.Owner = this;
            Items.Add(copy);
        }
    }

    // A declaration that is in the content is the declaration of the document.
    private Void InsertDocumentContent(ref Int32 at, Object? content)
    {
        XDeclaration? declaration = content as XDeclaration;
        if (declaration != null)
        {
            __declaration = declaration;
            return;
        }

        Object[]? array = content as Object[];
        if (array != null)
        {
            for (Int32 k = 0; k < array.Length; k++)
                InsertDocumentContent(ref at, array[k]);

            return;
        }

        InsertContent(ref at, content);
    }

    public override XmlNodeType NodeType => XmlNodeType.Document;

    public XDeclaration? Declaration
    {
        get { return __declaration; }
        set { __declaration = value; }
    }

    public XDocumentType? DocumentType
    {
        get
        {
            for (Int32 k = 0; k < Items.Count; k++)
            {
                XDocumentType? t = Items[k] as XDocumentType;
                if (t != null)
                    return t;
            }

            return null;
        }
    }

    // The root element; null when there is none.
    public XElement? Root
    {
        get
        {
            for (Int32 k = 0; k < Items.Count; k++)
            {
                XElement? e = Items[k] as XElement;
                if (e != null)
                    return e;
            }

            return null;
        }
    }

    internal override Void CheckNode(XNode node)
    {
        if (node is XElement)
        {
            if (Root != null)
                throw new InvalidOperationException("a document has one root element");

            return;
        }

        XText? text = node as XText;
        if (text != null)
        {
            if (text is XCData)
                throw new ArgumentException("a CDATA cannot be the content of a document");

            for (Int32 k = 0; k < text.Value.Length; k++)
            {
                Char c = text.Value[k];
                if (c != ' ' && c != '\t' && c != '\n' && c != '\r')
                    throw new ArgumentException("a text that is not a whitespace cannot be the content of a document");
            }

            return;
        }

        if (node is XDocumentType && DocumentType != null)
            throw new InvalidOperationException("a document has one document type");
    }

    ////////// ////////// ////////// ////////// //////////
    // Reading

    public static XDocument Parse(String text) => Parse(text, LoadOptions.None);

    public static XDocument Parse(String text, LoadOptions options) => Load(new StringReader(text), options);

    public static XDocument Load(String uri) => Load(uri, LoadOptions.None);

    public static XDocument Load(String uri, LoadOptions options) => __Load(XmlReader.Create(uri, XLoader.Settings()), options);

    public static XDocument Load(Stream stream) => Load(stream, LoadOptions.None);

    public static XDocument Load(Stream stream, LoadOptions options) => __Load(XmlReader.Create(stream, XLoader.Settings()), options);

    public static XDocument Load(TextReader reader) => Load(reader, LoadOptions.None);

    public static XDocument Load(TextReader reader, LoadOptions options) => __Load(XmlReader.Create(reader, XLoader.Settings()), options);

    public static XDocument Load(XmlReader reader) => Load(reader, LoadOptions.None);

    public static XDocument Load(XmlReader reader, LoadOptions options)
    {
        XDocument document = new XDocument();
        XLoader.Fill(document, reader, ((Int32)options & (Int32)LoadOptions.PreserveWhitespace) != 0, false);
        return document;
    }

    private static XDocument __Load(XmlReader reader, LoadOptions options)
    {
        XDocument document = Load(reader, options);
        reader.Close();
        return document;
    }

    ////////// ////////// ////////// ////////// //////////
    // Writing

    // The settings of the writers: indented unless DisableFormatting.
    internal static XmlWriterSettings WriterSettings(SaveOptions options, Encoding encoding)
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.Indent = ((Int32)options & (Int32)SaveOptions.DisableFormatting) == 0;
        settings.Encoding = encoding;
        return settings;
    }

    private Encoding __Encoding()
    {
        if (__declaration != null && __declaration.Encoding != null && __declaration.Encoding.Length > 0)
            return Encoding.GetEncoding(__declaration.Encoding);

        return Encoding.UTF8;
    }

    public Void Save(String fileName) => Save(fileName, SaveOptions.None);

    public Void Save(String fileName, SaveOptions options)
    {
        XmlWriter writer = XmlWriter.Create(fileName, WriterSettings(options, __Encoding()));
        WriteTo(writer);
        writer.Close();
    }

    public Void Save(Stream stream) => Save(stream, SaveOptions.None);

    public Void Save(Stream stream, SaveOptions options)
    {
        XmlWriter writer = XmlWriter.Create(stream, WriterSettings(options, __Encoding()));
        WriteTo(writer);
        writer.Flush();
    }

    public Void Save(TextWriter textWriter) => Save(textWriter, SaveOptions.None);

    public Void Save(TextWriter textWriter, SaveOptions options)
    {
        XmlWriter writer = XmlWriter.Create(textWriter, WriterSettings(options, __Encoding()));
        WriteTo(writer);
        writer.Flush();
    }

    public Void Save(XmlWriter writer) => WriteTo(writer);

    // The declaration is written first (version 1.0 when the document has none).
    public override Void WriteTo(XmlWriter writer)
    {
        if (__declaration != null && __declaration.Standalone == "yes")
            writer.WriteStartDocument(true);
        else if (__declaration != null && __declaration.Standalone == "no")
            writer.WriteStartDocument(false);
        else
            writer.WriteStartDocument();

        for (Int32 k = 0; k < Items.Count; k++)
            Items[k].WriteTo(writer);

        writer.WriteEndDocument();
    }

    internal override XNode CloneNode() => new XDocument(this);
}

////////// ////////// ////////// ////////// //////////

// The methods of the sequences: the result of Elements() or of a query is a sequence, and these give the elements, the attributes and the nodes that
// are in all of its items.
public static class Extensions
{
    public static IEnumerable<XElement> Elements<T>(this IEnumerable<T> source) where T : XContainer
    {
        List<XElement> list = new List<XElement>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Elements());
        }

        return list;
    }

    public static IEnumerable<XElement> Elements<T>(this IEnumerable<T> source, XName name) where T : XContainer
    {
        List<XElement> list = new List<XElement>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Elements(name));
        }

        return list;
    }

    public static IEnumerable<XNode> Nodes<T>(this IEnumerable<T> source) where T : XContainer
    {
        List<XNode> list = new List<XNode>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Nodes());
        }

        return list;
    }

    public static IEnumerable<XNode> DescendantNodes<T>(this IEnumerable<T> source) where T : XContainer
    {
        List<XNode> list = new List<XNode>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.DescendantNodes());
        }

        return list;
    }

    public static IEnumerable<XElement> Descendants<T>(this IEnumerable<T> source) where T : XContainer
    {
        List<XElement> list = new List<XElement>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Descendants());
        }

        return list;
    }

    public static IEnumerable<XElement> Descendants<T>(this IEnumerable<T> source, XName name) where T : XContainer
    {
        List<XElement> list = new List<XElement>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Descendants(name));
        }

        return list;
    }

    public static IEnumerable<XElement> DescendantsAndSelf(this IEnumerable<XElement> source)
    {
        List<XElement> list = new List<XElement>();
        foreach (XElement item in source)
        {
            if (item == null)
                continue;

            list.Add(item);
            list.AddRange(item.Descendants());
        }

        return list;
    }

    public static IEnumerable<XElement> DescendantsAndSelf(this IEnumerable<XElement> source, XName name)
    {
        List<XElement> list = new List<XElement>();
        foreach (XElement item in source)
        {
            if (item == null)
                continue;

            if (item.Name == name)
                list.Add(item);

            list.AddRange(item.Descendants(name));
        }

        return list;
    }

    public static IEnumerable<XAttribute> Attributes(this IEnumerable<XElement> source)
    {
        List<XAttribute> list = new List<XAttribute>();
        foreach (XElement item in source)
        {
            if (item != null)
                list.AddRange(item.Attributes());
        }

        return list;
    }

    public static IEnumerable<XAttribute> Attributes(this IEnumerable<XElement> source, XName name)
    {
        List<XAttribute> list = new List<XAttribute>();
        foreach (XElement item in source)
        {
            if (item != null)
                list.AddRange(item.Attributes(name));
        }

        return list;
    }

    public static IEnumerable<XElement> Ancestors<T>(this IEnumerable<T> source) where T : XNode
    {
        List<XElement> list = new List<XElement>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Ancestors());
        }

        return list;
    }

    public static IEnumerable<XElement> Ancestors<T>(this IEnumerable<T> source, XName name) where T : XNode
    {
        List<XElement> list = new List<XElement>();
        foreach (T item in source)
        {
            if (item != null)
                list.AddRange(item.Ancestors(name));
        }

        return list;
    }

    // The nodes in the order of the document (the sequences of this library are in it already when they come from one container; for the others the
    // nodes are sorted by their place in the tree).
    public static IEnumerable<T> InDocumentOrder<T>(this IEnumerable<T> source) where T : XNode
    {
        List<T> list = new List<T>();
        foreach (T item in source)
            list.Add(item);

        // The place of a node: the indices from the top.
        List<List<Int32>> places = new List<List<Int32>>();
        for (Int32 k = 0; k < list.Count; k++)
            places.Add(__PlaceOf((XNode)list[k]));

        for (Int32 i = 1; i < list.Count; i++)
        {
            T item = list[i];
            List<Int32> place = places[i];
            Int32 j = i - 1;

            while (j >= 0 && __Compare(places[j], place) > 0)
            {
                list[j + 1] = list[j];
                places[j + 1] = places[j];
                j--;
            }

            list[j + 1] = item;
            places[j + 1] = place;
        }

        return list;
    }

    private static List<Int32> __PlaceOf(XNode node)
    {
        List<Int32> place = new List<Int32>();
        XNode current = node;
        while (current.Owner != null)
        {
            place.Insert(0, current.Owner.IndexOfNode(current));
            current = current.Owner;
        }

        return place;
    }

    private static Int32 __Compare(List<Int32> a, List<Int32> b)
    {
        Int32 n = a.Count < b.Count? a.Count : b.Count;
        for (Int32 k = 0; k < n; k++)
        {
            if (a[k] != b[k])
                return a[k] < b[k]? -1 : 1;
        }

        return a.Count - b.Count;
    }

    // Takes the attributes (the nodes) of the sequence out of their elements (their containers).
    public static Void Remove(this IEnumerable<XAttribute> source)
    {
        List<XAttribute> list = new List<XAttribute>();
        foreach (XAttribute item in source)
            list.Add(item);

        for (Int32 k = 0; k < list.Count; k++)
            list[k].Remove();
    }

    public static Void Remove<T>(this IEnumerable<T> source) where T : XNode
    {
        List<T> list = new List<T>();
        foreach (T item in source)
            list.Add(item);

        for (Int32 k = 0; k < list.Count; k++)
            list[k].Remove();
    }
}
