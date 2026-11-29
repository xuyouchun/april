// XmlReader: a text that is not well formed is an XmlException, that has the line and the position.

/* EXPECT

good: ok 3
mismatch: The 'b' start tag on line 1 position 4 does not match the end tag of 'a'. Line 1, position 9. [1:9] after 2
unclosed: Unexpected end of file has occurred. The following elements are not closed: b, a. Line 1, position 7. [1:7] after 2
nothing: Root element is missing. Line 1, position 1. [1:1] after 0
text only: Data at the root level is invalid. Line 1, position 1. [1:1] after 0
two roots: There are multiple root elements. Line 1, position 5. [1:5] after 1
text after: Data at the root level is invalid. Line 1, position 5. [1:5] after 1
end only: Unexpected end tag. Line 1, position 1. [1:1] after 0
dup attribute: 'x' is a duplicate attribute name. Line 1, position 10. [1:10] after 0
dup ns attribute: 'q:x' is a duplicate attribute name. Line 1, position 36. [1:36] after 0
no quote: '1' is an unexpected token. The expected token is '"' or '''. Line 1, position 6. [1:6] after 0
lt in attribute: '<', hexadecimal value 0x3C, is an invalid attribute character. Line 1, position 7. [1:7] after 0
no value: '/' is an unexpected token. The expected token is '='. Line 1, position 5. [1:5] after 0
unknown entity: Reference to undeclared entity 'nope'. Line 1, position 4. [1:4] after 1
bad char ref: Invalid syntax for a decimal numeric entity reference. Line 1, position 4. [1:4] after 1
char ref 0: '0x0' is an invalid character. Line 1, position 4. [1:4] after 1
no semicolon: Unexpected end of file while parsing Name has occurred. Line 1, position 12. [1:12] after 1
cdata end: ']]>' is not allowed in character data. Line 1, position 4. [1:4] after 1
comment dashes: An XML comment cannot contain '--', and '-' cannot be the last character. Line 1, position 11. [1:11] after 1
comment open: Unexpected end of file has occurred. The following elements are not closed: a. Line 1, position 10. [1:10] after 1
prefix: 'p' is an undeclared prefix. Line 1, position 2. [1:2] after 0
attr prefix: 'q' is an undeclared prefix. Line 1, position 4. [1:4] after 0
prefix decl: Invalid namespace declaration: the prefix 'p' cannot be undeclared. Line 1, position 4. [1:4] after 0
xmlns decl: Prefix "xmlns" is reserved for use by XML. Line 1, position 4. [1:4] after 0
declaration late: Unexpected XML declaration. The XML declaration must be the first node in the document, and no white space characters are allowed to appear before it. Line 1, position 4. [1:4] after 0
declaration twice: Unexpected XML declaration. The XML declaration must be the first node in the document, and no white space characters are allowed to appear before it. Line 1, position 24. [1:24] after 1
declaration version: Version number '2.0' is invalid. Line 1, position 7. [1:7] after 0
declaration order: Syntax for XML declaration is invalid. Line 1, position 7. [1:7] after 0
bad name: Name cannot begin with the '1' character, hexadecimal value 0x31. Line 1, position 2. [1:2] after 0
bad end: 'b' is an unexpected token. The expected token is '>'. Line 1, position 8. [1:8] after 1
control char: '', hexadecimal value 0x01, is an invalid character. Line 1, position 4. [1:4] after 1
line two: The 'b' start tag on line 2 position 3 does not match the end tag of 'c'. Line 3, position 5. [3:5] after 4
dtd: For security reasons DTD is prohibited in this XML document. To enable DTD processing set the DtdProcessing property on XmlReaderSettings to Parse and pass the settings into XmlReader.Create method. Line 1, position 1. [1:1] after 0
dtd ignored: ok 2
entity not parsed: Reference to undeclared entity 'e'. Line 1, position 36. [1:36] after 2
entity parsed: ok 4
dtd twice: Unexpected DTD declaration. Line 1, position 13. [1:13] after 1
dtd late: Unexpected DTD declaration. Line 1, position 5. [1:5] after 1
entity loop: Entity 'e' references itself, directly or indirectly. Line 1, position 38. [1:38] after 2
entity markup: The entity 'e' has markup: it is not supported. Line 1, position 39. [1:39] after 2
bomb: The input document has exceeded a limit set by MaxCharactersFromEntities. Line 1, position 135. [1:135] after 2
Error False
ReadStartElement: 'Text' is an invalid XmlNodeType, 'Element' was expected. Line 1, position 4.
ReadElementContentAsString: ReadElementContentAs() methods cannot be called on an element that has child elements. Line 1, position 5.

*/

import System;

using System;
using System.IO;
using System.Text.Xml;

class Program
{
    static Void Try(String name, String xml)
    {
        Try(name, xml, null);
    }

    static Void Try(String name, String xml, XmlReaderSettings? settings)
    {
        Int32 nodes = 0;

        try
        {
            XmlReader r = XmlReader.Create(new StringReader(xml), settings);

            while (r.Read())
                nodes++;

            Console.WriteLine(name + ": ok " + nodes);
        }
        catch (XmlException e)
        {
            Console.WriteLine(name + ": " + e.Message + " [" + e.LineNumber + ":" + e.LinePosition + "] after " + nodes);
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Try("good", "<a><b/></a>");
        Try("mismatch", "<a><b></a></b>");
        Try("unclosed", "<a><b>");
        Try("nothing", "");
        Try("text only", "hello");
        Try("two roots", "<a/><b/>");
        Try("text after", "<a/>x");
        Try("end only", "</a>");
        Try("dup attribute", "<a x=\"1\" x=\"2\"/>");
        Try("dup ns attribute", "<a xmlns:p=\"u\" xmlns:q=\"u\" p:x=\"1\" q:x=\"2\"/>");
        Try("no quote", "<a x=1/>");
        Try("lt in attribute", "<a x=\"<\"/>");
        Try("no value", "<a x/>");
        Try("unknown entity", "<a>&nope;</a>");
        Try("bad char ref", "<a>&#xZZ;</a>");
        Try("char ref 0", "<a>&#0;</a>");
        Try("no semicolon", "<a>&amp</a>");
        Try("cdata end", "<a>]]></a>");
        Try("comment dashes", "<a><!-- a -- b --></a>");
        Try("comment open", "<a><!-- x");
        Try("prefix", "<p:a/>");
        Try("attr prefix", "<a q:x=\"1\"/>");
        Try("prefix decl", "<a xmlns:p=\"\"/>");
        Try("xmlns decl", "<a xmlns:xmlns=\"u\"/>");
        Try("declaration late", " <?xml version=\"1.0\"?><a/>");
        Try("declaration twice", "<?xml version=\"1.0\"?><?xml version=\"1.0\"?><a/>");
        Try("declaration version", "<?xml version=\"2.0\"?><a/>");
        Try("declaration order", "<?xml encoding=\"utf-8\"?><a/>");
        Try("bad name", "<1a/>");
        Try("bad end", "<a></a b>");
        Try("control char", "<a>\u0001</a>");
        Try("line two", "<a>\n  <b>\n  </c>\n</a>");
        Try("dtd", "<!DOCTYPE a><a/>");

        XmlReaderSettings ignore = new XmlReaderSettings();
        ignore.DtdProcessing = DtdProcessing.Ignore;
        Try("dtd ignored", "<!DOCTYPE a [ <!ENTITY e \"x\"> ]><a/>", ignore);
        Try("entity not parsed", "<!DOCTYPE a [ <!ENTITY e \"x\"> ]><a>&e;</a>", ignore);

        XmlReaderSettings parse = new XmlReaderSettings();
        parse.DtdProcessing = DtdProcessing.Parse;
        Try("entity parsed", "<!DOCTYPE a [ <!ENTITY e \"x\"> ]><a>&e;</a>", parse);
        Try("dtd twice", "<!DOCTYPE a><!DOCTYPE a><a/>", parse);
        Try("dtd late", "<a/><!DOCTYPE a>", parse);
        Try("entity loop", "<!DOCTYPE a [ <!ENTITY e \"&e;\"> ]><a>&e;</a>", parse);
        Try("entity markup", "<!DOCTYPE a [ <!ENTITY e \"<b/>\"> ]><a>&e;</a>", parse);

        // A pile of entities: the limit of the characters stops it.
        XmlReaderSettings limit = new XmlReaderSettings();
        limit.DtdProcessing = DtdProcessing.Parse;
        limit.MaxCharactersFromEntities = 100;
        String bomb = "<!DOCTYPE a [ <!ENTITY a \"0123456789\"> <!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\"> <!ENTITY c \"&b;&b;&b;&b;&b;&b;&b;&b;&b;&b;\"> ]><a>&c;</a>";
        Try("bomb", bomb, limit);

        // The reader is in an error state after the error.
        XmlReader bad = XmlReader.Create(new StringReader("<a><b></a>"));
        try
        {
            while (bad.Read())
            {
            }
        }
        catch (XmlException)
        {
        }

        Console.WriteLine(bad.ReadState + " " + bad.Read());

        // Reading when there is no element.
        XmlReader r2 = XmlReader.Create(new StringReader("<a>t</a>"));
        r2.Read();
        r2.Read();

        try
        {
            r2.ReadStartElement();
        }
        catch (XmlException e)
        {
            Console.WriteLine("ReadStartElement: " + e.Message);
        }

        r2 = XmlReader.Create(new StringReader("<a><b/></a>"));
        r2.Read();

        try
        {
            r2.ReadElementContentAsString();
        }
        catch (XmlException e)
        {
            Console.WriteLine("ReadElementContentAsString: " + e.Message);
        }
    }
}
