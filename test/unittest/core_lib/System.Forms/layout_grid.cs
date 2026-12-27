/* EXPECT
anchor kept 150 70 40 20
anchor right-bottom 250 120 40 20
anchor stretch 10 10 200 20
anchor centre 130 65 40 20
anchor reset by SetBounds 350 120
anchor changed 120 30 40 20
dock first 0 0 200 100
grid cols "100 auto *" rows "30 *" 3 2
grid c1 0 0 100 30
grid c2 100 0 50 30
grid c3 150 30 150 70
grid span 0 0 300 30
grid margin 5 5 90 20
grid stars 0 0 100 | 100 0 200
grid rounding 33 33 34
grid implicit fills 0 0 300 100
grid implicit rows 0 0 300 30 | 0 30 300 0
grid hidden 0 0 300 100
grid preferred 150 30
grid spacing 0 0 145 | 155 0 145
grid bad length True
grid length parse True True True False
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;

// Control.Anchor (the distances to the edges of the parent) and Grid (auto, pixel and star rows and columns, spans).
class Program
{
    static Control Box(int x, int y, int w, int h)
    {
        Panel p = new Panel();
        p.SetBounds(x, y, w, h);
        return p;
    }

    static String Rect(Control c) => c.X + " " + c.Y + " " + c.Width + " " + c.Height;

    static Void Main()
    {
        Panel p = new Panel();
        p.SetBounds(0, 0, 200, 100);

        Control rb = Box(150, 70, 40, 20);
        rb.Anchor = Anchor.Right | Anchor.Bottom;
        Control tb = Box(10, 10, 100, 20);
        tb.Anchor = Anchor.Left | Anchor.Top | Anchor.Right;
        Control mid = Box(80, 40, 40, 20);
        mid.Anchor = Anchor.None;
        p.Controls.Add(rb);
        p.Controls.Add(tb);
        p.Controls.Add(mid);

        p.LayoutChildren();
        Console.WriteLine("anchor kept " + Rect(rb));

        p.SetBounds(0, 0, 300, 150);
        p.LayoutChildren();
        Console.WriteLine("anchor right-bottom " + Rect(rb));
        Console.WriteLine("anchor stretch " + tb.X + " " + tb.Y + " " + tb.Width + " " + tb.Height);
        Console.WriteLine("anchor centre " + Rect(mid));

        // a place that the program gives is the new start of the distances
        rb.SetBounds(250, 120, 40, 20);
        p.LayoutChildren();
        p.SetBounds(0, 0, 400, 150);
        p.LayoutChildren();
        Console.WriteLine("anchor reset by SetBounds " + rb.X + " " + rb.Y);

        // a new anchor starts from the place that the control has
        Control c = Box(20, 30, 40, 20);
        p.Controls.Add(c);
        p.LayoutChildren();
        c.Anchor = Anchor.Right;
        p.LayoutChildren();
        p.SetBounds(0, 0, 500, 150);
        p.LayoutChildren();
        Console.WriteLine("anchor changed " + Rect(c));

        // a Dock wins over the anchor
        Panel d = new Panel();
        d.SetBounds(0, 0, 200, 100);
        Control f = Box(5, 5, 10, 10);
        f.Dock = Dock.Fill;
        f.Anchor = Anchor.Right;
        d.Controls.Add(f);
        d.LayoutChildren();
        Console.WriteLine("dock first " + Rect(f));

        Grid g = new Grid();
        g.SetBounds(0, 0, 300, 100);
        g.Spacing = 0;
        g.Columns = "100 auto *";
        g.Rows = "30 *";
        Control c1 = Box(0, 0, 0, 0), c2 = Box(0, 0, 50, 10), c3 = Box(0, 0, 0, 0);
        c2.GridColumn = 1;
        c3.GridColumn = 2; c3.GridRow = 1;
        g.Controls.Add(c1); g.Controls.Add(c2); g.Controls.Add(c3);
        g.LayoutChildren();
        Console.WriteLine("grid cols \"" + g.Columns + "\" rows \"" + g.Rows + "\" " + g.ColumnCount + " " + g.RowCount);
        Console.WriteLine("grid c1 " + Rect(c1));
        Console.WriteLine("grid c2 " + Rect(c2));
        Console.WriteLine("grid c3 " + Rect(c3));

        Control span = Box(0, 0, 0, 0);
        span.GridColumnSpan = 3;
        g.Controls.Add(span);
        g.LayoutChildren();
        Console.WriteLine("grid span " + Rect(span));
        g.Controls.Remove(span);

        c1.Margin = new Thickness(5);
        g.LayoutChildren();
        Console.WriteLine("grid margin " + Rect(c1));
        c1.Margin = new Thickness(0);

        Grid s = new Grid();
        s.SetBounds(0, 0, 300, 50);
        s.Spacing = 0;
        s.Columns = "* 2*";
        Control s1 = Box(0, 0, 0, 0), s2 = Box(0, 0, 0, 0);
        s2.GridColumn = 1;
        s.Controls.Add(s1); s.Controls.Add(s2);
        s.LayoutChildren();
        Console.WriteLine("grid stars " + s1.X + " " + s1.Y + " " + s1.Width + " | " + s2.X + " " + s2.Y + " " + s2.Width);

        Grid r = new Grid();
        r.SetBounds(0, 0, 100, 50);
        r.Spacing = 0;
        r.Columns = "* * *";
        Control r1 = Box(0, 0, 0, 0), r2 = Box(0, 0, 0, 0), r3 = Box(0, 0, 0, 0);
        r2.GridColumn = 1; r3.GridColumn = 2;
        r.Controls.Add(r1); r.Controls.Add(r2); r.Controls.Add(r3);
        r.LayoutChildren();
        Console.WriteLine("grid rounding " + r1.Width + " " + r2.Width + " " + r3.Width);

        // no lists: one star track, and one more for every row that a child needs
        Grid im = new Grid();
        im.SetBounds(0, 0, 300, 100);
        Control i1 = Box(0, 0, 0, 0);
        im.Controls.Add(i1);
        im.LayoutChildren();
        Console.WriteLine("grid implicit fills " + Rect(i1));

        Control i2 = Box(0, 0, 0, 0);
        i2.GridRow = 1;
        im.Controls.Add(i2);
        im.Spacing = 0;
        im.Rows = "30";
        im.LayoutChildren();
        Console.WriteLine("grid implicit rows " + Rect(i1) + " | " + Rect(i2));

        // a hidden child does not take a track
        i2.Visible = false;
        im.Rows = "";
        im.LayoutChildren();
        Console.WriteLine("grid hidden " + Rect(i1));

        // the size that the grid wants: pixels, autos and what the stars content needs
        Grid pg = new Grid();
        pg.Spacing = 0;
        pg.Columns = "100 auto *";
        pg.Rows = "30 auto";
        Control q2 = Box(0, 0, 50, 10), q3 = Box(0, 0, 0, 0);
        q2.GridColumn = 1;
        q3.GridColumn = 2; q3.GridRow = 1;
        pg.Controls.Add(Box(0, 0, 0, 0)); pg.Controls.Add(q2); pg.Controls.Add(q3);
        Console.WriteLine("grid preferred " + pg.GetPreferredSize().Width + " " + pg.GetPreferredSize().Height);

        Grid sp = new Grid();
        sp.SetBounds(0, 0, 300, 50);
        sp.Spacing = 10;
        sp.Columns = "* *";
        Control p1 = Box(0, 0, 0, 0), p2 = Box(0, 0, 0, 0);
        p2.GridColumn = 1;
        sp.Controls.Add(p1); sp.Controls.Add(p2);
        sp.LayoutChildren();
        Console.WriteLine("grid spacing " + p1.X + " " + p1.Y + " " + p1.Width + " | " + p2.X + " " + p2.Y + " " + p2.Width);

        bool bad = false;
        try { sp.Columns = "10 x"; } catch (ArgumentException) { bad = true; }
        Console.WriteLine("grid bad length " + bad);

        GridLength a, b, k, z;
        Console.WriteLine("grid length parse " + (GridLength.TryParse("auto", out a) && a.Unit == GridUnit.Auto) + " " + (GridLength.TryParse("2*", out b) && b.Unit == GridUnit.Star && b.Value == 2)
            + " " + (GridLength.TryParse("40", out k) && k.Unit == GridUnit.Pixel && k.Value == 40) + " " + GridLength.TryParse("0*", out z));
    }
}
