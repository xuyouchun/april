/* EXPECT
open after 12 14
close after 14 12
before char 9 17
nested 27 35
string skipped -1 -1
string between 1 9
comment skipped -1 -1
none -1 -1
unmatched -1 -1
text lang 12 14
*/

import System;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;

using System;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Languages;

// The brackets that go together at the caret of a code editor.
class Program
{
    static void Show(string name, CodeEditor e)
    {
        Console.WriteLine(name + " " + e.BracketAtCaret + " " + e.MatchedBracket);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.Initialize("brackets", "null");

        CodeEditor e = new CodeEditor();
        e.Language = Languages.ForName("csharp")!;
        e.Text = "void F() { G(1); }\nint x = (a + (b)) * 2;\n";

        // "void F() { G(1); }": ( at 6, ) at 7, { at 9, G at 11, ( at 12, 1 at 13, ) at 14
        e.Select(13, 0);
        Show("open after", e);

        e.Select(15, 0);
        Show("close after", e);

        // the bracket before the caret is tried first
        e.Select(9, 0);
        Show("before char", e);

        // "int x = (a + (b)) * 2;" starts at 19: ( at 27, ( at 32, ) at 34, ) at 35
        e.Select(28, 0);
        Show("nested", e);

        e.Text = "s = \"(\" + f(1);";
        e.Select(5, 0);
        Show("string skipped", e);

        e.Text = "f(\")\" + 1)";
        e.Select(2, 0);
        Show("string between", e);

        e.Text = "// (\nx = 1;";
        e.Select(4, 0);
        Show("comment skipped", e);

        e.Text = "abc";
        e.Select(1, 0);
        Show("none", e);

        e.Text = "f(1";
        e.Select(2, 0);
        Show("unmatched", e);

        e.Language = Languages.ForName("text")!;
        e.Text = "void F() { G(1); }";
        e.Select(13, 0);
        Show("text lang", e);
    }
}
