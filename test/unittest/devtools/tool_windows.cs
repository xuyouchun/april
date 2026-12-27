/* EXPECT
panel True shown True
menu True checked True
hide False checked False
command True
active none False
active page True
saved layout no tool: False
backfill True
*/

import System;
import System.Forms;
import April.DevTools.Processes;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Editor;
import April.Ide.Shell;

using System;
using System.Collections;
using System.IO;
using System.Forms;
using April.DevTools.Processes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Shell;

// A library registers a tool window: the shell makes the panel, lists it in the View menu, and puts it in a layout that was saved before.
class Program
{
    static MenuItem? Find(IdeShell shell, String text)
    {
        for (Int32 i = 0; i < shell.Menu.Items.Count; i++)
        {
            MenuItem top = shell.Menu.Items[i];
            if (top.Text != "View")
                continue;

            for (Int32 k = 0; k < top.Count; k++)
                if (top[k].Text == text)
                    return top[k];
        }

        return null;
    }

    [EntryPoint]
    public static void Main()
    {
        String dir = PathUtil.Normalize(Path.GetFullPath("april_tool_windows_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("tool-windows", "null");

        Label content = new Label("hello");
        ToolWindowKind kind = new ToolWindowKind("sample", "Sample");
        kind.Create = () => content;
        ToolWindows.Add(kind);

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/home/settings.json"));
        IdeShell shell = new IdeShell(options, new ShellDialogs());
        shell.RunToolsInBackground = false;
        Application.Step(0);

        DockPanel? panel = shell.ToolPanel("sample");
        Console.WriteLine("panel " + (panel != null) + " shown " + shell.Docking.IsShown(panel!));

        MenuItem? item = Find(shell, "Sample");
        Console.WriteLine("menu " + (item != null) + " checked " + (item != null && item.Checked));

        shell.Commands.Execute("view.sample");
        Console.WriteLine("hide " + shell.Docking.IsShown(panel!) + " checked " + (item != null && item.Checked));
        shell.Commands.Execute("view.sample");
        Console.WriteLine("command " + shell.Docking.IsShown(panel!));

        // the control of the active tab is told to the libraries
        Int32 told = 0;
        EditorHost.ActiveChanged += () => { told++; };
        Console.WriteLine("active none " + (EditorHost.Active != null));
        File.WriteAllText(dir + "/a.cs", "class A {}\n");
        shell.OpenFile(dir + "/a.cs");
        Console.WriteLine("active page " + (EditorHost.Active != null && told > 0));

        // a layout that was saved without the window: it is put in
        String saved = shell.Docking.Serialize();
        String without = saved.Replace("sample", "other");
        Console.WriteLine("saved layout no tool: " + (without.IndexOf("sample") >= 0));
        options.SaveDockLayout(without);
        IdeShell second = new IdeShell(options, new ShellDialogs());
        second.RunToolsInBackground = false;
        Console.WriteLine("backfill " + second.Docking.IsShown(second.ToolPanel("sample")!));
    }
}
