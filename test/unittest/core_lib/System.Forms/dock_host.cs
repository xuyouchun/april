/* EXPECT
start H(V([a] D) [b]) shown True True
places a left True b below True fill True True
dragging True
dropped V([a] [b] D) dragging False changes>0 True
closed V([a] D) b shown False
shown again V([b] [a] D) b shown True
nowhere True floating True
back V([a] [b] D) windows 1
auto hidden True shown True layout V([b] D)
flyout True a shown True over the layout True tall True
docked False V([a] [b] D) flyout True
activate True
toggle off True still auto True
hide from strip False False V([b] D)
floated True windows 2 own window True layout V([b] D)
docked False True windows 1 layout V([a] [b] D)
float command True windows 2 True
closed window False windows 1 saved has float True
restore True floating True windows 2
slide out True True panel True
going back True
slid in True True
ghost while dragging 6
ghost gone 2 floating True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

class DockHostTest
{
    static Window W;

    static void Post(EventKind k, Int32 a, Int32 b, Int32 c, Int32 d)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = W.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
    }

    static void PostTo(Window w, EventKind k, Int32 a, Int32 b, Int32 c, Int32 d)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = k; e.Window = w.Handle; e.A = a; e.B = b; e.C = c; e.D = d; e.Modifiers = Modifiers.None;
        Host.PostEvent(e);
        Application.Step(0);
    }

    static void Down(Int32 x, Int32 y)
    {
        Post(EventKind.MouseMove, x, y, 0, 0);
        Post(EventKind.MouseDown, x, y, 0, 1);
        Application.Step(0);
    }

    static void Move(Int32 x, Int32 y)
    {
        Post(EventKind.MouseMove, x, y, 0, 0);
        Application.Step(0);
    }

    static void Up(Int32 x, Int32 y)
    {
        Post(EventKind.MouseUp, x, y, 0, 1);
        Application.Step(0);
    }

    static String Show(DockNode n)
    {
        DockGroupNode g = n as DockGroupNode;
        if (g != null)
        {
            if (g.IsDocument)
                return "D";

            String s = "[";
            for (Int32 i = 0; i < g.Panels.Count; i++)
                s += (i > 0 ? "," : "") + g.Panels[i].Id;

            return s + "]";
        }

        DockSplitNode sp = (DockSplitNode)n;
        String r = (sp.Orientation == Orientation.Vertical ? "V" : "H") + "(";
        for (Int32 i = 0; i < sp.Children.Count; i++)
            r += (i > 0 ? " " : "") + Show(sp.Children[i]);

        return r + ")";
    }

    public static void Main()
    {
        Application.SetDarkMode(false);
        Application.Initialize("dockhost", "null");
        DockHost.AnimationMs = 0;
        W = new Window("Dock", 800, 500);

        Panel doc = new Panel();
        DockHost host = new DockHost(doc);
        host.Dock = Dock.Fill;
        W.Controls.Add(host);

        DockPanel a = new DockPanel("a", "Alpha", new Panel()), b = new DockPanel("b", "Beta", new Panel());
        host.Register(a);
        host.Register(b);
        host.Layout.AddToEdge(a, DockSide.Left, 0.25f);
        host.Layout.AddToEdge(b, DockSide.Bottom, 0.3f);
        Int32 changes = 0;
        host.LayoutChanged += () => { changes++; };
        Application.Step(0);

        Console.WriteLine("start " + Show(host.Layout.Root) + " shown " + a.IsShown + " " + b.IsShown);
        Rectangle ab = a.AbsoluteBounds, bb = b.AbsoluteBounds, db = doc.AbsoluteBounds;
        Console.WriteLine("places a left " + (ab.X < db.X) + " b below " + (bb.Y > db.Y) + " fill " + (ab.Height > 300) + " " + (db.Width > 400));

        // The caption of beta is a bit above its panel: a drag of it to the compass of the document group (the left button) puts it at the left of the documents.
        Int32 cap = bb.Y - 4;
        Down(bb.X + 40, cap);
        Move(bb.X + 80, cap - 30);
        Console.WriteLine("dragging " + host.IsDragging);
        Rectangle dgb = doc.AbsoluteBounds;
        Int32 cx = dgb.X + dgb.Width / 2, cy = dgb.Y + dgb.Height / 2;
        Int32 step = W.Theme.Px(32) + W.Theme.Px(4);
        Move(cx - step, cy);
        Up(cx - step, cy);
        Console.WriteLine("dropped " + Show(host.Layout.Root) + " dragging " + host.IsDragging + " changes>0 " + (changes > 0));

        // The x of a caption hides the panel.
        Rectangle b2 = b.AbsoluteBounds;
        Down(b2.X + b2.Width - 12, b2.Y - 10);
        Up(b2.X + b2.Width - 12, b2.Y - 10);
        Console.WriteLine("closed " + Show(host.Layout.Root) + " b shown " + host.IsShown(b));
        host.Show(b);
        Console.WriteLine("shown again " + Show(host.Layout.Root) + " b shown " + host.IsShown(b));

        // A drag that ends outside a button does nothing.
        Application.Step(0);
        Rectangle a2 = a.AbsoluteBounds;
        String before = Show(host.Layout.Root);
        Down(a2.X + 30, a2.Y - 10);
        Move(a2.X + 60, a2.Y + 100);
        Up(a2.X + 60, a2.Y + 100);
        // Dropped on no compass: the panel gets a window of its own (the group that is dragged shows no compass of its own).
        Console.WriteLine("nowhere " + (before != Show(host.Layout.Root)) + " floating " + host.IsFloating(a));
        host.Unfloat(a);
        Application.Step(20);
        Application.Step(20);
        Console.WriteLine("back " + Show(host.Layout.Root) + " windows " + Application.WindowCount);

        // The pin of a caption sends the panel to the strip at the edge: the strip takes a bit of the place, the tab is in the strip.
        Rectangle docBefore = doc.AbsoluteBounds;
        Rectangle a3 = a.AbsoluteBounds;
        Down(a3.X + a3.Width - 28, a3.Y - 10);
        Up(a3.X + a3.Width - 28, a3.Y - 10);
        Application.Step(0);
        Console.WriteLine("auto hidden " + host.IsAutoHidden(a) + " shown " + host.IsShown(a) + " layout " + Show(host.Layout.Root));

        // A click on the tab brings the panel out over the layout.
        Rectangle hb = host.AbsoluteBounds;
        Down(hb.X + 8, hb.Y + 30);
        Up(hb.X + 8, hb.Y + 30);
        Application.Step(0);
        Rectangle fa = a.AbsoluteBounds;
        Console.WriteLine("flyout " + (host.FlyoutPanel == a) + " a shown " + a.IsShown + " over the layout " + (fa.X < doc.AbsoluteBounds.X + 40) + " tall " + (fa.Height > 300));

        // The pin of the flyout docks the panel again.
        Down(fa.X + fa.Width - 28, fa.Y - 10);
        Up(fa.X + fa.Width - 28, fa.Y - 10);
        Application.Step(0);
        Console.WriteLine("docked " + host.IsAutoHidden(a) + " " + Show(host.Layout.Root) + " flyout " + (host.FlyoutPanel == null));

        // The tab again, and the same tab once more: the panel goes back to the strip. The command of a menu (Activate) brings an auto-hidden panel out too.
        host.AutoHide(a);
        Application.Step(0);
        host.Activate(a);
        Console.WriteLine("activate " + (host.FlyoutPanel == a));
        Down(hb.X + 8, hb.Y + 30);
        Up(hb.X + 8, hb.Y + 30);
        Console.WriteLine("toggle off " + (host.FlyoutPanel == null) + " still auto " + host.IsAutoHidden(a));

        host.Hide(a);
        Console.WriteLine("hide from strip " + host.IsAutoHidden(a) + " " + host.IsShown(a) + " " + Show(host.Layout.Root));

        // A caption dragged out of the window: the panel gets a window of its own there.
        host.Show(a);
        Application.Step(0);
        Rectangle a4 = a.AbsoluteBounds;
        Down(a4.X + 30, a4.Y - 10);
        Move(a4.X + 60, a4.Y - 40);
        Move(1200, 300);
        Up(1200, 300);
        Application.Step(0);
        Window fw = a.Window;
        Console.WriteLine("floated " + host.IsFloating(a) + " windows " + Application.WindowCount + " own window " + (fw != W) + " layout " + Show(host.Layout.Root));

        // The pin of the window docks it again; the window goes.
        Rectangle fb2 = a.AbsoluteBounds;
        PostTo(fw, EventKind.MouseMove, fb2.X + fb2.Width - 28, fb2.Y - 10, 0, 0);
        PostTo(fw, EventKind.MouseDown, fb2.X + fb2.Width - 28, fb2.Y - 10, 0, 1);
        PostTo(fw, EventKind.MouseUp, fb2.X + fb2.Width - 28, fb2.Y - 10, 0, 1);
        Application.Step(20);
        Application.Step(20);
        Console.WriteLine("docked " + host.IsFloating(a) + " " + host.IsShown(a) + " windows " + Application.WindowCount + " layout " + Show(host.Layout.Root));

        // The command of a menu; the x of the window hides the panel.
        host.Float(a, true);
        Application.Step(0);
        Window fw2 = a.Window;
        Console.WriteLine("float command " + host.IsFloating(a) + " windows " + Application.WindowCount + " " + (fw2 != W));
        String saved = host.Serialize();
        fw2.Close();
        Application.Step(20);
        Console.WriteLine("closed window " + host.IsShown(a) + " windows " + Application.WindowCount + " saved has float " + saved.Contains("|F=a@"));

        // A saved layout makes the window again.
        Console.WriteLine("restore " + host.Restore(saved) + " floating " + host.IsFloating(a) + " windows " + Application.WindowCount);

        // The animations: the flyout slides out and back; the window that follows the pointer is there while a caption is dragged.
        host.Layout.Unfloat(a);
        Application.Step(20);
        Application.Step(20);
        DockHost.AnimationMs = 120;
        host.AutoHide(a);
        Application.Step(0);
        host.ShowFlyout(a, false);
        Application.Step(0);
        Int32 w0 = a.Parent.AbsoluteBounds.Width;
        for (Int32 i = 0; i < 8; i++)
            Application.Step(20);

        Int32 w1 = a.Parent.AbsoluteBounds.Width;
        Console.WriteLine("slide out " + (w0 < w1) + " " + (w1 > 150) + " panel " + (host.FlyoutPanel == a));
        host.CloseFlyout();
        Console.WriteLine("going back " + (host.FlyoutPanel == null));
        for (Int32 i = 0; i < 8; i++)
            Application.Step(20);

        Console.WriteLine("slid in " + (a.Parent == null) + " " + host.IsAutoHidden(a));

        host.Pin(a);
        Application.Step(0);
        Rectangle a5 = a.AbsoluteBounds;
        Down(a5.X + 30, a5.Y - 10);
        Move(a5.X + 60, a5.Y + 60);
        Console.WriteLine("ghost while dragging " + Application.WindowCount);
        Up(a5.X + 60, a5.Y + 60);
        Application.Step(20);
        Console.WriteLine("ghost gone " + Application.WindowCount + " floating " + host.IsFloating(a));
        Application.Shutdown();
    }
}
