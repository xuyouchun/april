/*
 *  System.dll
 *
 *  The nodes of a document that have no children: the text, the comment, the instruction, the declaration; and the document type and
 *  the fragment.
 */

namespace Text.Xml;

using Collections;

////////// ////////// ////////// ////////// //////////

// A node that is a text.
public abstract class XmlCharacterData : XmlNode
{
    internal XmlCharacterData(String data, XmlDocument document) : base(document)
    {
        __data = data == null ? "" : data;
    }

    public String Data
    {
        get => __data;
        set { __data = value == null ? "" : value; }
    }

    public override String? Value
    {
        get => __data;
        set { __data = value == null ? "" : value; }
    }

    public override String InnerText
    {
        get => __data;
        set { __data = value == null ? "" : value; }
    }

    public Int32 Length => __data.Length;

    public String Substring(Int32 offset, Int32 count)
    {
        if (offset < 0 || offset > __data.Length || count < 0)
            throw new OutOfRangeException();

        Int32 n = __data.Length - offset;
        return __data.Substring(offset, count < n ? count : n);
    }

    public Void AppendData(String? strData)
    {
        __data += strData == null ? "" : strData;
    }

    public Void InsertData(Int32 offset, String? strData)
    {
        if (offset < 0 || offset > __data.Length)
            throw new OutOfRangeException();

        __data = __data.Insert(offset, strData == null ? "" : strData);
    }

    public Void DeleteData(Int32 offset, Int32 count)
    {
        if (offset < 0 || offset > __data.Length || count < 0)
            throw new OutOfRangeException();

        Int32 n = __data.Length - offset;
        __data = __data.Remove(offset, count < n ? count : n);
    }

    public Void ReplaceData(Int32 offset, Int32 count, String? strData)
    {
        DeleteData(offset, count);
        InsertData(offset, strData);
    }

    public override Void WriteContentTo(XmlWriter w) { }

    private String __data;
}

////////// ////////// ////////// ////////// //////////

public class XmlText : XmlCharacterData
{
    internal XmlText(String text, XmlDocument document) : base(text, document) { }

    public override XmlNodeType NodeType => XmlNodeType.Text;

    public override String Name => "#text";

    public override XmlNode CloneNode(Boolean deep) => new XmlText(Data, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteString(Data);

    // The text is two texts: this one has the characters before the offset, the new one that follows it the others.
    public XmlText SplitText(Int32 offset)
    {
        if (offset < 0 || offset > Length)
            throw new OutOfRangeException();

        XmlText tail = new XmlText(Data.Substring(offset), Doc);
        Data = Data.Substring(0, offset);

        if (ParentNode != null)
            ParentNode.InsertAfter(tail, this);

        return tail;
    }
}

public class XmlCDataSection : XmlCharacterData
{
    internal XmlCDataSection(String text, XmlDocument document) : base(text, document) { }

    public override XmlNodeType NodeType => XmlNodeType.CDATA;

    public override String Name => "#cdata-section";

    public override XmlNode CloneNode(Boolean deep) => new XmlCDataSection(Data, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteCData(Data);
}

public class XmlComment : XmlCharacterData
{
    internal XmlComment(String text, XmlDocument document) : base(text, document) { }

    public override XmlNodeType NodeType => XmlNodeType.Comment;

    public override String Name => "#comment";

    public override XmlNode CloneNode(Boolean deep) => new XmlComment(Data, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteComment(Data);
}

// White space that is only a space between the nodes.
public class XmlWhitespace : XmlCharacterData
{
    internal XmlWhitespace(String text, XmlDocument document) : base(text, document) { }

    public override XmlNodeType NodeType => XmlNodeType.Whitespace;

    public override String Name => "#whitespace";

    public override String? Value
    {
        get => Data;
        set
        {
            if (!XmlConvert.IsWhitespace(value))
                throw new ArgumentException("Only white space characters should be used.");

            Data = value;
        }
    }

    public override XmlNode CloneNode(Boolean deep) => new XmlWhitespace(Data, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteWhitespace(Data);
}

// White space that is a part of the content (xml:space="preserve").
public class XmlSignificantWhitespace : XmlCharacterData
{
    internal XmlSignificantWhitespace(String text, XmlDocument document) : base(text, document) { }

    public override XmlNodeType NodeType => XmlNodeType.SignificantWhitespace;

    public override String Name => "#significant-whitespace";

    public override XmlNode CloneNode(Boolean deep) => new XmlSignificantWhitespace(Data, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteString(Data);
}

////////// ////////// ////////// ////////// //////////

// <?target data?>
public class XmlProcessingInstruction : XmlCharacterData
{
    internal XmlProcessingInstruction(String target, String data, XmlDocument document) : base(data, document)
    {
        __target = target;
    }

    public override XmlNodeType NodeType => XmlNodeType.ProcessingInstruction;

    public override String Name => __target;

    public String Target => __target;

    public override XmlNode CloneNode(Boolean deep) => new XmlProcessingInstruction(__target, Data, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteProcessingInstruction(__target, Data);

    private String __target;
}

////////// ////////// ////////// ////////// //////////

// <?xml version="1.0" encoding="utf-8" standalone="yes"?>
public class XmlDeclaration : XmlCharacterData
{
    internal XmlDeclaration(String version, String? encoding, String? standalone, XmlDocument document) : base("", document)
    {
        __version = version;
        __encoding = encoding == null ? "" : encoding;
        __standalone = standalone == null ? "" : standalone;
    }

    public override XmlNodeType NodeType => XmlNodeType.XmlDeclaration;

    public override String Name => "xml";

    public String Version
    {
        get => __version;
        set { __version = value; }
    }

    // The encoding that the document says it has; "" when it says none.
    public String Encoding
    {
        get => __encoding;
        set { __encoding = value == null ? "" : value; }
    }

    // "yes", "no" or "".
    public String Standalone
    {
        get => __standalone;
        set
        {
            String s = value == null ? "" : value;

            if (s.Length > 0 && s != "yes" && s != "no")
                throw new ArgumentException("Wrong value for the standalone attribute: it must be 'yes' or 'no'.");

            __standalone = s;
        }
    }

    public override String? Value
    {
        get => __Text();
        set { throw new InvalidOperationException("The text of the declaration is made of its version, its encoding and its standalone."); }
    }

    public override String InnerText
    {
        get => __Text();
        set { throw new InvalidOperationException("The text of the declaration is made of its version, its encoding and its standalone."); }
    }

    private String __Text()
    {
        String text = "version=\"" + __version + "\"";

        if (__encoding.Length > 0)
            text += " encoding=\"" + __encoding + "\"";

        if (__standalone.Length > 0)
            text += " standalone=\"" + __standalone + "\"";

        return text;
    }

    public override XmlNode CloneNode(Boolean deep) => new XmlDeclaration(__version, __encoding, __standalone, Doc);

    public override Void WriteTo(XmlWriter w)
    {
        w.WriteDeclaration(__version, __encoding, __standalone);
    }

    private String __version;
    private String __encoding;
    private String __standalone;
}

////////// ////////// ////////// ////////// //////////

// <!DOCTYPE name PUBLIC "pubid" "sysid" [ subset ]>
public class XmlDocumentType : XmlNode
{
    internal XmlDocumentType(String name, String? publicId, String? systemId, String? internalSubset, XmlDocument document) : base(document)
    {
        __name = name;
        __publicId = publicId;
        __systemId = systemId;
        __subset = internalSubset == null ? "" : internalSubset;
    }

    public override XmlNodeType NodeType => XmlNodeType.DocumentType;

    public override String Name => __name;

    public String? PublicId => __publicId;

    public String? SystemId => __systemId;

    public String InternalSubset => __subset;

    public override String? Value
    {
        get => __subset;
        set { throw new InvalidOperationException("The internal subset of a document type cannot be set."); }
    }

    public override XmlNode CloneNode(Boolean deep) => new XmlDocumentType(__name, __publicId, __systemId, __subset, Doc);

    public override Void WriteTo(XmlWriter w) => w.WriteDocType(__name, __publicId, __systemId, __subset);

    public override Void WriteContentTo(XmlWriter w) { }

    private String __name;
    private String? __publicId;
    private String? __systemId;
    private String __subset;
}

////////// ////////// ////////// ////////// //////////

// Nodes that are not in a document yet: they are inserted all at once, as the children of the fragment.
public class XmlDocumentFragment : XmlNode
{
    internal XmlDocumentFragment(XmlDocument document) : base(document) { }

    public override XmlNodeType NodeType => XmlNodeType.DocumentFragment;

    public override String Name => "#document-fragment";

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

    public override String InnerXml
    {
        get => base.InnerXml;
        set
        {
            RemoveChildren();

            if (value != null && value.Length > 0)
                AppendChild(Doc.__ParseFragment(value, this));
        }
    }

    public override XmlNode CloneNode(Boolean deep)
    {
        XmlDocumentFragment copy = new XmlDocumentFragment(Doc);

        if (deep)
        {
            for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
                copy.AppendChild(n.CloneNode(true));
        }

        return copy;
    }

    public override Void WriteTo(XmlWriter w) => WriteContentTo(w);

    public override Void WriteContentTo(XmlWriter w)
    {
        for (XmlNode? n = NodeFirst; n != null; n = n.NodeNext)
            n.WriteTo(w);
    }
}
