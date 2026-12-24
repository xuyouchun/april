/* EXPECT
open True
add opens its items: second item (Existing) -> existing 1 closed True
left closes the items only True
escape closes: True
down down enter -> build 1 closed True
disabled is skipped: new 0 existing 2
checked and icon items stay one level: True
*/

import System;
import System.Forms;

using System;
using System.Forms;
using System.Forms.Platform;

// ContextMenu with items that have items: Right opens them, Left and Escape close them, Enter on an item ends all the menus.
class Program
{
    static Window W;

    static void Key(Key key)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = EventKind.KeyDown; e.Window = W.Handle; e.A = (int)key; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
        e = new PlatformEvent();
        e.Kind = EventKind.KeyUp; e.Window = W.Handle; e.A = (int)key; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
        Application.Step(0);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("submenu", "null");
        W = new Window("Submenu", 400, 300);
        Panel panel = new Panel();
        panel.Dock = System.Forms.Dock.Fill;
        W.Controls.Add(panel);
        Application.Step(0);

        int newCount = 0, existing = 0, build = 0;
        ContextMenu cm = new ContextMenu();
        MenuItem add = cm.Add("Add");
        MenuItem n = add.Add("New Project...", () => { newCount++; });
        add.Add("Existing Project...", () => { existing++; });
        add.AddSeparator();
        add.Add("New Folder", () => { });
        cm.AddSeparator();
        cm.Add("Build", () => { build++; });

        cm.Show(panel, 10, 10);
        Console.WriteLine("open " + W.HasPopup);

        // Down: Add; Right: its items open with the first one marked; Down: the second one; Enter
        Key(Key.Down);
        Key(Key.Right);
        Key(Key.Down);
        Key(Key.Enter);
        Console.WriteLine("add opens its items: second item (Existing) -> existing " + existing + " closed " + !W.HasPopup);

        cm.Show(panel, 10, 10);
        Key(Key.Down);
        Key(Key.Right);
        Key(Key.Left);
        Console.WriteLine("left closes the items only " + W.HasPopup);
        Key(Key.Escape);
        Console.WriteLine("escape closes: " + !W.HasPopup);

        cm.Show(panel, 10, 10);
        Key(Key.Down);
        Key(Key.Down);
        Key(Key.Enter);
        Console.WriteLine("down down enter -> build " + build + " closed " + !W.HasPopup);

        // a disabled item is skipped by the keys
        n.Enabled = false;
        cm.Show(panel, 10, 10);
        Key(Key.Down);
        Key(Key.Right);
        Key(Key.Enter);
        Console.WriteLine("disabled is skipped: new " + newCount + " existing " + existing);

        // a menu without sub items works as before
        ContextMenu flat = new ContextMenu();
        int hit = 0;
        flat.Add("One", () => { hit++; }).Checked = true;
        flat.Show(panel, 5, 5);
        Key(Key.Down);
        Key(Key.Enter);
        Console.WriteLine("checked and icon items stay one level: " + (hit == 1 && !W.HasPopup));
    }
}
