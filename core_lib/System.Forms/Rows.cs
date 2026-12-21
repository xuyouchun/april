/*
 *  System.Forms.dll
 *
 *  RowsControl: the base of the controls that show a column of rows of the same height and scroll them (ListBox, TreeView, the lists of the editors).
 *  The ones that derive give RowCount and DrawRow; the base has the bar, the wheel, the painting of the visible rows and the border.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class RowsControl : Control
{
    private ScrollBar __bar;
    private int __rowHeight;
    private bool __border = true;

    public RowsControl()
    {
        Focusable = true;
        __bar = new ScrollBar(Orientation.Vertical);
        __bar.Focusable = false;
        __bar.ValueChanged += OnBarChanged;
        Controls.Add(__bar);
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

    public int ViewHeight => Height;
    public int ViewWidth => __bar.Visible ? Width - __bar.Width : Width;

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
        bool need = total > Height;
        __bar.Visible = need;
        __bar.SetBounds(Width - Theme.ScrollBarWidth, 0, Theme.ScrollBarWidth, Height);
        __bar.SmallChange = RowHeight;
        __bar.SetRange(total, Height);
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
        if (y < 0 || y >= Height)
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
        else if (bottom > __bar.Value + Height)
            __bar.Value = bottom - Height;
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        if (__bar.Visible)
        {
            __bar.Value = __bar.Value - e.DeltaY / 120 * RowHeight * 3;
            e.Handled = true;
        }
    }

    // The number of the rows that fit.
    public int PageRows => Math.Max(1, Height / RowHeight);

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : (Enabled ? t.Field : t.FieldDisabled), 0, 0, Width, Height);

        int h = RowHeight;
        int first = __bar.Value / h;
        int count = RowCount;
        int w = ViewWidth;

        for (int i = first; i < count; i++)
        {
            int y = i * h - __bar.Value;
            if (y >= Height)
                break;

            g.Save();
            g.IntersectClip(new Rectangle(0, y, w, h));
            DrawRow(g, i, new Rectangle(0, y, w, h));
            g.Restore();
        }

        if (__border)
            g.DrawRectangle(new Pen(Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
    }
}

// A list of texts: one can be selected.
public class ListBox : RowsControl
{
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

    // The row under the mouse is shown (the lists that are popups).
    public bool HotTrack
    {
        get => __hotTrack;
        set { __hotTrack = value; }
    }

    public void Add(string item) { __items.Add(item); __icons.Add(-1); RefreshRows(); }

    // An item with an icon before the text.
    public void Add(string item, IconKind icon) { __items.Add(item); __icons.Add((int)icon); RefreshRows(); }
    public void Insert(int index, string item) { __items.Insert(index, item); __icons.Insert(index, -1); RefreshRows(); }

    public void RemoveAt(int index)
    {
        __items.RemoveAt(index);
        __icons.RemoveAt(index);
        if (__selected >= __items.Count)
            SelectedIndex = __items.Count - 1;

        RefreshRows();
    }

    public void Clear()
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

    private void RaiseSelectionChanged()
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
