// Draws the docking of System.Forms to PNG files (no OS window, no input from the mouse): the layout, a drag over the compass, and the layout after the drop.
//
//     april run tools/dock_preview.cs bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -- out-prefix
//     (writes out-prefix-1.png ... -5.png: the layout, a drag, the drop, the strips, a panel out of its strip)

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using System.Forms.Platform;

class DockPreview
{
    static Window W;

    static void Post(EventKind k, Int32 a, Int32 b, Int32 c, Int32 d)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
        Application.Step(0);
    }

    static DockPanel Panel(String id, String title, IconKind icon, String text)
    {
        Label l = new Label(text);
        l.Dock = System.Forms.Dock.Top;
        DockPanel p = new DockPanel(id, title, l);
        p.Icon = icon;
        return p;
    }

    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        String prefix = args.Length > 0 ? args[0] : "dock";
        Application.SetDarkMode(false);
        Application.Initialize("dockpreview", "null");
        DockHost.AnimationMs = 0;
        W = new Window("Dock", 900, 560);

        Panel doc = new Panel();
        doc.BackColor = Color.FromArgb(250, 250, 250);
        DockHost host = new DockHost(doc);
        host.Dock = System.Forms.Dock.Fill;
        W.Controls.Add(host);

        DockPanel ex = Panel("ex", "Explorer", IconKind.Folder, "files"), outp = Panel("out", "Output", IconKind.Output, "output"), prob = Panel("prob", "Problems", IconKind.Problems, "problems"), sea = Panel("sea", "Search", IconKind.Search, "search");
        host.Register(ex); host.Register(outp); host.Register(prob); host.Register(sea);
        DockLayout l = host.Layout;
        l.AddToEdge(ex, DockSide.Left, 0.2f);
        l.Dock(outp, l.Documents, DockPosition.Bottom, 0.3f);
        l.Dock(prob, l.GroupOf(outp), DockPosition.Center, 0.5f);
        l.Dock(sea, l.GroupOf(outp), DockPosition.Center, 0.5f);
        l.GroupOf(outp).Active = 0;
        host.Activate(outp);
        Application.Step(0);
        Png.Save(W.BackBuffer, prefix + "-1.png");

        // The caption of the output, dragged over the explorer: the compass of its group, the preview of "below".
        Rectangle ob = outp.AbsoluteBounds, eb = ex.AbsoluteBounds;
        Int32 cap = ob.Y - 6;
        Post(EventKind.MouseMove, ob.X + 60, cap, 0, 0);
        Post(EventKind.MouseDown, ob.X + 60, cap, 0, 1);
        Post(EventKind.MouseMove, ob.X + 40, cap - 40, 0, 0);
        Int32 cx = eb.X + eb.Width / 2, cy = eb.Y + eb.Height / 2, step = W.Theme.Px(36);
        Post(EventKind.MouseMove, cx, cy + step, 0, 0);
        Png.Save(W.BackBuffer, prefix + "-2.png");

        Post(EventKind.MouseUp, cx, cy + step, 0, 1);
        Png.Save(W.BackBuffer, prefix + "-3.png");

        // Auto-hide: the explorer and the output go to their strips (left, bottom); the explorer is out over the layout.
        host.AutoHide(host.Find("ex"));
        host.AutoHide(host.Find("out"));
        Application.Step(0);
        Png.Save(W.BackBuffer, prefix + "-4.png");

        host.ShowFlyout(host.Find("ex"), false);
        Application.Step(0);
        Png.Save(W.BackBuffer, prefix + "-5.png");

        // Floating: the output group goes into a window of its own.
        host.Pin(host.Find("ex"));
        host.Float(host.Find("out"), true);
        Application.Step(0);
        Window fw = host.Find("out").Window;
        Application.Step(0);
        Png.Save(fw.BackBuffer, prefix + "-6.png");

        Console.WriteLine("saved " + prefix);
        Application.Shutdown();
        return 0;
    }
}
