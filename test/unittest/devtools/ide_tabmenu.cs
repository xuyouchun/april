/* EXPECT
tabs a.cs< b.cs
right on b: context tab 1 selected b.cs
menu open True items Open Containing Folder,Copy Path enabled True,True
copy path True
clipboard ends with b.cs True
unsaved: enabled False,False
right on nothing: context tab -1
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Editor;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using April.DevTools.Controls;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;

// The menu of a document tab (the right button): where the file is, and its path.
class Program
{
    static Window W;

    static void Post(EventKind k, int a, int b, int c, int d)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
        Application.Step(0);
    }

    static string Titles(EditorTabs t)
    {
        string s = "";
        for (int i = 0; i < t.PageCount; i++)
            s += t.GetPage(i).Text + (i == t.SelectedIndex ? "<" : "") + " ";

        return s.Trim();
    }

    static void RightClick(int x, int y)
    {
        Post(EventKind.MouseMove, x, y, 0, 0);
        Post(EventKind.MouseDown, x, y, (int)MouseButton.Right, 1);
        Post(EventKind.MouseUp, x, y, (int)MouseButton.Right, 1);
    }

    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_tabmenu_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/a.cs", "class A { }\n");
        File.WriteAllText(dir + "/b.cs", "class B { }\n");

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("ide", "null");
        DockHost.AnimationMs = 0;
        W = new Window("Tab menu", 900, 500);

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/settings.json"));
        DocumentManager docs = new DocumentManager();
        EditorTabs tabs = new EditorTabs(docs, options);
        DockHost host = new DockHost(tabs);
        host.Dock = System.Forms.Dock.Fill;
        tabs.Attach(host);
        W.Controls.Add(host);
        Application.Step(0);

        Document a = docs.Open(dir + "/a.cs");
        Document b = docs.Open(dir + "/b.cs");
        docs.Active = a;
        Application.Step(0);
        Console.WriteLine("tabs " + Titles(tabs));

        // The right button on the second tab: it is the tab of the menu, and it is selected.
        Rectangle fb = tabs.AbsoluteBounds;
        int x = fb.X + 20 + 1 * 90, y = fb.Y + 8;
        RightClick(x, y);
        Console.WriteLine("right on b: context tab " + tabs.ContextTab + " selected " + docs.Active!.Title);

        ContextMenu menu = tabs.ContextMenu!;
        Console.WriteLine("menu open " + menu.IsOpen + " items " + menu.Items[0].Text + "," + menu.Items[1].Text + " enabled " + menu.Items[0].Enabled + "," + menu.Items[1].Enabled);

        menu.Items[1].PerformClick();
        Console.WriteLine("copy path " + (Host.GetClipboardText() != null));
        string text = Host.GetClipboardText()!;
        Console.WriteLine("clipboard ends with b.cs " + (text.EndsWith("b.cs")));
        menu.Close();

        // A document that is not saved has no file: nothing to show or copy.
        Document untitled = docs.New();
        Application.Step(0);
        RightClick(fb.X + 20 + 2 * 90, fb.Y + 8);
        Console.WriteLine("unsaved: enabled " + menu.Items[0].Enabled + "," + menu.Items[1].Enabled);
        menu.Close();

        // The right button where there is no tab.
        RightClick(fb.X + fb.Width - 20, fb.Y + 8);
        Console.WriteLine("right on nothing: context tab " + tabs.ContextTab);
        menu.Close();

        Directory.Delete(dir, true);
    }
}
