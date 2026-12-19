/*
 *  System.Forms.dll
 *
 *  Button: a push button. Click is raised when the left button is released inside it, or by Space or Enter when it has the focus.
 */

import System;
import System.Drawing;

using System;
using System.Drawing;
using System.Forms.Platform;

public class Button : Control
{
    private Boolean __hover, __pressed;
    private Boolean __autoSize = true;
    private Boolean __default;

    public Button()
    {
        Focusable = true;
        Cursor = CursorKind.Arrow;
    }

    public Button(String text) : this()
    {
        Text = text;
    }

    public Boolean AutoSize
    {
        get => __autoSize;
        set { __autoSize = value; RequestLayout(); }
    }

    // The button that Enter presses is drawn with the accent color.
    public Boolean IsDefault
    {
        get => __default;
        set { __default = value; Invalidate(); }
    }

    public override Size GetPreferredSize()
    {
        if (!__autoSize)
            return Size;

        Theme t = Theme;
        Font f = Font;
        return new Size(Math.Max(t.Px(75), f.MeasureWidth(Text) + 2 * t.Px(14)), f.Height + 2 * t.Px(6));
    }

    public override Void OnMouseEnter() { __hover = true; Invalidate(); }
    public override Void OnMouseLeave() { __hover = false; Invalidate(); }

    public override Void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            __pressed = true;
            Invalidate();
        }
    }

    public override Void OnMouseMove(MouseEvent e)
    {
        Boolean inside = e.X >= 0 && e.Y >= 0 && e.X < Width && e.Y < Height;
        if (__hover != inside)
        {
            __hover = inside;
            Invalidate();
        }
    }

    public override Void OnMouseUp(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && __pressed)
        {
            __pressed = false;
            Invalidate();

            if (e.X >= 0 && e.Y >= 0 && e.X < Width && e.Y < Height)
                OnClick();
        }
    }

    public override Void OnKeyDown(KeyEvent e)
    {
        if ((e.Key == Key.Space || e.Key == Key.Enter) && !e.Repeat)
        {
            e.Handled = true;
            OnClick();
        }
    }

    public override Void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Color face = !Enabled ? t.ButtonDisabled : (__pressed && __hover ? t.ButtonPressed : (__hover ? t.ButtonHover : t.ButtonFace));
        Color text = Enabled ? ForeColor : t.TextDisabled;
        Color border = t.ButtonBorder;

        if (__default && Enabled)
        {
            face = __pressed && __hover ? t.Accent.Darker(0.2f) : (__hover ? t.Accent.Lighter(0.1f) : t.Accent);
            text = t.AccentText;
            border = t.Accent;
        }

        g.FillRoundedRectangle(face, 0, 0, Width, Height, t.Radius);
        g.DrawRoundedRectangle(new Pen(border, t.BorderWidth), 0.5f, 0.5f, Width - 1, Height - 1, t.Radius);

        Font f = Font;
        Int32 w = f.MeasureWidth(Text);
        g.DrawString(Text, f, text, (Width - w) / 2, (Height - f.Height) / 2);

        if (Focused && Window != null && Window.IsActive)
        {
            Int32 inset = t.Px(3);
            g.DrawRoundedRectangle(new Pen(t.BorderFocus, t.BorderWidth), inset, inset, Width - 2 * inset, Height - 2 * inset, Math.Max(1, t.Radius - 2));
        }
    }
}
