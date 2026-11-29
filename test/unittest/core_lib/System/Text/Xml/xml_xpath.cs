// XPath 1.0: SelectNodes, SelectSingleNode, Evaluate: the axes, the tests, the predicates, the operators and the functions.

/* EXPECT

-- paths
/d:lib/d:book -> [book,book,book]
//d:title -> [title,title,title]
//title -> []
/d:lib/d:book[2]/d:title -> [title]
//d:book[@lang] -> [book,book]
//d:book[@lang='fr']/d:title -> [title]
//d:book[d:price>9]/@id -> [id=1,id=2]
//d:book[last()]/d:title -> [title]
//d:book[position()<3]/d:title -> [title,title]
//x:note -> [b:note]
//b:note !! Namespace Manager or XsltContext needed. This query has a prefix, variable, or user-defined function.
//b:note !! Namespace prefix 'b' is not defined.
//zz:note !! Namespace prefix 'zz' is not defined.
//d:title/text() -> [#text(A),#text(B),#text(C)]
//d:book/@* -> [id=1,lang=en,id=2,id=3,lang=fr]
//*[local-name()='price'] -> [price,price,price]
//d:*[1] -> [lib,book,title,title,title]
//x:* -> [b:note]
//comment() -> [#comment(last)]
//node()[self::comment()] -> [#comment(last)]
/ -> [#document]
/* -> [lib]
-- axes
.. -> [lib]
. -> [book]
d:price/.. -> [book]
following-sibling::* -> [book]
preceding-sibling::* -> [book]
preceding-sibling::*[1]/@id -> [id=1]
following::* -> [book,title,price]
preceding::* -> [book,title,price]
ancestor::* -> [lib]
ancestor-or-self::* -> [lib,book]
descendant::* -> [title,price,b:note]
descendant-or-self::* -> [book,title,price,b:note]
d:title/following-sibling::*[1] -> [price]
d:price/preceding-sibling::*[1] -> [title]
@id/.. -> [book]
@id/following::*[1] -> [title]
//d:book[3]//comment()/ancestor::*[1]/@id -> [id=3]
child::d:title/self::* -> [title]
namespace::* -> []
d:price/ancestor::d:lib/@* -> []
-- expressions
count(//d:book) -> 3
sum(//d:price) -> 42.5
//d:title | //d:price -> [title,price,title,price,title,price]
(//d:book)[2]/@id -> [id=2]
(//d:book)[last()]/@id -> [id=3]
//d:book[d:price > 8 and @lang]/@id -> [id=1]
//d:book[d:price < 8 or @id = 2]/@id -> [id=2,id=3]
//d:book[not(@lang)]/@id -> [id=2]
//d:book[d:title = 'B']/@id -> [id=2]
//d:book[d:title != 'B']/@id -> [id=1,id=3]
//d:book[@id > 1][@id < 3]/@id -> [id=2]
//d:book[contains(d:title, 'B')]/@id -> [id=2]
//d:book[starts-with(@lang, 'f')]/@id -> [id=3]
//d:book[d:price = //d:book[@id=3]/d:price]/@id -> [id=3]
//d:book[@id=//d:book[@lang]/@id]/d:title -> [title,title]
//d:book[(@lang)]/@id -> [id=1,id=3]
//d:book[1 + 1]/@id -> [id=2]
//d:book[@id = '3' or false()]/@id -> [id=3]
-- numbers and strings
1 + 2 * 3 - 4 -> 3
10 div 4 -> 2.5
10 div 0 -> Infinity
-10 div 0 -> -Infinity
0 div 0 -> NaN
7 mod 3 -> 1
-7 mod 3 -> -1
5 mod 0 -> NaN
2 * 3 * 4 -> 24
1 - -1 -> 2
3 > 2 -> True
'a' = 'a' -> True
'1' = 1 -> True
true() = 'x' -> True
1 = 1.0 -> True
number('12') -> 12
number('x') -> NaN
number(' 5 ') -> 5
number(true()) -> 1
string(1.50) -> 1.5
string(0.1 + 0.2) -> 0.30000000000000004
string(10 div 4) -> 2.5
string(//d:book[2]/d:title) -> B
string(//nothing) -> 
string(true()) -> true
concat('a', 'b', 1 + 2) -> ab3
substring('12345', 2, 3) -> 234
substring('12345', 2) -> 2345
substring('12345', 0, 3) -> 12
substring('12345', -1) -> 12345
substring('12345', 1.5, 2.6) -> 234
substring-before('a=b', '=') -> a
substring-after('a=b', '=') -> b
substring-after('ab', 'x') -> 
string-length('héllo') -> 5
normalize-space('  a   b ') -> a b
translate('abcabc', 'ab', 'xy') -> xycxyc
translate('abc', 'abc', 'x') -> x
floor(2.7) -> 2
ceiling(2.1) -> 3
round(2.5) -> 3
round(-2.5) -> -2
boolean('') -> False
boolean(0) -> False
boolean(//d:book) -> True
not(1) -> False
name(/*) -> lib
local-name(//x:note) -> note
namespace-uri(//x:note) -> urn:b
name(//d:book[1]/@id) -> id
count(//d:book[2]/@*) -> 1
string-length(//d:book[2]/d:title) -> 1
//d:book[string-length(d:title) = 1][last()]/@id -> [id=3]
-- errors
bad[ !! 'bad[' has an invalid token: the expression is not complete.
//d:book[ !! '//d:book[' has an invalid token: the expression is not complete.
1 + !! '1 +' has an invalid token: the expression is not complete.
// !! '//' has an invalid token: a step is expected.
foo() !! XPath function 'foo' is not supported.
count(1) !! Function 'count' needs a node set.
count() !! Function 'count' has a wrong number of arguments.
sideways::* !! 'sideways::*' has an invalid token: 'sideways' is not an axis.
'unclosed !! ''unclosed' has an invalid token: a string is not closed.
$var !! '$var' has an invalid token: '$' is not a valid character.
//d:book/1 !! '//d:book/1' has an invalid token: a name is expected.
1 | 2 !! The operands of '|' are not node sets.
-- select
3 2
C True
3 3 3
The expression 'count(//d:book)' does not select nodes.
3 2 1 2 2
1 4 5
//b | //a | /r -> [r,a,b,a,a]
//a[1]/following::a/@x | //a[1]/@x -> [x=1,x=2]
//a[3]/preceding::* -> [a,b,a]

*/

import System;

using System;
using System.Text.Xml;

class Program
{
    static String Names(XmlNodeList list)
    {
        String s = "";

        for (Int32 k = 0; k < list.Count; k++)
        {
            XmlNode n = list[k];
            String part = n.Name;

            if (n.NodeType == XmlNodeType.Attribute)
                part += "=" + n.Value;
            else if (n.NodeType == XmlNodeType.Text || n.NodeType == XmlNodeType.Comment)
                part += "(" + n.Value + ")";

            s += (k > 0 ? "," : "") + part;
        }

        return s;
    }

    static Void Show(XmlNode context, String path, XmlNamespaceManager? m)
    {
        try
        {
            Object v = context.Evaluate(path, m);

            if (v is XmlNodeList)
                Console.WriteLine(path + " -> [" + Names((XmlNodeList)v) + "]");
            else
                Console.WriteLine(path + " -> " + v);
        }
        catch (XmlException e)
        {
            Console.WriteLine(path + " !! " + e.Message);
        }
    }

    [EntryPoint]
    public static void Main()
    {
        XmlDocument doc = new XmlDocument();
        doc.LoadXml("<lib xmlns:b=\"urn:b\" xmlns=\"urn:default\"><book id=\"1\" lang=\"en\"><title>A</title><price>10</price></book><book id=\"2\"><title>B</title><price>25.5</price><b:note>x</b:note></book><book id=\"3\" lang=\"fr\"><title>C</title><price>7</price><!--last--></book></lib>");
        XmlNamespaceManager m = new XmlNamespaceManager(doc.NameTable);
        m.AddNamespace("d", "urn:default");
        m.AddNamespace("x", "urn:b");

        Console.WriteLine("-- paths");
        Show(doc, "/d:lib/d:book", m);
        Show(doc, "//d:title", m);
        Show(doc, "//title", m);
        Show(doc, "/d:lib/d:book[2]/d:title", m);
        Show(doc, "//d:book[@lang]", m);
        Show(doc, "//d:book[@lang='fr']/d:title", m);
        Show(doc, "//d:book[d:price>9]/@id", m);
        Show(doc, "//d:book[last()]/d:title", m);
        Show(doc, "//d:book[position()<3]/d:title", m);
        Show(doc, "//x:note", m);
        Show(doc, "//b:note", null);
        Show(doc, "//b:note", m);
        Show(doc, "//zz:note", m);
        Show(doc, "//d:title/text()", m);
        Show(doc, "//d:book/@*", m);
        Show(doc, "//*[local-name()='price']", m);
        Show(doc, "//d:*[1]", m);
        Show(doc, "//x:*", m);
        Show(doc, "//comment()", m);
        Show(doc, "//node()[self::comment()]", m);
        Show(doc, "/", m);
        Show(doc, "/*", m);

        Console.WriteLine("-- axes");
        XmlNode second = doc.SelectSingleNode("//d:book[2]", m);
        Show(second, "..", m);
        Show(second, ".", m);
        Show(second, "d:price/..", m);
        Show(second, "following-sibling::*", m);
        Show(second, "preceding-sibling::*", m);
        Show(second, "preceding-sibling::*[1]/@id", m);
        Show(second, "following::*", m);
        Show(second, "preceding::*", m);
        Show(second, "ancestor::*", m);
        Show(second, "ancestor-or-self::*", m);
        Show(second, "descendant::*", m);
        Show(second, "descendant-or-self::*", m);
        Show(second, "d:title/following-sibling::*[1]", m);
        Show(second, "d:price/preceding-sibling::*[1]", m);
        Show(second, "@id/..", m);
        Show(second, "@id/following::*[1]", m);
        Show(second, "//d:book[3]//comment()/ancestor::*[1]/@id", m);
        Show(second, "child::d:title/self::*", m);
        Show(second, "namespace::*", m);
        Show(second, "d:price/ancestor::d:lib/@*", m);

        Console.WriteLine("-- expressions");
        Show(doc, "count(//d:book)", m);
        Show(doc, "sum(//d:price)", m);
        Show(doc, "//d:title | //d:price", m);
        Show(doc, "(//d:book)[2]/@id", m);
        Show(doc, "(//d:book)[last()]/@id", m);
        Show(doc, "//d:book[d:price > 8 and @lang]/@id", m);
        Show(doc, "//d:book[d:price < 8 or @id = 2]/@id", m);
        Show(doc, "//d:book[not(@lang)]/@id", m);
        Show(doc, "//d:book[d:title = 'B']/@id", m);
        Show(doc, "//d:book[d:title != 'B']/@id", m);
        Show(doc, "//d:book[@id > 1][@id < 3]/@id", m);
        Show(doc, "//d:book[contains(d:title, 'B')]/@id", m);
        Show(doc, "//d:book[starts-with(@lang, 'f')]/@id", m);
        Show(doc, "//d:book[d:price = //d:book[@id=3]/d:price]/@id", m);
        Show(doc, "//d:book[@id=//d:book[@lang]/@id]/d:title", m);
        Show(doc, "//d:book[(@lang)]/@id", m);
        Show(doc, "//d:book[1 + 1]/@id", m);
        Show(doc, "//d:book[@id = '3' or false()]/@id", m);

        Console.WriteLine("-- numbers and strings");
        Show(doc, "1 + 2 * 3 - 4", m);
        Show(doc, "10 div 4", m);
        Show(doc, "10 div 0", m);
        Show(doc, "-10 div 0", m);
        Show(doc, "0 div 0", m);
        Show(doc, "7 mod 3", m);
        Show(doc, "-7 mod 3", m);
        Show(doc, "5 mod 0", m);
        Show(doc, "2 * 3 * 4", m);
        Show(doc, "1 - -1", m);
        Show(doc, "3 > 2", m);
        Show(doc, "'a' = 'a'", m);
        Show(doc, "'1' = 1", m);
        Show(doc, "true() = 'x'", m);
        Show(doc, "1 = 1.0", m);
        Show(doc, "number('12')", m);
        Show(doc, "number('x')", m);
        Show(doc, "number(' 5 ')", m);
        Show(doc, "number(true())", m);
        Show(doc, "string(1.50)", m);
        Show(doc, "string(0.1 + 0.2)", m);
        Show(doc, "string(10 div 4)", m);
        Show(doc, "string(//d:book[2]/d:title)", m);
        Show(doc, "string(//nothing)", m);
        Show(doc, "string(true())", m);
        Show(doc, "concat('a', 'b', 1 + 2)", m);
        Show(doc, "substring('12345', 2, 3)", m);
        Show(doc, "substring('12345', 2)", m);
        Show(doc, "substring('12345', 0, 3)", m);
        Show(doc, "substring('12345', -1)", m);
        Show(doc, "substring('12345', 1.5, 2.6)", m);
        Show(doc, "substring-before('a=b', '=')", m);
        Show(doc, "substring-after('a=b', '=')", m);
        Show(doc, "substring-after('ab', 'x')", m);
        Show(doc, "string-length('héllo')", m);
        Show(doc, "normalize-space('  a   b ')", m);
        Show(doc, "translate('abcabc', 'ab', 'xy')", m);
        Show(doc, "translate('abc', 'abc', 'x')", m);
        Show(doc, "floor(2.7)", m);
        Show(doc, "ceiling(2.1)", m);
        Show(doc, "round(2.5)", m);
        Show(doc, "round(-2.5)", m);
        Show(doc, "boolean('')", m);
        Show(doc, "boolean(0)", m);
        Show(doc, "boolean(//d:book)", m);
        Show(doc, "not(1)", m);
        Show(doc, "name(/*)", m);
        Show(doc, "local-name(//x:note)", m);
        Show(doc, "namespace-uri(//x:note)", m);
        Show(doc, "name(//d:book[1]/@id)", m);
        Show(doc, "count(//d:book[2]/@*)", m);
        Show(doc, "string-length(//d:book[2]/d:title)", m);
        Show(doc, "//d:book[string-length(d:title) = 1][last()]/@id", m);

        Console.WriteLine("-- errors");
        Show(doc, "bad[", m);
        Show(doc, "//d:book[", m);
        Show(doc, "1 +", m);
        Show(doc, "//", m);
        Show(doc, "foo()", m);
        Show(doc, "count(1)", m);
        Show(doc, "count()", m);
        Show(doc, "sideways::*", m);
        Show(doc, "'unclosed", m);
        Show(doc, "$var", m);
        Show(doc, "//d:book/1", m);
        Show(doc, "1 | 2", m);

        Console.WriteLine("-- select");
        XmlNodeList books = doc.SelectNodes("//d:book", m);
        Console.WriteLine(books.Count + " " + books[1].Attributes["id"].Value);
        Console.WriteLine(doc.SelectSingleNode("//d:book[@id=3]/d:title", m).InnerText + " " + (doc.SelectSingleNode("//d:nothing", m) == null));
        Console.WriteLine(doc.DocumentElement.SelectNodes("d:book/d:title", m).Count + " " + doc.DocumentElement.SelectNodes("//d:title", m).Count + " " + doc.DocumentElement.SelectNodes(".//d:title", m).Count);

        try
        {
            doc.SelectNodes("count(//d:book)", m);
        }
        catch (XmlException e)
        {
            Console.WriteLine(e.Message);
        }

        // The nodes that are in no namespace, the default namespace of a document is not theirs.
        XmlDocument plain = new XmlDocument();
        plain.LoadXml("<r><a x=\"1\"><b/></a><a x=\"2\"/><a/></r>");
        Console.WriteLine(plain.SelectNodes("//a").Count + " " + plain.SelectNodes("//a[@x]").Count + " " + plain.SelectNodes("//a[b]").Count + " " + plain.SelectNodes("//a[not(b)]").Count + " " + plain.SelectNodes("/r/a[2]/@x")[0].Value);
        Console.WriteLine(plain.SelectNodes("//a[@x > 1]").Count + " " + plain.SelectNodes("//a/descendant-or-self::*").Count + " " + plain.SelectNodes("//*").Count);

        // Order of the document for the results of a union and of the reverse axes.
        Show(plain, "//b | //a | /r", null);
        Show(plain, "//a[1]/following::a/@x | //a[1]/@x", null);
        Show(plain, "//a[3]/preceding::*", null);
    }
}
