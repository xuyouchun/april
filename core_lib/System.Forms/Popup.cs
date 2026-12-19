/*
 *  System.Forms.dll
 *
 *  Popup: a control that is drawn over the others, inside the window (drop-down lists, completion lists, tool tips). It is shown at a place of the window; a click outside
 *  it, Escape, or Close ends it. The window keeps the focus where it was: the control that opened the popup passes the keys on.
 */

import System;
import System.Drawing;

using System;
using System.Drawing;
using System.Forms.Platform;

public class Popup : Control
{
    private bool __open;
    private bool __autoClose = true;

    public event Action Closed;

    public Popup()
    {
        Focusable = false;
    }

    public bool IsOpen => __open;

    // true: a click outside, or Escape, closes it (a tool tip does not).
    public bool AutoClose
    {
        get => __autoClose;
        set { __autoClose = value; }
    }

    // Shows the popup with its upper left corner at (x, y) of the window; it is moved to be inside the window.
    public void Show(Window window, int x, int y, int width, int height)
    {
        if (__open)
            Close();

        int w = Math.Min(width, window.Width);
        int h = Math.Min(height, window.Height);
        int px = Math.Max(0, Math.Min(x, window.Width - w));
        int py = Math.Max(0, Math.Min(y, window.Height - h));

        SetBounds(px, py, w, h);
        __open = true;
        window.AddPopup(this);
    }

    // Shows it under a control (above it if there is no room under), as wide as the control or `minWidth`.
    public void ShowBelow(Control owner, int width, int height)
    {
        Window? w = owner.Window;
        if (w == null)
            return;

        Rectangle a = owner.AbsoluteBounds;
        int y = a.Y + a.Height;
        if (y + height > w.Height && a.Y - height >= 0)
            y = a.Y - height;

        Show(w, a.X, y, width, height);
    }

    public void Close()
    {
        if (!__open)
            return;

        __open = false;
        Window? w = Window;
        if (w != null)
            w.RemovePopup(this);

        if (Closed != null)
            Closed();
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : t.Field, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(t.Border, t.BorderWidth), 0, 0, Width, Height);
    }
}

// The text that appears near the mouse when it stays on a control that has ToolTipText.
internal class ToolTipPopup : Popup
{
    public string Message = "";

    public ToolTipPopup()
    {
        AutoClose = false;
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(t.Border, t.BorderWidth), 0, 0, Width, Height);
        Font f = Font;
        g.DrawString(Message, f, t.Text, t.Px(6), (Height - f.Height) / 2);
    }
}
