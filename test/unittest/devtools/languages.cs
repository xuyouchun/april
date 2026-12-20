/* EXPECT
language csharp visualbasic json text text
K:public K:static T:int I:Main P:( T:string P:[ P:] I:args P:) P:{ C:// go [0]
K:var I:x O:= N:0x1F O:+ N:1.5e-3 O:+ N:10L P:; T:string I:s O:= S:"a\"b" O:+ S:'c' P:; [0]
#:#region Stuff [0]
C:/* open [1]
C:  still comment [1]
C:  end *\/ T:int I:y P:; [0]
K:var I:t O:= S:""" [2]
S:  raw text with " inside [2]
S:  """ P:; I:x O:+ O:+ P:; [0]
K:var I:u O:= S:@"a""b" P:; S:$"v={x}" [0]
I:a O:. I:b P:( N:1 O:. O:. N:5 P:) [0]
S:"unterminated [0]
K:Dim I:X K:As T:Integer O:= N:5 C:' note [0]
C:REM whole line [0]
I:Remember O:= S:"a""b" [0]
P:{ S:"k" O:: P:[ N:1 P:, O:- N:2.5 P:, K:true P:, K:null P:] P:} [0]
P:< I:a I:b O:= S:"1" P:> C:<!-- c [1]
C:--> P:< O:/ I:a P:> [0]
complete co @46+2 const,continue,count2,counter,
complete Ba @29+2 Bar,base,
complete in the middle @0+3 while,whilex,
empty prefix True start 2 first abstract
number is not a word @4+0 a
case @0+2 stackalloc,static,struct,String,string,
*/

import System;
import April.DevTools.Languages;

using System;
using System.Collections;
using April.DevTools.Languages;

// The lexer (a line at a time, with the state between lines), the languages, the completion.
class Program
{
    static string Kind(TokenKind k)
    {
        switch (k)
        {
            case TokenKind.Keyword: return "K";
            case TokenKind.TypeName: return "T";
            case TokenKind.Identifier: return "I";
            case TokenKind.Number: return "N";
            case TokenKind.String: return "S";
            case TokenKind.Comment: return "C";
            case TokenKind.Operator: return "O";
            case TokenKind.Punctuation: return "P";
            case TokenKind.Preprocessor: return "#";
            default: return "_";
        }
    }

    // The tokens of a line as kind:text, the spaces left out.
    static string Show(LanguageDefinition d, string line, ref int state)
    {
        List<Token> tokens = new List<Token>();
        state = Lexer.TokenizeLine(d, line, state, tokens);

        string s = "";
        int covered = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].Start != covered)
                return "GAP at " + covered;

            covered = tokens[i].End;
            if (tokens[i].Kind != TokenKind.Text)
                s += Kind(tokens[i].Kind) + ":" + line.Substring(tokens[i].Start, tokens[i].Length) + " ";
        }

        if (covered != line.Length)
            return "SHORT " + covered + " of " + line.Length;

        // "*/" would end the EXPECT comment of this file.
        return s.TrimEnd().Replace("*/", "*\\/") + " [" + state + "]";
    }

    static string Words(CompletionResult r)
    {
        string s = "";
        for (int i = 0; i < r.Items.Count; i++)
            s += r.Items[i].Text + ",";

        return "@" + r.Start + "+" + r.Length + " " + s;
    }

    [EntryPoint]
    public static void Main()
    {
        LanguageDefinition cs = Languages.ForPath("src/Program.cs");
        Console.WriteLine("language " + cs.Name + " " + Languages.ForPath("a/b.VB").Name + " " + Languages.ForPath("x.json").Name + " " + Languages.ForPath("noext").Name + " " + Languages.ForPath("a.b/c").Name);

        int st = 0;
        Console.WriteLine(Show(cs, "public static int Main(string[] args) { // go", ref st));
        Console.WriteLine(Show(cs, "  var x = 0x1F + 1.5e-3 + 10L; string s = \"a\\\"b\" + 'c';", ref st));
        Console.WriteLine(Show(cs, "#region Stuff", ref st));
        Console.WriteLine(Show(cs, "  /* open", ref st));
        Console.WriteLine(Show(cs, "  still comment", ref st));
        Console.WriteLine(Show(cs, "  end */ int y;", ref st));
        Console.WriteLine(Show(cs, "var t = \"\"\"", ref st));
        Console.WriteLine(Show(cs, "  raw text with \" inside", ref st));
        Console.WriteLine(Show(cs, "  \"\"\"; x++;", ref st));
        Console.WriteLine(Show(cs, "var u = @\"a\"\"b\"; $\"v={x}\"", ref st));
        Console.WriteLine(Show(cs, "a.b(1..5)", ref st));
        Console.WriteLine(Show(cs, "\"unterminated", ref st));

        LanguageDefinition vb = Languages.ForName("VisualBasic")!;
        st = 0;
        Console.WriteLine(Show(vb, "Dim X As Integer = 5 ' note", ref st));
        Console.WriteLine(Show(vb, "REM whole line", ref st));
        Console.WriteLine(Show(vb, "Remember = \"a\"\"b\"", ref st));

        LanguageDefinition json = Languages.ForName("json")!;
        st = 0;
        Console.WriteLine(Show(json, "{ \"k\": [1, -2.5, true, null] }", ref st));
        LanguageDefinition xml = Languages.ForExtension(".project")!;
        st = 0;
        Console.WriteLine(Show(xml, "<a b=\"1\"> <!-- c", ref st));
        Console.WriteLine(Show(xml, "--> </a>", ref st));

        // the completion
        string code = "int counter = 0;\nint count2 = 1;\nstring name;\nco";
        Console.WriteLine("complete co " + Words(CompletionProvider.Complete(cs, code, code.Length)));
        string code2 = "class Foo { void Bar() { Foo.Ba";
        Console.WriteLine("complete Ba " + Words(CompletionProvider.Complete(cs, code2, code2.Length)));
        Console.WriteLine("complete in the middle " + Words(CompletionProvider.Complete(cs, "whilex while", 3)));
        CompletionResult all = CompletionProvider.Complete(cs, "x ", 2);
        Console.WriteLine("empty prefix " + (all.Items.Count > 50) + " start " + all.Start + " first " + all.Items[0].Text);
        Console.WriteLine("number is not a word " + Words(CompletionProvider.Complete(cs, "12ab", 4)).Substring(0, 6));
        Console.WriteLine("case " + Words(CompletionProvider.Complete(cs, "ST", 2)));
    }
}
