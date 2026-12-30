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

// The list of the windows that the drop-down of a tab strip shows: a row for each page (the title, and an x that closes it at the right), and "Close All" under them.
internal class TabOverflowList : RowsControl
{
    private TabControl __owner;
    private List<TabPage> __pages = new List<TabPage>();
    private int __hover = -1;
    private bool __overClose;

    public TabOverflowList(TabControl owner)
    {
        __owner = owner;
        Border = false;
        Focusable = false;
    }

    // The pages again, the most recently used first.
    public void Fill(List<TabPage> pages)
    {
        __pages = pages;
        RefreshRows();
    }

    public override int RowCount => __pages.Count > 0 ? __pages.Count + 1 : 0;

    public int WidestText()
    {
        int w = Font.MeasureWidth("Close All");
        for (int i = 0; i < __pages.Count; i++)
            w = Math.Max(w, Font.MeasureWidth(__pages[i].Text));

        return w;
    }

    private Rectangle CloseRect(Rectangle r)
    {
        int s = Theme.Px(14);
        return new Rectangle(r.X + r.Width - s - Theme.Px(8), r.Y + (r.Height - s) / 2, s, s);
    }

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        bool all = index == __pages.Count;
        if (index == __hover)
            g.FillRectangle(t.ButtonHover, r.X, r.Y, r.Width, r.Height);

        if (all)
        {
            g.DrawLine(new Pen(t.Border, t.BorderWidth), r.X, r.Y, r.X + r.Width, r.Y);
            g.DrawString("Close All", Font, t.Text, r.X + t.Px(10), r.Y + (r.Height - Font.Height) / 2);
            return;
        }

        bool selected = __pages[index] == __owner.SelectedPage;
        g.DrawString(__pages[index].Text, Font, selected ? t.Accent : t.Text, r.X + t.Px(10), r.Y + (r.Height - Font.Height) / 2);

        Rectangle c = CloseRect(r);
        bool hot = index == __hover && __overClose;
        if (hot)
            g.FillRoundedRectangle(t.ButtonPressed, c.X, c.Y, c.Width, c.Height, t.Radius);

        if (index == __hover)
        {
            int m = Math.Max(3, c.Width / 4);
            Pen pen = new Pen(hot ? t.Text : t.TextDisabled, Math.Max(1, t.Px(1)));
            g.DrawLine(pen, c.X + m, c.Y + m, c.X + c.Width - m, c.Y + c.Height - m, true);
            g.DrawLine(pen, c.X + c.Width - m, c.Y + m, c.X + m, c.Y + c.Height - m, true);
        }
    }

    private Rectangle RowRect(int row)
    {
        return new Rectangle(0, row * RowHeight - ScrollOffset, ViewWidth, RowHeight);
    }

    public override void OnMouseMove(MouseEvent e)
    {
        int row = RowAt(e.Y);
        bool over = row >= 0 && row < __pages.Count && CloseRect(RowRect(row)).Contains(e.X, e.Y);
        if (row != __hover || over != __overClose)
        {
            __hover = row;
            __overClose = over;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        __hover = -1;
        __overClose = false;
        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        int row = RowAt(e.Y);
        if (row < 0)
            return;

        if (row == __pages.Count)
        {
            __owner.CloseAllFromList();
            return;
        }

        if (CloseRect(RowRect(row)).Contains(e.X, e.Y))
        {
            __owner.ClosePageFromList(__pages[row]);
            return;
        }

        __owner.ChooseFromList(__pages[row]);
    }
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
    private List<TabPage> __recent = new List<TabPage>();      // the pages, the one that was used last first
    private Popup? __listPopup;
    private TabOverflowList? __list;
    private bool __overflowHover;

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

                if (v >= 0)
                    Used((TabPage)Controls[v]);

                Invalidate();
                if (SelectedIndexChanged != null)
                    SelectedIndexChanged();
            }
        }
    }

    public TabPage? SelectedPage => __selected >= 0 ? (TabPage)Controls[__selected] : null;

    // The page was used now: it is the first of the recent ones.
    private void Used(TabPage page)
    {
        __recent.Remove(page);
        __recent.Insert(0, page);
    }

    // The pages in the order of use (the pages that were never used are last, in the order of the tabs).
    private List<TabPage> RecentPages()
    {
        List<TabPage> list = new List<TabPage>();
        for (int i = 0; i < __recent.Count; i++)
            if (Controls.IndexOf(__recent[i]) >= 0)
                list.Add(__recent[i]);

        for (int i = 0; i < Controls.Count; i++)
            if (!list.Contains((TabPage)Controls[i]))
                list.Add((TabPage)Controls[i]);

        return list;
    }

    public override void OnChildrenChanged()
    {
        if (__selected < 0 && Controls.Count > 0)
            SelectedIndex = 0;
        else if (__selected >= Controls.Count)
            SelectedIndex = Controls.Count - 1;
        else
            for (int i = 0; i < Controls.Count; i++)
                Controls[i].Visible = i == __selected;

        __recent = RecentPages();
        if (__list != null && __listPopup != null && __listPopup.IsOpen)
        {
            if (Controls.Count == 0)
                __listPopup.Close();
            else
                ShowWindowList();
        }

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

    // The width of the button of the list of the windows (at the right end of the strip, when not all the tabs fit).
    private int OverflowWidth => StripHeight;

    // The tabs that are shown: all of them when they fit, else the ones that were used last (the chosen one is always there), in the order of the tabs. `overflow` tells that some are not.
    private List<int> VisibleTabs(out bool overflow)
    {
        List<int> shown = new List<int>();
        int total = 0;
        for (int i = 0; i < Controls.Count; i++)
            total += TabWidth(i);

        overflow = total > Width && Controls.Count > 1;
        if (!overflow)
        {
            for (int i = 0; i < Controls.Count; i++)
                shown.Add(i);

            return shown;
        }

        int room = Width - OverflowWidth;
        int used = 0;
        List<TabPage> recent = RecentPages();
        for (int k = 0; k < recent.Count; k++)
        {
            int index = Controls.IndexOf(recent[k]);
            int w = TabWidth(index);
            if (shown.Count > 0 && used + w > room)
                continue;

            shown.Add(index);
            used += w;
        }

        shown.Sort();
        overflow = shown.Count < Controls.Count;
        return shown;
    }

    private Rectangle OverflowRect()
    {
        return new Rectangle(Width - OverflowWidth, 0, OverflowWidth, StripHeight);
    }

    private int TabStart(int index)
    {
        bool overflow;
        List<int> shown = VisibleTabs(out overflow);
        int pos = 0;
        for (int k = 0; k < shown.Count; k++)
        {
            if (shown[k] == index)
                return pos;

            pos += TabWidth(shown[k]);
        }

        return -100000;
    }

    // Whether the tab is one of the ones that are shown.
    public bool IsTabShown(int index)
    {
        bool overflow;
        return VisibleTabs(out overflow).Contains(index);
    }

    // Whether some tabs do not fit (the list of the windows is at the right).
    public bool HasOverflow
    {
        get
        {
            bool overflow;
            VisibleTabs(out overflow);
            return overflow;
        }
    }

    // The list of the windows: opens under the button.
    public void ShowWindowList()
    {
        if (Controls.Count == 0 || Window == null)
            return;

        if (__listPopup == null)
        {
            __list = new TabOverflowList(this);
            __listPopup = new Popup();
            __listPopup.Controls.Add(__list);
            __listPopup.Closed += () => { Invalidate(); };
        }

        List<TabPage> pages = RecentPages();
        __list.Fill(pages);
        int rowHeight = Font.Height + 2 * Theme.Px(4);
        __list.RowHeight = rowHeight;
        int w = Math.Max(Theme.Px(160), __list.WidestText() + Theme.Px(10) + Theme.Px(14) + Theme.Px(8) + Theme.Px(10));
        int rows = Math.Min(pages.Count + 1, 16);
        int h = rows * rowHeight + 2 * Theme.BorderWidth;
        // under the button, with the right edge of the list at the right edge of the strip
        Rectangle at = AbsoluteBounds;
        int x = Math.Max(0, at.X + Width - w);
        __listPopup.Show(Window, x, at.Y + StripHeight, w, h);
        __list.SetBounds(Theme.BorderWidth, Theme.BorderWidth, w - 2 * Theme.BorderWidth, h - 2 * Theme.BorderWidth);
        Invalidate();
    }

    public bool WindowListOpen => __listPopup != null && __listPopup.IsOpen;

    internal void ChooseFromList(TabPage page)
    {
        if (__listPopup != null)
            __listPopup.Close();

        int index = Controls.IndexOf(page);
        if (index >= 0)
            SelectedIndex = index;
    }

    // The x of a row: the owner closes the page (it can ask to save); the list stays open for the next one.
    internal void ClosePageFromList(TabPage page)
    {
        int index = Controls.IndexOf(page);
        if (index >= 0)
            RequestClose(index);
    }

    // Close All of the list: every page is asked to close, one after the other (a page that stays, because the user cancelled, stops it).
    internal void CloseAllFromList()
    {
        if (__listPopup != null)
            __listPopup.Close();

        List<TabPage> pages = RecentPages();
        for (int i = 0; i < pages.Count; i++)
        {
            int index = Controls.IndexOf(pages[i]);
            if (index < 0)
                continue;

            RequestClose(index);
            if (Controls.IndexOf(pages[i]) >= 0)
                return;
        }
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

        bool overflow;
        List<int> shown = VisibleTabs(out overflow);
        int pos = 0;
        for (int k = 0; k < shown.Count; k++)
        {
            int w = TabWidth(shown[k]);
            if (x >= pos && x < pos + w)
                return shown[k];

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
        if (e.Button == MouseButton.Left && HasOverflow && OverflowRect().Contains(e.X, e.Y))
        {
            if (WindowListOpen)
                __listPopup!.Close();
            else
                ShowWindowList();

            return;
        }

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
        bool onList = HasOverflow && OverflowRect().Contains(e.X, e.Y);
        if (i != __hover || over != __overClose || onList != __overflowHover)
        {
            __hover = i;
            __overClose = over;
            __overflowHover = onList;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hover >= 0 || __overflowHover)
        {
            __hover = -1;
            __overflowHover = false;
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
        bool overflow;
        List<int> shown = VisibleTabs(out overflow);
        for (int k = 0; k < shown.Count; k++)
        {
            int i = shown[k];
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

        // The button of the list of the windows: a chevron.
        if (overflow)
        {
            Rectangle b = OverflowRect();
            if (__overflowHover || WindowListOpen)
                g.FillRectangle(t.ButtonHover, b.X, b.Y, b.Width, b.Height - 1);

            int s = Math.Max(4, t.Px(5));
            int cx = b.X + b.Width / 2, cy = b.Y + (b.Height - 1) / 2;
            Pen arrow = new Pen(t.Text, Math.Max(1, t.Px(1)));
            g.DrawLine(arrow, cx - s, cy - s / 2, cx, cy + s / 2, true);
            g.DrawLine(arrow, cx, cy + s / 2, cx + s, cy - s / 2, true);
        }

        if (Focused && Window != null && Window.IsActive && __selected >= 0)
            g.DrawRectangle(new Pen(t.BorderFocus, t.BorderWidth), 0, h - 1, Width, 1);
    }
}
