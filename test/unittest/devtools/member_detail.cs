/* EXPECT
doc Doubles a number.|k=The number to double.|Twice k.
items Plain,Twice,Zero
twice int Twice(int k)|Doubles a number.|k|Twice k.|+1
plain int Plain(int a)||0|+0
field Int32 Size|The size.
*/

import System;
import April.DevTools.Languages;
import April.DevTools.Processes;
import April.DevTools.Controls;

using System;
using System.Collections;
using April.DevTools.Languages;
using April.DevTools.Processes;
using April.DevTools.Controls;

// The detail beside the completion list: the first overload tells its prototype and its documents, the others are counted.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        string symbols = "{\"kind\":\"members\",\"file\":\"C:/a.cs\",\"line\":2,\"column\":3,\"type\":\"Box\",\"items\":["
            + "{\"name\":\"Twice\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Twice(int k)\",\"doc\":{\"summary\":\"Doubles a number.\",\"params\":[[\"k\",\"The number to double.\"]],\"returns\":\"Twice k.\"}},"
            + "{\"name\":\"Twice\",\"kind\":\"method\",\"type\":\"Int64\",\"signature\":\"long Twice(long k)\"},"
            + "{\"name\":\"Plain\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Plain(int a)\"},"
            + "{\"name\":\"Zero\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Zero()\"},"
            + "{\"name\":\"Size\",\"kind\":\"field\",\"type\":\"Int32\",\"doc\":{\"summary\":\"The size.\"}}]}";

        MemberList list = SemanticMap.Parse(symbols).MembersAt("C:/a.cs", 2);
        MemberDoc doc = list.Items[0].Doc!;
        Console.WriteLine("doc " + doc.Summary + "|" + doc.Params[0][0] + "=" + doc.Params[0][1] + "|" + doc.Returns);

        List<CompletionItem> items = new List<CompletionItem>();
        MemberDetail.AddItems(list, "", 50, items);
        string names = "";
        for (int i = 0; i < items.Count; i++)
            names += (i > 0 ? "," : "") + items[i].Text;

        Console.WriteLine("items " + names.Replace(",Size", ""));

        MemberDetail twice = (MemberDetail)items[2].Detail!;
        Console.WriteLine("twice " + twice.Prototype + "|" + twice.Summary + "|" + twice.Params[0][0] + "|" + twice.Returns + "|+" + twice.MoreOverloads);

        MemberDetail plain = (MemberDetail)items[0].Detail!;
        Console.WriteLine("plain " + plain.Prototype + "||" + plain.Params.Count + "|+" + plain.MoreOverloads);

        MemberDetail size = (MemberDetail)items[1].Detail!;
        Console.WriteLine("field " + size.Prototype + "|" + size.Summary);
    }
}
