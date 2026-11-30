// LINQ to XML: XName and XNamespace, building (functional construction), reading, the queries (Elements, Descendants, Attributes, Where, Select),
// the changes (Add, Remove, ReplaceWith, SetValue, SetAttributeValue), the namespaces and their prefixes, the conversions, documents and their
// declaration, the writing (indented and not), the copies, and the errors.

/* EXPECT

names True True False {http://example.com/ns}item item http://example.com/ns 0 True 0
<library name="City">
  <book id="1">
    <title>April</title>
    <price>12.5</price>
    <tags>a</tags>
  </book>
  <book id="2">
    <title>Bee &amp; &lt;Co&gt;</title>
    <price>7</price>
    <!--cheap-->
  </book>
  <book id="3">
    <title>Tool</title>
    <price>30</price>
  </book>
</library>
flat <library name="City"><book id="1"><title>April</title><price>12.5</price><tags>a</tags></book><book id="2"><title>Bee &amp; &lt;Co&gt;</title><price>7</price><!--cheap--></book><book id="3"><title>Tool</title><price>30</price></book></library>
count 3 3 3 10 3 0
cheap April,Bee & <Co>
total 49.5 49.5
second 2 2 Bee & <Co> Bee & <Co>7 True False
axes library Element Element 1 1 2 1 3
sequence 3 1|2|3 True 3
typed 42 2.5 True 2024-03-09T14:05:07.0000000Z True 42 True 42
edit <root k="v2"><a>one</a><after /><c2>33</c2><c3 />text<before /><d>4</d><e>new</e></root>
removed <root><a>one</a><after /><c2>33</c2>text<before /><d>4</d><e>new</e></root>
value <root>only text</root> False
empty <root /> True
replace <root x="1"><y />z</root>
joined <j>ab1true<e />c</j> 3
copy <one><shared>changed</shared></one> <two><shared>s</shared></two> True
sequence content <list><n>1</n><n>2</n><n>3</n></list> <l>ab</l>
<feed xmlns="http://www.w3.org/2005/Atom" xmlns:dc="http://purl.org/dc/" xml:lang="en">
  <title>News</title>
  <dc:creator xmlns:p1="http://www.w3.org/2005/Atom" p1:kind="person">Ann</dc:creator>
  <plain xmlns="">no namespace</plain>
</feed>
ns {http://www.w3.org/2005/Atom}feed News True dc http://purl.org/dc/ 0 1
parsed <a x="1" xmlns:p="urn:p"><b>text</b><!--note--><c><![CDATA[<raw>]]></c><p:d p:y="2" /><e>  keep  </e></a>
parsed nodes 5 CDATA <raw> 2 8 note
whitespace 1 3
document 1.0 utf-8 yes r 3 r True True Comment
document text <!-- top --><!DOCTYPE r [<!ELEMENT r ANY>]><r><s /></r>
saved <?xml version="1.0" encoding="utf-16"?>|<!--made-->|<root a="1">|  <child>x</child>|</root>
made <!--made-->|<root a="1">|  <child>x</child>|</root>
load x utf-8 True False
clone <o a="1"><i>x</i></o> <o a="2"><i>y</i></o> True
order a,y,c a,x,b,x,y,c r,a,x,b,x,y,c
errors duplicate name root xml remove format text 

*/

import System;

using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Xml;
using System.Text.Xml.Linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // The names: the same name is the same object.
        XName a = "item";
        XName b = XName.Get("item");
        XNamespace ns = "http://example.com/ns";
        XName c = ns + "item";
        XName d = XName.Get("{http://example.com/ns}item");
        Console.WriteLine("names " + (a == b) + " " + (c == d) + " " + (a == c) + " " + c + " " + c.LocalName + " " + c.NamespaceName + " " + a.Namespace.NamespaceName.Length
                          + " " + (XNamespace.Get("http://example.com/ns") == ns) + " " + XNamespace.None.NamespaceName.Length);

        // Functional construction.
        XElement library = new XElement("library",
            new XAttribute("name", "City"),
            new XElement("book", new XAttribute("id", 1), new XElement("title", "April"), new XElement("price", 12.5), new XElement("tags", "a")),
            new XElement("book", new XAttribute("id", 2), new XElement("title", "Bee & <Co>"), new XElement("price", 7), new XComment("cheap")),
            new XElement("book", new XAttribute("id", 3), new XElement("title", "Tool"), new XElement("price", 30)));

        Console.WriteLine(library.ToString());
        Console.WriteLine("flat " + library.ToString(SaveOptions.DisableFormatting));

        // The queries.
        Console.WriteLine("count " + library.Elements().Count() + " " + library.Elements("book").Count() + " " + library.Descendants("title").Count() + " " + library.Descendants().Count()
                          + " " + library.Nodes().Count() + " " + library.Elements("none").Count());

        var cheap = library.Elements("book").Where(x => (Double)x.Element("price") < 20).Select(x => (String)x.Element("title"));
        Console.WriteLine("cheap " + String.Join(",", cheap.ToArray()));

        Double total = 0;
        foreach (XElement book in library.Elements("book"))
            total += (Double)book.Element("price");

        Console.WriteLine("total " + total + " " + library.Elements("book").Select(x => (Double)x.Element("price")).Sum());

        XElement second = library.Elements("book").ElementAt(1);
        Console.WriteLine("second " + (Int32)second.Attribute("id") + " " + second.Attribute("id").Value + " " + second.Element("title").Value + " " + second.Value + " " + second.HasElements + " " + second.Element("price").HasElements);
        Console.WriteLine("axes " + second.Parent.Name + " " + second.NextNode.NodeType + " " + second.PreviousNode.NodeType + " " + second.ElementsAfterSelf().Count() + " " + second.ElementsBeforeSelf().Count()
                          + " " + second.Element("title").Ancestors().Count() + " " + library.Attributes().Count() + " " + library.Elements().Attributes("id").Count());
        Console.WriteLine("sequence " + library.Elements("book").Elements("title").Count() + " " + String.Join("|", library.Elements("book").Attributes("id").Select(x => x.Value).ToArray())
                          + " " + (library.Element("book").FirstAttribute.NextAttribute == null) + " " + library.Descendants("title").Ancestors("book").Count());

        // The conversions: numbers, booleans, null.
        XElement typed = new XElement("t", new XElement("n", 42), new XElement("d", 2.5), new XElement("b", true), new XElement("when", new DateTime(2024, 3, 9, 14, 5, 7)));
        Console.WriteLine("typed " + (Int32)typed.Element("n") + " " + (Double)typed.Element("d") + " " + (Boolean)typed.Element("b") + " " + typed.Element("when").Value + " "
                          + ((Int32?)typed.Element("missing") == null) + " " + ((Int32?)typed.Element("n")).Value + " " + ((String)typed.Element("missing") == null) + " " + (Int64)typed.Element("n"));

        // The changes.
        XElement edit = new XElement("root", new XElement("a", "1"), new XElement("b", "2"), new XElement("c", "3"));
        edit.Add(new XElement("d", "4"));
        edit.AddFirst(new XElement("first"));
        edit.Element("b").Remove();
        edit.Element("c").ReplaceWith(new XElement("c2", "33"), new XElement("c3"));
        edit.Element("a").AddAfterSelf(new XElement("after"));
        edit.Element("d").AddBeforeSelf("text", new XElement("before"));
        edit.SetAttributeValue("k", "v");
        edit.SetAttributeValue("k", "v2");
        edit.SetAttributeValue("n", 5);
        edit.SetAttributeValue("n", null);
        edit.SetElementValue("a", "one");
        edit.SetElementValue("e", "new");
        edit.SetElementValue("first", null);
        Console.WriteLine("edit " + edit.ToString(SaveOptions.DisableFormatting));

        edit.Elements("c3").Remove();
        edit.Attribute("k").Remove();
        Console.WriteLine("removed " + edit.ToString(SaveOptions.DisableFormatting));

        edit.Value = "only text";
        Console.WriteLine("value " + edit.ToString(SaveOptions.DisableFormatting) + " " + edit.IsEmpty);
        edit.RemoveAll();
        Console.WriteLine("empty " + edit.ToString() + " " + edit.IsEmpty);
        edit.ReplaceAll(new XAttribute("x", 1), new XElement("y"), "z");
        Console.WriteLine("replace " + edit.ToString(SaveOptions.DisableFormatting));

        // A text that is added is joined to the text that is before it.
        XElement joined = new XElement("j", "a", "b", 1, true, new XElement("e"), "c");
        Console.WriteLine("joined " + joined.ToString(SaveOptions.DisableFormatting) + " " + joined.Nodes().Count());

        // The nodes that have a parent are copied when they are added.
        XElement shared = new XElement("shared", "s");
        XElement one = new XElement("one", shared);
        XElement two = new XElement("two", shared);
        shared.Value = "changed";
        Console.WriteLine("copy " + one.ToString(SaveOptions.DisableFormatting) + " " + two.ToString(SaveOptions.DisableFormatting) + " " + (one.Element("shared") != two.Element("shared")));

        // The sequences as content.
        XElement list = new XElement("list", Enumerable.Range(1, 3).Select(i => new XElement("n", i)));
        Console.WriteLine("sequence content " + list.ToString(SaveOptions.DisableFormatting) + " " + new XElement("l", new String[] { "a", "b" }).ToString(SaveOptions.DisableFormatting));

        // The namespaces.
        XNamespace atom = "http://www.w3.org/2005/Atom";
        XNamespace dc = "http://purl.org/dc/";
        XElement feed = new XElement(atom + "feed",
            new XAttribute(XNamespace.Xmlns + "dc", dc.NamespaceName),
            new XAttribute(XNamespace.Xml + "lang", "en"),
            new XElement(atom + "title", "News"),
            new XElement(dc + "creator", "Ann", new XAttribute(atom + "kind", "person")),
            new XElement("plain", "no namespace"));
        Console.WriteLine(feed.ToString());
        Console.WriteLine("ns " + feed.Name + " " + feed.Element(atom + "title").Value + " " + (feed.Element("title") == null) + " " + feed.GetPrefixOfNamespace(dc) + " "
                          + feed.GetNamespaceOfPrefix("dc") + " " + feed.GetDefaultNamespace().NamespaceName.Length + " " + feed.Descendants(dc + "creator").Count());

        // Reading.
        XElement parsed = XElement.Parse("<?xml version=\"1.0\"?><a x=\"1\" xmlns:p=\"urn:p\"><b>text</b><!--note--><c><![CDATA[<raw>]]></c><p:d p:y=\"2\"/>  <e>  keep  </e></a>");
        Console.WriteLine("parsed " + parsed.ToString(SaveOptions.DisableFormatting));
        Console.WriteLine("parsed nodes " + parsed.Nodes().Count() + " " + parsed.Element("c").FirstNode.NodeType + " " + parsed.Element("c").Value + " "
                          + parsed.Element(XNamespace.Get("urn:p") + "d").Attribute(XNamespace.Get("urn:p") + "y").Value + " " + parsed.Element("e").Value.Length
                          + " " + parsed.Nodes().OfType<XComment>().First().Value);

        XElement spaced = XElement.Parse("<a>\n  <b/>\n</a>", LoadOptions.PreserveWhitespace);
        Console.WriteLine("whitespace " + XElement.Parse("<a>\n  <b/>\n</a>").Nodes().Count() + " " + spaced.Nodes().Count());

        XDocument document = XDocument.Parse("<?xml version=\"1.0\" encoding=\"utf-8\" standalone=\"yes\"?>\n<!-- top -->\n<!DOCTYPE r [<!ELEMENT r ANY>]>\n<r><s/></r>");
        Console.WriteLine("document " + document.Declaration.Version + " " + document.Declaration.Encoding + " " + document.Declaration.Standalone + " " + document.Root.Name + " " + document.Nodes().Count()
                          + " " + document.DocumentType.Name + " " + (document.Root.Document == document) + " " + (document.Root.Parent == null) + " " + document.FirstNode.NodeType);
        Console.WriteLine("document text " + document.ToString(SaveOptions.DisableFormatting));

        // Writing a document: the declaration is written by Save.
        XDocument made = new XDocument(new XDeclaration("1.0", "utf-8", null), new XComment("made"), new XElement("root", new XAttribute("a", "1"), new XElement("child", "x")));
        StringWriter saved = new StringWriter();
        made.Save(saved);
        Console.WriteLine("saved " + saved.ToString().Replace("\r", "").Replace("\n", "|"));
        Console.WriteLine("made " + made.ToString().Replace("\r", "").Replace("\n", "|"));

        MemoryStream stream = new MemoryStream();
        made.Save(stream, SaveOptions.DisableFormatting);
        stream.Position = 0;
        XDocument loaded = XDocument.Load(stream);
        Console.WriteLine("load " + loaded.Root.Element("child").Value + " " + loaded.Declaration.Encoding + " " + XNode.DeepEquals(made.Root, loaded.Root) + " " + XNode.DeepEquals(made.Root, new XElement("root")));

        // A copy is a deep copy.
        XElement original = new XElement("o", new XAttribute("a", "1"), new XElement("i", "x"));
        XElement copy = new XElement(original);
        copy.Element("i").Value = "y";
        copy.SetAttributeValue("a", "2");
        Console.WriteLine("clone " + original.ToString(SaveOptions.DisableFormatting) + " " + copy.ToString(SaveOptions.DisableFormatting) + " " + XNode.DeepEquals(original, new XElement(original)));

        // The order of a sequence from many places.
        XElement tree = XElement.Parse("<r><a><x/></a><b><x/><y/></b><c/></r>");
        var mixed = new XElement[] { tree.Element("c"), tree.Descendants("y").First(), tree.Element("a") };
        Console.WriteLine("order " + String.Join(",", mixed.InDocumentOrder().Select(e => e.Name.LocalName).ToArray()) + " " + String.Join(",", tree.Descendants().Select(e => e.Name.LocalName).ToArray())
                          + " " + String.Join(",", new XElement[] { tree }.DescendantsAndSelf().Select(e => e.Name.LocalName).ToArray()));

        // The errors.
        String errors = "";
        try { new XElement("a", new XAttribute("x", 1), new XAttribute("x", 2)); } catch (InvalidOperationException e) { errors += "duplicate "; }
        try { XName.Get("a b"); } catch (ArgumentException e) { errors += "name "; }
        try { new XDocument(new XElement("a"), new XElement("b")); } catch (InvalidOperationException e) { errors += "root "; }
        try { XElement.Parse("<a><b></a>"); } catch (XmlException e) { errors += "xml "; }
        try { XDocument.Parse("<a/>").Root.Remove(); new XElement("q").Remove(); } catch (InvalidOperationException e) { errors += "remove "; }
        try { Int32 n = (Int32)new XElement("a", "text"); } catch (FormatException e) { errors += "format "; }
        try { new XDocument(new XText("not space")); } catch (ArgumentException e) { errors += "text "; }
        Console.WriteLine("errors " + errors);
    }
}
