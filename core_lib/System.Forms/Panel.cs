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

// Children one after another that wrap: in a row (Orientation Horizontal, the default) from the left, to the next row when the next child does not fit; or in a column from the
// top, to the next column. A child keeps its own size (the preferred one when it has none). WrapContents false puts all in one line.
public class FlowPanel : Panel
{
    public override IconKind DefaultIcon => IconKind.CtlFlowPanel;

    private Orientation __orientation = Orientation.Horizontal;
    private int __spacing = -1;
    private bool __wrap = true;

    [Property("Whether the children go along a row (and wrap to the next row) or along a column.", Category = "Layout", Default = "Horizontal")]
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

    [Property("Whether a child that does not fit goes to the next row (column); off puts all in one line.", Category = "Layout", Default = true)]
    public bool WrapContents
    {
        get => __wrap;
        set { __wrap = value; RequestLayout(); }
    }

    // The size of the child in the flow: its own, or the preferred one when it has none.
    private Size SizeOf(Control c)
    {
        Size pref = c.GetPreferredSize();
        return new Size(c.Width > 0 ? c.Width : pref.Width, c.Height > 0 ? c.Height : pref.Height);
    }

    // The places of the children (with their margins) in an area of the size; gives the size that is used.
    private Size Flow(int limit, bool place, Rectangle area)
    {
        bool horizontal = __orientation == Orientation.Horizontal;
        int along = 0, lineAcross = 0, across = 0, maxAlong = 0, lineStart = 0, count = 0;
        for (int i = 0; i < Controls.Count; i++)
        {
            Control c = Controls[i];
            if (!c.Visible)
                continue;

            Size s = SizeOf(c);
            Thickness m = c.Margin;
            int a = (horizontal ? s.Width + m.Horizontal : s.Height + m.Vertical);
            int b = (horizontal ? s.Height + m.Vertical : s.Width + m.Horizontal);
            if (__wrap && count > 0 && along > 0 && along + a > limit)
            {
                lineStart += lineAcross + Spacing;
                along = 0;
                lineAcross = 0;
            }

            if (place)
            {
                int x = horizontal ? area.X + along + m.Left : area.X + lineStart + m.Left;
                int y = horizontal ? area.Y + lineStart + m.Top : area.Y + along + m.Top;
                c.SetBounds(x, y, s.Width, s.Height);
            }

            along += a + Spacing;
            maxAlong = Math.Max(maxAlong, along - Spacing);
            lineAcross = Math.Max(lineAcross, b);
            across = lineStart + lineAcross;
            count++;
        }

        return horizontal ? new Size(maxAlong, across) : new Size(across, maxAlong);
    }

    public override void LayoutChildren()
    {
        Rectangle area = ContentRectangle;
        Flow(__orientation == Orientation.Horizontal ? area.Width : area.Height, true, area);
    }

    public override Size GetPreferredSize()
    {
        Thickness pad = Padding;
        int limit = __orientation == Orientation.Horizontal ? Width - pad.Horizontal : Height - pad.Vertical;
        Size used = Flow(limit > 0 ? limit : 100000, false, new Rectangle(0, 0, 0, 0));
        return new Size(used.Width + pad.Horizontal, used.Height + pad.Vertical);
    }
}
