/*
 *  System.Forms.dll
 *
 *  CheckBox: a box that is checked or not. RadioButton: one of a group (the radio buttons of the same parent); checking one unchecks the others.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class CheckBox : Control
{
    public override IconKind DefaultIcon => IconKind.CtlCheckBox;

    private bool __checked;
    private bool __hover;

    public event Action CheckedChanged;

    public CheckBox()
    {
        Focusable = true;
    }

    public CheckBox(string text) : this()
    {
        Text = text;
    }

    [Property("Whether the box is checked.", Category = "Behavior", Default = false)]
    public bool Checked
    {
        get => __checked;
        set
        {
            if (__checked != value)
            {
                __checked = value;
                Invalidate();
                OnCheckedChanged();
            }
        }
    }

    public virtual void OnCheckedChanged()
    {
        if (CheckedChanged != null)
            CheckedChanged();
    }

    protected int BoxSize => Math.Max(8, Font.Height - Theme.Px(2));

    public override Size GetPreferredSize()
    {
        Font f = Font;
        int box = BoxSize;
        return new Size(box + Theme.Px(8) + f.MeasureWidth(Text), Math.Max(box, f.Height) + Theme.Px(4));
    }

    // What a click does.
    public virtual void Toggle()
    {
        Checked = !__checked;
    }

    public override void OnClick()
    {
        Toggle();
        base.OnClick();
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
        if (e.Key == Key.Space && !e.Repeat)
        {
            e.Handled = true;
            OnClick();
        }
    }

    protected virtual void DrawBox(Graphics g, int x, int y, int size, Theme t)
    {
        Color border = __hover ? t.BorderFocus : t.ButtonBorder;
        g.FillRoundedRectangle(__checked ? t.Accent : t.Field, x, y, size, size, Math.Max(1, t.Radius / 2));
        g.DrawRoundedRectangle(new Pen(__checked ? t.Accent : border, t.BorderWidth), x + 0.5f, y + 0.5f, size - 1, size - 1, Math.Max(1, t.Radius / 2));

        if (__checked)
        {
            Pen pen = new Pen(t.AccentText, Math.Max(1, t.Px(2)));
            int a = size / 5;
            g.DrawLine(pen, x + a + 1, y + size / 2, x + size / 2 - 1, y + size - a - 2, true);
            g.DrawLine(pen, x + size / 2 - 1, y + size - a - 2, x + size - a - 1, y + a + 1, true);
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Font f = Font;
        int box = BoxSize;
        int y = (Height - box) / 2;

        DrawBox(g, 0, y, box, t);
        g.DrawString(Text, f, Enabled ? ForeColor : t.TextDisabled, box + t.Px(8), (Height - f.Height) / 2);

        if (Focused && Window != null && Window.IsActive)
        {
            int w = f.MeasureWidth(Text);
            g.DrawRectangle(new Pen(t.BorderFocus, t.BorderWidth), box + t.Px(6), (Height - f.Height) / 2 - 1, w + t.Px(4), f.Height + 2);
        }
    }
}

public class RadioButton : CheckBox
{
    public override IconKind DefaultIcon => IconKind.CtlRadioButton;

    public RadioButton() { }
    public RadioButton(string text) : base(text) { }

    public override void Toggle()
    {
        // A radio button is checked by a click; it is unchecked by checking another one.
        Checked = true;
    }

    public override void OnCheckedChanged()
    {
        if (Checked && Parent != null)
        {
            for (int i = 0; i < Parent.Controls.Count; i++)
            {
                RadioButton? other = Parent.Controls[i] as RadioButton;
                if (other != null && other != this && other.Checked)
                    other.Checked = false;
            }
        }

        base.OnCheckedChanged();
    }

    protected override void DrawBox(Graphics g, int x, int y, int size, Theme t)
    {
        g.FillEllipse(t.Field, x, y, size, size);
        g.DrawEllipse(new Pen(Checked ? t.Accent : t.ButtonBorder, t.BorderWidth), x + 0.5f, y + 0.5f, size - 1, size - 1);

        if (Checked)
        {
            int inset = size / 4;
            g.FillEllipse(t.Accent, x + inset, y + inset, size - 2 * inset, size - 2 * inset);
        }
    }
}
