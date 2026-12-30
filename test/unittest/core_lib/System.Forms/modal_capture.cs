/* EXPECT
inside capture False
dialog result OK
after click True
steps ok
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

class Dlg : Window
{
    public Button Ok;

    public Dlg(Window owner) : base("d", 300, 200, WindowFlags.Resizable | WindowFlags.NoMinimize, owner)
    {
        Ok = new Button("OK");
        Ok.SetBounds(10, 10, 80, 25);
        Ok.DialogResult = System.Forms.DialogResult.OK;
        Controls.Add(Ok);
    }
}

// A dialog that a Click of a button opens: the window of the button must have let go of the mouse (else the system gives it all the mouse input and the dialog gets none),
// and the OK button of the dialog that closes it by its click must not make an error in the window that is closed.
class Program
{
    static Void Post(Window w, EventKind k, Int32 x, Int32 y, Int32 button)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = w.Handle; e.A = x; e.B = y; e.C = button; e.D = 1; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("modal-capture", "null");

        Window main = new Window("main", 400, 300);
        Button open = new Button("Open");
        open.SetBounds(10, 10, 100, 30);
        main.Controls.Add(open);
        main.Show();
        Application.Step(0);

        DialogResult result = DialogResult.None;
        open.Click += () =>
        {
            Dlg d = new Dlg(main);
            Application.StartTimer(30, false, () =>
            {
                Console.WriteLine("inside capture " + main.HasMouseCapture);
                Rectangle b = d.Ok.AbsoluteBounds;
                Post(d, EventKind.MouseMove, b.X + 5, b.Y + 5, 0);
                Post(d, EventKind.MouseDown, b.X + 5, b.Y + 5, 0);
                Post(d, EventKind.MouseUp, b.X + 5, b.Y + 5, 0);
            });
            result = d.ShowDialog();
        };

        Post(main, EventKind.MouseMove, 20, 20, 0);
        Post(main, EventKind.MouseDown, 20, 20, 0);
        Post(main, EventKind.MouseUp, 20, 20, 0);
        Application.Step(0);
        Console.WriteLine("dialog result " + result);
        Console.WriteLine("after click " + (!main.HasMouseCapture));

        for (Int32 i = 0; i < 5; i++)
            Application.Step(20);
        Console.WriteLine("steps ok");
    }
}
