// XmlDocument: loading, the tree of nodes, changing it, the attributes, the namespaces, copies, saving.

/* EXPECT

-- load
<?xml version="1.0" encoding="utf-8"?><!DOCTYPE shop [ <!ENTITY owner "Ann"> ]><!-- start --><shop name="Ann's" xmlns:u="urn:u"><item id="1" u:tag="t">Apple</item><item id="2" /><item id="3"></item><?run now?><![CDATA[a<b]]></shop>
shop Ann's 5 2
XmlDeclaration utf-8 shop 4
-- navigation
item Apple item  CDATA ProcessingInstruction
shop True
1 t [] TrueFalse u:tag
Element Element Element ProcessingInstruction CDATA 
3 3 4 3
-- empty elements
True False <item id="3"></item> <item id="2" />
-- edit
first Comment <item id="4">Pear &amp; &lt;Plum&gt;</item>
2 1 True
<item x="y">Pear &amp; &lt;Plum&gt;</item>
<item x="y"><k a="1">v&amp;</k>tail<u:z xmlns:u="urn:u" /></item> 3 v&
<k a="1">v&amp;</k>tail<u:z xmlns:u="urn:u" />
-- moving
<a></a> <c><b /></c> False
<a><c></c><b /></a>
<a><f1 />t<f2 /><c></c><b /></a> False
-- namespaces
<q:root xmlns:q="urn:q" xmlns:z="urn:z"><z:child a="1" z:b="2" /></q:root>
z child urn:z urn:q urn:z [] q z 2
-- copies
7 0 2 True True
other document: ArgumentException The node to be inserted is from a different document context.
<o><x a="1">t</x></o> True
True True
-- text
abcd a<b>b<c>c</c></b>d<!--x--> a True
5 [] a-! 3 -!
4 a-!
<r>new</r>
<r></r> False
-- white space
3 Whitespace <a>|  <b />|</a>
2 SignificantWhitespace
-- save
True
<a>
  <f1 />t<f2 /><c></c><b /><o><x a="1">t</x></o></a>
<?xml version="1.0" encoding="utf-8" standalone="yes"?><!DOCTYPE r SYSTEM "r.dtd"><?pi x?><r><e /> <![CDATA[c]]></r>
-- errors
two roots: InvalidOperationException This document already has a 'DocumentElement' node.
declaration late: InvalidOperationException The XML declaration is the first node of the document.
text in document: InvalidOperationException This node of the type 'Document' cannot have a child of the type 'Text'.
child of text: InvalidOperationException This node of the type 'Text' cannot have a child of the type 'Text'.
ancestor: ArgumentException Cannot insert the node in the specified location: the node is an ancestor of this node.
own descendant: ArgumentException Cannot insert the node in the specified location: the node is an ancestor of this node.
not a child: ArgumentException The node to be removed is not a child of this node.
reference: ArgumentException The reference node is not a child of this node.
bad element name: XmlException The 'a b' name is not valid.
bad prefix: XmlException The '1:a' name is not valid.
whitespace: ArgumentException Only white space characters should be used.
value of element: InvalidOperationException Cannot set a value on a node of the type 'Element'.
attribute twice: InvalidOperationException The attribute 'a' is in the element already.
bad xml: XmlException Unexpected end of file has occurred. The following elements are not closed: a. Line 1, position 4.

*/

import System;

using System;
using System.IO;
using System.Text;
using System.Text.Xml;

class Program
{
    static Void Fails(String name, Action body)
    {
        try
        {
            body();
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
        XmlDocument doc = new XmlDocument();
        doc.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<!DOCTYPE shop [ <!ENTITY owner \"Ann\"> ]>\n<!-- start --><shop name=\"&owner;'s\" xmlns:u=\"urn:u\">\n  <item id=\"1\" u:tag=\"t\">Apple</item>\n  <item id=\"2\"/>\n  <item id=\"3\"></item>\n  <?run now?><![CDATA[a<b]]>\n</shop>");

        Console.WriteLine("-- load");
        Console.WriteLine(doc.OuterXml);
        XmlElement shop = doc.DocumentElement;
        Console.WriteLine(shop.Name + " " + shop.GetAttribute("name") + " " + shop.ChildNodes.Count + " " + shop.Attributes.Count);
        Console.WriteLine(doc.FirstChild.NodeType + " " + ((XmlDeclaration)doc.FirstChild).Encoding + " " + doc.DocumentType.Name + " " + doc.ChildNodes.Count);

        Console.WriteLine("-- navigation");
        XmlNode first = shop.FirstChild;
        Console.WriteLine(first.Name + " " + first.InnerText + " " + first.NextSibling.Name + " " + first.PreviousSibling + " " + shop.LastChild.NodeType + " " + shop.LastChild.PreviousSibling.NodeType);
        Console.WriteLine(first.ParentNode.Name + " " + (first.OwnerDocument == doc));
        XmlElement it = shop["item"];
        Console.WriteLine(it.GetAttribute("id") + " " + it.GetAttribute("tag", "urn:u") + " [" + it.GetAttribute("none") + "] " + it.HasAttribute("id") + it.HasAttribute("zz") + " " + it.Attributes["tag", "urn:u"].Name);
        foreach (XmlNode n in shop)
            Console.Write(n.NodeType + " ");

        Console.WriteLine();
        XmlNodeList items = shop.GetElementsByTagName("item");
        Console.WriteLine(items.Count + " " + items[2].Attributes["id"].Value + " " + doc.GetElementsByTagName("*").Count + " " + doc.GetElementsByTagName("item", "").Count);

        Console.WriteLine("-- empty elements");
        Console.WriteLine(((XmlElement)items[1]).IsEmpty + " " + ((XmlElement)items[2]).IsEmpty + " " + items[2].OuterXml + " " + items[1].OuterXml);

        Console.WriteLine("-- edit");
        XmlElement added = doc.CreateElement("item");
        added.SetAttribute("id", "4");
        added.InnerText = "Pear & <Plum>";
        shop.AppendChild(added);
        XmlElement front = doc.CreateElement("first");
        shop.PrependChild(front);
        shop.InsertAfter(doc.CreateComment("after first"), front);
        Console.WriteLine(shop.FirstChild.Name + " " + shop.FirstChild.NextSibling.NodeType + " " + shop.LastChild.OuterXml);
        shop.RemoveChild(items[1]);
        shop.ReplaceChild(doc.CreateElement("two"), items[0]);
        Console.WriteLine(shop.GetElementsByTagName("item").Count + " " + shop.GetElementsByTagName("two").Count + " " + (items[0].ParentNode == null));
        added.SetAttribute("id", "40");
        added.SetAttribute("x", "y");
        added.RemoveAttribute("id");
        Console.WriteLine(added.OuterXml);
        added.InnerXml = "<k a=\"1\">v&amp;</k>tail<u:z xmlns:u=\"urn:u\"/>";
        Console.WriteLine(added.OuterXml + " " + added.ChildNodes.Count + " " + added.FirstChild.InnerText);
        Console.WriteLine(added.InnerXml);

        Console.WriteLine("-- moving");
        XmlElement a = doc.CreateElement("a");
        XmlElement b = doc.CreateElement("b");
        a.AppendChild(b);
        XmlElement c = doc.CreateElement("c");
        c.AppendChild(b);
        Console.WriteLine(a.OuterXml + " " + c.OuterXml + " " + a.HasChildNodes);
        a.AppendChild(c);
        a.AppendChild(b);
        Console.WriteLine(a.OuterXml);
        XmlDocumentFragment frag = doc.CreateDocumentFragment();
        frag.AppendChild(doc.CreateElement("f1"));
        frag.AppendChild(doc.CreateTextNode("t"));
        frag.AppendChild(doc.CreateElement("f2"));
        a.InsertBefore(frag, c);
        Console.WriteLine(a.OuterXml + " " + frag.HasChildNodes);

        Console.WriteLine("-- namespaces");
        XmlElement ns = doc.CreateElement("q", "root", "urn:q");
        ns.SetAttribute("xmlns:z", "urn:z");
        XmlElement inner = doc.CreateElement("z", "child", "urn:z");
        inner.SetAttribute("a", "1");
        XmlAttribute na = doc.CreateAttribute("z", "b", "urn:z");
        na.Value = "2";
        inner.SetAttributeNode(na);
        ns.AppendChild(inner);
        Console.WriteLine(ns.OuterXml);
        Console.WriteLine(inner.Prefix + " " + inner.LocalName + " " + inner.NamespaceURI + " " + inner.GetNamespaceOfPrefix("q") + " " + inner.GetNamespaceOfPrefix("z") + " [" + inner.GetNamespaceOfPrefix("none") + "] " + inner.GetPrefixOfNamespace("urn:q") + " " + inner.GetPrefixOfNamespace("urn:z") + " " + inner.GetAttribute("b", "urn:z"));

        Console.WriteLine("-- copies");
        XmlNode deep = shop.CloneNode(true);
        XmlNode shallow = shop.CloneNode(false);
        Console.WriteLine(deep.ChildNodes.Count + " " + shallow.ChildNodes.Count + " " + shallow.Attributes.Count + " " + (deep.ParentNode == null) + " " + (deep.OwnerDocument == doc));
        XmlDocument other = new XmlDocument();
        other.LoadXml("<o><x a=\"1\">t</x></o>");
        Fails("other document", () => doc.DocumentElement.AppendChild(other.DocumentElement));
        XmlNode imported = doc.ImportNode(other.DocumentElement, true);
        a.AppendChild(imported);
        Console.WriteLine(a.LastChild.OuterXml + " " + (imported.OwnerDocument == doc));
        XmlDocument copy = (XmlDocument)doc.CloneNode(true);
        Console.WriteLine((copy.OuterXml == doc.OuterXml) + " " + (copy.DocumentElement != doc.DocumentElement));

        Console.WriteLine("-- text");
        XmlDocument t = new XmlDocument();
        t.LoadXml("<r>a<b>b<c>c</c></b>d<!--x--></r>");
        Console.WriteLine(t.DocumentElement.InnerText + " " + t.DocumentElement.InnerXml + " " + t.DocumentElement.FirstChild.Value + " " + (t.DocumentElement.Value == null));
        XmlText tx = (XmlText)t.DocumentElement.FirstChild;
        XmlText tail = tx.SplitText(0);
        tail.AppendData("!");
        tail.InsertData(1, "-");
        Console.WriteLine(t.DocumentElement.ChildNodes.Count + " [" + tx.Data + "] " + tail.Data + " " + tail.Length + " " + tail.Substring(1, 5));
        t.DocumentElement.Normalize();
        Console.WriteLine(t.DocumentElement.ChildNodes.Count + " " + t.DocumentElement.FirstChild.Value);
        t.DocumentElement.InnerText = "new";
        Console.WriteLine(t.OuterXml);
        t.DocumentElement.RemoveAll();
        Console.WriteLine(t.OuterXml + " " + t.DocumentElement.IsEmpty);

        Console.WriteLine("-- white space");
        XmlDocument ws = new XmlDocument();
        ws.PreserveWhitespace = true;
        ws.LoadXml("<a>\n  <b/>\n</a>");
        Console.WriteLine(ws.DocumentElement.ChildNodes.Count + " " + ws.DocumentElement.FirstChild.NodeType + " " + ws.OuterXml.Replace("\n", "|"));
        ws.PreserveWhitespace = false;
        ws.LoadXml("<a>\n  <b/>\n<c xml:space=\"preserve\"> </c></a>");
        Console.WriteLine(ws.DocumentElement.ChildNodes.Count + " " + ws.DocumentElement.LastChild.FirstChild.NodeType);

        Console.WriteLine("-- save");
        StringWriter sw = new StringWriter();
        doc.Save(sw);
        Console.WriteLine(sw.ToString().Length > 100);
        StringBuilder sb = new StringBuilder();
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.Indent = true;
        settings.OmitXmlDeclaration = true;
        XmlWriter w = XmlWriter.Create(sb, settings);
        a.WriteTo(w);
        w.Flush();
        Console.WriteLine(sb.ToString());

        XmlDocument fresh = new XmlDocument();
        fresh.AppendChild(fresh.CreateXmlDeclaration("1.0", "utf-8", "yes"));
        fresh.AppendChild(fresh.CreateDocumentType("r", null, "r.dtd", null));
        fresh.AppendChild(fresh.CreateProcessingInstruction("pi", "x"));
        XmlElement root = fresh.CreateElement("r");
        fresh.AppendChild(root);
        root.AppendChild(fresh.CreateElement("e"));
        root.AppendChild(fresh.CreateWhitespace(" "));
        root.AppendChild(fresh.CreateCDataSection("c"));
        Console.WriteLine(fresh.OuterXml);

        Console.WriteLine("-- errors");
        Fails("two roots", () => fresh.AppendChild(fresh.CreateElement("second")));
        Fails("declaration late", () => fresh.AppendChild(fresh.CreateXmlDeclaration("1.0", null, null)));
        Fails("text in document", () => fresh.AppendChild(fresh.CreateTextNode("x")));
        Fails("child of text", () => fresh.CreateTextNode("x").AppendChild(fresh.CreateTextNode("y")));
        Fails("ancestor", () => root.AppendChild(fresh.DocumentElement.ParentNode));
        Fails("own descendant", () => { XmlElement p = fresh.CreateElement("p"); XmlElement q = fresh.CreateElement("q"); p.AppendChild(q); q.AppendChild(p); });
        Fails("not a child", () => root.RemoveChild(fresh.CreateElement("z")));
        Fails("reference", () => root.InsertBefore(fresh.CreateElement("z"), fresh.CreateElement("y")));
        Fails("bad element name", () => fresh.CreateElement("a b"));
        Fails("bad prefix", () => fresh.CreateElement("1:a"));
        Fails("whitespace", () => fresh.CreateWhitespace("x"));
        Fails("value of element", () => root.Value = "x");
        Fails("attribute twice", () => { XmlElement p = fresh.CreateElement("p"); p.SetAttributeNode(fresh.CreateAttribute("a")); p.Attributes.Append(fresh.CreateAttribute("a")); });
        Fails("bad xml", () => fresh.LoadXml("<a>"));
    }
}
