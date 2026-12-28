/*
 *  System.Forms.dll
 *
 *  Panel: a control that holds others (it draws the color of panels, or its BackColor). StackPanel: puts its children one after another.
 */

using System;
using System.Drawing;

public class Panel : Control
{
    public override IconKind DefaultIcon => IconKind.CtlPanel;

    public bool Border;

    public override bool NeedsDesignFrame => !Border && Controls.Count == 0;

    public override void OnPaint(Graphics g)
    {
        g.FillRectangle(HasBackColor ? BackColor : Theme.Panel, 0, 0, Width, Height);

        if (Border)
            g.DrawRectangle(new Pen(Theme.Border, Theme.BorderWidth), 0, 0, Width, Height);
    }
}

// Children one after another along the Orientation (each has its preferred size on that axis and the whole panel on the other one), with Spacing between them.
public class StackPanel : Panel
{
    public override IconKind DefaultIcon => IconKind.CtlStackPanel;

    private Orientation __orientation = Orientation.Vertical;
    private int __spacing = -1;           // -1: the one of the theme

    [Property("Whether the children (or the two parts) are in a row or in a column.", Category = "Layout")]
    public Orientation Orientation
    {
        get => __orientation;
        set { __orientation = value; RequestLayout(); }
    }

    [Property("The space between the children, in pixels.", Category = "Layout")]
    public int Spacing
    {
        get => __spacing >= 0 ? __spacing : Theme.Spacing;
        set { __spacing = value; RequestLayout(); }
    }

    public override void LayoutChildren()
    {
        Rectangle area = ContentRectangle;
        int pos = __orientation == Orientation.Vertical ? area.Y : area.X;

        for (int i = 0; i < Controls.Count; i++)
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
        int along = 0, across = 0, count = 0;

        for (int i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            Size p = c.GetPreferredSize();
            Thickness m = c.Margin;
            int a = __orientation == Orientation.Vertical ? p.Height + m.Vertical : p.Width + m.Horizontal;
            int b = __orientation == Orientation.Vertical ? p.Width + m.Horizontal : p.Height + m.Vertical;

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
