/*
 *  System.Forms.dll
 *
 *  TabControl: a strip of tabs over pages. A TabPage is a panel whose Text is the title; only the page of the selected tab is shown.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class TabPage : Panel
{
    private int __icon = -1;

    // The icon before the title of the tab (none by default).
    public bool HasIcon => __icon >= 0;

    public IconKind Icon
    {
        get => (IconKind)__icon;
        set
        {
            __icon = (int)value;
            if (Parent != null)
            {
                Parent.Invalidate();
                Parent.RequestLayout();
            }
        }
    }

    public TabPage() { Border = false; }
    public TabPage(string title) : this() { Text = title; }
}

public class TabControl : Control
{
    public override IconKind DefaultIcon => IconKind.CtlTabControl;

    private int __selected = -1;
    private int __hover = -1;
    private bool __closeButtons;
    private bool __overClose;

    public event Action SelectedIndexChanged;

    // A tab asks to be closed (its x was clicked, or the middle button was pressed on it): the owner decides, the control does not remove the page.
    public event Action<int> TabCloseRequested;

    // A tab is dragged (the pointer moved a few pixels with the button down; only when someone listens): the index and the point on the screen. The move goes on until the
    // button is released: then TabDragEnded tells it (true: released over the control that the owner chose, the owner decides, the control does not move the page).
    public event Action<int, int, int> TabDragStarted;
    public event Action<int, int> TabDragMoved;
    public event Action TabDragCanceled;
    public event Action<int, int> TabDragEnded;

    private int __pressTab = -1;
    private int __pressX, __pressY;
    private bool __dragging;
    private int __contextTab = -1;

    // The tab that the right button was pressed on last (-1: it was pressed elsewhere): the menu of the control (ContextMenu) is for it. The tab is selected too.
    public int ContextTab => __contextTab;

    // Each tab has an x at its right.
    public bool ShowCloseButtons
    {
        get => __closeButtons;
        set { __closeButtons = value; Invalidate(); RequestLayout(); }
    }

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

    private int CloseSize => Theme.Px(14);

    private int IconSpace(int index)
    {
        TabPage? page = Controls[index] as TabPage;
        return page != null && page.HasIcon ? Icons.RowSize(Theme) + Theme.Px(6) : 0;
    }

    private int TabWidth(int index) => IconSpace(index) + Font.MeasureWidth(Controls[index].Text) + 2 * Theme.Px(14) + (__closeButtons ? CloseSize + Theme.Px(4) : 0);

    // The square of the x of a tab that starts at the x.
    private Rectangle CloseRect(int tabX, int tabWidth)
    {
        int s = CloseSize;
        return new Rectangle(tabX + tabWidth - s - Theme.Px(8), (StripHeight - s) / 2, s, s);
    }

    private int TabStart(int index)
    {
        int pos = 0;
        for (int i = 0; i < index; i++)
            pos += TabWidth(i);

        return pos;
    }

    // Whether the point is on the x of the tab.
    private bool OnClose(int index, int x, int y)
    {
        return __closeButtons && index >= 0 && CloseRect(TabStart(index), TabWidth(index)).Contains(x, y);
    }

    private void RequestClose(int index)
    {
        if (TabCloseRequested != null)
            TabCloseRequested(index);
    }

    // The place of the tab, in the coordinates of the control.
    public Rectangle TabBounds(int index)
    {
        return new Rectangle(TabStart(index), 0, TabWidth(index), StripHeight);
    }

    // The tab under the pointer of the window (-1: the pointer is not on a tab, or the control has no window).
    public int TabAtPointer()
    {
        Window? window = Window;
        if (window == null)
            return -1;

        Point p = window.MousePosition;
        Rectangle b = AbsoluteBounds;
        return TabAt(p.X - b.X, p.Y - b.Y);
    }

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
        int i = TabAt(e.X, e.Y);
        if (e.Button == MouseButton.Right)
        {
            __contextTab = i;
            if (i >= 0)
                SelectedIndex = i;
        }

        if (i < 0)
            return;

        if (e.Button == MouseButton.Left)
        {
            if (OnClose(i, e.X, e.Y))
            {
                RequestClose(i);
            }
            else
            {
                SelectedIndex = i;
                __pressTab = i;
                __pressX = e.X;
                __pressY = e.Y;
                __dragging = false;
            }
        }
        else if (e.Button == MouseButton.Middle && __closeButtons)
        {
            RequestClose(i);
        }
    }

    public override void OnCaptureLost()
    {
        if (__dragging && TabDragCanceled != null)
            TabDragCanceled();

        __dragging = false;
        __pressTab = -1;
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (__dragging)
        {
            Point p = PointToScreen(e.X, e.Y);
            __dragging = false;
            __pressTab = -1;
            if (TabDragEnded != null)
                TabDragEnded(p.X, p.Y);
        }

        __pressTab = -1;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__pressTab >= 0 && TabDragStarted != null)
        {
            Point p = PointToScreen(e.X, e.Y);
            if (!__dragging)
            {
                int dx = e.X - __pressX, dy = e.Y - __pressY;
                if (dx * dx + dy * dy >= 36)
                {
                    __dragging = true;
                    TabDragStarted(__pressTab, p.X, p.Y);
                }
            }
            else if (TabDragMoved != null)
            {
                TabDragMoved(p.X, p.Y);
            }
        }

        int i = TabAt(e.X, e.Y);
        bool over = OnClose(i, e.X, e.Y);
        if (i != __hover || over != __overClose)
        {
            __hover = i;
            __overClose = over;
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

            int textX = x + t.Px(14);
            TabPage? tab = Controls[i] as TabPage;
            if (tab != null && tab.HasIcon)
            {
                int size = Icons.RowSize(t);
                Icons.Draw(g, tab.Icon, textX, (h - size) / 2, size, on ? t.Text : t.TextDisabled);
                textX += size + t.Px(6);
            }

            g.DrawString(Controls[i].Text, f, on ? t.Text : t.TextDisabled, textX, (h - f.Height) / 2);

            // The x: seen on the tab that is selected and on the one that the pointer is over.
            if (__closeButtons && (on || i == __hover))
            {
                Rectangle c = CloseRect(x, w);
                bool hot = i == __hover && __overClose;
                if (hot)
                    g.FillRoundedRectangle(t.ButtonPressed, c.X, c.Y, c.Width, c.Height, t.Radius);

                int m = Math.Max(3, c.Width / 4);
                Pen pen = new Pen(hot || on ? t.Text : t.TextDisabled, Math.Max(1, t.Px(1)));
                g.DrawLine(pen, c.X + m, c.Y + m, c.X + c.Width - m, c.Y + c.Height - m, true);
                g.DrawLine(pen, c.X + c.Width - m, c.Y + m, c.X + m, c.Y + c.Height - m, true);
            }

            x += w;
        }

        if (Focused && Window != null && Window.IsActive && __selected >= 0)
            g.DrawRectangle(new Pen(t.BorderFocus, t.BorderWidth), 0, h - 1, Width, 1);
    }
}
