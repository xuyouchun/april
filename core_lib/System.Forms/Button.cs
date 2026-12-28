/*
 *  System.Forms.dll
 *
 *  Button: a push button. Click is raised when the left button is released inside it, or by Space or Enter when it has the focus.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class Button : Control
{
    public override IconKind DefaultIcon => IconKind.CtlButton;

    private bool __hover, __pressed;
    private bool __autoSize = true;
    private bool __default;

    public Button()
    {
        Focusable = true;
        Cursor = CursorKind.Arrow;
    }

    public Button(string text) : this()
    {
        Text = text;
    }

    // The result that the window that has the button gets when it is clicked (the window shown by ShowDialog is closed with it).
    public DialogResult DialogResult { get; set; } = System.Forms.DialogResult.None;

    public override void OnClick()
    {
        base.OnClick();

        if (DialogResult != System.Forms.DialogResult.None)
        {
            Window? w = Window;
            if (w != null)
                w.DialogResult = DialogResult;
        }
    }

    public bool AutoSize
    {
        get => __autoSize;
        set { __autoSize = value; RequestLayout(); }
    }

    // The button that Enter presses is drawn with the accent color.
    public bool IsDefault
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

    public override void OnMouseEnter() { __hover = true; Invalidate(); }
    public override void OnMouseLeave() { __hover = false; Invalidate(); }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            __pressed = true;
            Invalidate();
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        bool inside = e.X >= 0 && e.Y >= 0 && e.X < Width && e.Y < Height;
        if (__hover != inside)
        {
            __hover = inside;
            Invalidate();
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && __pressed)
        {
            __pressed = false;
            Invalidate();

            if (e.X >= 0 && e.Y >= 0 && e.X < Width && e.Y < Height)
                OnClick();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if ((e.Key == Key.Space || e.Key == Key.Enter) && !e.Repeat)
        {
            e.Handled = true;
            OnClick();
        }
    }

    public override void OnPaint(Graphics g)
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
        int w = f.MeasureWidth(Text);
        g.DrawString(Text, f, text, (Width - w) / 2, (Height - f.Height) / 2);

        if (Focused && Window != null && Window.IsActive)
        {
            int inset = t.Px(3);
            g.DrawRoundedRectangle(new Pen(t.BorderFocus, t.BorderWidth), inset, inset, Width - 2 * inset, Height - 2 * inset, Math.Max(1, t.Radius - 2));
        }
    }
}
