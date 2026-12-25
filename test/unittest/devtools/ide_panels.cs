/* EXPECT
tabs a.cs b.json< active b.json
view True json csharp 11
active a a.cs< b.json
click second tab -> b.json a.cs b.json<
click first tab -> a.cs
typed a.cs*< b.json True [// hi class A { }|]
saved a.cs< b.json
new a.cs b.json Untitled 1< text text
saved as a.cs b.json new.json< json
find bar True False
options dark 2 False
closed a.cs b.json< active b.json
all closed 0 True
explorer empty No folder 0
explorer april_ide_panels_test 4 True
open requested /src/c.txt
refreshed 2 /src/c.txt True
cleared No folder 0
panel 5 2 Problems (2) tab 1
problem C:/p/a.cs:8:11 error AP0003: expected "class" | 2
location C:/p/b.cs 2:3
plain line True
output error line AP0003
copy line [* error AP0003: expected "class"] bar False
long line bar True
clear 0 0 Problems
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;
import April.DevTools.Processes;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Editor;
import April.Ide.Explorer;
import April.Ide.Output;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using April.DevTools.Controls;
using April.DevTools.Processes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Explorer;
using April.Ide.Output;

// The panels of the IDE on the null backend: the tabs of the documents (and the view of one), the explorer, the output and the problems.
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

    static void ClickTab(TabControl tabs, int x)
    {
        Rectangle b = tabs.AbsoluteBounds;
        Post(EventKind.MouseMove, b.X + x, b.Y + 6, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, b.X + x, b.Y + 6, 0, 1, Modifiers.None);
        Post(EventKind.MouseUp, b.X + x, b.Y + 6, 0, 1, Modifiers.None);
        Application.Step(0);
    }

    static string Titles(EditorTabs t)
    {
        string s = "";
        for (int i = 0; i < t.PageCount; i++)
            s += t.GetPage(i).Text + (i == t.SelectedIndex ? "<" : "") + " ";

        return s.Trim();
    }

    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_panels_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/src");
        File.WriteAllText(dir + "/a.cs", "class A { }\n");
        File.WriteAllText(dir + "/b.json", "{ \"k\": 1 }\n");
        File.WriteAllText(dir + "/src/c.txt", "text\n");

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("ide", "null");
        W = new Window("Panels", 800, 500);

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/settings.json"));
        DocumentManager docs = new DocumentManager();

        // the tabs
        EditorTabs tabs = new EditorTabs(docs, options);
        tabs.Dock = System.Forms.Dock.Fill;
        W.Controls.Add(tabs);
        Application.Step(0);

        Document a = docs.Open(dir + "/a.cs");
        Document b = docs.Open(dir + "/b.json");
        Console.WriteLine("tabs " + Titles(tabs) + " active " + docs.Active!.Title);
        Console.WriteLine("view " + (tabs.ActiveView!.Document == b) + " " + tabs.ActiveView!.Editor.Language.Name + " " + (tabs.ViewOf(a)!.Editor.Language.Name) + " " + tabs.ActiveView!.Editor.Text.Length);

        docs.Active = a;
        Console.WriteLine("active a " + Titles(tabs));
        ClickTab(tabs, tabs.Width / 2 > 100 ? 150 : 10);
        Console.WriteLine("click second tab -> " + docs.Active!.Title + " " + Titles(tabs));
        ClickTab(tabs, 8);
        Console.WriteLine("click first tab -> " + docs.Active!.Title);

        DocumentView view = tabs.ActiveView!;
        view.FocusEditor();
        Application.Step(0);
        view.Editor.CaretPosition = 0;
        Type("// hi ");
        Console.WriteLine("typed " + Titles(tabs) + " " + a.Modified + " [" + a.Text.Replace("\n", "|") + "]");
        a.Save();
        Console.WriteLine("saved " + Titles(tabs));

        Document n = docs.New();
        Console.WriteLine("new " + Titles(tabs) + " " + n.Language.Name + " " + tabs.ActiveView!.Editor.Language.Name);
        n.SaveAs(dir + "/new.json");
        Console.WriteLine("saved as " + Titles(tabs) + " " + tabs.ActiveView!.Editor.Language.Name);

        DocumentView last = tabs.ActiveView!;
        last.OpenFind(false);
        Console.WriteLine("find bar " + tabs.ActiveView!.FindBar.Visible + " " + tabs.ViewOf(a)!.FindBar.Visible);

        options.Theme = "dark";
        options.TabSize = 2;
        options.ShowLineNumbers = false;
        tabs.ApplyOptions();
        Console.WriteLine("options " + tabs.ViewOf(a)!.Editor.Scheme.Name + " " + tabs.ViewOf(b)!.Editor.TabSize + " " + tabs.ViewOf(b)!.Editor.ShowLineNumbers);

        docs.Close(n);
        Console.WriteLine("closed " + Titles(tabs) + " active " + docs.Active!.Title);
        docs.Close(a);
        docs.Close(b);
        Console.WriteLine("all closed " + tabs.PageCount + " " + (tabs.ActiveView == null));

        // the explorer
        ExplorerPanel explorer = new ExplorerPanel();
        explorer.Dock = System.Forms.Dock.Left;
        explorer.SetSize(200, 100);
        W.Controls.Add(explorer);
        Console.WriteLine("explorer empty " + explorer.Title + " " + explorer.Tree.Nodes.Count);
        WorkspaceModel ws = WorkspaceModel.Open(dir);
        explorer.Load(ws);
        Application.Step(0);
        Console.WriteLine("explorer " + explorer.Title + " " + explorer.Tree.Nodes.Count + " " + (explorer.Tree.RootPath == dir));
        string requested = "-";
        explorer.FileOpenRequested += (string p) => { requested = p; };
        explorer.Tree.Select(dir + "/src/c.txt");
        explorer.Tree.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("open requested " + requested.Substring(dir.Length));
        File.WriteAllText(dir + "/src/d.txt", "d");
        explorer.Refresh();
        Console.WriteLine("refreshed " + explorer.Tree.Nodes[0].Count + " " + explorer.Tree.SelectedPath!.Substring(dir.Length) + " " + explorer.Tree.Nodes[0].Expanded);
        explorer.Clear();
        Console.WriteLine("cleared " + explorer.Title + " " + explorer.Tree.Nodes.Count);

        // the output and the problems
        OutputPanel panel = new OutputPanel();
        DockHost dockHost = new DockHost(new Panel());
        dockHost.Dock = System.Forms.Dock.Bottom;
        dockHost.SetSize(100, 150);
        W.Controls.Add(dockHost);
        panel.Attach(dockHost);
        dockHost.Layout.AddToEdge(panel.OutputDock, DockSide.Bottom, 0.5f);
        dockHost.Layout.Dock(panel.ProblemsDock, dockHost.Layout.GroupOf(panel.OutputDock)!, DockPosition.Center, 0.5f);
        dockHost.Layout.Dock(panel.SearchDock, dockHost.Layout.GroupOf(panel.OutputDock)!, DockPosition.Center, 0.5f);
        Application.Step(0);

        ToolResult r = new ToolResult();
        r.Lines.Add("compiling");
        r.Lines.Add("* error AP0003: expected \"class\"");
        r.Lines.Add("C:/p/a.cs:8:11");
        r.Lines.Add("* warning AP1: unused");
        r.Lines.Add("C:/p/b.cs:2:3");
        for (int i = 0; i < r.Lines.Count; i++)
            panel.AddLine(r.Lines[i]);

        r.Diagnostics = DiagnosticParser.Parse(string.Join("\n", r.Lines.ToArray()));
        panel.ShowDiagnostics(r);
        Application.Step(0);
        Console.WriteLine("panel " + panel.Output.Count + " " + panel.Problems.Count + " " + panel.ProblemsTitle + " tab " + panel.SelectedIndex);
        Console.WriteLine("problem " + panel.Problems[0].Text + " | " + (int)panel.Problems[1].Kind);

        Diagnostic? got = null;
        panel.LocationActivated += (Diagnostic g) => { got = g; };
        panel.Problems.SelectedIndex = 1;
        panel.Problems.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("location " + got!.Path + " " + got.Line + ":" + got.Column);
        got = null;
        panel.Output.SelectedIndex = 0;
        panel.Output.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("plain line " + (got == null));
        panel.Output.SelectedIndex = 1;
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("output error line " + got!.Code);

        // Ctrl+C copies the selected line; a line longer than the panel gives a bar below
        Host.SetClipboardText("");
        Key(Key.C, Modifiers.Control);
        Console.WriteLine("copy line [" + Host.GetClipboardText() + "] bar " + panel.Output.HasHorizontalBar);
        string longLine = "";
        for (int i = 0; i < 40; i++)
            longLine += "0123456789";

        panel.AddLine(longLine);
        Application.Step(0);
        Console.WriteLine("long line bar " + panel.Output.HasHorizontalBar);

        panel.Clear();
        Console.WriteLine("clear " + panel.Output.Count + " " + panel.Problems.Count + " " + panel.ProblemsTitle);

        W.Close();
        Directory.Delete(dir, true);
    }
}
