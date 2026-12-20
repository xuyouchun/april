/* EXPECT
menus File(10) Edit(6) View(6) Build(2)
shortcuts Ctrl+S F5 Ctrl+E []
enabled True False False True
title [April IDE] status []
folder april_ide_shell_test 3 [april_ide_shell_test - April IDE] recent 1
file 1 [april_ide_shell_test - notes.txt - April IDE] status [Ln 1, Col 1|text|LF] enabled True
missing The file does not ex|1
typed [april_ide_shell_test - notes.txt* - April IDE] Ln 1, Col 4 notes.txt*
saved by key [april_ide_shell_test - notes.txt - April IDE] // one message [Saved]
goto bar True
went False Ln 3, Col 2
bad place stays True
escape False Ln 3, Col 2
parse True12:1 True4:7 False False False
find True
found two 1 of 1
find closed False
new [april_ide_shell_test - Untitled 1 - April IDE] 2
save cancelled True
save as made.json abc [april_ide_shell_test - made.json - April IDE] made.json
close cancel 2 asked 1
close no 1 asked 2 abc
dark dark dark True
numbers False False
output hidden False False
explorer key False
explorer back True
run > april run D/hello/hello.cs|from shell| [Exited with code 0]
project 1 True
build ok [Build succeeded] Problems 1
build failed [Build failed: 1 error] Problems tab 1 saved True
problem True 4
jump a.cs line 4
session /proj 3 /proj/a.cs theme dark recent 4 closed True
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
using System.Forms;
using System.Forms.Platform;
using System.IO;
using April.DevTools.Processes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Shell;

// Answers for the questions of the shell.
class Scripted : ShellDialogs
{
    public string? OpenFile;
    public string? SaveFile;
    public string? Folder;
    public DialogResult Save = DialogResult.Cancel;
    public string Messages = "";
    public int Asked;

    public override string? ChooseOpenFile(Window owner, string directory) => OpenFile;
    public override string? ChooseSaveFile(Window owner, string directory, string name) => SaveFile;
    public override string? ChooseFolder(Window owner, string directory) => Folder;
    public override DialogResult AskSave(Window owner, string name) { Asked++; return Save; }
    public override void ShowMessage(Window owner, string text) { Messages += text.Substring(0, Math.Min(20, text.Length)) + "|"; }
}

// The main window on the null backend: menus, keys, documents, find, go to, build and the session.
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

    static MenuItem Item(IdeShell shell, string menu, string text)
    {
        for (int i = 0; i < shell.Menu.Items.Count; i++)
        {
            MenuItem m = shell.Menu.Items[i];
            if (m.Text != menu)
                continue;

            for (int j = 0; j < m.Count; j++)
                if (m[j].Text == text)
                    return m[j];
        }

        throw new Exception("no item " + menu + "/" + text);
    }

    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_shell_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/hello");
        Directory.CreateDirectory(dir + "/proj");
        File.WriteAllText(dir + "/hello/hello.cs", "import System;\nusing System;\nclass P { [EntryPoint] public static void Main() { Console.WriteLine(\"from shell\"); } }\n");
        File.WriteAllText(dir + "/proj/Good.project", "<project><name>Good</name><files><file><path>*.cs</path></file></files></project>");
        File.WriteAllText(dir + "/proj/a.cs", "import System;\nclass A\n{\n    public int F() { return 1; }\n}\n");
        File.WriteAllText(dir + "/notes.txt", "one\ntwo\nthree\nfour\n");

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("ide-shell", "null");

        string settings = dir + "/home/settings.json";
        IdeOptions options = new IdeOptions(SettingsStore.Load(settings));
        options.Store.Put("keys", System.Text.Json.Nodes.JsonNode.Parse("{\"view.explorer\":\"Ctrl+E\"}"));
        Scripted ask = new Scripted();
        IdeShell shell = new IdeShell(options, ask);
        shell.RunToolsInBackground = false;
        W = shell.Window;
        Application.Step(0);

        // the menu
        string menus = "";
        for (int i = 0; i < shell.Menu.Items.Count; i++)
            menus += shell.Menu.Items[i].Text + "(" + shell.Menu.Items[i].Count + ") ";

        Console.WriteLine("menus " + menus.Trim());
        Console.WriteLine("shortcuts " + Item(shell, "File", "Save").ShortcutText + " " + Item(shell, "Build", "Run").ShortcutText + " " + Item(shell, "View", "Explorer").ShortcutText + " [" + Item(shell, "View", "Dark Theme").ShortcutText + "]");
        Console.WriteLine("enabled " + Item(shell, "File", "New").Enabled + " " + Item(shell, "File", "Save").Enabled + " " + Item(shell, "Edit", "Find...").Enabled + " " + Item(shell, "Build", "Build").Enabled);
        Console.WriteLine("title [" + shell.Title + "] status [" + shell.Status.GetSection(0) + "]");

        // folders and files
        ask.Folder = dir;
        Item(shell, "File", "Open Folder...").PerformClick();
        Console.WriteLine("folder " + shell.Workspace!.Name + " " + shell.Explorer.Tree.Nodes.Count + " [" + shell.Title + "] recent " + options.RecentFolders.Count);
        ask.OpenFile = dir + "/notes.txt";
        Item(shell, "File", "Open File...").PerformClick();
        Application.Step(0);
        Console.WriteLine("file " + shell.Documents.Count + " [" + shell.Title + "] status [" + shell.Status.GetSection(0) + "|" + shell.Status.GetSection(1) + "|" + shell.Status.GetSection(2) + "] enabled " + Item(shell, "File", "Save").Enabled);
        shell.OpenFile(dir + "/nope.cs");
        Console.WriteLine("missing " + ask.Messages + shell.Documents.Count);
        ask.Messages = "";

        // typing, the status, saving by the key
        Type("// ");
        Console.WriteLine("typed [" + shell.Title + "] " + shell.Status.GetSection(0) + " " + shell.Tabs.GetPage(0).Text);
        Key(Key.S, Modifiers.Control);
        Console.WriteLine("saved by key [" + shell.Title + "] " + File.ReadAllText(dir + "/notes.txt").Substring(0, 6) + " message [" + shell.Message.Substring(0, 5) + "]");

        // go to line
        Key(Key.G, Modifiers.Control);
        Console.WriteLine("goto bar " + shell.GoTo.Visible);
        Type("3:2");
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("went " + shell.GoTo.Visible + " " + shell.Status.GetSection(0));
        Key(Key.G, Modifiers.Control);
        Type("zz");
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("bad place stays " + shell.GoTo.Visible);
        Key(Key.Escape, Modifiers.None);
        Console.WriteLine("escape " + shell.GoTo.Visible + " " + shell.Status.GetSection(0));
        int l, c;
        Console.WriteLine("parse " + GoToBar.TryParse("12", out l, out c) + l + ":" + c + " " + GoToBar.TryParse(" 4 : 7 ", out l, out c) + l + ":" + c + " " + GoToBar.TryParse("0", out l, out c) + " " + GoToBar.TryParse("1:2:3", out l, out c) + " " + GoToBar.TryParse("", out l, out c));

        // find by the key
        Key(Key.F, Modifiers.Control);
        DocumentView view = shell.ActiveView!;
        Console.WriteLine("find " + view.FindBar.Visible);
        Type("two");
        Console.WriteLine("found " + view.Editor.SelectedText + " " + view.FindBar.Status);
        Key(Key.Escape, Modifiers.None);
        Console.WriteLine("find closed " + view.FindBar.Visible);

        // untitled and save as
        Key(Key.N, Modifiers.Control);
        Console.WriteLine("new [" + shell.Title + "] " + shell.Documents.Count);
        Type("abc");
        ask.SaveFile = null;
        Key(Key.S, Modifiers.Control);
        Console.WriteLine("save cancelled " + shell.Documents.Active!.IsUntitled);
        ask.SaveFile = dir + "/made.json";
        Key(Key.S, Modifiers.Control);
        Console.WriteLine("save as " + shell.Documents.Active!.Title + " " + File.ReadAllText(dir + "/made.json") + " [" + shell.Title + "] " + shell.Tabs.GetPage(1).Text);

        // close with questions
        Document cur = shell.Documents.Active!;
        cur.Buffer.Insert(0, "x");
        ask.Save = DialogResult.Cancel;
        Key(Key.W, Modifiers.Control);
        Console.WriteLine("close cancel " + shell.Documents.Count + " asked " + ask.Asked);
        ask.Save = DialogResult.No;
        Key(Key.W, Modifiers.Control);
        Console.WriteLine("close no " + shell.Documents.Count + " asked " + ask.Asked + " " + File.ReadAllText(dir + "/made.json"));

        // the view menu
        Item(shell, "View", "Dark Theme").PerformClick();
        Console.WriteLine("dark " + options.Theme + " " + shell.ActiveView!.Editor.Scheme.Name + " " + Item(shell, "View", "Dark Theme").Checked);
        Item(shell, "View", "Line Numbers").PerformClick();
        Console.WriteLine("numbers " + options.ShowLineNumbers + " " + Item(shell, "View", "Line Numbers").Checked);
        Item(shell, "View", "Output").PerformClick();
        Console.WriteLine("output hidden " + shell.InnerSplit.Panel2.Visible + " " + Item(shell, "View", "Output").Checked);
        Item(shell, "View", "Output").PerformClick();
        Key(Key.E, Modifiers.Control);
        Console.WriteLine("explorer key " + shell.OuterSplit.Panel1.Visible);
        Key(Key.E, Modifiers.Control);
        Console.WriteLine("explorer back " + shell.OuterSplit.Panel1.Visible);

        // run a file (no project in the folder)
        shell.OpenFolder(dir + "/hello");
        shell.OpenFile(dir + "/hello/hello.cs");
        Key(Key.F5, Modifiers.None);
        string output = "";
        for (int i = 0; i < shell.Output.Output.Count; i++)
            output += shell.Output.Output[i].Text.Replace(dir, "D") + "|";

        Console.WriteLine("run " + output + " [" + shell.Message + "]");

        // build a project: success, then an error that can be opened
        shell.OpenFolder(dir + "/proj");
        Console.WriteLine("project " + shell.Workspace!.ProjectPaths.Count + " " + (shell.Workspace!.MainTarget == dir + "/proj/Good.project"));
        Key(Key.F7, Modifiers.None);
        Console.WriteLine("build ok [" + shell.Message + "] " + shell.Output.ProblemsTitle + " " + Directory.GetFiles(dir + "/proj/bin").Length);

        Document a = shell.OpenFile(dir + "/proj/a.cs")!;
        a.Buffer.Replace(a.Buffer.LineStart(3), a.Buffer.LineLength(3), "    public int F() { return \"s\"; }");
        Key(Key.F7, Modifiers.None);
        Console.WriteLine("build failed [" + shell.Message + "] " + shell.Output.ProblemsTitle.Substring(0, 8) + " tab " + shell.Output.SelectedIndex + " saved " + !a.Modified);
        Console.WriteLine("problem " + (shell.Output.Problems.Count > 0) + " " + shell.Output.Problems[0].Diagnostic!.Line);

        shell.Documents.Close(a);
        shell.Output.Problems.SelectedIndex = 0;
        shell.Output.Problems.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("jump " + shell.Documents.Active!.Title + " line " + shell.ActiveView!.Editor.CurrentLine);

        // closing the window: the session
        Document last = shell.Documents.Active!;
        last.Buffer.Insert(0, "#");
        ask.Save = DialogResult.No;
        W.Close();
        IdeOptions again = new IdeOptions(SettingsStore.Load(settings));
        Console.WriteLine("session " + again.SessionFolder.Substring(dir.Length) + " " + again.SessionFiles.Length + " " + again.SessionActive.Substring(dir.Length) + " theme " + again.Theme + " recent " + again.RecentFiles.Count + " closed " + W.IsClosed);

        Directory.Delete(dir, true);
    }
}
