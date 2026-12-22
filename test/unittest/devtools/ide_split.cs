/* EXPECT
start 1 1: a.cs< b.json c.txt
drag b to the right of the documents 2 1: a.cs c.txt< 2: b.json<
active b.json group of b True
drag c to the middle of the second group 2 1: a.cs< 2: b.json c.txt<
click in the first group a.cs
closing the last tab of the second group 2
closed 1 1: a.cs<
text D|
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

// The groups of document tabs: a tab dragged to the side of a group of documents makes a new group, to the middle moves it.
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

    static string Groups(DockHost host)
    {
        List<DockGroupNode> list = host.Layout.DocumentGroups();
        string s = list.Count + "";
        for (int i = 0; i < list.Count; i++)
        {
            EditorTabs t = (EditorTabs)list[i].Document!;
            s += " " + (i + 1) + ": " + Titles(t);
        }

        return s;
    }

    // Drags the tab (index) of a group to the button of the compass of another group (position: 0 middle, 1 left, 2 right, 3 top, 4 bottom).
    static void DragTab(EditorTabs src, int index, EditorTabs to, int position)
    {
        Rectangle fb = src.AbsoluteBounds;
        int x = fb.X + 20 + index * 90, y = fb.Y + 8;
        Post(EventKind.MouseMove, x, y, 0, 0);
        Post(EventKind.MouseDown, x, y, 0, 1);
        Post(EventKind.MouseMove, x + 10, y + 20, 0, 0);

        Rectangle tb = to.AbsoluteBounds;
        int step = W.Theme.Px(32) + W.Theme.Px(4);
        int cx = tb.X + tb.Width / 2, cy = tb.Y + tb.Height / 2;
        int px = cx + (position == 1 ? -step : (position == 2 ? step : 0)), py = cy + (position == 3 ? -step : (position == 4 ? step : 0));
        Post(EventKind.MouseMove, px, py, 0, 0);
        Post(EventKind.MouseUp, px, py, 0, 1);
    }

    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_split_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/a.cs", "class A { }\n");
        File.WriteAllText(dir + "/b.json", "{ }\n");
        File.WriteAllText(dir + "/c.txt", "text\n");

        Theme.UseBuiltinFont = true;
        TextBox.CaretBlink = false;
        Application.SetDarkMode(false);
        Application.Initialize("ide", "null");
        DockHost.AnimationMs = 0;
        W = new Window("Split", 900, 500);

        IdeOptions options = new IdeOptions(SettingsStore.Load(dir + "/settings.json"));
        DocumentManager docs = new DocumentManager();
        EditorTabs tabs = new EditorTabs(docs, options);
        DockHost host = new DockHost(tabs);
        host.Dock = System.Forms.Dock.Fill;
        tabs.Attach(host);
        W.Controls.Add(host);
        Application.Step(0);

        Document a = docs.Open(dir + "/a.cs");
        Document b = docs.Open(dir + "/b.json");
        Document c = docs.Open(dir + "/c.txt");
        docs.Active = a;
        Application.Step(0);
        Console.WriteLine("start " + Groups(host));

        // The second tab goes to the right of the documents.
        DragTab(tabs, 1, tabs, 2);
        Console.WriteLine("drag b to the right of the documents " + Groups(host));
        EditorTabs second = (EditorTabs)host.Layout.DocumentGroups()[1].Document!;
        Console.WriteLine("active " + docs.Active!.Title + " group of b " + (tabs.GroupOf(b) == second));

        // The tab c of the first group goes to the middle of the second one.
        DragTab(tabs, 1, second, 0);
        Console.WriteLine("drag c to the middle of the second group " + Groups(host));

        // The focus in an editor of the first group makes its document the active one.
        tabs.ViewOf(a)!.FocusEditor();
        Application.Step(0);
        Console.WriteLine("click in the first group " + docs.Active!.Title);

        // The documents of the second group close: the group goes.
        docs.Close(b);
        Console.WriteLine("closing the last tab of the second group " + host.Layout.DocumentGroups().Count);
        docs.Close(c);
        Console.WriteLine("closed " + Groups(host));
        Console.WriteLine("text " + host.Layout.Serialize());
        Application.Shutdown();
        Directory.Delete(dir, true);
    }
}
