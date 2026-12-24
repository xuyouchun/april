/* EXPECT
file (New>(Project...,File),Open>(Project/Solution...,Folder...,File...),Add>(New Project...,Existing Project...,-,New Item...,Existing Item...,-,New Solution Folder),-,Close,Close Solution,-,Save,Save As...,Save All,-,Recent Files>((none)),Recent Projects and Solutions>((none)),-,Exit)
add enabled before False close False
opened /sol/S.solution 2 recent 1
add enabled after True close True
recent menu (D/sol/S.solution)
solution menu Build Solution,Rebuild Solution,-,Add>(New Project...,Existing Project...,-,New Solution Folder),-,Open Folder in File Explorer,Copy Full Path,-,Rename...
folder True
folder menu Add>(New Project...,Existing Project...,-,New Solution Folder),-,Remove,Rename...
inner True
folder twice [The folder exists already.|]
existing True projects 3
existing twice [The solution has the project a|]
renamed folder True False
project menu Build,Rebuild,-,Add>(New Item...,Existing Item...,New Folder,-,Reference...),Set as Startup Project,-,Open Folder in File Explorer,Copy Full Path,-,Remove,Rename...
startup before True 0
startup /sol/B/B.project saved True
item copied True
item made True
reference True
reference unknown [There is no project or library|]
deps menu Add Reference...
ref menu Remove
reference removed False
project renamed True import True
assemblies A,B,Cee | A | 0
project removed False projects 2
folder removed False False False
solution renamed True
wizard True
closed True False
open path True 2
recent after 1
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
    public string? Project;
    public string? OpenFile;
    public string Messages = "";
    public bool Yes = true;

    public override string? ChooseProjectFile(Window owner, string directory) => Project;
    public override string? ChooseOpenFile(Window owner, string directory) => OpenFile;
    public override bool Confirm(Window owner, string text) => Yes;
    public override void ShowMessage(Window owner, string text) { Messages += text.Substring(0, Math.Min(30, text.Length)) + "|"; }
}

// The solution in the shell: the File menu, the menus of the right button of the explorer, the files of the solution that they change.
class Program
{
    static IdeShell shell;
    static Scripted ask;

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

    static string Names(MenuItem menu)
    {
        string r = "";
        for (int i = 0; i < menu.Count; i++)
            r += (menu[i].IsSeparator ? "-" : menu[i].Text + (menu[i].Count > 0 ? ">" + Names(menu[i]) : "")) + (i < menu.Count - 1 ? "," : "");

        return r.Length > 0 && menu.Count > 0 && menu[0].Parent != null && menu[0].Parent.Parent != null ? "(" + r + ")" : r;
    }

    // Selects the node and opens the menu of the right button on it; the names of its items.
    static string Open(string path)
    {
        shell.Explorer.Tree.Select(path);
        shell.Explorer.Menu.Show(shell.Explorer.Tree, 4, 4);
        return Names(shell.Explorer.Menu.Items);
    }

    static void Click(string path, string text)
    {
        Open(path);
        MenuItem? item = Find(shell.Explorer.Menu.Items, text);
        if (item == null)
            throw new Exception("no item " + text);

        shell.Explorer.Menu.Close();
        item.PerformClick();
    }

    static void Answer(string value)
    {
        shell.Prompt.Value = value;
        shell.Prompt.Accept();
    }

    static string Text(string path) => File.ReadAllText(path).Replace("\r\n", "\n");

    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_solution_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/sol/A");
        Directory.CreateDirectory(dir + "/sol/B");
        Directory.CreateDirectory(dir + "/other/C");
        File.WriteAllText(dir + "/sol/S.solution", "<solution>\n    <name>S</name>\n    <projects>\n        <project>\n            <path>A/A.project</path>\n        </project>\n        <project>\n            <path>B/B.project</path>\n        </project>\n    </projects>\n</solution>\n");
        File.WriteAllText(dir + "/sol/A/A.project", "<project>\n    <name>A</name>\n    <type>console</type>\n    <files><file><path>*.cs</path></file></files>\n</project>\n");
        File.WriteAllText(dir + "/sol/A/a.cs", "class A { }\n");
        File.WriteAllText(dir + "/sol/B/B.project", "<project>\n    <name>B</name>\n    <type>library</type>\n    <files><file><path>*.cs</path></file></files>\n</project>\n");
        File.WriteAllText(dir + "/sol/B/b.cs", "class B { }\n");
        File.WriteAllText(dir + "/other/C/C.project", "<project>\n    <name>C</name>\n    <type>library</type>\n    <files><file><path>*.cs</path></file></files>\n</project>\n");
        File.WriteAllText(dir + "/other/C/c.cs", "class C { }\n");
        File.WriteAllText(dir + "/extra.cs", "class Extra { }\n");

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("ide-solution", "null");

        string settings = dir + "/home/settings.json";
        IdeOptions options = new IdeOptions(SettingsStore.Load(settings));
        ask = new Scripted();
        shell = new IdeShell(options, ask);
        shell.RunToolsInBackground = false;
        options.AutoCheck = false;
        Application.Step(0);

        string sol = dir + "/sol/S.solution";
        string projA = dir + "/sol/A/A.project";
        string projB = dir + "/sol/B/B.project";

        // the File menu
        MenuItem file = shell.Menu.Items[0];
        Console.WriteLine("file " + Names(file));
        Console.WriteLine("add enabled before " + Find(file, "New Solution Folder")!.Enabled + " close " + Find(file, "Close Solution")!.Enabled);

        shell.OpenSolution(sol);
        Console.WriteLine("opened " + shell.Workspace!.SolutionPath.Substring(dir.Length) + " " + shell.Workspace!.ProjectPaths.Count + " recent " + options.RecentFolders.Count);
        Console.WriteLine("add enabled after " + Find(file, "New Solution Folder")!.Enabled + " close " + Find(file, "Close Solution")!.Enabled);
        Console.WriteLine("recent menu " + Names(file[file.Count - 3]).Replace(dir, "D"));

        // the menus of the right button
        Console.WriteLine("solution menu " + Open(sol));
        shell.Explorer.Menu.Close();

        Click(sol, "New Solution Folder");
        Answer("Libs");
        Console.WriteLine("folder " + (Text(sol).Contains("<folders>") && Text(sol).Contains("<name>Libs</name>")));
        string folderPath = sol + "#folder/Libs";
        Console.WriteLine("folder menu " + Open(folderPath));
        shell.Explorer.Menu.Close();

        ask.Messages = "";
        Click(folderPath, "New Solution Folder");
        Answer("Inner");
        Console.WriteLine("inner " + Text(sol).Contains("<name>Inner</name>"));
        Click(folderPath, "New Solution Folder");
        Answer("Inner");
        Console.WriteLine("folder twice [" + ask.Messages + "]");

        ask.Project = dir + "/other/C/C.project";
        Click(folderPath, "Existing Project...");
        Console.WriteLine("existing " + Text(sol).Contains("../other/C/C.project") + " projects " + shell.Workspace!.ProjectPaths.Count);
        ask.Messages = "";
        Click(folderPath, "Existing Project...");
        Console.WriteLine("existing twice [" + ask.Messages + "]");

        Click(folderPath, "Rename...");
        Answer("Libraries");
        Console.WriteLine("renamed folder " + Text(sol).Contains("<name>Libraries</name>") + " " + Text(sol).Contains("<name>Libs</name>"));
        folderPath = sol + "#folder/Libraries";

        // a project
        Console.WriteLine("project menu " + Open(projA));
        shell.Explorer.Menu.Close();
        Console.WriteLine("startup before " + (shell.Workspace!.StartupPath.Length == 0) + " " + AprilTool.StartupAssembly.Length);
        Click(projB, "Set as Startup Project");
        Console.WriteLine("startup " + shell.Workspace!.StartupPath.Substring(dir.Length) + " saved " + (options.GetStartup(sol).Length > 0));

        ask.OpenFile = dir + "/extra.cs";
        Click(projA, "Existing Item...");
        Console.WriteLine("item copied " + File.Exists(dir + "/sol/A/extra.cs"));

        Click(projA, "New Item...");
        Answer("made.cs");
        Console.WriteLine("item made " + File.Exists(dir + "/sol/A/made.cs"));

        Click(projA, "Reference...");
        Answer("B");
        Console.WriteLine("reference " + Text(projA).Contains("<import>B</import>"));
        ask.Messages = "";
        Click(projA, "Reference...");
        Answer("NoSuch");
        Console.WriteLine("reference unknown [" + ask.Messages + "]");

        string deps = projA + "#deps";
        Console.WriteLine("deps menu " + Open(deps));
        shell.Explorer.Menu.Close();
        string refPath = projA + "#ref/B";
        Console.WriteLine("ref menu " + Open(refPath));
        shell.Explorer.Menu.Close();
        Click(refPath, "Remove");
        Console.WriteLine("reference removed " + Text(projA).Contains("<import>"));

        // rename a project: the others that import it follow
        Click(projA, "Reference...");
        Answer("C");
        Click(dir + "/other/C/C.project", "Rename...");
        Answer("Cee");
        Console.WriteLine("project renamed " + Text(dir + "/other/C/C.project").Contains("<name>Cee</name>") + " import " + Text(projA).Contains("<import>Cee</import>"));

        // assemblies of the targets (the rebuild clears their caches)
        Console.WriteLine("assemblies " + string.Join(",", BuildService.AssemblyNames(sol)) + " | " + string.Join(",", BuildService.AssemblyNames(projA)) + " | " + BuildService.AssemblyNames(dir + "/extra.cs").Length);

        // remove
        Click(dir + "/other/C/C.project", "Remove");
        Console.WriteLine("project removed " + Text(sol).Contains("C.project") + " projects " + shell.Workspace!.ProjectPaths.Count);
        Click(folderPath, "Remove");
        Console.WriteLine("folder removed " + Text(sol).Contains("Libraries") + " " + Text(sol).Contains("Inner") + " " + Text(sol).Contains("<folders>"));

        Click(sol, "Rename...");
        Answer("T");
        Console.WriteLine("solution renamed " + Text(sol).Contains("<name>T</name>"));

        // the wizard from the Add menu
        Click(sol, "New Project...");
        Console.WriteLine("wizard " + (shell.Wizard != null && shell.Wizard.IsOpen));

        shell.CloseSolution();
        Console.WriteLine("closed " + (shell.Workspace == null) + " " + Find(file, "New Solution Folder")!.Enabled);

        shell.OpenPath(sol);
        Console.WriteLine("open path " + (shell.Workspace != null) + " " + shell.Workspace!.ProjectPaths.Count);

        Console.WriteLine("recent after " + options.RecentFolders.Count);
        Directory.Delete(dir, true);
    }
}
