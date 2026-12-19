/* EXPECT
shortcut text [Ctrl+N] [Ctrl+Shift+O] [F5]
items 4 2 separator True
menu new 1
menu wrap 1 checked True
menu wrap again 2 checked False
separator and unknown ids do nothing 0
ctrl+N 2
N alone 2
ctrl+shift+O 1
ctrl+O 1
disabled 2
textbox keeps ctrl+A 0 selected [abc]
no menu, no shortcut
menu again 3
message 3 message|Editor|Save the changes?|3|4
message ok 1
open True [C:\src\a.cs] 1 file|Open|0|C# files|*.cs|All files|*.*|C:\src|
multiple True 2 [C:\src\b.cs]
cancelled False 0
save True [C:\out\x.txt] file||1|||x.txt
folder True [C:\proj]
*/

import System;
import System.Forms;

using System;
using System.Forms;
using System.Forms.Platform;

// The menu bar (the items, the commands, the shortcuts) and the dialogs on the backend without a screen.
class Program
{
    static Window W;

    static Void Post(EventKind k, int a, int b, int c, int d, Modifiers m)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = m;
        Host.PostEvent(e);
    }

    static Void Key(Key key, Modifiers m)
    {
        Post(EventKind.KeyDown, (int)key, 0, 0, 0, m);
        Post(EventKind.KeyUp, (int)key, 0, 0, 0, m);
        Application.Step(0);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("menus", "null");

        W = new Window("Menus", 400, 300);

        int newCount = 0, openCount = 0, exitCount = 0, wrapCount = 0;

        MenuBar bar = new MenuBar();
        MenuItem file = bar.Add("&File");
        MenuItem mNew = file.Add("&New", () => { newCount++; });
        mNew.SetShortcut(Platform.Key.N, Modifiers.Control);
        MenuItem mOpen = file.Add("&Open...", () => { openCount++; });
        mOpen.SetShortcut(Platform.Key.O, Modifiers.Control | Modifiers.Shift);
        file.AddSeparator();
        MenuItem mExit = file.Add("E&xit", () => { exitCount++; });
        MenuItem edit = bar.Add("&Edit");
        MenuItem wrap = edit.Add("&Word wrap", () => { wrapCount++; });
        wrap.CheckOnClick = true;
        MenuItem f5 = edit.Add("Run", () => { });
        f5.SetShortcut(Platform.Key.F5, Modifiers.None);

        W.MenuBar = bar;
        W.Show();
        Application.Step(0);

        Console.WriteLine("shortcut text [" + mNew.ShortcutText + "] [" + mOpen.ShortcutText + "] [" + f5.ShortcutText + "]");
        Console.WriteLine("items " + file.Count + " " + edit.Count + " separator " + file[2].IsSeparator);

        // the commands of the system: the ids are made in the order of the items (File 1, New 2, Open 3, - 4, Exit 5, Edit 6, Word wrap 7)
        Post(EventKind.Menu, 2, 0, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("menu new " + newCount);
        Post(EventKind.Menu, 7, 0, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("menu wrap " + wrapCount + " checked " + wrap.Checked);
        Post(EventKind.Menu, 7, 0, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("menu wrap again " + wrapCount + " checked " + wrap.Checked);
        Post(EventKind.Menu, 4, 0, 0, 0, Modifiers.None);
        Post(EventKind.Menu, 99, 0, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("separator and unknown ids do nothing " + exitCount);

        // the shortcuts
        Key(Platform.Key.N, Modifiers.Control);
        Console.WriteLine("ctrl+N " + newCount);
        Key(Platform.Key.N, Modifiers.None);
        Console.WriteLine("N alone " + newCount);
        Key(Platform.Key.O, Modifiers.Control | Modifiers.Shift);
        Console.WriteLine("ctrl+shift+O " + openCount);
        Key(Platform.Key.O, Modifiers.Control);
        Console.WriteLine("ctrl+O " + openCount);
        Key(Platform.Key.F5, Modifiers.None);
        mNew.Enabled = false;
        Key(Platform.Key.N, Modifiers.Control);
        Post(EventKind.Menu, 2, 0, 0, 0, Modifiers.None);
        Application.Step(0);
        Console.WriteLine("disabled " + newCount);
        mNew.Enabled = true;

        // a TextBox that uses a key keeps it
        TextBox box = new TextBox("abc");
        box.SetBounds(10, 10, 100, 24);
        W.Controls.Add(box);
        box.Focus();
        Application.Step(0);
        MenuItem selectAll = edit.Add("Select all");
        int selectCount = 0;
        selectAll.Click += () => { selectCount++; };
        selectAll.SetShortcut(Platform.Key.A, Modifiers.Control);
        Key(Platform.Key.A, Modifiers.Control);
        Console.WriteLine("textbox keeps ctrl+A " + selectCount + " selected [" + box.SelectedText + "]");

        // the menu can be taken away and put back
        W.MenuBar = null;
        Application.Step(0);
        Key(Platform.Key.F5, Modifiers.None);
        Console.WriteLine("no menu, no shortcut");
        W.MenuBar = bar;
        Application.Step(0);
        Key(Platform.Key.N, Modifiers.Control);
        Console.WriteLine("menu again " + newCount);

        // the dialogs
        Host.SetTestDialogAnswer(3, null);
        DialogResult r = MessageBox.Show(W, "Save the changes?", "Editor", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        Console.WriteLine("message " + (int)r + " " + Host.LastDialog.Replace("\t", "|"));

        Host.SetTestDialogAnswer(1, null);
        Console.WriteLine("message ok " + (int)MessageBox.Show("Hello"));

        Host.SetTestDialogAnswer(0, "C:\\src\\a.cs");
        OpenFileDialog open = new OpenFileDialog();
        open.Title = "Open";
        open.Filter = "C# files|*.cs|All files|*.*";
        open.InitialDirectory = "C:\\src";
        Console.WriteLine("open " + open.ShowDialog(W) + " [" + open.FileName + "] " + open.FileNames.Length + " " + Host.LastDialog.Replace("\t", "|"));

        Host.SetTestDialogAnswer(0, "C:\\src\\a.cs\nC:\\src\\b.cs");
        open.Multiselect = true;
        Console.WriteLine("multiple " + open.ShowDialog(W) + " " + open.FileNames.Length + " [" + open.FileNames[1] + "]");

        Host.SetTestDialogAnswer(0, null);
        Console.WriteLine("cancelled " + open.ShowDialog(W) + " " + open.FileNames.Length);

        Host.SetTestDialogAnswer(0, "C:\\out\\x.txt");
        SaveFileDialog save = new SaveFileDialog();
        save.FileName = "x.txt";
        Console.WriteLine("save " + save.ShowDialog(W) + " [" + save.FileName + "] " + Host.LastDialog.Replace("\t", "|"));

        Host.SetTestDialogAnswer(0, "C:\\proj");
        FolderBrowserDialog folder = new FolderBrowserDialog();
        Console.WriteLine("folder " + folder.ShowDialog(W) + " [" + folder.SelectedPath + "]");

        W.Close();
        Application.Shutdown();
    }
}
