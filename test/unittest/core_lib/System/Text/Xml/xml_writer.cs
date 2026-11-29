// XmlWriter: the elements, the attributes, the escaping, the namespaces that are declared when they are used, the indentation.

/* EXPECT

<root a="1 &amp; 2 &lt; 3 &quot;q&quot;" t="x&#x9;y&#xA;z"><e>text &lt;&amp;&gt; ]]&gt;</e><empty></empty><full></full><short /><!-- a comment --><![CDATA[<raw> ]]]]><![CDATA[> more]]><?pi data here?>&amp;&#x41;<r/>tail</root>
<?xml version="1.0" encoding="utf-16"?><a />
<?xml version="1.0" encoding="utf-16" standalone="yes"?><a />
-- namespaces
<p:root xmlns:p="urn:p" xmlns:q="urn:q" a="1" q:id="2"><p:child><other xmlns="urn:o" q:id="3"><plain xmlns="" /></other></p:child><p:last>v</p:last></p:root>
<a xmlns="urn:d" xmlns:x="urn:x"><b><c xmlns="" /></b><x:d /></a>
<a xmlns:p="urn:p" xmlns="urn:default"><b>p||</b></a>
-- indent
<root>
  <!--c-->
  <a>1</a>
  <b>
    <c />
    <d>x</d>
  </b>
  <mixed>text<i>in</i>more</mixed>
  <empty />
</root>
<a<CR>
	x="1"<CR>
	y="2"><CR>
	<b<CR>
		z="3" /><CR>
</a>
-- document type
<!DOCTYPE html PUBLIC "-//W3C//DTD" "x.dtd"><html />
-- values
<v b="true">12 2.5 INF false 1.5</v>
-- errors
bad name: ArgumentException The 'a b' name is not a valid local name.
empty name: ArgumentException The local name of an element cannot be empty.
two roots: InvalidOperationException This operation would create an incorrectly structured document: there is a root element already.
end without start: InvalidOperationException There was no XML start tag open.
attribute outside: InvalidOperationException WriteStartAttribute needs an open element: an attribute is written before the content of the element.
attribute after content: InvalidOperationException WriteStartAttribute needs an open element: an attribute is written before the content of the element.
duplicate attribute: XmlException 'b' is a duplicate attribute name.
comment dashes: ArgumentException An XML comment cannot contain '--', and '-' cannot be the last character.
comment end: ArgumentException An XML comment cannot contain '--', and '-' cannot be the last character.
pi xml: ArgumentException Cannot write XML declaration. WriteStartDocument method has already written it.
pi end: ArgumentException The text of a processing instruction cannot contain '?>'.
bad char: ArgumentException Invalid XML character: '0x0001'.
lone surrogate: ArgumentException Invalid XML character: '0xD800'.
text at root: InvalidOperationException Token Text in state Start would result in an invalid XML document.
undefined prefix: ArgumentException An undefined prefix 'p' is used.
prefix without namespace: ArgumentException Cannot use a prefix with an empty namespace.
whitespace: ArgumentException Only white space characters should be used.
closed: InvalidOperationException The XmlWriter is closed.
11 55357 56832
Element
<a><b k="v" /></a> Closed

*/

import System;

using System;
using System.IO;
using System.Text;
using System.Text.Xml;

class Program
{
    static String Write(XmlWriterSettings? settings, Action<XmlWriter> body)
    {
        StringBuilder sb = new StringBuilder();
        XmlWriter w = XmlWriter.Create(sb, settings);
        body(w);
        w.Flush();
        return sb.ToString();
    }

    static XmlWriterSettings Plain()
    {
        XmlWriterSettings s = new XmlWriterSettings();
        s.OmitXmlDeclaration = true;
        return s;
    }

    static XmlWriterSettings Indented()
    {
        XmlWriterSettings s = new XmlWriterSettings();
        s.Indent = true;
        s.OmitXmlDeclaration = true;
        return s;
    }

    static Void Fails(String name, Action<XmlWriter> body)
    {
        try
        {
            Write(Plain(), body);
            Console.WriteLine(name + ": no error");
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(name + ": ArgumentException " + e.Message);
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(name + ": InvalidOperationException " + e.Message);
        }
        catch (XmlException e)
        {
            Console.WriteLine(name + ": XmlException " + e.Message);
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Write(Plain(), w =>
        {
            w.WriteStartElement("root");
            w.WriteAttributeString("a", "1 & 2 < 3 \"q\"");
            w.WriteAttributeString("t", "x\ty\nz");
            w.WriteElementString("e", "text <&> ]]>");
            w.WriteElementString("empty", "");
            w.WriteStartElement("full");
            w.WriteFullEndElement();
            w.WriteStartElement("short");
            w.WriteEndElement();
            w.WriteComment(" a comment ");
            w.WriteCData("<raw> ]]> more");
            w.WriteProcessingInstruction("pi", "data here");
            w.WriteEntityRef("amp");
            w.WriteCharEntity('A');
            w.WriteRaw("<r/>");
            w.WriteString("tail");
            w.WriteEndElement();
        }));

        Console.WriteLine(Write(null, w =>
        {
            w.WriteStartDocument();
            w.WriteStartElement("a");
            w.WriteEndDocument();
        }));

        Console.WriteLine(Write(null, w =>
        {
            w.WriteStartDocument(true);
            w.WriteStartElement("a");
            w.WriteEndElement();
        }));

        Console.WriteLine("-- namespaces");
        Console.WriteLine(Write(Plain(), w =>
        {
            w.WriteStartElement("p", "root", "urn:p");
            w.WriteAttributeString("a", "1");
            w.WriteAttributeString("q", "id", "urn:q", "2");
            w.WriteStartElement("child", "urn:p");
            w.WriteStartElement("other", "urn:o");
            w.WriteAttributeString("id", "urn:q", "3");
            w.WriteStartElement("plain", "");
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteElementString("p", "last", "urn:p", "v");
            w.WriteEndElement();
        }));

        Console.WriteLine(Write(Plain(), w =>
        {
            w.WriteStartElement("a", "urn:d");
            w.WriteAttributeString("xmlns", "x", null, "urn:x");
            w.WriteStartElement("b");
            w.WriteStartElement("c", "");
            w.WriteEndElement();
            w.WriteEndElement();
            w.WriteStartElement("x", "d", "urn:x");
            w.WriteEndElement();
            w.WriteEndElement();
        }));

        Console.WriteLine(Write(Plain(), w =>
        {
            w.WriteStartElement("a");
            w.WriteAttributeString("xmlns", "p", null, "urn:p");
            w.WriteAttributeString("xmlns", "urn:default");
            w.WriteStartElement("b", "urn:default");
            w.WriteString(w.LookupPrefix("urn:p") + "|" + w.LookupPrefix("urn:none") + "|" + w.LookupPrefix("urn:default"));
            w.WriteEndElement();
            w.WriteEndElement();
        }));

        Console.WriteLine("-- indent");
        Console.WriteLine(Write(Indented(), w =>
        {
            w.WriteStartDocument();
            w.WriteStartElement("root");
            w.WriteComment("c");
            w.WriteElementString("a", "1");
            w.WriteStartElement("b");
            w.WriteStartElement("c");
            w.WriteEndElement();
            w.WriteElementString("d", "x");
            w.WriteEndElement();
            w.WriteStartElement("mixed");
            w.WriteString("text");
            w.WriteElementString("i", "in");
            w.WriteString("more");
            w.WriteEndElement();
            w.WriteStartElement("empty");
            w.WriteEndElement();
            w.WriteEndElement();
        }));

        XmlWriterSettings custom = Indented();
        custom.IndentChars = "\t";
        custom.NewLineChars = "\r\n";
        custom.NewLineOnAttributes = true;
        Console.WriteLine(Write(custom, w =>
        {
            w.WriteStartElement("a");
            w.WriteAttributeString("x", "1");
            w.WriteAttributeString("y", "2");
            w.WriteStartElement("b");
            w.WriteAttributeString("z", "3");
            w.WriteEndElement();
            w.WriteEndElement();
        }).Replace("\r", "<CR>"));

        Console.WriteLine("-- document type");
        Console.WriteLine(Write(Plain(), w =>
        {
            w.WriteDocType("html", "-//W3C//DTD", "x.dtd", null);
            w.WriteStartElement("html");
            w.WriteEndElement();
        }));

        Console.WriteLine("-- values");
        Console.WriteLine(Write(Plain(), w =>
        {
            w.WriteStartElement("v");
            w.WriteAttributeString("b", XmlConvert.ToString(true));
            w.WriteValue(12);
            w.WriteValue(" ");
            w.WriteValue(2.5);
            w.WriteValue(" ");
            w.WriteValue(Double.PositiveInfinity);
            w.WriteValue(" ");
            w.WriteValue(false);
            w.WriteValue(" ");
            w.WriteValue(1.5m);
            w.WriteEndElement();
        }));

        Console.WriteLine("-- errors");
        Fails("bad name", w => w.WriteStartElement("a b"));
        Fails("empty name", w => w.WriteStartElement(""));
        Fails("two roots", w => { w.WriteStartElement("a"); w.WriteEndElement(); w.WriteStartElement("b"); });
        Fails("end without start", w => w.WriteEndElement());
        Fails("attribute outside", w => w.WriteAttributeString("a", "1"));
        Fails("attribute after content", w => { w.WriteStartElement("a"); w.WriteString("t"); w.WriteAttributeString("b", "1"); });
        Fails("duplicate attribute", w => { w.WriteStartElement("a"); w.WriteAttributeString("b", "1"); w.WriteAttributeString("b", "2"); });
        Fails("comment dashes", w => { w.WriteStartElement("a"); w.WriteComment("a--b"); });
        Fails("comment end", w => { w.WriteStartElement("a"); w.WriteComment("a-"); });
        Fails("pi xml", w => { w.WriteStartElement("a"); w.WriteProcessingInstruction("xml", "x"); });
        Fails("pi end", w => { w.WriteStartElement("a"); w.WriteProcessingInstruction("p", "a?>b"); });
        Fails("bad char", w => { w.WriteStartElement("a"); w.WriteString("a\u0001b"); });
        Fails("lone surrogate", w => { w.WriteStartElement("a"); w.WriteString("a" + ((Char)0xD800).ToString() + "b"); });
        Fails("text at root", w => w.WriteString("text"));
        Fails("undefined prefix", w => w.WriteStartElement("p", "a", null));
        Fails("prefix without namespace", w => w.WriteStartElement("p", "a", ""));
        Fails("whitespace", w => { w.WriteStartElement("a"); w.WriteWhitespace("x"); });
        Fails("closed", w => { w.Close(); w.WriteStartElement("a"); });

        // A pair of surrogates is a character.
        String pair = Write(Plain(), w =>
        {
            w.WriteElementString("a", "x😀y");
        });
        Console.WriteLine(pair.Length + " " + (Int32)pair[4] + " " + (Int32)pair[5]);

        // Close ends the elements that are open.
        StringWriter sw = new StringWriter();
        XmlWriter cw = XmlWriter.Create(sw, Plain());
        cw.WriteStartElement("a");
        cw.WriteStartElement("b");
        cw.WriteAttributeString("k", "v");
        Console.WriteLine(cw.WriteState);
        cw.Close();
        Console.WriteLine(sw.ToString() + " " + cw.WriteState);
    }
}
