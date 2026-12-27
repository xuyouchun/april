/* EXPECT
open a.cs csharp False lines 3 eol True untitled False
edit True changes 1 undo True
disk False
saved False crlf // yRN// xRNint a;RNint b;RN False
undo modified True
reload False 5 False
untitled Untitled 3 True True text
untitled save throws True
saveas new.json False json hello 1
manager 2 True True 1
new Untitled 1 Untitled 2 4 True
modified 2 saveall 1 1 yplain
close last -> Untitled 1
close first -> b.txt 2
all closed 0 True
log +a.cs active +b.txt active active +Untitled 1 active +Untitled 2 active -Untitled 2 active active -a.cs active -b.txt active -Untitled 1 active
commands 3 Ctrl+S 0
execute True False 1
disabled False 1 False
key True False 11
keys 2 Ctrl+Alt+S [] False True 12
reset Ctrl+S Ctrl+F
duplicate throws True
workspace april_ide_core_test 1 [] True 6
two projects 2 []
solution True 1 True True
target True [] True [] True
outside True inside True
member True loose True
defaults light 4 True True True light 0
reloaded dark dark 16 1 2 C:/b.cs C:/work
session C:/work 2 C:/work/b.cs C:/work/b.cs
default path True
*/

import System;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;

using System;
using System.Collections;
using System.Forms.Platform;
using System.IO;
using System.Text.Json.Nodes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;

// The core of the IDE (no window): documents, the manager, commands and keys, the workspace, the build target, the options and the session.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_core_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/sub");
        File.WriteAllText(dir + "/a.cs", "int a;\r\nint b;\r\n");
        File.WriteAllText(dir + "/b.txt", "plain");

        // a document
        Document d = Document.Open(dir + "/a.cs");
        int changes = 0;
        d.Changed += () => { changes++; };
        Console.WriteLine("open " + d.Title + " " + d.Language.Name + " " + d.Modified + " lines " + d.Buffer.LineCount + " eol " + (d.LineEnding == "\r\n") + " untitled " + d.IsUntitled);
        d.Buffer.Insert(0, "// x\n");
        d.Buffer.Insert(0, "// y\n");
        Console.WriteLine("edit " + d.Modified + " changes " + changes + " undo " + d.Buffer.CanUndo);
        Console.WriteLine("disk " + d.ChangedOnDisk);
        d.Save();
        Console.WriteLine("saved " + d.Modified + " crlf " + File.ReadAllText(dir + "/a.cs").Replace("\r", "R").Replace("\n", "N") + " " + d.ChangedOnDisk);
        d.Buffer.Undo();
        Console.WriteLine("undo modified " + d.Modified);
        d.Reload();
        Console.WriteLine("reload " + d.Modified + " " + d.Buffer.LineCount + " " + d.Buffer.CanUndo);

        Document u = Document.CreateUntitled(3);
        u.Buffer.Insert(0, "hello");
        Console.WriteLine("untitled " + u.Title + " " + u.IsUntitled + " " + u.Modified + " " + u.Language.Name);
        bool threw = false;
        try { u.Save(); } catch (InvalidOperationException) { threw = true; }
        Console.WriteLine("untitled save throws " + threw);
        u.SaveAs(dir + "/sub/new.json");
        Console.WriteLine("saveas " + u.Title + " " + u.Modified + " " + u.Language.Name + " " + File.ReadAllText(dir + "/sub/new.json") + " " + u.LineEnding.Length);

        // the manager
        DocumentManager m = new DocumentManager();
        string log = "";
        m.Opened += (Document x) => { log += "+" + x.Title + " "; };
        m.Closed += (Document x) => { log += "-" + x.Title + " "; };
        m.ActiveChanged += () => { log += "active "; };
        Document a = m.Open(dir + "/a.cs");
        Document b = m.Open(dir + "/b.txt");
        Document again = m.Open(dir + "/A.CS");
        Console.WriteLine("manager " + m.Count + " " + (again == a) + " " + (m.Active == a) + " " + m.IndexOf(b));
        Document n1 = m.New();
        Document n2 = m.New();
        Console.WriteLine("new " + n1.Title + " " + n2.Title + " " + m.Count + " " + (m.Active == n2));
        n1.Buffer.Insert(0, "x");
        b.Buffer.Insert(0, "y");
        Console.WriteLine("modified " + m.ModifiedDocuments().Count + " saveall " + m.SaveAll() + " " + m.ModifiedDocuments().Count + " " + File.ReadAllText(dir + "/b.txt"));
        m.Close(n2);
        Console.WriteLine("close last -> " + m.Active!.Title);
        m.Active = a;
        m.Close(a);
        Console.WriteLine("close first -> " + m.Active!.Title + " " + m.Count);
        m.Close(b); m.Close(n1);
        Console.WriteLine("all closed " + m.Count + " " + (m.Active == null));
        Console.WriteLine("log " + log.Trim());

        // commands
        CommandRegistry c = new CommandRegistry();
        int saved = 0;
        bool can = true;
        c.Register("file.save", "Save", "Ctrl+S", () => { saved++; }, () => can);
        c.Register("file.open", "Open", "Ctrl+O", () => { saved += 10; });
        c.Register("edit.find", "Find", "Ctrl+F", () => { saved += 100; });
        Console.WriteLine("commands " + c.Count + " " + c.KeyOf("file.save") + " " + c.KeyOf("nope").Length);
        Console.WriteLine("execute " + c.Execute("file.save") + " " + c.Execute("nope") + " " + saved);
        can = false;
        Console.WriteLine("disabled " + c.Execute("file.save") + " " + saved + " " + c.Find("file.save")!.Enabled);
        can = true;
        Console.WriteLine("key " + c.ExecuteKey(Key.O, Modifiers.Control) + " " + c.ExecuteKey(Key.O, Modifiers.None) + " " + saved);
        int changed = c.ApplyKeys(JsonNode.Parse("{\"file.save\":\"Ctrl+Alt+S\",\"edit.find\":\"\",\"unknown\":\"F1\",\"file.open\":\"junk+\"}")!.AsObject());
        Console.WriteLine("keys " + changed + " " + c.KeyOf("file.save") + " [" + c.KeyOf("edit.find") + "] " + c.ExecuteKey(Key.S, Modifiers.Control) + " " + c.ExecuteKey(Key.S, Modifiers.Control | Modifiers.Alt) + " " + saved);
        c.ResetKeys();
        Console.WriteLine("reset " + c.KeyOf("file.save") + " " + c.KeyOf("edit.find"));
        threw = false;
        try { c.Register("file.save", "x", "", () => { }); } catch (ArgumentException) { threw = true; }
        Console.WriteLine("duplicate throws " + threw);

        // the workspace and the build target
        File.WriteAllText(dir + "/Main.project", "<project><name>Main</name><files><file><path>*.cs</path></file></files></project>");
        WorkspaceModel w = WorkspaceModel.Open(dir);
        Console.WriteLine("workspace " + w.Name + " " + w.ProjectPaths.Count + " [" + w.SolutionPath + "] " + (w.MainTarget == dir + "/Main.project") + " " + w.Tree.Count);
        File.WriteAllText(dir + "/Two.project", "<project><name>Two</name></project>");
        w.Refresh();
        Console.WriteLine("two projects " + w.ProjectPaths.Count + " [" + w.MainTarget + "]");
        File.WriteAllText(dir + "/All.solution", "<solution><name>All</name><projects><project><path>sub/Other.project</path></project></projects></solution>");
        w.Refresh();
        Console.WriteLine("solution " + (w.SolutionPath == dir + "/All.solution") + " " + w.ProjectPaths.Count + " " + (w.ProjectPaths[0] == dir + "/sub/Other.project") + " " + (w.MainTarget == w.SolutionPath));

        Document cs = Document.Open(dir + "/a.cs");
        Document txt = Document.Open(dir + "/b.txt");
        Console.WriteLine("target " + (BuildService.ChooseTarget(w, null) == w.SolutionPath) + " [" + BuildService.ChooseTarget(null, txt) + "] " + (BuildService.ChooseTarget(null, cs) == cs.Path) + " [" + BuildService.ChooseTarget(null, Document.CreateUntitled(1)) + "] " + (BuildService.OutputDirectory(dir + "/a.cs") == dir + "/bin"));

        // a file that is not in the workspace is built by itself (not the solution of the workspace)
        string other = dir + "_other";
        Directory.CreateDirectory(other);
        File.WriteAllText(other + "/o.cs", "class O { }\n");
        Document outside = Document.Open(other + "/o.cs");
        Console.WriteLine("outside " + (BuildService.ChooseTarget(w, outside) == outside.Path) + " inside " + (BuildService.ChooseTarget(w, cs) == cs.Path));
        Directory.Delete(other, true);

        // a file of a project builds the whole solution; a file of the folder that no project has is built by itself
        Directory.CreateDirectory(dir + "/sub");
        File.WriteAllText(dir + "/sub/s.cs", "class S { }\n");
        Document member = Document.Open(dir + "/sub/s.cs");
        Console.WriteLine("member " + (BuildService.ChooseTarget(w, member) == w.SolutionPath) + " loose " + (BuildService.ChooseTarget(w, cs) == cs.Path));

        // the options and the session
        string settings = dir + "/home/settings.json";
        IdeOptions o = new IdeOptions(SettingsStore.Load(settings));
        Console.WriteLine("defaults " + o.Theme + " " + o.TabSize + " " + o.UseSpaces + " " + o.ShowLineNumbers + " " + o.AutoComplete + " " + o.Scheme.Name + " " + o.Keys.Count);
        o.Theme = "dark";
        o.TabSize = 99;
        o.Store.Put("keys", JsonNode.Parse("{\"file.save\":\"F2\"}"));
        o.RecentFiles.Add("C:/a.cs");
        o.RecentFiles.Add("C:/b.cs");
        o.RecentFolders.Add("C:/work");
        o.SaveSession("C:/work", new string[] { "C:/work/a.cs", "C:/work/b.cs" }, "C:/work/b.cs");
        o.Save();

        IdeOptions p = new IdeOptions(SettingsStore.Load(settings));
        Console.WriteLine("reloaded " + p.Theme + " " + p.Scheme.Name + " " + p.TabSize + " " + p.Keys.Count + " " + p.RecentFiles.Count + " " + p.RecentFiles[0] + " " + p.RecentFolders[0]);
        Console.WriteLine("session " + p.SessionFolder + " " + p.SessionFiles.Length + " " + p.SessionFiles[1] + " " + p.SessionActive);
        Console.WriteLine("default path " + IdeOptions.DefaultPath().EndsWith("/.april-ide/settings.json"));

        Directory.Delete(dir, true);
    }
}
