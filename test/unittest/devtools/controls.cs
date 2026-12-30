/* EXPECT
find 0 4 4 -1 -1
last 20 0 -1 4
count 6 4 3 2
replace X X X food foofoo 3 bb 2
lines 4 tokens0 2 3 7 4 8 6 | 1 6 | 2 6 2 3 8
edited 1 6 | 2 6 3 7 7 2 3 8
undone 2 6 2 3 8
plain 3 3 4 3
goto 3:3 23
goto end 4:11
dark #1E1E1E gutter #252526
light #FFFFFF
no numbers #FFFFFF
indent [void F() {|    x;]
braces [{|    |}] 6
tab [    a   ]
tab char 9
completion True const,continue,count2,counter
down 1
typed u True count2,counter
back True const,continue,count2,counter
escape False
accepted False [count2] 31/31
undo co
empty prefix open
alt+right True const,continue,counter
auto True const,continue,counter
place 0 False True
place 1 True False
place 2 False True
place 3 False True
place 4 True False
place 5 True False
place 6 False True
typed in a string False
block True linq,lm,loom,lq,rec,records,System.Compiler.Languages.Linq,System.Compiler.Languages.Loom,System.Compiler.Languages.Records
block l True linq,lm,loom,lq
block lm True lm
block text [x = f(<%lm  %>] caret 11
block given True lm,loom,qq,rec,records,System.Compiler.Languages.Linq,System.Compiler.Languages.Loom,System.Compiler.Languages.Records
block closed [x = <%linq  %>] 11
flag True linq,lm,loom,lq,rec,records,System.Compiler.Languages.Linq,System.Compiler.Languages.Loom,System.Compiler.Languages.Records
flag text [x = ``lm ]
using True linq,lm,loom,lq,modern,rec,records,System.Compiler.Languages.Linq,System.Compiler.Languages.Loom,System.Compiler.Languages.Records
using given True
using dot True Compiler
using dot text [using language System.Compiler.] True Languages
using dot text [using language System.Compiler.Languages.] True Linq,Loom,Records
detail True int Twice(int k)|Doubles a number.|+1
detail down True int Zero()||+0
detail closed False False
sig asked 3
sig int Twice(int k)|10,5|0/2
sig down long Twice(long k)|1/2
sig closed False
using words True language,static,System,Zed
using S True static,System
using System. True Collections,Linq,Text
using System.T True Text
using text [import System;
using System.Text]
using language word [using language ] True linq,lm,loom,lq,modern,rec,records,System.Compiler.Languages.Linq,System.Compiler.Languages.Loom,System.Compiler.Languages.Records
using static True System,Zed
language word Keyword Identifier
type uses 1 True
keywords told TrueFalseTrueTrueTrue TrueFalse
typed TrueFalse
pending painted True False
quick fix True open True [Add using language lq;] 1
quick fix text [using System;\nusing language lq;\nvar x = from a in b select a;] pending moved True
block in a string False
bar True height True
incremental 0+3 1 of 3
next True 8 2 of 3
next True 18 3 of 3
wrap True 0 1 of 3
previous True 18
case 1 of 2 0
whole No results
none False No results
replace row True
replace one True [1 two one|three One] 6
replace all 2 [1 two 1|three 1] 2 replaced
undo all [1 two one|three One]
closed False True
tree 2 C:/proj C:/proj -
select True C:/proj/src/a.cs dir C:/proj/src open True
activated [C:/proj/src/a.cs]
folder [-] dir C:/proj/src
select none False
reload True C:/proj/src
kept C:/proj/src
restored True
double click open closed open - - True
double click current True f.form
double click folder True -
double click file -
double click file current -
output 6 1002 8 C:/p/b.cs True
line activated True 11
down 2
text lines 7
colored 1 * error AP9: colored
output multi 3 3 3 1
cleared 0 -1
add using [// head\nusing System;\nusing System.IO;\nusing static X.Y;\n\nclass A {}] caret True
add imports [' head\nImports System\nImports System.IO\n\nClass A\nEnd Class]
add imports first [Imports System.IO\nClass A\nEnd Class]
enter   if (x) {\n      | |   a {\n      |\n  } | a\n|;
close     if (x) {\n        a;\n    }| | {\n  "}"\n} | a }
vb enter Class A\n    | |     Sub F()\n        | |     If x Then y\n    | |     If x Then\n        | | End Sub\n| | Else\n    | |     MustOverride Sub F()\n    |
vb end Class A\n    Sub F()\n    End Sub\n    | | Class A\n    Sub F()\n        x = 1\n    End Sub\n    | | Class A\n    Sub F()\n        If x Then\n            y\n        End If\n    End Sub\n    |
vb words Public ByRef Interface
site 334150
toolbar Top 3 True 1 preview True 426 True | Bottom True | Left True | Top True
container 1 True preview True True 400 Bottom
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Workspace;
import April.DevTools.Settings;
import April.DevTools.Processes;
import April.DevTools.Controls;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.ToolItems;
using System.Forms.Platform;
using April.DevTools.Languages;
using April.DevTools.Workspace;
using April.DevTools.Settings;
using April.DevTools.Processes;
using April.DevTools.Controls;

// The controls of devtools on the null backend with the built-in font: the search, the code editor (colors, states of the lines, keys, completion), the find bar,
// the file tree and the output view.
class Program
{
    static Window W;

    static void Post(EventKind k, int a, int b, int c, int d, Modifiers m)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = m;
        Host.PostEvent(e);
    }

    static void Key(Key key, Modifiers m)
    {
        Post(EventKind.KeyDown, (int)key, 0, 0, 0, m);
        Post(EventKind.KeyUp, (int)key, 0, 0, 0, m);
        Application.Step(0);
    }

    static void Type(string s)
    {
        for (int i = 0; i < s.Length; i++)
            Post(EventKind.Text, s[i], 0, 0, 0, Modifiers.None);

        Application.Step(0);
    }

    static void Click(Control c, int x, int y, int clicks)
    {
        Rectangle b = c.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + y, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, b.X + x, b.Y + y, 0, clicks, Modifiers.None);
        Post(EventKind.MouseUp, b.X + x, b.Y + y, 0, 1, Modifiers.None);
        Application.Step(0);
    }

    static string Kinds(List<Token> tokens)
    {
        string s = "";
        for (int i = 0; i < tokens.Count; i++)
            if (tokens[i].Kind != TokenKind.Text)
                s += (int)tokens[i].Kind + " ";

        return s.TrimEnd();
    }

    static int Asked;

    static string Words(CodeEditor e)
    {
        return string.Join(",", e.CompletionWords);
    }

    [EntryPoint]
    public static void Main()
    {
        // the search
        string text = "Foo foo FOO food foofoo";
        Console.WriteLine("find " + TextSearch.Find(text, "foo", 0, false, false) + " " + TextSearch.Find(text, "foo", 0, true, false) + " " + TextSearch.Find(text, "foo", 1, false, true) + " " + TextSearch.Find(text, "x", 0, false, false) + " " + TextSearch.Find(text, "", 0, false, false));
        Console.WriteLine("last " + TextSearch.FindLast(text, "foo", 23, false, false) + " " + TextSearch.FindLast(text, "foo", 3, false, false) + " " + TextSearch.FindLast(text, "foo", 0, false, false) + " " + TextSearch.FindLast(text, "foo", 100, true, true));
        Console.WriteLine("count " + TextSearch.Count(text, "foo", false, false) + " " + TextSearch.Count(text, "foo", true, false) + " " + TextSearch.Count(text, "foo", false, true) + " " + TextSearch.CountBefore(text, "foo", 8, false, false));
        int n;
        Console.WriteLine("replace " + TextSearch.ReplaceAll(text, "foo", "X", false, true, out n) + " " + n + " " + TextSearch.ReplaceAll("aaaa", "aa", "b", true, false, out n) + " " + n);

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("devtools", "null");

        W = new Window("Devtools", 700, 460);

        FindBar bar = new FindBar();
        bar.Dock = System.Forms.Dock.Top;
        W.Controls.Add(bar);

        CodeEditor editor = new CodeEditor();
        editor.Dock = System.Forms.Dock.Fill;
        editor.Language = Languages.ForName("csharp")!;
        editor.Text = "int x = 1; // c\n/* a\nb */ string s;\n    foo();";
        W.Controls.Add(editor);
        bar.Editor = editor;
        editor.Focus();
        Application.Step(0);

        Console.WriteLine("lines " + editor.Buffer.LineCount + " tokens0 " + Kinds(editor.TokensOfLine(0)) + " | 1 " + Kinds(editor.TokensOfLine(1)) + " | 2 " + Kinds(editor.TokensOfLine(2)));

        // a comment is closed on line 1: the states of the next lines are made again
        editor.Buffer.Insert(editor.Buffer.LineStart(1) + 5, " */ int");
        Console.WriteLine("edited 1 " + Kinds(editor.TokensOfLine(1)) + " | 2 " + Kinds(editor.TokensOfLine(2)));
        editor.Buffer.Undo();
        Console.WriteLine("undone 2 " + Kinds(editor.TokensOfLine(2)));

        editor.Language = Languages.ForName("text")!;
        Console.WriteLine("plain " + Kinds(editor.TokensOfLine(0)));
        editor.Language = Languages.ForName("csharp")!;

        editor.GoTo(3, 3);
        Console.WriteLine("goto " + editor.CurrentLine + ":" + editor.CurrentColumn + " " + editor.CaretPosition);
        editor.GoTo(99, 99);
        Console.WriteLine("goto end " + editor.CurrentLine + ":" + editor.CurrentColumn);

        // the colors
        editor.Scheme = ColorScheme.Dark();
        editor.ShowLineNumbers = true;
        Application.Step(0);
        Rectangle eb = editor.AbsoluteBounds;
        Color corner = W.BackBuffer.GetPixel(eb.X + eb.Width - 30, eb.Y + eb.Height - 30);
        Color gutter = W.BackBuffer.GetPixel(eb.X + 10, eb.Y + eb.Height - 8);
        Console.WriteLine("dark " + ColorScheme.Format(corner) + " gutter " + ColorScheme.Format(gutter));
        editor.Scheme = ColorScheme.Light();
        Application.Step(0);
        Console.WriteLine("light " + ColorScheme.Format(W.BackBuffer.GetPixel(eb.X + eb.Width - 30, eb.Y + eb.Height - 30)));
        editor.ShowLineNumbers = false;
        Application.Step(0);
        Console.WriteLine("no numbers " + ColorScheme.Format(W.BackBuffer.GetPixel(eb.X + 10, eb.Y + eb.Height - 8)));
        editor.ShowLineNumbers = true;

        // the keys: auto indent and Tab
        editor.Text = "";
        editor.Focus();
        Type("void F() {");
        Key(Control_Enter(), Modifiers.None);
        Type("x;");
        Console.WriteLine("indent [" + editor.Text.Replace("\n", "|") + "]");
        editor.Text = "";
        Type("{}");
        editor.CaretPosition = 1;
        Key(Control_Enter(), Modifiers.None);
        Console.WriteLine("braces [" + editor.Text.Replace("\n", "|") + "] " + editor.CaretPosition);
        editor.Text = "";
        Key(Key.Tab, Modifiers.None);
        Type("a");
        Key(Key.Tab, Modifiers.None);
        Console.WriteLine("tab [" + editor.Text + "]");
        editor.UseSpaces = false;
        Key(Key.Tab, Modifiers.None);
        Console.WriteLine("tab char " + (int)editor.Text[editor.Text.Length - 1]);
        editor.UseSpaces = true;

        // the completion
        editor.Text = "counter = 1;\ncount2 = 2;\nco";
        editor.CaretPosition = editor.Buffer.Length;
        Key(Key.Space, Modifiers.Control);
        Console.WriteLine("completion " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Down, Modifiers.None);
        Console.WriteLine("down " + editor.CompletionIndex);
        Type("u");
        Console.WriteLine("typed u " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Back, Modifiers.None);
        Console.WriteLine("back " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Escape, Modifiers.None);
        Console.WriteLine("escape " + editor.IsCompletionOpen);
        Key(Key.Space, Modifiers.Control);
        Key(Key.Down, Modifiers.None);
        Key(Key.Down, Modifiers.None);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("accepted " + editor.IsCompletionOpen + " [" + editor.Text.Substring(editor.Text.LastIndexOf('\n') + 1) + "] " + editor.CaretPosition + "/" + editor.Buffer.Length);
        editor.Buffer.Undo();
        Console.WriteLine("undo " + editor.Text.Substring(editor.Text.LastIndexOf('\n') + 1));
        Type(" ");
        Key(Key.Space, Modifiers.Control);
        Console.WriteLine("empty prefix " + (editor.IsCompletionOpen ? "open" : "closed"));
        Key(Key.Escape, Modifiers.None);

        // Alt+Right asks the same, for the machines where an input method keeps Ctrl+Space
        editor.Text = "counter = 1;\nco";
        editor.CaretPosition = editor.Buffer.Length;
        Key(Key.Right, Modifiers.Alt);
        Console.WriteLine("alt+right " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Escape, Modifiers.None);

        editor.AutoComplete = true;
        editor.Text = "counter = 1;\nc";
        editor.CaretPosition = editor.Buffer.Length;
        Type("o");
        Console.WriteLine("auto " + editor.IsCompletionOpen + " " + Words(editor));
        editor.CloseCompletion();
        editor.AutoComplete = false;

        // a string or a comment offers nothing, after it the list is back
        editor.AutoComplete = true;
        string[] places = { "x = \"co", "x = \"a\" co", "// co", "/* co", "/* a */ co", "x = 1; // note\nco", "/* a\n b co" };
        for (int i = 0; i < places.Length; i++)
        {
            editor.Text = "counter = 1;\n" + places[i];
            editor.CaretPosition = editor.Buffer.Length;
            editor.CloseCompletion();
            Key(Key.Space, Modifiers.Control);
            Console.WriteLine("place " + i + " " + editor.IsCompletionOpen + " " + editor.IsInStringOrComment(editor.CaretPosition));
            Key(Key.Escape, Modifiers.None);
        }

        editor.Text = "counter = 1;\nx = \"c";
        editor.CaretPosition = editor.Buffer.Length;
        Type("o");
        Console.WriteLine("typed in a string " + editor.IsCompletionOpen);
        editor.AutoComplete = false;

        // the languages that the file can name: after "<%", after two backticks and in `using language` (what the compiler told, and the names that the head gives)
        string languagesLine = "{\"kind\":\"languages\",\"file\":\"C:/t/a.cs\",\"items\":["
            + "{\"name\":\"lq\",\"aliases\":[\"linq\"],\"full\":[\"System.Compiler.Languages.Linq\"]},"
            + "{\"name\":\"lm\",\"aliases\":[\"loom\"],\"full\":[\"System.Compiler.Languages.Loom\"]},"
            + "{\"name\":\"rec\",\"aliases\":[\"records\"],\"full\":[\"System.Compiler.Languages.Records\"]}],"
            + "\"packages\":[\"modern\"],\"given\":[],\"hidden\":[]}";
        editor.Semantic = SemanticMap.Parse(languagesLine);
        editor.SemanticPath = "C:/t/a.cs";
        editor.AutoComplete = true;
        editor.Text = "x = f(";
        editor.CaretPosition = editor.Buffer.Length;
        Type("<");
        Type("%");
        Console.WriteLine("block " + editor.IsCompletionOpen + " " + Words(editor));
        Type("l");
        Console.WriteLine("block l " + editor.IsCompletionOpen + " " + Words(editor));
        Type("m");
        Console.WriteLine("block lm " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("block text [" + editor.Text + "] caret " + editor.CaretPosition);
        editor.Text = "using language qq = System.Compiler.Languages.Linq;\nx = <%";
        editor.CaretPosition = editor.Buffer.Length;
        editor.CloseCompletion();
        Key(Key.Space, Modifiers.Control);
        Console.WriteLine("block given " + editor.IsCompletionOpen + " " + Words(editor));
        editor.CloseCompletion();
        editor.Text = "x = <%l  %>";
        editor.CaretPosition = 7;
        Key(Key.Space, Modifiers.Control);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("block closed [" + editor.Text + "] " + editor.CaretPosition);
        editor.Text = "x = `";
        editor.CaretPosition = editor.Buffer.Length;
        Type("`");
        Console.WriteLine("flag " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Down, Modifiers.None);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("flag text [" + editor.Text + "]");
        editor.Text = "using language";
        editor.CaretPosition = editor.Buffer.Length;
        Type(" ");
        Console.WriteLine("using " + editor.IsCompletionOpen + " " + Words(editor));
        editor.CloseCompletion();
        editor.Text = "using language qq";
        editor.CaretPosition = editor.Buffer.Length;
        Type(" ");
        Type("=");
        Console.WriteLine("using given " + editor.IsCompletionOpen);
        editor.CloseCompletion();
        // a full name is completed one part at a time, after each point
        editor.Text = "using language System";
        editor.CaretPosition = editor.Buffer.Length;
        Type(".");
        Console.WriteLine("using dot " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("using dot text [" + editor.Text + "] " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Down, Modifiers.None);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("using dot text [" + editor.Text + "] " + editor.IsCompletionOpen + " " + Words(editor));
        editor.CloseCompletion();

        // the detail of a member beside the list: the prototype and the documents of the first overload, and how many more there are
        editor.MemberRequest = (CodeEditor e, int s) => { };
        editor.Text = "b.";
        editor.CaretPosition = 2;
        MemberList boxList = SemanticMap.Parse("{\"kind\":\"members\",\"file\":\"C:/a.cs\",\"line\":1,\"column\":1,\"type\":\"Box\",\"items\":["
            + "{\"name\":\"Twice\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Twice(int k)\",\"parameters\":[[\"k\",\"Int32\",\"\"]],\"doc\":{\"summary\":\"Doubles a number.\"}},"
            + "{\"name\":\"Twice\",\"kind\":\"method\",\"type\":\"Int64\",\"signature\":\"long Twice(long k)\",\"parameters\":[[\"k\",\"Int64\",\"\"]]},"
            + "{\"name\":\"Zero\",\"kind\":\"method\",\"type\":\"Int32\",\"signature\":\"int Zero()\",\"parameters\":[]}]}").MembersAt("C:/a.cs", 1);
        editor.ProvideMembers(boxList, 2);
        MemberDetail? first = editor.CurrentDetail;
        Console.WriteLine("detail " + editor.IsCompletionOpen + " " + first!.Prototype + "|" + first.Summary + "|+" + first.MoreOverloads);
        Key(Key.Down, Modifiers.None);
        MemberDetail? second = editor.CurrentDetail;
        Console.WriteLine("detail down " + editor.IsCompletionOpen + " " + second!.Prototype + "|" + second.Summary + "|+" + second.MoreOverloads);
        editor.CloseCompletion();
        Console.WriteLine("detail closed " + editor.IsCompletionOpen + " " + (editor.CurrentDetail != null));

        // the help of a call: `b.Twice(` shows the overloads with the param at the caret (the answer of the compiler comes after it was asked)
        Asked = -1;
        editor.MemberRequest = (CodeEditor e, int s) => { Asked = s; };
        editor.Text = "bb.Twice";
        editor.CaretPosition = editor.Buffer.Length;
        Type("(");
        Console.WriteLine("sig asked " + Asked);
        editor.ProvideMembers(boxList, 3);
        MemberDetail? sig = editor.CurrentSignature;
        Console.WriteLine("sig " + sig!.Prototype + "|" + sig.HighlightStart + "," + sig.HighlightLength + "|" + sig.OverloadIndex + "/" + sig.OverloadCount);
        Key(Key.Down, Modifiers.None);
        sig = editor.CurrentSignature;
        Console.WriteLine("sig down " + sig!.Prototype + "|" + sig.OverloadIndex + "/" + sig.OverloadCount);
        Type(")");
        Console.WriteLine("sig closed " + (editor.CurrentSignature != null));

        // `using x`: the words of the statement and the namespaces that the compiler told; after a point, the parts that follow
        editor.Semantic = SemanticMap.Parse(languagesLine + "\n{\"kind\":\"namespaces\",\"file\":\"C:/t/a.cs\",\"items\":[\"System\",\"System.Collections\",\"System.Linq\",\"System.Text\",\"System.Text.Json\",\"Zed\"]}");
        editor.Text = "import System;\nusing";
        editor.CaretPosition = editor.Buffer.Length;
        Type(" ");
        Console.WriteLine("using words " + editor.IsCompletionOpen + " " + Words(editor));
        Type("S");
        Console.WriteLine("using S " + editor.IsCompletionOpen + " " + Words(editor));
        Type("y"); Type("s"); Type("t"); Type("e"); Type("m"); Type(".");
        Console.WriteLine("using System. " + editor.IsCompletionOpen + " " + Words(editor));
        Type("T");
        Console.WriteLine("using System.T " + editor.IsCompletionOpen + " " + Words(editor));
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("using text [" + editor.Text + "]");
        editor.CloseCompletion();
        editor.Text = "using";
        editor.CaretPosition = editor.Buffer.Length;
        Type(" ");
        Type("l");
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("using language word [" + editor.Text + "] " + editor.IsCompletionOpen + " " + Words(editor));
        editor.CloseCompletion();
        editor.Text = "using static";
        editor.CaretPosition = editor.Buffer.Length;
        Type(" ");
        Console.WriteLine("using static " + editor.IsCompletionOpen + " " + Words(editor));
        editor.CloseCompletion();
        editor.Semantic = SemanticMap.Parse(languagesLine);

        // `language` after `using` is a keyword; the names that the compiler says are types are known by line
        editor.Text = "using language lq;\nList<int> x;\nint language;";
        List<Token> usingTokens = editor.TokensOfLine(0);
        List<Token> plainTokens = editor.TokensOfLine(2);
        Console.WriteLine("language word " + usingTokens[2].Kind + " " + plainTokens[2].Kind);
        editor.Semantic = SemanticMap.Parse("{\"file\":\"C:/t/a.cs\",\"line\":2,\"column\":1,\"length\":4,\"kind\":\"type\",\"name\":\"List\",\"type\":\"List<Int32>\",\"signature\":\"List<Int32>\"}");
        editor.SemanticPath = "C:/t/a.cs";
        List<SemanticUse>? typeUses = editor.Semantic.TypeUsesOfLine("C:/t/a.cs", 2);
        Console.WriteLine("type uses " + (typeUses == null ? -1 : typeUses.Count) + " " + (editor.Semantic.TypeUsesOfLine("C:/t/a.cs", 1) == null));
        // the keywords are the words that the compiler told: where is a name on the first line, a keyword on the second; an edit moves them
        editor.Text = "int where = 1;\nfrom a in b where a > 1 select a;";
        editor.SemanticPath = "C:/t/a.cs";
        editor.Semantic = SemanticMap.Parse("{\"kind\":\"keywords\",\"file\":\"C:/t/a.cs\",\"items\":[[1,1,3],[2,1,4],[2,13,5],[2,25,6]]}");
        int kwLine2 = editor.Buffer.LineStart(1);
        string kwBefore = "" + editor.IsKeywordAt(0) + editor.IsKeywordAt(4) + editor.IsKeywordAt(kwLine2) + editor.IsKeywordAt(kwLine2 + 12) + editor.IsKeywordAt(kwLine2 + 24);
        editor.Buffer.Insert(0, "// x\n");
        int kwShift = editor.Buffer.LineStart(2);
        Console.WriteLine("keywords told " + kwBefore + " " + editor.IsKeywordAt(kwShift + 12) + editor.IsKeywordAt(kwShift + 13));
        // a word that was just typed is painted at once, by what the list of the words says of it
        editor.Text = "";
        editor.CaretPosition = 0;
        Type("while foo ");
        Console.WriteLine("typed " + editor.IsKeywordAt(0) + editor.IsKeywordAt(6));
        editor.Semantic = SemanticMap.Parse(languagesLine);

        // a word that a language that the file does not say reads as a keyword: painted dimmer than a keyword; Ctrl+. offers to say the language
        editor.Text = "using System;\nvar x = from a in b select a;\n";
        editor.SemanticPath = "C:/t/a.cs";
        editor.Semantic = SemanticMap.Parse("{\"kind\":\"keywords\",\"file\":\"C:/t/a.cs\",\"items\":[[1,1,5],[2,1,3]],\"pending\":[[2,9,4],[2,18,2],[2,23,6]]}\n"
            + "{\"kind\":\"fixes\",\"file\":\"C:/t/a.cs\",\"items\":[{\"line\":2,\"column\":9,\"length\":4,\"insertLine\":2,\"options\":[{\"title\":\"using language lq;\",\"text\":\"using language lq;\"}]}]}");
        int pendingOffset = editor.Buffer.LineStart(1) + 8;
        Console.WriteLine("pending painted " + editor.IsPendingAt(pendingOffset) + " " + editor.IsKeywordAt(pendingOffset));
        editor.CaretPosition = pendingOffset + 2;
        Key(Key.Period, Modifiers.Control);
        Console.WriteLine("quick fix " + editor.HasQuickFix + " open " + editor.IsCompletionOpen + " [" + Words(editor) + "] " + editor.CompletionWords.Length);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("quick fix text [" + editor.Text.Substring(0, editor.Text.Length - 1).Replace("\n", "\\n") + "] pending moved " + editor.IsPendingAt(editor.Buffer.LineStart(2) + 8));

        editor.Text = "x = \"<%";
        editor.CaretPosition = editor.Buffer.Length;
        editor.CloseCompletion();
        Key(Key.Space, Modifiers.Control);
        Console.WriteLine("block in a string " + editor.IsCompletionOpen);
        editor.AutoComplete = false;
        editor.Semantic = null;


        // the find bar
        editor.Text = "one two one\nthree One";
        editor.CaretPosition = 0;
        bar.Open(false);
        Application.Step(0);
        Console.WriteLine("bar " + bar.Visible + " height " + (bar.Height == bar.PreferredHeight));
        bar.Query = "one";
        Console.WriteLine("incremental " + editor.SelectionStart + "+" + editor.SelectionLength + " " + bar.Status);
        Console.WriteLine("next " + bar.FindNext() + " " + editor.SelectionStart + " " + bar.Status);
        Console.WriteLine("next " + bar.FindNext() + " " + editor.SelectionStart + " " + bar.Status);
        Console.WriteLine("wrap " + bar.FindNext() + " " + editor.SelectionStart + " " + bar.Status);
        Console.WriteLine("previous " + bar.FindPrevious() + " " + editor.SelectionStart);
        bar.MatchCase = true;
        Console.WriteLine("case " + bar.Status + " " + editor.SelectionStart);
        bar.MatchCase = false;
        bar.WholeWord = true;
        bar.Query = "on";
        Console.WriteLine("whole " + bar.Status);
        bar.WholeWord = false;
        bar.Query = "zzz";
        Console.WriteLine("none " + bar.FindNext() + " " + bar.Status);

        bar.ShowReplace = true;
        Application.Step(0);
        Console.WriteLine("replace row " + (bar.Height == bar.PreferredHeight));
        bar.Query = "one";
        editor.CaretPosition = 0;
        bar.Replacement = "1";
        bar.FindNext();
        Console.WriteLine("replace one " + bar.Replace() + " [" + editor.Text.Replace("\n", "|") + "] " + editor.SelectionStart);
        Console.WriteLine("replace all " + bar.ReplaceAllMatches() + " [" + editor.Text.Replace("\n", "|") + "] " + bar.Status);
        editor.Buffer.Undo();
        Console.WriteLine("undo all [" + editor.Text.Replace("\n", "|") + "]");

        bar.Close();
        Console.WriteLine("closed " + bar.Visible + " " + editor.Focused);

        // the file tree
        FileNode root = new FileNode("proj", "C:/proj", true);
        FileNode src = new FileNode("src", "C:/proj/src", true);
        src.Children.Add(new FileNode("a.cs", "C:/proj/src/a.cs", false));
        root.Children.Add(src);
        root.Children.Add(new FileNode("b.txt", "C:/proj/b.txt", false));

        FileTreeView tree = new FileTreeView();
        tree.Dock = System.Forms.Dock.Left;
        tree.SetSize(150, 100);
        W.Controls.Add(tree);
        tree.Load(root);
        Application.Step(0);
        string activated = "-";
        tree.FileActivated += (string p) => { activated = p; };
        Console.WriteLine("tree " + tree.Nodes.Count + " " + tree.RootPath + " " + tree.SelectedDirectory + " " + (tree.SelectedPath ?? "-"));
        tree.Focus();
        Console.WriteLine("select " + tree.Select("c:/proj/SRC/a.cs") + " " + tree.SelectedPath + " dir " + tree.SelectedDirectory + " open " + tree.Nodes[0].Expanded);
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("activated [" + activated + "]");
        activated = "-";
        tree.Select("C:/proj/src");
        tree.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("folder [" + activated + "] dir " + tree.SelectedDirectory);
        Console.WriteLine("select none " + tree.Select("C:/proj/nope"));

        // loaded again: the open folder stays open and the selection too
        tree.Load(root);
        Console.WriteLine("reload " + tree.Nodes[0].Expanded + " " + tree.SelectedPath);

        // the open nodes are kept and given to another tree of the same root (the next time that the solution is opened)
        string kept = string.Join("|", tree.OpenPaths().ToArray());
        FileTreeView again = new FileTreeView();
        again.InitialOpen = tree.OpenPaths();
        again.Load(root);
        Console.WriteLine("kept " + kept + "\nrestored " + again.Nodes[0].Expanded);

        // the double click: a form that is not shown is opened (its files stay closed); shown, it opens or closes them; a folder opens or closes; a file that is shown is left
        FileNode droot = new FileNode("proj", "C:/dp", true);
        FileNode dfolder = new FileNode("d", "C:/dp/d", true);
        dfolder.Children.Add(new FileNode("x.cs", "C:/dp/d/x.cs", false));
        FileNode dform = new FileNode("f.form", "C:/dp/f.form", false);
        dform.Children.Add(new FileNode("f.form.cs", "C:/dp/f.form.cs", false));
        droot.Children.Add(dfolder);
        droot.Children.Add(dform);
        droot.Children.Add(new FileNode("g.txt", "C:/dp/g.txt", false));
        FileTreeView dt = new FileTreeView();
        dt.Dock = System.Forms.Dock.Right;
        dt.SetSize(150, 100);
        W.Controls.Add(dt);
        dt.Load(droot);
        Application.Step(0);
        string opened = "-";
        string current = "";
        dt.FileActivated += (string p) => { opened = p; };
        dt.IsCurrentEditor = (string p) => p == current;
        int rh = dt.RowHeight;
        Click(dt, 40, rh / 2 + 1 * rh, 2);
        Console.WriteLine("double click open " + (dt.Nodes[1].Expanded ? "open" : "closed") + " " + (opened == "C:/dp/f.form" ? "open" : "-") + " - - " + !dt.Nodes[1].Expanded);
        current = "C:/dp/f.form";
        opened = "-";
        Click(dt, 40, rh / 2 + 1 * rh, 2);
        Console.WriteLine("double click current " + dt.Nodes[1].Expanded + " " + (opened == "-" ? "f.form" : opened));
        Click(dt, 40, rh / 2, 2);
        Console.WriteLine("double click folder " + dt.Nodes[0].Expanded + " " + opened);
        int g = dt.Nodes[0].Expanded ? 4 : 3;
        opened = "-";
        current = "";
        Click(dt, 40, rh / 2 + (dt.Nodes[1].Expanded ? 3 : 2) * rh + (dt.Nodes[0].Expanded ? rh : 0), 2);
        Console.WriteLine("double click file " + (opened == "C:/dp/g.txt" ? "-" : opened));
        current = "C:/dp/g.txt";
        opened = "-";
        Click(dt, 40, rh / 2 + (dt.Nodes[1].Expanded ? 3 : 2) * rh + (dt.Nodes[0].Expanded ? rh : 0), 2);
        Console.WriteLine("double click file current " + opened);

        // the output view
        OutputView output = new OutputView();
        output.Dock = System.Forms.Dock.Bottom;
        output.SetSize(100, 80);
        W.Controls.Add(output);
        output.Add("plain", OutputKind.Normal);
        ToolResult r = new ToolResult();
        r.Lines.Add("* error AP0003: bad");
        r.Lines.Add("C:/p/a.cs:8:11");
        r.Lines.Add("    code");
        r.Lines.Add("* warning AP1: careful");
        r.Lines.Add("C:/p/b.cs:2:1");
        r.Diagnostics = DiagnosticParser.Parse(string.Join("\n", r.Lines.ToArray()));
        output.AddResult(r);
        Application.Step(0);
        Console.WriteLine("output " + output.Count + " " + (int)output[1].Kind + (int)output[2].Kind + (int)output[3].Kind + (int)output[4].Kind + " " + output[1].Diagnostic!.Line + " " + output[4].Diagnostic!.Path + " " + (output[2].Diagnostic == null));

        OutputLine? got = null;
        output.LineActivated += (OutputLine l) => { got = l; };
        output.SelectedIndex = 1;
        output.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("line activated " + (got != null) + " " + got!.Diagnostic!.Column);
        Key(Key.Down, Modifiers.None);
        Console.WriteLine("down " + output.SelectedIndex);
        Console.WriteLine("text lines " + output.GetText().Split('\n').Length);
        output.AddToolLine("\u001b[31m* error\u001b[0m AP9: colored");
        Console.WriteLine("colored " + (int)output[output.Count - 1].Kind + " " + output[output.Count - 1].Text);
        // more than one line: Ctrl+click turns a line, Shift+click takes a range, Ctrl+A all of them; Ctrl+C copies the selected ones
        output.AddToolLine("a"); output.AddToolLine("b"); output.AddToolLine("c"); output.AddToolLine("d");
        int r0 = output.Count - 4;
        output.LineClick(r0, Modifiers.None, false);
        output.LineClick(r0 + 2, Modifiers.Control, false);
        output.LineClick(r0 + 3, Modifiers.Shift, false);
        output.LineClick(r0 + 1, Modifiers.Control, false);
        Console.WriteLine("output multi " + output.SelectedCount + " " + output.GetSelectedText().Split('\n').Length + " " + output.SelectedIndices.Count + " " + (output.IsSelected(r0 + 1) ? 1 : 0));
        output.Clear();
        Console.WriteLine("cleared " + output.Count + " " + output.SelectedIndex);

        // AddUsing: the language says where and what (using in C#, Imports in Visual Basic); the editor does it, and the caret stays in its text
        CodeEditor imp = new CodeEditor();
        imp.Language = Languages.ForName("csharp")!;
        imp.Text = "// head\nusing System;\nusing static X.Y;\n\nclass A {}";
        imp.CaretPosition = imp.Text.Length;
        imp.AddUsing("System.IO");
        imp.AddUsing("System.IO");
        Console.WriteLine("add using [" + imp.Text.Replace("\n", "\\n") + "] caret " + (imp.CaretPosition == imp.Text.Length));
        imp.Language = Languages.ForName("visualbasic")!;
        imp.Text = "' head\nImports System\n\nClass A\nEnd Class";
        imp.AddUsing("System.IO");
        imp.AddUsing("system.io");
        Console.WriteLine("add imports [" + imp.Text.Replace("\n", "\\n") + "]");
        imp.Text = "Class A\nEnd Class";
        imp.AddUsing("System.IO");
        Console.WriteLine("add imports first [" + imp.Text.Replace("\n", "\\n") + "]");

        // Enter and the signs that close: the language says the indent (C#: after "{", a "}" goes to the indent of its "{"; Visual Basic: the words of the statements)
        LanguageSupport csl = Languages.ForName("csharp")!;
        LanguageSupport vbl = Languages.ForName("visualbasic")!;
        Console.WriteLine("enter " + Enter(csl, "  if (x) {", 10, 0) + " | " + Enter(csl, "  a {}", 5, 0) + " | " + Enter(csl, "a;", 1, 0));
        Console.WriteLine("close " + Typed(csl, "    if (x) {\n        a;\n        }", 33, "}") + " | " + Typed(csl, "{\n  \"}\"\n}", 9, "}") + " | " + Typed(csl, "a }", 3, "}"));
        Console.WriteLine("vb enter " + Enter(vbl, "Class A", 7, 0) + " | " + Enter(vbl, "    Sub F()", 11, 0) + " | " + Enter(vbl, "    If x Then y", 15, 0) + " | " + Enter(vbl, "    If x Then", 13, 0)
            + " | " + Enter(vbl, "    End Sub", 11, 0) + " | " + Enter(vbl, "    Else", 8, 0) + " | " + Enter(vbl, "    MustOverride Sub F()", 24, 0));
        // `End Sub` has the indent of its `Sub`: typed in the body's indent it goes back, in its own it stays (each Enter after it does not move it again).
        string endSub = "Class A\n    Sub F()\n    End Sub";
        string deepEnd = "Class A\n    Sub F()\n        x = 1\n        End Sub";
        string nested = "Class A\n    Sub F()\n        If x Then\n            y\n        End If\n    End Sub";
        Console.WriteLine("vb end " + Enter(vbl, endSub, endSub.Length, 0) + " | " + Enter(vbl, deepEnd, deepEnd.Length, 0) + " | " + Enter(vbl, nested, nested.Length, 0));
        // The words of vb are offered as vb writes them.
        CompletionResult vbWords = CompletionProvider.Complete(vbl, "Pu", 2);
        Console.WriteLine("vb words " + vbWords.Items[0].Text + " " + CompletionProvider.Complete(vbl, "ByR", 3).Items[0].Text + " " + CompletionProvider.Complete(vbl, "Inte", 4).Items[0].Text);
        int siteStart;
        Console.WriteLine("site " + (int)csl.FindSite(new EditRequest("using language ", 15), out siteStart) + (int)vbl.FindSite(new EditRequest("Imports Language ", 17), out siteStart)
            + (int)csl.FindSite(new EditRequest("using ", 6), out siteStart) + (int)vbl.FindSite(new EditRequest("x <%lq", 6), out siteStart) + (int)csl.FindSite(new EditRequest("using static S", 14), out siteStart) + (int)vbl.FindSite(new EditRequest("using ", 6), out siteStart));

        // the toolbar: a split button, and a grip that drags it to an edge of the window
        ToolStrip tb = new ToolStrip();
        tb.Dock = System.Forms.Dock.Top;
        tb.Draggable = true;
        int clicked = 0, picked = 0;
        ToolSplitButton split = new ToolSplitButton(IconKind.NewFile, "New");
        split.Click += () => { clicked++; };
        ContextMenu drop = new ContextMenu();
        drop.Add("Item", () => { picked++; });
        split.DropDown = drop;
        tb.Add(split);
        tb.Add(IconKind.Save, "Save", () => { });
        tb.Add(IconKind.Find, "Find", () => { });
        W.Controls.Add(tb);
        Application.Step(0);
        Rectangle sb = tb.ItemBounds(0);
        Click(tb, sb.X + 4, sb.Y + sb.Height / 2, 1);
        Click(tb, sb.X + sb.Width - 3, sb.Y + sb.Height / 2, 1);
        string state = "Top " + tb.Count + " " + drop.IsOpen + " " + clicked;
        drop.Close();
        Application.Step(0);

        string docked = "";
        int[][] drops = new int[][] { new int[] { 300, W.Height - 4 }, new int[] { 3, 200 }, new int[] { 400, 2 } };
        string[] expect = new string[] { "Bottom", "Left", "Top" };
        for (int i = 0; i < drops.Length; i++)
        {
            Rectangle t0 = tb.AbsoluteBounds;
            Rectangle g0 = tb.ItemBounds(0);
            int gx = tb.Dock == System.Forms.Dock.Top || tb.Dock == System.Forms.Dock.Bottom ? 8 : tb.Width / 2;
            int gy = tb.Dock == System.Forms.Dock.Top || tb.Dock == System.Forms.Dock.Bottom ? tb.Height / 2 : 8;
            Post(EventKind.MouseMove, t0.X + gx, t0.Y + gy, 0, 0, Modifiers.None);
            Post(EventKind.MouseDown, t0.X + gx, t0.Y + gy, 0, 1, Modifiers.None);
            Post(EventKind.MouseMove, drops[i][0], drops[i][1], 0, 0, Modifiers.None);
            Application.Step(0);
            if (i == 0)
                state += " preview " + W.HasPreview + " " + W.PreviewBounds.Y + " " + (W.PreviewBounds.Width == W.Width);

            Post(EventKind.MouseUp, drops[i][0], drops[i][1], 0, 1, Modifiers.None);
            Application.Step(0);
            docked += (docked.Length > 0 ? " | " : "") + tb.Dock + " " + (tb.Dock.ToString() == expect[i]);
        }

        Console.WriteLine("toolbar " + state + " | " + docked);

        // a strip in a ToolStripContainer is dragged to the edges of the container
        W.Controls.Remove(tb);
        ToolStripContainer box = new ToolStripContainer();
        box.SetBounds(100, 100, 400, 200);
        ToolStrip strip = new ToolStrip();
        strip.Dock = System.Forms.Dock.Top;
        strip.Add(IconKind.Save, "Save", () => { });
        box.Controls.Add(strip);
        W.Controls.Add(box);
        W.LayoutChildren();
        Application.Step(0);
        string inBox = "" + box.StripCount + " " + strip.Draggable;
        Rectangle s0 = strip.AbsoluteBounds;
        Post(EventKind.MouseMove, s0.X + 8, s0.Y + strip.Height / 2, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, s0.X + 8, s0.Y + strip.Height / 2, 0, 1, Modifiers.None);
        Post(EventKind.MouseMove, 300, 100 + 200 - 3, 0, 0, Modifiers.None);
        Application.Step(0);
        inBox += " preview " + W.HasPreview + " " + (W.PreviewBounds.Y > 250) + " " + W.PreviewBounds.Width;
        Post(EventKind.MouseUp, 300, 100 + 200 - 3, 0, 1, Modifiers.None);
        Application.Step(0);
        inBox += " " + strip.Dock;
        Console.WriteLine("container " + inBox);

        W.Close();
    }
    // The text after Enter at the caret (the caret is shown as |).
    static string Enter(LanguageSupport language, string source, int position, int selection)
    {
        EditRequest request = new EditRequest(source, position);
        request.SelectionLength = selection;
        EditResult result = language.Edit(EditKind.NewLine, request);
        return Apply(source, result).Replace("\n", "\\n");
    }

    static string Typed(LanguageSupport language, string source, int position, string text)
    {
        EditRequest request = new EditRequest(source, position);
        request.Argument = text;
        EditResult result = language.Edit(EditKind.CharTyped, request);
        return Apply(source, result).Replace("\n", "\\n");
    }

    static string Apply(string source, EditResult result)
    {
        for (int i = result.Edits.Count - 1; i >= 0; i--)
            source = source.Substring(0, result.Edits[i].Offset) + result.Edits[i].Text + source.Substring(result.Edits[i].Offset + result.Edits[i].Length);

        return result.Caret >= 0 ? source.Substring(0, result.Caret) + "|" + source.Substring(result.Caret) : source;
    }

    static Key Control_Enter() => Key.Enter;
}
