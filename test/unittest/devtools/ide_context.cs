/* EXPECT
parsed 2 sets cs 4 calcx 3 members 2
keywords where, rule type: no
restricted True int False
april sqrt True
kw keyword where|A keyword of C#. / keyword sqrt|A keyword of calcx.
types True
compiler types Console,ConsoleKey,Container Container->App.Ui
type detail class System.Console|The console.
generic List<> List
vb (Of ) Dictionary(Of ,)
members Size Twice
no grammar: Keyword True
body if,int | member abstract,if,int
*/

import System;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Processes;
import April.DevTools.Controls;

using System;
using System.Collections;
using April.DevTools.Languages;
using April.DevTools.Processes;
using April.DevTools.Controls;

// The completion of a place: what the compiler says (the expected sets of the languages that have it, the members) is put together with the lexical lists.
class Program
{
    static string Words(CompletionResult r)
    {
        string text = "";
        for (int i = 0; i < r.Items.Count; i++)
            text += (i > 0 ? "," : "") + r.Items[i].Text;

        return text;
    }

    [EntryPoint]
    public static void Main()
    {
        string symbols =
            "{\"kind\":\"expected\",\"lang\":\"cs\",\"file\":\"C:/a.cs\",\"line\":1,\"column\":9,\"items\":[{\"text\":\"where\",\"kind\":\"token\"},{\"text\":\"{\",\"kind\":\"token\"},{\"text\":\":\",\"kind\":\"token\"},{\"text\":\"generic_params\",\"kind\":\"rule\"}]}\n"
            + "{\"kind\":\"expected\",\"lang\":\"calcx\",\"file\":\"C:/a.cs\",\"line\":1,\"column\":9,\"items\":[{\"text\":\"number\",\"kind\":\"token\"},{\"text\":\"sqrt\",\"kind\":\"token\"},{\"text\":\"function\",\"kind\":\"rule\"}]}\n"
            + "{\"kind\":\"members\",\"file\":\"C:/a.cs\",\"line\":2,\"column\":3,\"type\":\"Box\",\"items\":[{\"name\":\"Size\",\"kind\":\"field\"},{\"name\":\"Twice\",\"kind\":\"method\"}]}\n";

        SemanticMap map = SemanticMap.Parse(symbols);
        List<ExpectedSet> sets = map.ExpectedAt("c:\\a.cs", 1);
        Console.WriteLine("parsed " + map.Expected.Count + " sets " + sets[0].Lang + " " + sets[0].Items.Count + " " + sets[1].Lang + " " + sets[1].Items.Count + " members " + map.MembersAt("C:/a.cs", 2).Items.Count);

        LanguageSupport cs = Languages.ForName("csharp");
        string text = "class A w";
        CompletionContext context = new CompletionContext();
        context.Start = 8;
        context.Expected.Add(sets[0]);
        CompletionResult r = ContextCompletion.Build(cs, text, text.Length, context);
        Console.WriteLine("keywords " + Words(r) + ", rule type: " + (Words(r).IndexOf("int") >= 0 ? "yes" : "no"));

        // The keywords are the ones that the grammar takes (where, not while or with).
        Console.WriteLine("restricted " + (Words(r) == "where") + " int " + (Words(r).IndexOf("while") >= 0));

        context.Expected.Add(sets[1]);
        CompletionResult all = ContextCompletion.Build(cs, "class A s", 9, context);
        Console.WriteLine("april " + Words(all) + " " + (Words(all).IndexOf("sqrt") >= 0));
        MemberDetail whereDetail = (MemberDetail)r.Items[0].Detail!;
        MemberDetail sqrtDetail = null!;
        for (int i = 0; i < all.Items.Count; i++)
            if (all.Items[i].Text == "sqrt")
                sqrtDetail = (MemberDetail)all.Items[i].Detail!;

        Console.WriteLine("kw " + whereDetail.Prototype + "|" + whereDetail.Summary + " / " + sqrtDetail.Prototype + "|" + sqrtDetail.Summary);

        CompletionContext typeContext = new CompletionContext();
        ExpectedSet typeSet = new ExpectedSet();
        ExpectedItem rule = new ExpectedItem();
        rule.Text = "type";
        rule.IsRule = true;
        typeSet.Items.Add(rule);
        typeContext.Expected.Add(typeSet);
        CompletionResult types = ContextCompletion.Build(cs, "x i", 3, typeContext);
        Console.WriteLine("types " + (Words(types).IndexOf("int") >= 0));

        // The types that the compiler says the code can name: the ones of the namespaces that the file uses first, the others carry their using
        SemanticMap typeMap = SemanticMap.Parse("{\"kind\":\"types\",\"file\":\"C:/a.cs\",\"items\":[[\"Console\",\"System\",\"c\",0,{\"summary\":\"The console.\"}],[\"ConsoleKey\",\"System\",\"e\",0],[\"Container\",\"App.Ui\",\"c\",0],[\"List\",\"System.Collections.Generic\",\"c\",1]],\"used\":[\"System\"]}");
        typeContext.Types = typeMap.TypesOf("C:/a.cs");
        CompletionResult withTypes = ContextCompletion.Build(cs, "x Con", 5, typeContext);
        string usings = "";
        for (int i = 0; i < withTypes.Items.Count; i++)
            usings += (withTypes.Items[i].UsingNamespace == null ? "" : " " + withTypes.Items[i].Text + "->" + withTypes.Items[i].UsingNamespace);
        Console.WriteLine("compiler types " + Words(withTypes) + usings);
        MemberDetail typeDetail = (MemberDetail)withTypes.Items[0].Detail!;
        Console.WriteLine("type detail " + typeDetail.Prototype + "|" + typeDetail.Summary);
        CompletionResult generic = ContextCompletion.Build(cs, "x Li", 4, typeContext);
        Console.WriteLine("generic " + Words(generic) + " " + generic.Items[0].Insert);
        LanguageSupport vb = Languages.ForName("visualbasic");
        Console.WriteLine("vb " + ContextCompletion.GenericMark(vb, 1) + " Dictionary" + ContextCompletion.GenericMark(vb, 2));

        CompletionContext point = new CompletionContext();
        point.Members = map.MembersAt("C:/a.cs", 2);
        CompletionResult members = ContextCompletion.Build(cs, "b.", 2, point);
        Console.WriteLine("members " + Words(members).Replace(",", " "));

        CompletionResult none = ContextCompletion.Build(cs, "i", 1, new CompletionContext());
        Console.WriteLine("no grammar: " + (none.Items.Count > 0 ? none.Items[0].Kind.ToString() : "empty") + " " + (none.Items.Count > 3));

        // In a body the modifiers of a member are not offered (the grammar of a local declaration shares them).
        CompletionContext body = new CompletionContext();
        ExpectedSet bodySet = new ExpectedSet();
        string[] bodyWords = new string[] { "abstract", "if", "int" };
        for (int i = 0; i < bodyWords.Length; i++)
        {
            ExpectedItem w = new ExpectedItem();
            w.Text = bodyWords[i];
            bodySet.Items.Add(w);
        }

        body.Expected.Add(bodySet);
        string inMethod = "class A { void F() { ";
        Console.WriteLine("body " + Words(ContextCompletion.Build(cs, inMethod, inMethod.Length, body)) + " | member " + Words(ContextCompletion.Build(cs, "class A { ", 10, body)));
    }
}
