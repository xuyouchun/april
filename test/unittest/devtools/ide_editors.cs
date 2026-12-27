/* EXPECT
double-click 1 [MainForm.form [Design]]
view-code 2 [MainForm.form [Design]|MainForm.form]
active-view True
properties True
location code 23 True
close-tab 1 1
reopen-design 2
res 1 [F.form.res [Resources]]
cs 1 [a.cs]
session MainForm.form,MainForm.form|code,F.form.res,a.cs
restored 2 [MainForm.form [Design]|MainForm.form]
*/

import System;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Processes;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Editor;
import April.Ide.Designer;
import April.Ide.Shell;

using System;
using System.Collections;
using System.IO;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Processes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Designer;
using April.Ide.Shell;

// In the shell: a double click on a form opens the designer, View Code opens a second tab of the same document, and the session remembers the tabs.
class Program
{
    static String Titles(IdeShell shell, Document d)
    {
        List<EditorPage> pages = shell.Tabs.PagesOf(d);
        String s = "";
        for (Int32 i = 0; i < pages.Count; i++)
            s += (i > 0 ? "|" : "") + shell.Tabs.TitleOf(pages[i]);
        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        String dir = PathUtil.Normalize(Path.GetFullPath("april_ide_editors_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/MainForm.form", "form MainForm : Window\n{\n    title: \"x\"\n    Label a (text: \"A\")\n}\n");
        File.WriteAllText(dir + "/F.form.res", "resources F\n{\n}\n");
        File.WriteAllText(dir + "/a.cs", "class A {}\n");

        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("ide-editors", "null");
        FormDesigner.Register();

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/home/settings.json"));
        IdeShell shell = new IdeShell(options, new ShellDialogs());
        shell.RunToolsInBackground = false;
        options.AutoCheck = false;
        Application.Step(0);

        Document form = shell.OpenFile(dir + "/MainForm.form")!;
        Console.WriteLine("double-click " + shell.Tabs.PagesOf(form).Count + " [" + Titles(shell, form) + "]");

        // View Code: through the host, as the menu of the right button does
        EditorHost.Open(dir + "/MainForm.form", EditorKinds.Code, 0);
        Console.WriteLine("view-code " + shell.Tabs.PagesOf(form).Count + " [" + Titles(shell, form) + "]");
        Console.WriteLine("active-view " + (shell.Tabs.ActiveView != null));

        // the designer tab is the one that the property editor follows
        shell.Tabs.Show(form, "form.designer");
        Console.WriteLine("properties " + (PropertyHub.Current != null));

        // the place of a diagnostic is a place of the code
        Diagnostic place = new Diagnostic();
        place.Path = dir + "/MainForm.form";
        place.Line = 2;
        place.Column = 1;
        shell.OpenLocation(place);
        Console.WriteLine("location " + shell.Tabs.ActivePage!.Kind + " " + shell.ActiveView!.Editor.CaretPosition + " " + (shell.ActiveView != null));

        // the x of the tab of the code: the designer stays
        shell.Tabs.ClosePage(shell.Tabs.ActivePage!);
        Console.WriteLine("close-tab " + shell.Tabs.PagesOf(form).Count + " " + shell.Documents.Count);
        shell.OpenFileWith(dir + "/MainForm.form", "code");
        shell.OpenFile(dir + "/MainForm.form");
        Console.WriteLine("reopen-design " + shell.Tabs.PagesOf(form).Count);

        // the other files
        Document res = shell.OpenFile(dir + "/F.form.res")!;
        Console.WriteLine("res " + shell.Tabs.PagesOf(res).Count + " [" + Titles(shell, res) + "]");
        Document cs = shell.OpenFile(dir + "/a.cs")!;
        Console.WriteLine("cs " + shell.Tabs.PagesOf(cs).Count + " [" + Titles(shell, cs) + "]");

        // the session has the tabs: a path for the kind that the file opens by default, `path|kind` for the others
        shell.Window.Close();
        String saved = "";
        for (Int32 i = 0; i < options.SessionFiles.Length; i++)
            saved += (i > 0 ? "," : "") + options.SessionFiles[i].Replace(dir + "/", "");
        Console.WriteLine("session " + saved);

        IdeShell second = new IdeShell(new IdeOptions(SettingsStore.Load(dir + "/home/settings.json")), new ShellDialogs());
        second.RunToolsInBackground = false;
        second.RestoreSession();
        Document back = second.Documents.Find(dir + "/MainForm.form")!;
        Console.WriteLine("restored " + second.Tabs.PagesOf(back).Count + " [" + Titles(second, back) + "]");
    }
}
