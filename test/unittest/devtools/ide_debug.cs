/* EXPECT
tools start True stop False
breakpoint True 1 line 14
started Paused breakpoint
tools paused start False stop True
bound 14:9-14:17
hint []
frame Main 14 count 1 mark 13
panels 1 2 Locals Arguments
hover n = 41    (Int32) cursor ArrowRight text IBeam
numbers ArrowRight line selected 4 True
step Paused 15 mark 14
step hint True
tools ended start True stop False
ended Idle exit 0
output from program
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Processes;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Editor;
import April.DevTools.Controls;
import April.Ide.Explorer;
import April.Ide.Output;
import April.Ide.Shell;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using System.Threading;
using April.DevTools.Controls;
using April.DevTools.Processes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Output;
using April.Ide.Shell;

class Quiet : ShellDialogs
{
    public override string? ChooseOpenFile(Window owner, string directory) => null;
    public override string? ChooseSaveFile(Window owner, string directory, string name) => null;
    public override string? ChooseFolder(Window owner, string directory) => null;
    public override DialogResult AskSave(Window owner, string name) => DialogResult.Cancel;
    public override bool Confirm(Window owner, string text) => true;
    public override void ShowMessage(Window owner, string text) { }
}

// The debugger in the main window: a breakpoint with F9, Alt+F5 starts, the program stops there (the mark, the call stack, the variables), F10 steps, F5 goes on.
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

    static string Tools(IdeShell shell)
    {
        bool start = false, stop = false;
        for (int i = 0; i < shell.ToolBar.Count; i++)
        {
            if (shell.ToolBar[i].Tip == "Start Debugging")
                start = shell.ToolBar[i].Enabled;
            else if (shell.ToolBar[i].Tip == "Stop Debugging")
                stop = shell.ToolBar[i].Enabled;
        }

        return "start " + start + " stop " + stop;
    }

    // The window gets what the threads of the debugger posted.
    static bool WaitFor(Func<bool> f)
    {
        for (int i = 0; i < 1200; i++)
        {
            Application.Step(0);
            if (f())
                return true;

            Thread.Sleep(25);
        }

        return false;
    }

    [EntryPoint]
    public static void Main()
    {
        string dir = Path.GetFullPath("april_ide_debug_test");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        string source = dir + "/a.cs";
        File.WriteAllText(source, "import System;\nusing System;\n\nclass P\n{\n    static void Hello()\n    {\n        Console.WriteLine(\"from program\");\n    }\n\n    [EntryPoint]\n    public static void Main()\n    {  int n = 41;\n        Hello();\n        Console.WriteLine(\"end\");\n    }\n}\n");

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("ide-debug", "null");

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/home/settings.json"));
        IdeShell shell = new IdeShell(options, new Quiet());
        options.AutoCheck = false;
        W = shell.Window;
        Application.Step(0);

        shell.OpenFolder(dir);
        shell.OpenFile(source);
        Console.WriteLine("tools " + Tools(shell));
        shell.ActiveView!.Editor.GoTo(14, 1);
        Key(Key.F9, Modifiers.None);
        Console.WriteLine("breakpoint " + shell.Breakpoints.Has(source, 14) + " " + shell.Breakpoints.Count + " line " + shell.Breakpoints.Lines(source)[0]);

        Key(Key.F5, Modifiers.Alt);
        bool paused = WaitFor(() => shell.Debug.State == DebugState.Paused && shell.Debug.Locals.Count + shell.Debug.Arguments.Count >= 0 && shell.Debug.Frames.Count > 0);
        Console.WriteLine("started " + shell.Debug.State + " " + shell.Debug.StopReason);
        WaitFor(() => shell.ActiveView!.Editor.ExecutionLine == 13);

        Console.WriteLine("tools paused " + Tools(shell));
        BreakpointStatus? bound = shell.Breakpoints.StatusOf(source, 14);
        Console.WriteLine("bound " + (bound == null ? "none" : bound.Line + ":" + bound.Column + "-" + bound.EndLine + ":" + bound.EndColumn));
        Console.WriteLine("hint [" + shell.ActiveView!.Editor.ExecutionHint + "]");
        DebugFrame f = shell.Debug.Frame!;
        Console.WriteLine("frame " + f.Name.Replace("a.", "") + " " + f.Line + " count " + shell.Debug.Frames.Count + " mark " + shell.ActiveView!.Editor.ExecutionLine);
        Console.WriteLine("panels " + shell.DebugPanel.CallStack.Count + " " + shell.DebugPanel.Variables.Nodes.Count + " " + shell.DebugPanel.Variables.Nodes[0].Text + " " + shell.DebugPanel.Variables.Nodes[1].Text);

        string hover = "";
        shell.ActiveView!.Editor.DebugHover("n", (string text) => { hover = text; });
        WaitFor(() => hover.Length > 0);
        shell.ActiveView!.Editor.OnMouseMove(new MouseEvent(12, 40, MouseButton.Left, 0, Modifiers.None));
        string margin = shell.ActiveView!.Editor.Cursor.ToString();
        shell.ActiveView!.Editor.OnMouseMove(new MouseEvent(300, 40, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("hover " + hover + " cursor " + margin + " text " + shell.ActiveView!.Editor.Cursor);

        // the line numbers: the arrow too, a click selects the whole line
        shell.ActiveView!.Editor.OnMouseMove(new MouseEvent(50, 40, MouseButton.Left, 0, Modifiers.None));
        string numbersCursor = shell.ActiveView!.Editor.Cursor.ToString();
        shell.ActiveView!.Editor.OnMouseDown(new MouseEvent(50, 40, MouseButton.Left, 1, Modifiers.None));
        string picked = shell.ActiveView!.Editor.SelectedText;
        int row = shell.ActiveView!.Editor.Buffer.LineOfOffset(shell.ActiveView!.Editor.SelectionStart);
        Console.WriteLine("numbers " + numbersCursor + " line selected " + (row + 1) + " " + (picked.Length > 0 && picked.EndsWith("\n") && picked.IndexOf('\n') == picked.Length - 1));

        Key(Key.F10, Modifiers.None);
        WaitFor(() => shell.ActiveView!.Editor.ExecutionLine == 14);
        Console.WriteLine("step " + shell.Debug.State + " " + shell.Debug.Frame!.Line + " mark " + shell.ActiveView!.Editor.ExecutionLine);
        Console.WriteLine("step hint " + shell.ActiveView!.Editor.ExecutionHint.Contains("ms elapsed"));

        Key(Key.F5, Modifiers.None);
        WaitFor(() => shell.Debug.State == DebugState.Idle);
        Console.WriteLine("tools ended " + Tools(shell));
        Console.WriteLine("ended " + shell.Debug.State + " exit " + shell.Debug.ExitCode);

        string output = "";
        for (int i = 0; i < shell.Output.Output.Count; i++)
            output += shell.Output.Output[i].Text + "|";

        Console.WriteLine("output " + (output.Contains("from program|") ? "from program" : output));

        Thread.Sleep(500);
        try { Directory.Delete(dir, true); } catch (Exception) { }
    }
}
