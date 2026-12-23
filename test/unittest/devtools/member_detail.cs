/* EXPECT
doc Doubles a number.|k=The number to double.|Twice k.
items Plain,Twice,Zero
twice int Twice(int k)|Doubles a number.|k|Twice k.|+1
plain int Plain(int a)||0|+0
field int Size|The size.
vb Function Twice(k As Integer) As Integer|Shared Sub Write(value As String)|Size As Integer
cs static void Write(string value)
cs int F(ref int a, out string b) ref int a|6,9
type class System.Console|Class System.Console|class System.Collections.Generic.List<>|Class System.Collections.Generic.List(Of )
keyword keyword while|A keyword of C#.|A keyword of the languages C#, Linq.|Keyword While|A keyword of Visual Basic.
call True 12 17 2 Write
if False
string False
nested True 0 3
vb True 2
vb comment False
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
            + "{\"name\":\"Twice\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Twice(int k)\",\"parameters\":[[\"k\",\"Int32\",\"\"]],\"doc\":{\"summary\":\"Doubles a number.\",\"params\":[[\"k\",\"The number to double.\"]],\"returns\":\"Twice k.\"}},"
            + "{\"name\":\"Twice\",\"kind\":\"method\",\"type\":\"Int64\",\"signature\":\"long Twice(long k)\",\"parameters\":[[\"k\",\"Int64\",\"\"]]},"
            + "{\"name\":\"Plain\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Plain(int a)\",\"parameters\":[[\"a\",\"Int32\",\"\"]]},"
            + "{\"name\":\"Zero\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Zero()\",\"parameters\":[]},"
            + "{\"name\":\"Size\",\"kind\":\"field\",\"type\":\"Int32\",\"doc\":{\"summary\":\"The size.\"}}]}";

        MemberList list = SemanticMap.Parse(symbols).MembersAt("C:/a.cs", 2);
        MemberDoc doc = list.Items[0].Doc!;
        Console.WriteLine("doc " + doc.Summary + "|" + doc.Params[0][0] + "=" + doc.Params[0][1] + "|" + doc.Returns);

        List<CompletionItem> items = new List<CompletionItem>();
        MemberDetail.AddItems(list, "", 50, items, Languages.ForName("csharp")!);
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

        // The same things in Visual Basic, and the prototype with the param that the call is at.
        LanguageSupport cs = Languages.ForName("csharp")!;
        LanguageSupport vb = Languages.ForName("visualbasic")!;
        int hs, hl;
        SymbolInfo write = new SymbolInfo();
        write.Kind = "method";
        write.Name = "Write";
        write.Type = "Void";
        write.IsStatic = true;
        write.Parameters.Add(new string[] { "value", "String", "" });
        Console.WriteLine("vb " + vb.DescribeSymbol(MemberDetail.InfoOf(list.Items[0]), -1, out hs, out hl) + "|" + vb.DescribeSymbol(write, -1, out hs, out hl) + "|"
            + vb.DescribeSymbol(MemberDetail.InfoOf(list.Items[4]), -1, out hs, out hl));
        Console.WriteLine("cs " + cs.DescribeSymbol(write, -1, out hs, out hl));

        SymbolInfo two = new SymbolInfo();
        two.Kind = "method";
        two.Name = "F";
        two.Type = "Int32";
        two.Parameters.Add(new string[] { "a", "Int32", "ref" });
        two.Parameters.Add(new string[] { "b", "String", "out" });
        string text = cs.DescribeSymbol(two, 0, out hs, out hl);
        Console.WriteLine("cs " + text + " " + text.Substring(hs, hl) + "|" + hs + "," + hl);

        TypeEntry console = new TypeEntry();
        console.Name = "Console";
        console.Namespace = "System";
        TypeEntry generic = new TypeEntry();
        generic.Name = "List";
        generic.Namespace = "System.Collections.Generic";
        generic.Generics = 1;
        Console.WriteLine("type " + MemberDetail.ForType(console, cs).Prototype + "|" + MemberDetail.ForType(console, vb).Prototype + "|" + MemberDetail.ForType(generic, cs).Prototype
            + "|" + MemberDetail.ForType(generic, vb).Prototype);

        MemberDetail one = MemberDetail.ForKeyword("while", new string[] { "cs" }, cs);
        MemberDetail many = MemberDetail.ForKeyword("while", new string[] { "cs", "lq" }, cs);
        MemberDetail basic = MemberDetail.ForKeyword("While", new string[] { "vb" }, vb);
        Console.WriteLine("keyword " + one.Prototype + "|" + one.Summary + "|" + many.Summary + "|" + basic.Prototype + "|" + basic.Summary);

        // Where a call is written: the name and the arg.
        int ns, ne, arg;
        string t1 = "x = Console.Write(a, \"x,)\", b";
        bool f1 = cs.FindCall(t1, t1.Length, out ns, out ne, out arg);
        Console.WriteLine("call " + f1 + " " + ns + " " + ne + " " + arg + " " + t1.Substring(ns, ne - ns));
        string t2 = "if (x";
        Console.WriteLine("if " + cs.FindCall(t2, t2.Length, out ns, out ne, out arg));
        string t3 = "f(\"a";
        Console.WriteLine("string " + cs.FindCall(t3, t3.Length, out ns, out ne, out arg));
        string t4 = "f(a, g(b), (c, d), ";
        Console.WriteLine("nested " + cs.FindCall(t4, t4.Length, out ns, out ne, out arg) + " " + ns + " " + arg);
        string t5 = "Console.WriteLine(1, \"a\"\"b,\", 2";
        Console.WriteLine("vb " + vb.FindCall(t5, t5.Length, out ns, out ne, out arg) + " " + arg);
        string t6 = "Foo(1 ' ,";
        Console.WriteLine("vb comment " + vb.FindCall(t6, t6.Length, out ns, out ne, out arg));
    }
}
