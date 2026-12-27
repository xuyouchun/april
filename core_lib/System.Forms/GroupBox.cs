/*
 *  System.Forms.dll
 *
 *  GroupBox: a panel with a frame and a caption (Text) in its upper edge; the children are inside the frame. LinkLabel: a text that works as a link (Click is raised when it
 *  is pressed; it is drawn in the accent color and underlined while the mouse is on it).
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class GroupBox : Panel
{
    public override IconKind DefaultIcon => IconKind.CtlGroupBox;

    public override bool NeedsDesignFrame => false;

    public GroupBox()
    {
        Padding = new Thickness(6, 22, 6, 6);
    }

    public GroupBox(string text) : this()
    {
        Text = text;
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : t.Panel, 0, 0, Width, Height);
        Font f = Font;
        int top = f.Height / 2;
        g.DrawRoundedRectangle(new Pen(t.Border, t.BorderWidth), 0.5f, top + 0.5f, Width - 1, Height - top - 1, t.Radius);
        if (Text.Length > 0)
        {
            int w = f.MeasureWidth(Text) + t.Px(8);
            g.FillRectangle(HasBackColor ? BackColor : t.Panel, t.Px(8), 0, w, f.Height);
            g.DrawString(Text, f, Enabled ? ForeColor : t.TextDisabled, t.Px(12), 0);
        }
    }
}

public class LinkLabel : Label
{
    public override IconKind DefaultIcon => IconKind.CtlLinkLabel;

    private bool __hover;

    public LinkLabel()
    {
        Cursor = CursorKind.Hand;
        Focusable = true;
    }

    public LinkLabel(string text) : this()
    {
        Text = text;
    }

    public override void OnMouseEnter() { __hover = true; Invalidate(); }
    public override void OnMouseLeave() { __hover = false; Invalidate(); }

    public override void OnMouseUp(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && e.X >= 0 && e.Y >= 0 && e.X < Width && e.Y < Height)
            OnClick();
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Enter || e.Key == Key.Space)
        {
            e.Handled = true;
            OnClick();
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Font f = Font;
        Rectangle area = ContentRectangle;
        Color color = Enabled ? (__hover ? t.Accent.Darker(0.2f) : t.Accent) : t.TextDisabled;
        g.DrawString(Text, f, color, area.X, area.Y);
        if (__hover || Focused)
        {
            int y = area.Y + f.Height - 1;
            g.DrawLine(new Pen(color, 1), area.X, y, area.X + f.MeasureWidth(Text), y);
        }
    }
}
