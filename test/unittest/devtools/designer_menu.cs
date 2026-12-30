/* EXPECT
form Open Form Designer|View Code|Add Code File|-
res Open Resource Editor|View Code|Add Code File|-
code New File...
click form.designer 0
click code 0
click res.editor 0
*/

import System;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Explorer;
import April.Ide.Designer;

using System;
using System.IO;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Explorer;
using April.Ide.Designer;

// The menu of the right button on a file in the explorer has what the designer adds for .form and .res files, and nothing for the others.
class Program
{
    static String Items(ContextMenu menu, Int32 count)
    {
        String s = "";
        for (Int32 i = 0; i < count && i < menu.Items.Count; i++)
            s += (i > 0 ? "|" : "") + (menu.Items[i].IsSeparator ? "-" : menu.Items[i].Text);
        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("designer-menu", "null");
        FormDesigner.Register();

        String dir = Path.GetFullPath("april_menu_test");
        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/A.form", "form A : Window\n{\n}\n");
        File.WriteAllText(dir + "/R.res", "resources A\n{\n}\n");
        File.WriteAllText(dir + "/a.cs", "class A {}\n");

        Window w = new Window("Menu", 400, 300);
        ExplorerPanel explorer = new ExplorerPanel();
        explorer.Dock = System.Forms.Dock.Fill;
        w.Controls.Add(explorer);
        explorer.Load(WorkspaceModel.Open(dir));
        Application.Step(0);

        explorer.Tree.Select(dir + "/A.form");
        explorer.UpdateMenu();
        Console.WriteLine("form " + Items(explorer.Menu, 4));
        MenuItem designer = explorer.Menu.Items[0];
        MenuItem code = explorer.Menu.Items[1];

        explorer.Tree.Select(dir + "/R.res");
        explorer.UpdateMenu();
        Console.WriteLine("res " + Items(explorer.Menu, 4));
        MenuItem resources = explorer.Menu.Items[0];

        explorer.Tree.Select(dir + "/a.cs");
        explorer.UpdateMenu();
        Console.WriteLine("code " + Items(explorer.Menu, 1));

        String asked = "";
        EditorHost.Opener = (String path, String kind, Int32 line) => { asked = kind + " " + line + " " + path.EndsWith("A.form") + path.EndsWith("R.res"); };
        designer.PerformClick();
        Console.WriteLine("click " + asked.Substring(0, asked.IndexOf(' ')) + " " + 0);
        code.PerformClick();
        Console.WriteLine("click " + asked.Substring(0, asked.IndexOf(' ')) + " " + 0);
        resources.PerformClick();
        Console.WriteLine("click " + asked.Substring(0, asked.IndexOf(' ')) + " " + 0);
    }
}
