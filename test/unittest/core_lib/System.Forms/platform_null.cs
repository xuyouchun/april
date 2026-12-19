/* EXPECT
init True
kind 0 screens 1
size 320x200 state 0
resize 400 300
paint
state 1 400x300
clip [line1|line2 ?] 14 True
timer True
no more events
key 65 ctrl True
mouse 10 20 button 1 clicks 2
wake True
cross-thread wake True
min size 300x200
presented
focus 1 True
close
disposed True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms.Platform;
using System.Threading;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("init " + Host.Initialize("test", "null"));
        Console.WriteLine("kind " + Host.Info.Kind + " screens " + Host.Screens.Length);

        NativeWindow w = new NativeWindow("Hello", 320, 200);
        Console.WriteLine("size " + w.ClientSize.Width + "x" + w.ClientSize.Height + " state " + (Int32)w.State);

        PlatformEvent e;
        w.SetClientSize(400, 300);
        w.Show();
        Host.NextEvent(100, out e);
        Console.WriteLine("resize " + e.A + " " + e.B);
        Host.NextEvent(100, out e);
        Console.WriteLine(e.Kind == EventKind.Paint ? "paint" : "?");
        Console.WriteLine("state " + (Int32)w.State + " " + w.ClientSize.Width + "x" + w.ClientSize.Height);

        Host.SetClipboardText("line1\nline2 \u4e2d\u6587");
        String clip = Host.GetClipboardText();
        Console.WriteLine("clip [" + clip.Replace("\n", "|").Replace("\u4e2d\u6587", "?") + "] " + clip.Length + " " + (clip[13] == '\u6587'));

        Int64 t = Host.StartTimer(20, false);
        Boolean got = Host.NextEvent(1000, out e);
        Console.WriteLine("timer " + (got && e.Kind == EventKind.Timer && e.Id == t));
        Console.WriteLine(Host.NextEvent(60, out e) ? "more events" : "no more events");

        PlatformEvent k = new PlatformEvent();
        k.Kind = EventKind.KeyDown; k.Window = w.Handle; k.A = (Int32)Key.A; k.Modifiers = Modifiers.Control;
        Host.PostEvent(k);
        Host.NextEvent(100, out e);
        Console.WriteLine("key " + e.A + " ctrl " + ((e.Modifiers & Modifiers.Control) != 0));

        PlatformEvent m = new PlatformEvent();
        m.Kind = EventKind.MouseDown; m.Window = w.Handle; m.A = 10; m.B = 20; m.C = (Int32)MouseButton.Right; m.D = 2;
        Host.PostEvent(m);
        Host.NextEvent(100, out e);
        Console.WriteLine("mouse " + e.A + " " + e.B + " button " + e.C + " clicks " + e.D);

        Host.Wake();
        Console.WriteLine("wake " + (Host.NextEvent(100, out e) && e.Kind == EventKind.Wake));

        Thread thread = new Thread(() => Host.Wake());
        thread.Start();
        Console.WriteLine("cross-thread wake " + (Host.NextEvent(2000, out e) && e.Kind == EventKind.Wake));
        thread.Join();

        w.SetMinClientSize(300, 200);
        w.SetClientSize(100, 100);
        Console.WriteLine("min size " + w.ClientSize.Width + "x" + w.ClientSize.Height);
        while (Host.NextEvent(20, out e)) { }

        Bitmap bmp = new Bitmap(400, 300);
        bmp.Clear(Color.CornflowerBlue);
        w.Present(bmp);
        w.Present(bmp, new Rectangle(10, 10, 50, 50));
        Console.WriteLine("presented");

        w.Focus();
        Host.NextEvent(100, out e);
        Console.WriteLine("focus " + e.A + " " + w.HasFocus);

        PlatformEvent c = new PlatformEvent();
        c.Kind = EventKind.Close; c.Window = w.Handle;
        Host.PostEvent(c);
        Host.NextEvent(100, out e);
        Console.WriteLine(e.Kind == EventKind.Close ? "close" : "?");

        w.Dispose();
        Console.WriteLine("disposed " + w.IsDisposed);
        Host.Shutdown();
    }
}
