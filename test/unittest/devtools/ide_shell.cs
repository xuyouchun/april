/* EXPECT
menus File(15) Edit(9) View(11) Build(4) Debug(13) Help(2)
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
new file dialog True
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
solution view True [proj (solution)] nodes 1 files 1
folder view False [proj] nodes 2
wizard True [Add a new project] 4
wizard made False True True active Class1.cs [Created D/proj/Made/Made.project]
search prompt True [Find in files:]
search Search (1) tab 2 first [a.cs:4:22  public int F() { return 1; }] msg [1 places in 2 files]
search none Search [No place has "zzzz-not-there".]
search jump a.cs line 4
build ok [Build succeeded] Problems 1
build failed [Build failed: 1 error] Problems tab 1 saved True
problem True 4
jump a.cs line 4
check [1 error] marks 1 problems Problems (1) at line 4 True
check fixed [No errors] marks 0 modified True problems Problems
semantic use True [(method) A.F() : Int32]
semantic f12 a.cs line 4
semantic members True [A has F True]
f12 on using 1 [No declaration of import]
word [return]
symbol F 4:16
symbol none [No declaration of zzzq]
auto before 0
auto after 1 checking False
auto again 0
explorer menu True selected True
prompt True [New file in proj:]
new file True fresh.cs prompt False
tab-follow True
bad folder name False
new folder True
messages 'fresh.cs' exists al| prompt True
renamed True False True
family plan 3 .form.cs
family True True False False
family class True True True
family folder True
delete no True
delete yes False False
delete open no True True
delete open yes False True True
session /proj 4 /proj/Login.form.cs theme dark recent 9 closed True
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
import April.Ide.Wizard;

using System;
using System.Collections;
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
using April.Ide.Shell;
using April.Ide.Wizard;

// Answers for the questions of the shell.
class Scripted : ShellDialogs
{
    public string? OpenFile;
    public string? SaveFile;
    public string? Folder;
    public DialogResult Save = DialogResult.Cancel;
    public string Messages = "";
    public int Asked;
    public bool Yes = true;
    public string? Name;

    public override string? ChooseOpenFile(Window owner, string directory) => OpenFile;
    public override string? ChooseSaveFile(Window owner, string directory, string name) => SaveFile;
    public override string? ChooseFolder(Window owner, string directory) => Folder;
    public override DialogResult AskSave(Window owner, string name) { Asked++; return Save; }
    public override bool Confirm(Window owner, string text) => Yes;
    public override string? AskName(Window owner, string title, string label, string initial, Func<string, string?> check) { string? bad = Name == null ? null : check(Name); return bad == null ? Name : null; }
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

    // The item of the menu, or of its submenus.
    static MenuItem? Find(MenuItem parent, string text)
    {
        for (int j = 0; j < parent.Count; j++)
        {
            if (parent[j].Text == text && parent[j].Count == 0)
                return parent[j];

            MenuItem? inner = Find(parent[j], text);
            if (inner != null)
                return inner;
        }

        return null;
    }

    static MenuItem Item(IdeShell shell, string menu, string text)
    {
        for (int i = 0; i < shell.Menu.Items.Count; i++)
        {
            MenuItem m = shell.Menu.Items[i];
            if (m.Text != menu)
                continue;

            MenuItem? found = Find(m, text);
            if (found != null)
                return found;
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
        File.WriteAllText(dir + "/proj/a.cs", "import System;\nclass A\n{\n    public int F() { return 1; }\n}\nclass B { public int G() => new A().F(); }\n");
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
        options.AutoCheck = false;
        W = shell.Window;
        Application.Step(0);

        // the menu
        string menus = "";
        for (int i = 0; i < shell.Menu.Items.Count; i++)
            menus += shell.Menu.Items[i].Text + "(" + shell.Menu.Items[i].Count + ") ";

        Console.WriteLine("menus " + menus.Trim());
        Console.WriteLine("shortcuts " + Item(shell, "File", "Save").ShortcutText + " " + Item(shell, "Build", "Run").ShortcutText + " " + Item(shell, "View", "Explorer").ShortcutText + " [" + Item(shell, "View", "Dark Theme").ShortcutText + "]");
        Console.WriteLine("enabled " + Item(shell, "File", "File").Enabled + " " + Item(shell, "File", "Save").Enabled + " " + Item(shell, "Edit", "Find...").Enabled + " " + Item(shell, "Build", "Build").Enabled);
        Console.WriteLine("title [" + shell.Title + "] status [" + shell.Status.GetSection(0) + "]");

        // folders and files
        ask.Folder = dir;
        Item(shell, "File", "Folder...").PerformClick();
        Console.WriteLine("folder " + shell.Workspace!.Name + " " + shell.Explorer.Tree.Nodes.Count + " [" + shell.Title + "] recent " + options.RecentFolders.Count);
        ask.OpenFile = dir + "/notes.txt";
        Item(shell, "File", "File...").PerformClick();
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
        // New File asks for the item in the folder that is open (the dialog), it is not an empty document
        Key(Key.N, Modifiers.Control);
        Console.WriteLine("new file dialog " + (shell.ItemDialog != null && shell.ItemDialog.IsOpen));
        Key(Key.Escape, Modifiers.None);
        shell.Documents.New();
        shell.ActiveView!.FocusEditor();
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
        Console.WriteLine("output hidden " + shell.Docking.IsShown(shell.Output.OutputDock) + " " + Item(shell, "View", "Output").Checked);
        Item(shell, "View", "Output").PerformClick();
        Key(Key.E, Modifiers.Control);
        Console.WriteLine("explorer key " + shell.Docking.IsShown(shell.ExplorerDock));
        Key(Key.E, Modifiers.Control);
        Console.WriteLine("explorer back " + shell.Docking.IsShown(shell.ExplorerDock));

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
        Console.WriteLine("solution view " + shell.Explorer.ShowsSolution + " [" + shell.Explorer.Title + "] nodes " + shell.Explorer.Tree.Nodes.Count + " files " + shell.Explorer.Tree.Nodes[0].Count);
        shell.Explorer.SolutionView = false;
        Console.WriteLine("folder view " + shell.Explorer.ShowsSolution + " [" + shell.Explorer.Title + "] nodes " + shell.Explorer.Tree.Nodes.Count);
        shell.Explorer.SolutionView = true;

        // the wizard of a new project: Ctrl+Shift+N opens it over the window; Create makes the project in the open folder and opens its file
        Key(Key.N, Modifiers.Control | Modifiers.Shift);
        NewProjectWizard wiz = shell.Wizard!;
        Console.WriteLine("wizard " + wiz.IsOpen + " [" + wiz.TitleLabel.Text + "] " + wiz.Templates.Count);
        wiz.Templates.SelectedIndex = 2;
        wiz.NextButton.OnClick();
        wiz.NameBox.Text = "Made";
        wiz.SolutionBox.SelectedIndex = 1;
        wiz.NextButton.OnClick();
        Application.Step(0);
        Console.WriteLine("wizard made " + wiz.IsOpen + " " + File.Exists(dir + "/proj/Made/Made.project") + " " + File.Exists(dir + "/proj/Made/Class1.cs") + " active " + Path.GetFileName(shell.Documents.Active!.Path) + " [" + shell.Message.Replace(dir, "D") + "]");

        shell.Documents.Close(shell.Documents.Active!);
        Directory.Delete(dir + "/proj/Made", true);
        shell.Explorer.Refresh();

        shell.FindInFiles();
        Console.WriteLine("search prompt " + shell.Prompt.IsOpen + " [" + shell.Prompt.Label + "]");
        shell.Prompt.Value = "RETURN";
        shell.Prompt.Accept();
        Console.WriteLine("search " + shell.Output.SearchTitle + " tab " + shell.Output.SelectedIndex + " first [" + shell.Output.Search[0].Text + "] msg [" + shell.Message + "]");
        shell.RunSearch("zzzz-not-there");
        Console.WriteLine("search none " + shell.Output.SearchTitle + " [" + shell.Output.Search[0].Text + "]");
        shell.RunSearch("return");
        shell.Output.Search.SelectedIndex = 0;
        shell.Output.Search.Focus();
        Key(Key.Enter, Modifiers.None);
        Console.WriteLine("search jump " + shell.Documents.Active!.Title + " line " + shell.ActiveView!.Editor.CurrentLine);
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

        // the check: the error is underlined; the text that is fixed in the editor (not saved) clears it
        shell.CheckNow(true);
        CodeEditor ed = shell.ActiveView!.Editor;
        Console.WriteLine("check [" + shell.Message + "] marks " + ed.MarkCount + " problems " + shell.Output.ProblemsTitle + " at line 4 " + (ed.DiagnosticAt(3, 24) != null));
        Document ad = shell.Documents.Active!;
        ad.Buffer.Replace(ad.Buffer.LineStart(3), ad.Buffer.LineLength(3), "    public int F() { return 1; }");
        shell.CheckNow(true);
        Console.WriteLine("check fixed [" + shell.Message + "] marks " + ed.MarkCount + " modified " + ad.Modified + " problems " + shell.Output.ProblemsTitle);
        ad.Buffer.Undo();
        ad.Save();

        // what the compiler says about the names: the tip of a name, F12 on a use goes to the declaration, the members after a point
        CodeEditor be = ed;
        string btext = ad.Text;
        int fAt = btext.IndexOf(".F()") + 1 - be.Buffer.LineStart(5);
        SemanticUse? fuse = be.UseAt(5, fAt);
        Console.WriteLine("semantic use " + (fuse != null) + " [" + (fuse == null ? "" : fuse.Text) + "]");
        be.GoTo(6, fAt + 1);
        shell.GoToDefinition();
        Console.WriteLine("semantic f12 " + shell.Documents.Active!.Title + " line " + be.CurrentLine);
        be.GoTo(6, fAt + 2);
        MemberList? ml = be.MemberQuery(be, be.Buffer.LineStart(5) + fAt);
        Console.WriteLine("semantic members " + (ml != null) + " [" + (ml == null ? "" : ml.Type + " has F " + (ml.Items.Count > 0 && ml.Items[0].Name == "F")) + "]");
        be.GoTo(1, 1);

        // go to definition: F12 on a name, a name that has none, the list of the symbols
        ed.GoTo(1, 1);
        shell.GoToDefinition();
        Console.WriteLine("f12 on using " + ed.CurrentLine + " [" + shell.Message + "]");
        ed.GoTo(4, 22);
        Console.WriteLine("word [" + ed.WordAtCaret + "]");
        ed.GoTo(1, 1);
        shell.FindSymbols("F");
        Console.WriteLine("symbol F " + ed.CurrentLine + ":" + ed.CurrentColumn);
        shell.FindSymbols("zzzq");
        Console.WriteLine("symbol none [" + shell.Message + "]");

        // while it is written: the check starts when the typing stops
        options.AutoCheck = true;
        shell.CheckDelay = 50;
        ad.Buffer.Replace(ad.Buffer.LineStart(3), ad.Buffer.LineLength(3), "    public int F() { return \"t\"; }");
        Application.Step(0);
        Console.WriteLine("auto before " + ed.MarkCount);
        Application.Step(300);
        Application.Step(0);
        Console.WriteLine("auto after " + ed.MarkCount + " checking " + shell.Checking);
        // the document is changed already: the next edit is checked too (not only the first one, and the save)
        ad.Buffer.Replace(ad.Buffer.LineStart(3), ad.Buffer.LineLength(3), "    public int F() { return 1; }");
        Application.Step(0);
        Application.Step(300);
        Application.Step(0);
        Console.WriteLine("auto again " + ed.MarkCount);
        ad.Buffer.Undo();
        ad.Buffer.Undo();
        options.AutoCheck = false;

        // the menu of the explorer: right click, new file, new folder, rename, delete
        string proj = dir + "/proj";
        Rectangle tb = shell.Explorer.Tree.AbsoluteBounds;
        Post(EventKind.MouseMove, tb.X + 30, tb.Y + 8, 0, 0, Modifiers.None);
        Post(EventKind.MouseDown, tb.X + 30, tb.Y + 8, 1, 1, Modifiers.None);
        Post(EventKind.MouseUp, tb.X + 30, tb.Y + 8, 1, 1, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("explorer menu " + W.HasPopup + " selected " + (shell.Explorer.Tree.SelectedPath != null));
        Key(Key.Escape, Modifiers.None);

        shell.NewFileIn(proj);
        Console.WriteLine("prompt " + shell.Prompt.IsOpen + " [" + shell.Prompt.Label + "]");
        shell.Prompt.Value = "fresh.cs";
        shell.Prompt.Accept();
        Console.WriteLine("new file " + File.Exists(proj + "/fresh.cs") + " " + shell.Documents.Active!.Title + " prompt " + shell.Prompt.IsOpen);

        Console.WriteLine("tab-follow " + (shell.Explorer.Tree.SelectedPath == proj + "/fresh.cs"));

        ask.Name = "bad:name";
        shell.NewFolderIn(proj);
        Console.WriteLine("bad folder name " + Directory.Exists(proj + "/bad:name"));
        ask.Name = "subdir";
        shell.NewFolderIn(proj);
        Console.WriteLine("new folder " + Directory.Exists(proj + "/subdir"));

        ask.Messages = "";
        shell.NewFileIn(proj);
        shell.Prompt.Value = "fresh.cs";
        shell.Prompt.Accept();
        shell.RenamePath(proj + "/fresh.cs");
        Console.WriteLine("messages " + ask.Messages + " prompt " + shell.Prompt.IsOpen);

        shell.Documents.Close(shell.Documents.Active!);
        shell.RenamePath(proj + "/fresh.cs");
        shell.Prompt.Value = "renamed.cs";
        shell.Prompt.Accept();
        Console.WriteLine("renamed " + File.Exists(proj + "/renamed.cs") + " " + File.Exists(proj + "/fresh.cs") + " " + (shell.Explorer.Tree.SelectedPath == proj + "/renamed.cs"));

        // a form and the files that go with it: one name for all, the end of each name stays, the class follows
        File.WriteAllText(proj + "/Win.form", "Window Win\n{\n}\n");
        File.WriteAllText(proj + "/Win.form.cs", "partial class Win { Win() { } }\n");
        File.WriteAllText(proj + "/Win.form.res", "resources Win { }\n");
        File.WriteAllText(proj + "/Other.cs", "class Other { Win w = new Win(); string Wine = \"Win\"; }\n");
        string planProblem;
        List<string[]> plan = FileFamily.Plan(proj + "/Win.form.cs", "Login.form.cs", out planProblem);
        Console.WriteLine("family plan " + plan.Count + " " + Path.GetFileName(plan[1][1]).Substring(5));
        shell.OpenFile(proj + "/Win.form.cs");
        shell.RenameTo(proj + "/Win.form", "Login.form");
        Console.WriteLine("family " + File.Exists(proj + "/Login.form") + " " + File.Exists(proj + "/Login.form.cs") + " " + File.Exists(proj + "/Win.form") + " " + File.Exists(proj + "/Win.form.res"));
        string code = File.ReadAllText(proj + "/Login.form.cs");
        Console.WriteLine("family class " + code.Contains("class Login") + " " + File.ReadAllText(proj + "/Login.form.res").Contains("resources Login") + " " + File.ReadAllText(proj + "/Other.cs").Contains("new Login()") + (File.ReadAllText(proj + "/Other.cs").Contains("Wine") ? "" : "?"));
        Directory.CreateDirectory(proj + "/oldDir");
        shell.RenameTo(proj + "/oldDir", "newDir");
        Console.WriteLine("family folder " + (Directory.Exists(proj + "/newDir") && !Directory.Exists(proj + "/oldDir")));

        ask.Yes = false;
        shell.DeletePath(proj + "/renamed.cs");
        Console.WriteLine("delete no " + File.Exists(proj + "/renamed.cs"));
        ask.Yes = true;
        shell.DeletePath(proj + "/renamed.cs");
        shell.DeletePath(proj + "/subdir");
        Console.WriteLine("delete yes " + File.Exists(proj + "/renamed.cs") + " " + Directory.Exists(proj + "/subdir"));

        // a file that is open (and changed) is closed by its deletion, after the question
        shell.NewFileIn(proj);
        shell.Prompt.Value = "doomed.cs";
        shell.Prompt.Accept();
        Document doomed = shell.Documents.Active!;
        doomed.Buffer.Insert(0, "// changed");
        Int32 openBefore = shell.Documents.Count;
        ask.Yes = false;
        shell.DeletePath(proj + "/doomed.cs");
        Console.WriteLine("delete open no " + File.Exists(proj + "/doomed.cs") + " " + (shell.Documents.Count == openBefore));
        ask.Yes = true;
        shell.DeletePath(proj + "/doomed.cs");
        Console.WriteLine("delete open yes " + File.Exists(proj + "/doomed.cs") + " " + (shell.Documents.Count == openBefore - 1) + " " + (shell.Documents.Count > 0 && shell.Documents.Active != doomed));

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
