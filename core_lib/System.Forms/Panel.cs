/*
 *  System.Forms.dll
 *
 *  Panel: a control that holds others (it draws the color of panels, or its BackColor). StackPanel: puts its children one after another.
 */

import System;
import System.Drawing;

using System;
using System.Drawing;

public class Panel : Control
{
    public Boolean Border;

    public override Void OnPaint(Graphics g)
    {
        g.FillRectangle(HasBackColor ? BackColor : Theme.Panel, 0, 0, Width, Height);

        if (Border)
            g.DrawRectangle(new Pen(Theme.Border, Theme.BorderWidth), 0, 0, Width, Height);
    }
}

// Children one after another along the Orientation (each has its preferred size on that axis and the whole panel on the other one), with Spacing between them.
public class StackPanel : Panel
{
    private Orientation __orientation = Orientation.Vertical;
    private Int32 __spacing = -1;           // -1: the one of the theme

    public Orientation Orientation
    {
        get => __orientation;
        set { __orientation = value; RequestLayout(); }
    }

    public Int32 Spacing
    {
        get => __spacing >= 0 ? __spacing : Theme.Spacing;
        set { __spacing = value; RequestLayout(); }
    }

    public override Void LayoutChildren()
    {
        Rectangle area = ContentRectangle;
        Int32 pos = __orientation == Orientation.Vertical ? area.Y : area.X;

        for (Int32 i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            Size pref = c.GetPreferredSize();
            Thickness m = c.Margin;

            if (__orientation == Orientation.Vertical)
            {
                c.SetBounds(area.X + m.Left, pos + m.Top, area.Width - m.Horizontal, pref.Height);
                pos += pref.Height + m.Vertical + Spacing;
            }
            else
            {
                c.SetBounds(pos + m.Left, area.Y + m.Top, pref.Width, area.Height - m.Vertical);
                pos += pref.Width + m.Horizontal + Spacing;
            }
        }
    }

    public override Size GetPreferredSize()
    {
        Int32 along = 0, across = 0, count = 0;

        for (Int32 i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            Size p = c.GetPreferredSize();
            Thickness m = c.Margin;
            Int32 a = __orientation == Orientation.Vertical ? p.Height + m.Vertical : p.Width + m.Horizontal;
            Int32 b = __orientation == Orientation.Vertical ? p.Width + m.Horizontal : p.Height + m.Vertical;

            along += a;
            across = Math.Max(across, b);
            count++;
        }

        if (count > 1)
            along += (count - 1) * Spacing;

        Thickness pad = Padding;
        return __orientation == Orientation.Vertical ? new Size(across + pad.Horizontal, along + pad.Vertical) : new Size(along + pad.Horizontal, across + pad.Vertical);
    }
}
