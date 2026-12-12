// json and xml literals: the forms of the text (numbers, escapes, nested, comments, CDATA, entities), a literal in a hole of a literal, and in a call.

/* EXPECT

[1,-2.5,1E3,0,"a\nA","/"]
{"o":{"p":[{},[]]}}
{"in":{"x":1}}
<a x="1&amp;2" y="3"><!-- c --><![CDATA[<raw>]]><b />t&lt;u</a>
<a><b>7</b></a>
<l><i>1</i><i>2</i></l>
2
done
*/

import System; using language literals; using language csharp;

using System;
using System.Text.Json.Nodes;
using System.Text.Xml.Linq;

class Program
{
    static Int32 Count(JsonNode? node) => node.AsArray().Count;

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(json"""[1, -2.5, 1E3, 0, "a\nA", "/"]""".ToJsonString());
        Console.WriteLine(json"""
            {
                "o": { "p": [ {}, [] ] }
            }
            """.ToJsonString());

        JsonNode? inner = json"""{ "x": 1 }""";
        Console.WriteLine(json$$"""{ "in": {{inner}} }""".ToJsonString());

        Console.WriteLine(xml"""<a x="1&amp;2" y='3'><!-- c --><![CDATA[<raw>]]><b/>t&lt;u</a>""".ToString(SaveOptions.DisableFormatting));

        XElement b = xml$$"""<b>{{3 + 4}}</b>""";
        Console.WriteLine(xml$$"""<a>{{b}}</a>""".ToString(SaveOptions.DisableFormatting));

        XElement list = xml"""<l/>""";
        for (Int32 i = 1; i <= 2; i++)
            list.Add(xml$"""<i>{i}</i>""");

        Console.WriteLine(list.ToString(SaveOptions.DisableFormatting));
        Console.WriteLine(Count(json"""[1, 2]"""));
        Console.WriteLine("done");
    }
}
