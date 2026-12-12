// The tagged raw strings json"""...""" and xml"""...""" of the language literals: the compiler checks the text, the holes ($ and braces as in a raw string) are the
// values of expressions: in a JSON value or in a string, in an element or in the value of an attribute.

/* EXPECT

{"a":1,"b":[true,null,"x"]}
{"name":"Ann","id":7,"tags":["a","b"],"none":null}
say "hi" \ ok
<item id="5"><name>A &amp; B</name></item>
<r><x>1</x><y /></r>
<p>3 apples</p>
done
*/

import System; using language literals; using language csharp;

using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Xml.Linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        JsonNode? a = json"""{ "a": 1, "b": [true, null, "x"] }""";
        Console.WriteLine(a.ToJsonString());

        String name = "Ann";
        Int32 id = 7;
        String[] tags = new String[] { "a", "b" };
        Object? none = null;
        JsonNode? b = json$$"""{ "name": "{{name}}", "id": {{id}}, "tags": {{tags}}, "none": {{none}} }""";
        Console.WriteLine(b.ToJsonString());

        String quote = "say \"hi\" \\ ok";
        JsonNode? c = json$$"""{ "text": "{{quote}}" }""";
        Console.WriteLine(c["text"].ToString());

        Int32 n = 5;
        String t = "A & B";
        XElement e = xml$"""<item id="{n}"><name>{t}</name></item>""";
        Console.WriteLine(e.ToString(SaveOptions.DisableFormatting));

        XElement child = xml"""<x>1</x>""";
        XElement f = xml$"""<r>{child}<y/></r>""";
        Console.WriteLine(f.ToString(SaveOptions.DisableFormatting));

        XElement g = xml$"""
            <p>{3} apples</p>
            """;
        Console.WriteLine(g.ToString(SaveOptions.DisableFormatting));

        Console.WriteLine("done");
    }
}
