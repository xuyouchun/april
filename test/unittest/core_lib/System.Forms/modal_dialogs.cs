/* EXPECT
modal before True
color True 0 255 128 | modal gone True
color cancel False 255 0 0
color closed False
font True 20 True False
font cancel False 14
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The modal window (Window.ShowDialog) and the dialogs of a color and of a font that are made on it: the loop runs inside ShowDialog, the test drives the dialog from a timer.
class Program
{
    static TextBox FindText(Control parent)
    {
        for (Int32 i = 0; i < parent.Controls.Count; i++)
            if (parent.Controls[i] is TextBox)
                return (TextBox)parent.Controls[i];

        throw new Exception("no text box");
    }

    static NumericUpDown FindNumber(Control parent)
    {
        for (Int32 i = 0; i < parent.Controls.Count; i++)
            if (parent.Controls[i] is NumericUpDown)
                return (NumericUpDown)parent.Controls[i];

        throw new Exception("no number");
    }

    static CheckBox FindCheck(Control parent)
    {
        for (Int32 i = 0; i < parent.Controls.Count; i++)
            if (parent.Controls[i] is CheckBox)
                return (CheckBox)parent.Controls[i];

        throw new Exception("no check");
    }

    static Button PressButton(Window w, String text)
    {
        for (Int32 i = 0; i < w.Controls.Count; i++)
        {
            Button? b = w.Controls[i] as Button;
            if (b != null && b.Text == text)
                return b;
        }

        throw new Exception("no button " + text);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("modal", "null");

        Window owner = new Window("owner", 300, 200);
        owner.Show();

        ColorDialog cd = new ColorDialog();
        cd.Color = Color.Red;

        Application.StartTimer(30, false, () =>
        {
            Window w = Application.ModalWindow!;
            Console.Write("modal before " + (w != null) + "\n");
            TextBox hex = FindText(w);
            hex.Text = "#00FF80";
            hex.OnKeyDown(new KeyEvent(Key.Enter, Modifiers.None, false));
            PressButton(w, "OK").OnClick();
        });
        Boolean ok = cd.ShowDialog(owner);
        Console.WriteLine("color " + ok + " " + cd.Color.R + " " + cd.Color.G + " " + cd.Color.B + " | modal gone " + (Application.ModalWindow == null));

        cd.Color = Color.Red;
        Application.StartTimer(30, false, () =>
        {
            Window w = Application.ModalWindow!;
            FindText(w).Text = "#123456";
            PressButton(w, "Cancel").OnClick();
        });
        Boolean ok2 = cd.ShowDialog(owner);
        Console.WriteLine("color cancel " + ok2 + " " + cd.Color.R + " " + cd.Color.G + " " + cd.Color.B);

        Application.StartTimer(30, false, () => { Application.ModalWindow!.Close(); });
        Console.WriteLine("color closed " + cd.ShowDialog(owner));

        FontDialog fd = new FontDialog();
        fd.Size = 14;
        Application.StartTimer(30, false, () =>
        {
            Window w = Application.ModalWindow!;
            FindNumber(w).Value = 20;
            FindCheck(w).Checked = true;
            PressButton(w, "OK").OnClick();
        });
        Boolean f1 = fd.ShowDialog(owner);
        Console.WriteLine("font " + f1 + " " + fd.Size + " " + fd.Bold + " " + fd.Italic);

        fd.Size = 14;
        fd.Bold = false;
        Application.StartTimer(30, false, () =>
        {
            Window w = Application.ModalWindow!;
            FindNumber(w).Value = 30;
            PressButton(w, "Cancel").OnClick();
        });
        Boolean f2 = fd.ShowDialog(owner);
        Console.WriteLine("font cancel " + f2 + " " + fd.Size);
    }
}
