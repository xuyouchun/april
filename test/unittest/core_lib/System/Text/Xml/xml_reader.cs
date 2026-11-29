// XmlReader: the nodes of a text, the attributes, the namespaces, the entities, the helpers that read elements and skip them.

/* EXPECT

XmlDeclaration@0[xml]=version="1.0" encoding="utf-8" standalone="yes"{version=1.0 encoding=utf-8 standalone=yes}
Comment@0[]= note 
Element@0[root]{a=1 b=two xmlns:p=urn:p<http://www.w3.org/2000/xmlns/> xmlns=urn:d<http://www.w3.org/2000/xmlns/>}
Element@1[p:item]{p:id=x&y<urn:p>}
Text@2[]=Hi <there> AB
EndElement@1[p:item]
Element@1[e]/
CDATA@1[]=<raw> & 
Whitespace@1[]=|  
ProcessingInstruction@1[pi]=some data
Element@1[n]
Text@2[]=1
EndElement@1[n]
EndElement@0[root]
-- settings
Element@0[a]
Element@1[b]/
Element@1[c]
Text@2[]= t 
EndElement@1[c]
EndElement@0[a]
-- attributes
4 2 1 1 3 True
True Attribute y 2 1
True Text 2 False
True Element True z q urn:q
urn:q http://www.w3.org/XML/1998/namespace True
-- helpers
Element list True True False
one i 2
i 3 3
True 2.5 []
EndOfFile True False True
-- find
True1 True2 True3 False
True1 False True2 True
-- xml of
t<c />&amp; | d
<b x="1">t<c />&amp;</b> | d
-- positions
a 1:2
b 2:4
c 3:6
-- dtd
DocumentType@0[a]= <!ENTITY who "World"> <!ENTITY msg "Hello &who;!"> {SYSTEM=a.dtd}
Element@0[a]{t=Hello World!}
Text@1[]=Hello World! <
EndElement@0[a]

*/

import System;

using System;
using System.IO;
using System.Text;
using System.Text.Xml;

class Program
{
    static String Dump(XmlReader r)
    {
        StringBuilder sb = new StringBuilder();

        while (r.Read())
        {
            sb.Append(r.NodeType + "@" + r.Depth + "[" + r.Name + "]");

            if (r.HasValue)
                sb.Append("=" + r.Value.Replace("\n", "|"));

            if (r.IsEmptyElement)
                sb.Append("/");

            if (r.HasAttributes)
            {
                sb.Append("{");
                Boolean first = true;

                while (r.MoveToNextAttribute())
                {
                    sb.Append((first ? "" : " ") + r.Name + "=" + r.Value + (r.NamespaceURI.Length > 0 ? "<" + r.NamespaceURI + ">" : ""));
                    first = false;
                }

                r.MoveToElement();
                sb.Append("}");
            }

            sb.Append("\n");
        }

        return sb.ToString();
    }

    static XmlReader Make(String xml) => XmlReader.Create(new StringReader(xml));

    static XmlReader Make(String xml, XmlReaderSettings s) => XmlReader.Create(new StringReader(xml), s);

    [EntryPoint]
    public static void Main()
    {
        Console.Write(Dump(Make("<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?>\r\n<!-- note --><root a=\"1\" b='two' xmlns:p=\"urn:p\" xmlns=\"urn:d\"><p:item p:id=\"x&amp;y\">Hi &lt;there&gt; &#65;&#x42;</p:item><e/><![CDATA[<raw> & ]]>\r\n  <?pi some data?><n>1</n></root>")));

        Console.WriteLine("-- settings");
        XmlReaderSettings st = new XmlReaderSettings();
        st.IgnoreWhitespace = true;
        st.IgnoreComments = true;
        st.IgnoreProcessingInstructions = true;
        Console.Write(Dump(Make("<a>\n <!-- c --><b/>\n <?p x?>\n <c> t </c>\n</a>", st)));

        Console.WriteLine("-- attributes");
        XmlReader r = Make("<a x=\"1\" y=\"2\" xmlns:q=\"urn:q\" q:z=\"3\"/>");
        r.Read();
        Console.WriteLine(r.AttributeCount + " " + r.GetAttribute("y") + " " + r.GetAttribute(0) + " " + r["x"] + " " + r.GetAttribute("z", "urn:q") + " " + (r.GetAttribute("none") == null));
        Console.WriteLine(r.MoveToAttribute("y") + " " + r.NodeType + " " + r.Name + " " + r.Value + " " + r.Depth);
        Console.WriteLine(r.ReadAttributeValue() + " " + r.NodeType + " " + r.Value + " " + r.ReadAttributeValue());
        Console.WriteLine(r.MoveToElement() + " " + r.NodeType + " " + r.MoveToAttribute("q:z") + " " + r.LocalName + " " + r.Prefix + " " + r.NamespaceURI);
        Console.WriteLine(r.LookupNamespace("q") + " " + r.LookupNamespace("xml") + " " + (r.LookupNamespace("zz") == null));

        Console.WriteLine("-- helpers");
        r = Make("<?xml version=\"1.0\"?><list><i n=\"1\">one</i><i n=\"2\"><x>skip<y/></x></i><i n=\"3\">3</i><s>true</s><d>2.5</d><e/></list>");
        r.MoveToContent();
        Console.WriteLine(r.NodeType + " " + r.Name + " " + r.IsStartElement() + " " + r.IsStartElement("list") + " " + r.IsStartElement("other"));
        r.ReadStartElement("list");
        Console.WriteLine(r.ReadElementContentAsString() + " " + r.Name + " " + r["n"]);
        r.Skip();
        Console.WriteLine(r.Name + " " + r["n"] + " " + r.ReadElementContentAsInt());
        Console.WriteLine(r.ReadElementContentAsBoolean() + " " + r.ReadElementContentAsDouble() + " [" + r.ReadElementString() + "]");
        r.ReadEndElement();
        Console.WriteLine(r.ReadState + " " + r.EOF + " " + r.Read() + " " + r.EOF);

        Console.WriteLine("-- find");
        r = Make("<a><b><c k=\"1\"/></b><c k=\"2\"/><d><c k=\"3\"/></d><c k=\"4\"/></a>");
        Console.WriteLine(r.ReadToFollowing("c") + r["k"] + " " + r.ReadToFollowing("c") + r["k"] + " " + r.ReadToFollowing("c") + r["k"] + " " + r.ReadToFollowing("nope"));
        r = Make("<a><b><c k=\"1\"/></b><c k=\"2\"/><d><c k=\"3\"/></d><c k=\"4\"/></a>");
        r.ReadToFollowing("a");
        Console.WriteLine(r.ReadToDescendant("c") + r["k"] + " " + r.ReadToNextSibling("c") + r["k"] + " " + r.ReadToNextSibling("c") + r["k"] + " " + r.ReadToNextSibling("c"));

        Console.WriteLine("-- xml of");
        r = Make("<a><b x=\"1\">t<c/>&amp;</b><d/></a>");
        r.ReadToFollowing("b");
        Console.WriteLine(r.ReadInnerXml() + " | " + r.Name);
        r = Make("<a><b x=\"1\">t<c/>&amp;</b><d/></a>");
        r.ReadToFollowing("b");
        Console.WriteLine(r.ReadOuterXml() + " | " + r.Name);

        Console.WriteLine("-- positions");
        r = Make("<a>\n  <b/>\n    <c/></a>");
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element)
                Console.WriteLine(r.Name + " " + r.LineNumber + ":" + r.LinePosition);
        }

        Console.WriteLine("-- dtd");
        XmlReaderSettings dtd = new XmlReaderSettings();
        dtd.DtdProcessing = DtdProcessing.Parse;
        r = Make("<!DOCTYPE a SYSTEM \"a.dtd\" [ <!ENTITY who \"World\"> <!ENTITY msg \"Hello &who;!\"> ]><a t=\"&msg;\">&msg; &lt;</a>", dtd);
        Console.Write(Dump(r));
    }
}
