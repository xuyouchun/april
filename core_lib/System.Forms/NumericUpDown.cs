/*
 *  System.Forms.dll
 *
 *  NumericUpDown: a box of a number with two small buttons (the arrows Up and Down of the keys work too) that add and take away Increment. The text is read when Enter is
 *  pressed or the box loses the focus; a text that is not a number goes back to the value. ValueChanged is raised when the value changes.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class NumericUpDown : Control
{
    public override IconKind DefaultIcon => IconKind.CtlNumericUpDown;

    private TextBox __box = new TextBox();
    private double __min, __max = 100, __value, __step = 1;
    private int __places;

    public event Action ValueChanged;

    public NumericUpDown()
    {
        __box.Text = "0";
        __box.EnterPressed += Commit;
        __box.LostFocus += Commit;
        Controls.Add(__box);
    }

    [Property("The smallest value.", Category = "Behavior")]
    public double Minimum
    {
        get => __min;
        set { __min = value; if (__max < __min) __max = __min; Value = __value; }
    }

    [Property("The largest value.", Category = "Behavior")]
    public double Maximum
    {
        get => __max;
        set { __max = value; if (__min > __max) __min = __max; Value = __value; }
    }

    public double Increment
    {
        get => __step;
        set { __step = value; }
    }

    // The number of the digits after the point.
    public int DecimalPlaces
    {
        get => __places;
        set { __places = Math.Max(0, value); ShowValue(); }
    }

    [Property("The current value.", Category = "Behavior")]
    public double Value
    {
        get => __value;
        set
        {
            double v = Math.Max(__min, Math.Min(__max, Math.Round(value, __places)));
            bool changed = v != __value;
            __value = v;
            ShowValue();
            if (changed && ValueChanged != null)
                ValueChanged();
        }
    }

    // The text of the box.
    public string FieldText => __box.Text;

    private void ShowValue()
    {
        __box.Text = __places == 0 ? ((long)Math.Round(__value)).ToString() : __value.ToString();
    }

    // Reads the text of the box as the value.
    public void Commit()
    {
        double v;
        if (double.TryParse(__box.Text.Trim(), out v))
            Value = v;
        else
            ShowValue();
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(90), Font.Height + 2 * Theme.Px(6));

    private int SpinWidth => Theme.Px(18);

    public override void LayoutChildren()
    {
        __box.SetBounds(0, 0, Math.Max(0, Width - SpinWidth), Height);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && e.X >= Width - SpinWidth)
        {
            Commit();
            Value = __value + (e.Y < Height / 2 ? __step : -__step);
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Up) { Commit(); Value = __value + __step; e.Handled = true; }
        else if (e.Key == Key.Down) { Commit(); Value = __value - __step; e.Handled = true; }
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        if (__box.Focused)
        {
            Value = __value + (e.DeltaY > 0 ? __step : -__step);
            e.Handled = true;
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int sw = SpinWidth, x = Width - sw;
        g.FillRectangle(Enabled ? t.ButtonFace : t.ButtonDisabled, x, 0, sw, Height);
        Pen border = new Pen(t.Border, t.BorderWidth);
        g.DrawRectangle(border, 0, 0, Width, Height);
        g.DrawLine(border, x, 0, x, Height);
        g.DrawLine(border, x, Height / 2, Width, Height / 2);
        Pen arrow = new Pen(Enabled ? t.Text : t.TextDisabled, 1);
        int cx = x + sw / 2, a = Math.Max(2, t.Px(3)), uy = Height / 4, dy = Height * 3 / 4;
        g.DrawLine(arrow, cx - a, uy + a / 2, cx, uy - a / 2, true);
        g.DrawLine(arrow, cx, uy - a / 2, cx + a, uy + a / 2, true);
        g.DrawLine(arrow, cx - a, dy - a / 2, cx, dy + a / 2, true);
        g.DrawLine(arrow, cx, dy + a / 2, cx + a, dy - a / 2, true);
    }
}
