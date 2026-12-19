/* EXPECT
init True
system backend True
window True
scale ok True
resize 360 240
move 120 130
bounds 120 130 360 240
paint after invalidate: skipped (hidden)
timer True
wake True
posted key 83
present ok
screens ok True
destroyed True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms.Platform;

// The backend of the system: a window that is never shown (no flash on the screen), and no change of the clipboard.
class Program
{
    private static PlatformEvent Next(Int32 ms)
    {
        PlatformEvent e;
        // The events that the system sends on its own (focus, theme) are skipped.
        while (Host.NextEvent(ms, out e))
        {
            if (e.Kind != EventKind.Focus && e.Kind != EventKind.Theme && e.Kind != EventKind.Scale)
                return e;
        }

        return e;
    }

    [EntryPoint]
    public static void Main()
    {
        Boolean ok = Host.Initialize("test");
        Console.WriteLine("init " + ok);
        if (!ok) return;

        PlatformInfo info = Host.Info;
        Console.WriteLine("system backend " + (info.Kind != 0));

        NativeWindow w = new NativeWindow("Test", 300, 200, WindowFlags.Resizable, null);
        Console.WriteLine("window " + (w.Handle != 0));
        Console.WriteLine("scale ok " + (w.Scale >= 1.0f && w.Scale <= 4.0f));

        w.SetClientSize(360, 240);
        PlatformEvent e = Next(500);
        Console.WriteLine("resize " + e.A + " " + e.B);

        w.SetPosition(120, 130);
        e = Next(500);
        Console.WriteLine("move " + e.A + " " + e.B);

        Rectangle b = w.Bounds;
        Console.WriteLine("bounds " + b.X + " " + b.Y + " " + b.Width + " " + b.Height);
        Console.WriteLine("paint after invalidate: skipped (hidden)");

        Int64 t = Host.StartTimer(20, false);
        e = Next(1000);
        Console.WriteLine("timer " + (e.Kind == EventKind.Timer && e.Id == t));

        Host.Wake();
        e = Next(1000);
        Console.WriteLine("wake " + (e.Kind == EventKind.Wake));

        PlatformEvent k = new PlatformEvent();
        k.Kind = EventKind.KeyDown; k.Window = w.Handle; k.A = (Int32)Key.S;
        Host.PostEvent(k);
        e = Next(500);
        Console.WriteLine("posted key " + e.A);

        Bitmap bmp = new Bitmap(360, 240);
        bmp.Clear(Color.White);
        w.Present(bmp);
        w.Present(bmp, new Rectangle(5, 5, 20, 20));
        Console.WriteLine("present ok");

        ScreenInfo[] screens = Host.Screens;
        Console.WriteLine("screens ok " + (screens.Length >= 1 && screens[0].Width > 0));

        w.Dispose();
        Console.WriteLine("destroyed " + w.IsDisposed);
        Host.Shutdown();
    }
}
