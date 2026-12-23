/* EXPECT
marks 2 at 2 True err AP3200 at 1 False warn W1 at word end False
line end True False False
squiggle pixels True
tip before True
tip shown [AP3200: y is not defined]
tip other [W1: be careful]
tip none True
cleared 0 False
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;
import April.DevTools.Processes;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Controls;
using April.DevTools.Languages;
using April.DevTools.Processes;

// The errors that a code editor underlines, and the tip with their message.
class Program
{
    static Window W;

    static void Post(EventKind k, int a, int b, int c, int d, Modifiers m)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = m;
        Host.PostEvent(e);
    }

    static Diagnostic Make(Severity s, string code, string message, int line, int column, int length)
    {
        Diagnostic d = new Diagnostic();
        d.Severity = s; d.Code = code; d.Message = message; d.Path = "x.cs"; d.Line = line; d.Column = column; d.Length = length;
        return d;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("marks", "null");
        W = new Window("Marks", 500, 200);

        CodeEditor e = new CodeEditor();
        e.Language = Languages.ForName("csharp")!;
        e.ShowLineNumbers = false;
        e.HighlightCurrentLine = false;
        e.Dock = Dock.Fill;
        W.Controls.Add(e);
        e.Text = "int x = y;\nreturn x;\n";
        Application.Step(0);

        List<Diagnostic> list = new List<Diagnostic>();
        list.Add(Make(Severity.Error, "AP3200", "y is not defined", 1, 9, 0));
        list.Add(Make(Severity.Warning, "W1", "be careful", 2, 1, 6));
        e.SetDiagnostics(list);

        Console.WriteLine("marks " + e.MarkCount + " at 2 " + (e.DiagnosticAt(0, 8) != null) + " err " + e.DiagnosticAt(0, 8)!.Code + " at 1 " + (e.DiagnosticAt(0, 1) != null)
            + " warn " + e.DiagnosticAt(1, 2)!.Code + " at word end " + (e.DiagnosticAt(1, 6) != null));

        // a mistake after the last word of a line (something is missing there) is marked on that word
        CodeEditor tail = new CodeEditor();
        tail.Language = Languages.ForName("csharp")!;
        tail.Text = "f(  \nx;";
        List<Diagnostic> tailList = new List<Diagnostic>();
        tailList.Add(Make(Severity.Error, "AP0003", "expected )", 1, 5, 0));
        tail.SetDiagnostics(tailList);
        Console.WriteLine("line end " + (tail.DiagnosticAt(0, 1) != null) + " " + (tail.DiagnosticAt(0, 0) != null) + " " + (tail.DiagnosticAt(0, 2) != null));

        // the wavy line is red under the word y: some pixel of the line of the text under the glyph has the color
        Application.Step(0);
        Rectangle b = e.AbsoluteBounds;
        int lh = e.Theme.MonoFont.Height;
        int sw = e.Theme.MonoFont.SpaceWidth;
        int left = b.X + 4 + 1 + 8 * sw, top = b.Y + 4 + 1;
        bool found = false;
        for (int y = top + lh - 6; y < top + lh; y++)
            for (int x = left; x < left + sw; x++)
            {
                Color c = W.BackBuffer.GetPixel(x, y);
                if (c.R > 200 && c.G < 60 && c.B < 40)
                    found = true;
            }

        Console.WriteLine("squiggle pixels " + found);

        // the tip over the error, then over the warning, then over nothing
        Post(EventKind.MouseMove, 1, 1, 0, 0, Modifiers.None);
        Application.Step(0);
        Post(EventKind.MouseMove, left + 2, top + lh / 2, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("tip before " + (W.ToolTipShown == null));
        Application.Step(900);
        Application.Step(0);
        Console.WriteLine("tip shown [" + W.ToolTipShown + "]");

        Post(EventKind.MouseMove, b.X + 4 + 1 + 2 * sw, top + lh + lh / 2, 0, 0, Modifiers.None);
        Application.Step(0);
        Application.Step(900);
        Application.Step(0);
        Console.WriteLine("tip other [" + W.ToolTipShown + "]");

        Post(EventKind.MouseMove, b.X + 4 + 1 + 12 * sw, top + lh / 2, 0, 0, Modifiers.None);
        Application.Step(0);
        Application.Step(900);
        Application.Step(0);
        Console.WriteLine("tip none " + (W.ToolTipShown == null));

        e.ClearDiagnostics();
        Console.WriteLine("cleared " + e.MarkCount + " " + (e.DiagnosticAt(0, 8) != null));

        W.Close();
    }
}
