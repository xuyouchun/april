/*
 *  System.Forms.dll
 *
 *  TabControl: a strip of tabs over pages. A TabPage is a panel whose Text is the title; only the page of the selected tab is shown.
 */

import System;
import System.Drawing;

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class TabPage : Panel
{
    public TabPage() { Border = false; }
    public TabPage(string title) : this() { Text = title; }
}

public class TabControl : Control
{
    private int __selected = -1;
    private int __hover = -1;

    public event Action SelectedIndexChanged;

    public TabControl()
    {
        Focusable = true;
    }

    public int PageCount => Controls.Count;
    public TabPage GetPage(int index) => (TabPage)Controls[index];

    public void AddPage(TabPage page) { Controls.Add(page); }

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= Controls.Count ? -1 : value;
            if (v != __selected)
            {
                __selected = v;
                for (int i = 0; i < Controls.Count; i++)
                    Controls[i].Visible = i == v;

                Invalidate();
                if (SelectedIndexChanged != null)
                    SelectedIndexChanged();
            }
        }
    }

    public TabPage? SelectedPage => __selected >= 0 ? (TabPage)Controls[__selected] : null;

    public override void OnChildrenChanged()
    {
        if (__selected < 0 && Controls.Count > 0)
            SelectedIndex = 0;
        else if (__selected >= Controls.Count)
            SelectedIndex = Controls.Count - 1;
        else
            for (int i = 0; i < Controls.Count; i++)
                Controls[i].Visible = i == __selected;

        base.OnChildrenChanged();
    }

    public int StripHeight => Font.Height + 2 * Theme.Px(6);

    private int TabWidth(int index) => Font.MeasureWidth(Controls[index].Text) + 2 * Theme.Px(14);

    private int TabAt(int x, int y)
    {
        if (y < 0 || y >= StripHeight)
            return -1;

        int pos = 0;
        for (int i = 0; i < Controls.Count; i++)
        {
            int w = TabWidth(i);
            if (x >= pos && x < pos + w)
                return i;

            pos += w;
        }

        return -1;
    }

    public override void LayoutChildren()
    {
        int top = StripHeight;
        for (int i = 0; i < Controls.Count; i++)
            Controls[i].SetBounds(0, top, Width, Math.Max(0, Height - top));
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            int i = TabAt(e.X, e.Y);
            if (i >= 0)
                SelectedIndex = i;
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        int i = TabAt(e.X, e.Y);
        if (i != __hover)
        {
            __hover = i;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hover >= 0)
        {
            __hover = -1;
            Invalidate();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Left && __selected > 0)
        {
            SelectedIndex = __selected - 1;
            e.Handled = true;
        }
        else if (e.Key == Key.Right && __selected < Controls.Count - 1)
        {
            SelectedIndex = __selected + 1;
            e.Handled = true;
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Font f = Font;
        int h = StripHeight;

        g.FillRectangle(t.Window, 0, 0, Width, h);
        g.DrawLine(new Pen(t.Border, t.BorderWidth), 0, h - 1, Width, h - 1);

        int x = 0;
        for (int i = 0; i < Controls.Count; i++)
        {
            int w = TabWidth(i);
            bool on = i == __selected;

            if (on)
            {
                g.FillRectangle(t.Panel, x, 0, w, h);
                g.FillRectangle(t.Accent, x, 0, w, Math.Max(2, t.Px(2)));
                g.FillRectangle(t.Panel, x, h - 1, w, 1);
            }
            else if (i == __hover)
            {
                g.FillRectangle(t.ButtonHover, x, 0, w, h - 1);
            }

            g.DrawString(Controls[i].Text, f, on ? t.Text : t.TextDisabled, x + t.Px(14), (h - f.Height) / 2);
            x += w;
        }

        if (Focused && Window != null && Window.IsActive && __selected >= 0)
            g.DrawRectangle(new Pen(t.BorderFocus, t.BorderWidth), 0, h - 1, Width, 1);
    }
}
