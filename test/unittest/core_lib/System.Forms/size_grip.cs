/* EXPECT
grip 15 15 True
grip place 285 185
grip click True
grip off True
grip fixed False
grip frameless False
grip maximized True
grown 500 400
dock fill 0 0 500 400
anchor edit 10 10 480 20
anchor ok 410 365 80 25
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The grip at the lower right corner of a window that can be resized, and the controls of a window that follow its size (Dock and Anchor, when the window is resized).
class Program
{
    static Window W;

    static Void Post(EventKind k, Int32 a, Int32 b, Int32 c, Int32 d)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
    }

    static String Rect(Control c) => c.X + " " + c.Y + " " + c.Width + " " + c.Height;

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("size-grip", "null");

        W = new Window("grip", 300, 200);
        Rectangle g = W.GripBounds();
        Console.WriteLine("grip " + g.Width + " " + g.Height + " " + W.SizeGrip);
        Console.WriteLine("grip place " + g.X + " " + g.Y);

        Button b = new Button("b");
        b.SetBounds(0, 0, 300, 200);
        W.Controls.Add(b);
        int clicks = 0;
        b.Click += () => { clicks++; };
        Application.Step(0);

        // the click on the grip goes to the system (not to the control under it)
        Post(EventKind.MouseMove, 295, 195, 0, 0);
        Post(EventKind.MouseDown, 295, 195, 0, 1);
        Post(EventKind.MouseUp, 295, 195, 0, 1);
        Application.Step(0);
        Console.WriteLine("grip click " + (clicks == 0));

        W.SizeGrip = false;
        Console.WriteLine("grip off " + W.GripBounds().IsEmpty);
        Window fixedSize = new Window("fixed", 200, 100, WindowFlags.None);
        Console.WriteLine("grip fixed " + fixedSize.SizeGrip);
        Window frameless = new Window("pop", 200, 100, WindowFlags.Resizable | WindowFlags.NoFrame);
        Console.WriteLine("grip frameless " + frameless.SizeGrip);
        W.SizeGrip = true;
        W.NativeWindow.State = WindowState.Maximized;
        Console.WriteLine("grip maximized " + W.GripBounds().IsEmpty);
        W.NativeWindow.State = WindowState.Normal;

        // the window gets a new size: what is docked fills it, what is anchored keeps its distances to the edges
        Window f = new Window("layout", 300, 200);
        W = f;
        Panel fill = new Panel();
        fill.Dock = Dock.Fill;
        f.Controls.Add(fill);
        Panel edit = new Panel();
        edit.SetBounds(10, 10, 280, 20);
        edit.Anchor = Anchor.Left | Anchor.Top | Anchor.Right;
        fill.Controls.Add(edit);
        Panel ok = new Panel();
        ok.SetBounds(210, 165, 80, 25);
        ok.Anchor = Anchor.Right | Anchor.Bottom;
        fill.Controls.Add(ok);
        Application.Step(0);

        Post(EventKind.Resize, 500, 400, 0, 0);
        Application.Step(0);
        Console.WriteLine("grown " + f.Width + " " + f.Height);
        Console.WriteLine("dock fill " + Rect(fill));
        Console.WriteLine("anchor edit " + Rect(edit));
        Console.WriteLine("anchor ok " + Rect(ok));
    }
}
