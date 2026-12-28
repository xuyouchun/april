/*
 *  System.Forms.dll
 *
 *  ProgressBar: a bar that is filled from the left as far as Value is between Minimum and Maximum. TrackBar: a slider that the user moves (mouse, Left, Right, Home, End,
 *  PageUp, PageDown); ValueChanged is raised when the value changes.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class ProgressBar : Control
{
    public override IconKind DefaultIcon => IconKind.CtlProgressBar;

    private int __min, __max = 100, __value;

    [Property("The smallest value.", Category = "Behavior")]
    public int Minimum
    {
        get => __min;
        set { __min = value; if (__max < __min) __max = __min; Value = __value; Invalidate(); }
    }

    [Property("The largest value.", Category = "Behavior")]
    public int Maximum
    {
        get => __max;
        set { __max = value; if (__min > __max) __min = __max; Value = __value; Invalidate(); }
    }

    [Property("The current value.", Category = "Behavior")]
    public int Value
    {
        get => __value;
        set { __value = Math.Max(__min, Math.Min(__max, value)); Invalidate(); }
    }

    // How far the bar is filled (0 to 1).
    public float Fraction => __max > __min ? (float)(__value - __min) / (__max - __min) : 0.0f;

    public override Size GetPreferredSize() => new Size(Theme.Px(150), Theme.Px(18));

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRoundedRectangle(t.ScrollTrack, 0, 0, Width, Height, t.Radius);
        int w = (int)(Width * Fraction);
        if (w > 0)
            g.FillRoundedRectangle(Enabled ? t.Accent : t.TextDisabled, 0, 0, Math.Max(w, t.Radius), Height, t.Radius);
    }
}

public class TrackBar : Control
{
    public override IconKind DefaultIcon => IconKind.CtlTrackBar;

    private int __min, __max = 10, __value, __step = 1;
    private bool __drag;

    public event Action ValueChanged;

    public TrackBar()
    {
        Focusable = true;
    }

    [Property("The smallest value.", Category = "Behavior")]
    public int Minimum
    {
        get => __min;
        set { __min = value; if (__max < __min) __max = __min; Value = __value; Invalidate(); }
    }

    [Property("The largest value.", Category = "Behavior")]
    public int Maximum
    {
        get => __max;
        set { __max = value; if (__min > __max) __min = __max; Value = __value; Invalidate(); }
    }

    // How much the arrow keys change the value.
    public int SmallChange
    {
        get => __step;
        set { __step = Math.Max(1, value); }
    }

    [Property("The current value.", Category = "Behavior")]
    public int Value
    {
        get => __value;
        set
        {
            int v = Math.Max(__min, Math.Min(__max, value));
            if (v == __value)
                return;

            __value = v;
            Invalidate();
            if (ValueChanged != null)
                ValueChanged();
        }
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(150), Theme.Px(28));

    private int Margin_ => Theme.Px(8);

    private int ThumbX() => __max > __min ? Margin_ + (Width - 2 * Margin_) * (__value - __min) / (__max - __min) : Margin_;

    private void MoveTo(int x)
    {
        int span = Math.Max(1, Width - 2 * Margin_);
        int v = __min + (int)Math.Round((double)(x - Margin_) * (__max - __min) / span);
        Value = v;
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            __drag = true;
            MoveTo(e.X);
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__drag)
            MoveTo(e.X);
    }

    public override void OnMouseUp(MouseEvent e)
    {
        __drag = false;
    }

    public override void OnKeyDown(KeyEvent e)
    {
        int page = Math.Max(__step, (__max - __min) / 10);
        switch (e.Key)
        {
            case Key.Left: case Key.Down: Value = __value - __step; e.Handled = true; break;
            case Key.Right: case Key.Up: Value = __value + __step; e.Handled = true; break;
            case Key.PageDown: Value = __value - page; e.Handled = true; break;
            case Key.PageUp: Value = __value + page; e.Handled = true; break;
            case Key.Home: Value = __min; e.Handled = true; break;
            case Key.End: Value = __max; e.Handled = true; break;
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int cy = Height / 2, th = Math.Max(2, t.Px(4)), x = ThumbX();
        g.FillRoundedRectangle(t.ScrollTrack, Margin_, cy - th / 2, Width - 2 * Margin_, th, th / 2);
        g.FillRoundedRectangle(Enabled ? t.Accent : t.TextDisabled, Margin_, cy - th / 2, Math.Max(1, x - Margin_), th, th / 2);
        int r = t.Px(8);
        g.FillRoundedRectangle(Enabled ? t.ButtonFace : t.ButtonDisabled, x - r / 2, cy - r, r, 2 * r, r / 2);
        g.DrawRoundedRectangle(new Pen(Focused ? t.BorderFocus : t.ButtonBorder, t.BorderWidth), x - r / 2 + 0.5f, cy - r + 0.5f, r - 1, 2 * r - 1, r / 2);
    }
}
