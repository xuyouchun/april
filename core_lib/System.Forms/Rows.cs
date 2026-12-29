/*
 *  System.Forms.dll
 *
 *  RowsControl: the base of the controls that show a column of rows of the same height and scroll them (ListBox, TreeView, the lists of the editors).
 *  The ones that derive give RowCount and DrawRow; the base has the bar, the wheel, the painting of the visible rows and the border. A control whose rows are
 *  wider than the view says it with ContentWidth: then it has a bar below too, and DrawRow is given the row as wide as the content, moved to the left by the scroll.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class RowsControl : Control
{
    private ScrollBar __bar;
    private ScrollBar __hbar;
    private int __rowHeight;
    private bool __border = true;

    public RowsControl()
    {
        Focusable = true;
        __bar = new ScrollBar(Orientation.Vertical);
        __bar.Focusable = false;
        __bar.ValueChanged += OnBarChanged;
        Controls.Add(__bar);

        __hbar = new ScrollBar(Orientation.Horizontal);
        __hbar.Focusable = false;
        __hbar.Visible = false;
        __hbar.ValueChanged += OnBarChanged;
        Controls.Add(__hbar);
    }

    public bool Border
    {
        get => __border;
        set { __border = value; Invalidate(); }
    }

    // The number of the rows.
    public virtual int RowCount => 0;

    // The height of a row (0: the height of the font and some space).
    public int RowHeight
    {
        get => __rowHeight > 0 ? __rowHeight : Font.Height + 2 * Theme.Px(2);
        set { __rowHeight = value; RequestLayout(); Invalidate(); }
    }

    // Draws row `index` in `r` (the coordinates of the control; the clip is the row).
    public virtual void DrawRow(Graphics g, int index, Rectangle r) { }

    // The width that the rows need (0: the rows are as wide as the view and there is no bar below). Derived controls give it; call RefreshRows when it changed.
    public virtual int ContentWidth => 0;

    public int ViewHeight => __hbar.Visible ? Height - __hbar.Height : Height;
    public int ViewWidth => __bar.Visible ? Width - __bar.Width : Width;

    // The first pixel of the width that is seen.
    public int ScrollX
    {
        get => __hbar.Visible ? __hbar.Value : 0;
        set { if (__hbar.Visible) __hbar.Value = value; }
    }

    public bool HasHorizontalBar => __hbar.Visible;
    public bool HasVerticalBar => __bar.Visible;

    // The first pixel of the content that is seen.
    public int ScrollOffset
    {
        get => __bar.Value;
        set { __bar.Value = value; }
    }

    public int FirstVisibleRow => __bar.Value / RowHeight;

    // Call when the rows changed (count or content).
    public void RefreshRows()
    {
        UpdateBar();
        Invalidate();
    }

    private void UpdateBar()
    {
        int total = RowCount * RowHeight;
        int content = ContentWidth;
        int w = Theme.ScrollBarWidth;

        // Each bar takes a part of the other one's room: the second is looked at when the first is there.
        bool needV = total > Height;
        bool needH = content > Width - (needV ? w : 0);
        if (needH)
            needV = total > Height - w;

        int viewH = needH ? Height - w : Height;
        int viewW = needV ? Width - w : Width;

        __bar.Visible = needV;
        __bar.SetBounds(Width - w, 0, w, viewH);
        __bar.SmallChange = RowHeight;
        __bar.SetRange(total, viewH);

        __hbar.Visible = needH;
        __hbar.SetBounds(0, Height - w, viewW, w);
        __hbar.SmallChange = Math.Max(1, Theme.Px(24));
        __hbar.SetRange(content, viewW);
    }

    public override void LayoutChildren()
    {
        UpdateBar();
    }

    private void OnBarChanged()
    {
        Invalidate();
    }

    // The row at the y of the control (-1: none).
    public int RowAt(int y)
    {
        if (y < 0 || y >= ViewHeight)
            return -1;

        int row = (y + __bar.Value) / RowHeight;
        return row < RowCount ? row : -1;
    }

    // Scrolls so that the row is seen.
    public void EnsureVisible(int row)
    {
        if (row < 0 || row >= RowCount)
            return;

        int top = row * RowHeight;
        int bottom = top + RowHeight;

        if (top < __bar.Value)
            __bar.Value = top;
        else if (bottom > __bar.Value + ViewHeight)
            __bar.Value = bottom - ViewHeight;
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        // The wheel with Shift (or the side wheel, or a list that has only the bar below) goes sideways.
        bool sideways = (e.Modifiers & Modifiers.Shift) != 0 || e.DeltaX != 0 || !__bar.Visible;
        if (sideways && __hbar.Visible)
        {
            int delta = e.DeltaX != 0 ? e.DeltaX : e.DeltaY;
            __hbar.Value = __hbar.Value - delta / 120 * __hbar.SmallChange * 3;
            e.Handled = true;
        }
        else if (__bar.Visible)
        {
            __bar.Value = __bar.Value - e.DeltaY / 120 * RowHeight * 3;
            e.Handled = true;
        }
    }

    // The number of the rows that fit.
    public int PageRows => Math.Max(1, ViewHeight / RowHeight);

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : (Enabled ? t.Field : t.FieldDisabled), 0, 0, Width, Height);

        int h = RowHeight;
        int first = __bar.Value / h;
        int count = RowCount;
        int w = ViewWidth;
        int viewH = ViewHeight;
        int x = -ScrollX;
        int rowW = Math.Max(w, ContentWidth);

        for (int i = first; i < count; i++)
        {
            int y = i * h - __bar.Value;
            if (y >= viewH)
                break;

            g.Save();
            g.IntersectClip(new Rectangle(0, y, w, h));
            DrawRow(g, i, new Rectangle(x, y, rowW, h));
            g.Restore();
        }

        if (__border)
            g.DrawRectangle(new Pen(Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
    }
}

// A list of texts: one can be selected.
public class ListBox : RowsControl
{
    public override IconKind DefaultIcon => IconKind.CtlListBox;

    private List<string> __items = new List<string>();
    private List<int> __icons = new List<int>();
    private int __selected = -1;
    private int __hover = -1;
    private bool __hotTrack;

    public event Action SelectionChanged;
    public event Action ItemActivated;

    public ListBox() { }

    public override int RowCount => __items.Count;
    public int Count => __items.Count;
    public string this[int index] => __items[index];

    // The list has a bar below when an item is wider than it (off: the items are cut, as the lists of the popups have it).
    public bool HorizontalScroll
    {
        get => __horizontal;
        set { __horizontal = value; RefreshRows(); }
    }

    private bool __horizontal;

    public override int ContentWidth
    {
        get
        {
            if (!__horizontal)
                return 0;

            int w = 0;
            for (int i = 0; i < __items.Count; i++)
                w = Math.Max(w, Font.MeasureWidth(__items[i]) + (__icons[i] >= 0 ? Icons.RowSize(Theme) + Theme.Px(5) : 0));

            return w + 2 * Theme.Px(8);
        }
    }

    // The row under the mouse is shown (the lists that are popups).
    public bool HotTrack
    {
        get => __hotTrack;
        set { __hotTrack = value; }
    }

    public virtual void Add(string item) { __items.Add(item); __icons.Add(-1); RefreshRows(); }

    // An item with an icon before the text.
    public virtual void Add(string item, IconKind icon) { __items.Add(item); __icons.Add((int)icon); RefreshRows(); }
    public virtual void Insert(int index, string item) { __items.Insert(index, item); __icons.Insert(index, -1); RefreshRows(); }

    public virtual void RemoveAt(int index)
    {
        __items.RemoveAt(index);
        __icons.RemoveAt(index);
        if (__selected >= __items.Count)
            SelectedIndex = __items.Count - 1;

        RefreshRows();
    }

    public virtual void Clear()
    {
        __items.Clear();
        __icons.Clear();
        __selected = -1;
        RefreshRows();
        RaiseSelectionChanged();
    }

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= __items.Count ? -1 : value;
            if (v != __selected)
            {
                __selected = v;
                EnsureVisible(v);
                Invalidate();
                RaiseSelectionChanged();
            }
        }
    }

    public string? SelectedItem => __selected >= 0 ? __items[__selected] : null;

    public override string? GetCopyText() => SelectedItem;

    protected void RaiseSelectionChanged()
    {
        if (SelectionChanged != null)
            SelectionChanged();
    }

    // The width that shows the longest item.
    public override Size GetPreferredSize()
    {
        int w = 0;
        for (int i = 0; i < __items.Count; i++)
            w = Math.Max(w, Font.MeasureWidth(__items[i]) + (__icons[i] >= 0 ? Icons.RowSize(Theme) + Theme.Px(5) : 0));

        return new Size(w + 2 * Theme.Px(8), Math.Min(__items.Count, 8) * RowHeight);
    }

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        bool selected = index == __selected;
        bool hot = __hotTrack && index == __hover;

        if (selected)
            g.FillRectangle(Focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);
        else if (hot)
            g.FillRectangle(t.ButtonHover, r.X, r.Y, r.Width, r.Height);

        Font f = Font;
        Color fore = selected ? t.SelectionText : (Enabled ? ForeColor : t.TextDisabled);
        int x = r.X + t.Px(8);
        if (__icons[index] >= 0)
        {
            int size = Math.Min(Icons.RowSize(t), r.Height - 2);
            Icons.Draw(g, (IconKind)__icons[index], x, r.Y + (r.Height - size) / 2, size, fore);
            x += size + t.Px(5);
        }

        g.DrawString(__items[index], f, fore, x, r.Y + (r.Height - f.Height) / 2);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        int row = RowAt(e.Y);
        if (row >= 0)
        {
            SelectedIndex = row;
            if (e.Clicks >= 2 && ItemActivated != null)
                ItemActivated();
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__hotTrack)
        {
            int row = RowAt(e.Y);
            if (row != __hover)
            {
                __hover = row;
                Invalidate();
            }
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (__hotTrack && e.Button == MouseButton.Left && RowAt(e.Y) >= 0 && e.X >= 0 && e.X < Width && ItemActivated != null)
            ItemActivated();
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
        int n = __items.Count;
        if (n == 0)
            return;

        switch (e.Key)
        {
            case Key.Up: SelectedIndex = Math.Max(0, __selected - 1); break;
            case Key.Down: SelectedIndex = Math.Min(n - 1, __selected + 1); break;
            case Key.PageUp: SelectedIndex = Math.Max(0, __selected - PageRows); break;
            case Key.PageDown: SelectedIndex = Math.Min(n - 1, __selected + PageRows); break;
            case Key.Home: SelectedIndex = 0; break;
            case Key.End: SelectedIndex = n - 1; break;
            case Key.Enter:
                if (ItemActivated != null)
                    ItemActivated();
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
