/*
 *  System.Forms.dll
 *
 *  ListView: a table of rows with columns and a header (the "details" view). Columns are added with AddColumn(title, width); a row is a ListViewItem (the text of the first
 *  column, and SubItems for the others). One row is selected (click, Up, Down); SelectionChanged and ItemActivated (double click, Enter) are raised.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class ListViewColumn
{
    public string Title = "";
    public int Width = 100;

    public ListViewColumn(string title, int width)
    {
        Title = title;
        Width = width;
    }
}

public class ListViewItem
{
    public string Text = "";
    public List<string> SubItems = new List<string>();
    public object? Tag;

    // The picture in the ImageList of the list (by position, or by the key when it is not empty) before the text of the first column.
    public int ImageIndex = -1;
    public string ImageKey = "";

    public ListViewItem(string text)
    {
        Text = text;
    }

    public ListViewItem(string text, params string[] subItems) : this(text)
    {
        for (int i = 0; i < subItems.Length; i++)
            SubItems.Add(subItems[i]);
    }

    public string Cell(int column) => column == 0 ? Text : (column - 1 < SubItems.Count ? SubItems[column - 1] : "");
}

internal class ListViewRows : RowsControl
{
    private ListView __owner;

    public ListViewRows(ListView owner)
    {
        __owner = owner;
        Border = false;
    }

    public override int RowCount => __owner.Items.Count;
    public override int ContentWidth => __owner.ColumnsWidth;

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        bool selected = index == __owner.SelectedIndex;
        if (selected)
            g.FillRectangle(Focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);

        Color color = selected && Focused ? t.SelectionText : ForeColor;
        int x = r.X;
        ListViewItem item = __owner.Items[index];
        for (int c = 0; c < __owner.Columns.Count; c++)
        {
            g.Save();
            g.IntersectClip(new Rectangle(x, r.Y, __owner.Columns[c].Width, r.Height));
            int textX = x + t.Px(6);
            Bitmap? picture = c == 0 && __owner.ImageList != null ? __owner.ImageList.Find(item.ImageIndex, item.ImageKey) : null;
            if (picture != null)
            {
                int size = Math.Min(Icons.RowSize(t), r.Height - 2);
                g.DrawImage(picture, new Rectangle(textX, r.Y + (r.Height - size) / 2, size, size), true);
                textX += size + t.Px(5);
            }

            g.DrawString(item.Cell(c), Font, color, textX, r.Y + (r.Height - Font.Height) / 2);
            g.Restore();
            x += __owner.Columns[c].Width;
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            int row = RowAt(e.Y);
            if (row >= 0)
                __owner.SelectedIndex = row;

            if (e.Clicks >= 2 && row >= 0)
                __owner.Activate();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case Key.Up: __owner.SelectedIndex = Math.Max(0, __owner.SelectedIndex - 1); e.Handled = true; break;
            case Key.Down: __owner.SelectedIndex = Math.Min(__owner.Items.Count - 1, __owner.SelectedIndex + 1); e.Handled = true; break;
            case Key.Home: __owner.SelectedIndex = __owner.Items.Count > 0 ? 0 : -1; e.Handled = true; break;
            case Key.End: __owner.SelectedIndex = __owner.Items.Count - 1; e.Handled = true; break;
            case Key.Enter: __owner.Activate(); e.Handled = true; break;
        }

        if (e.Handled && __owner.SelectedIndex >= 0)
            EnsureVisible(__owner.SelectedIndex);
    }

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);
        __owner.RowsScrolled(ScrollX);
    }

    public void Refresh() => RefreshRows();
}

public class ListView : Control
{
    public override IconKind DefaultIcon => IconKind.CtlListView;

    private List<ListViewColumn> __columns = new List<ListViewColumn>();
    private List<ListViewItem> __items = new List<ListViewItem>();
    private ListViewRows __rows;
    private ImageList? __images;
    private int __selected = -1;

    // The pictures of the items (ListViewItem.ImageIndex / ImageKey).
    public ImageList? ImageList
    {
        get => __images;
        set { __images = value; __rows.Refresh(); }
    }

    private int __seenScroll;

    public event Action SelectionChanged;
    public event Action ItemActivated;

    public ListView()
    {
        __rows = new ListViewRows(this);
        Controls.Add(__rows);
        Focusable = false;
    }

    public List<ListViewColumn> Columns => __columns;
    public List<ListViewItem> Items => __items;

    public ListViewColumn AddColumn(string title, int width)
    {
        ListViewColumn c = new ListViewColumn(title, width);
        __columns.Add(c);
        Changed();
        return c;
    }

    public ListViewItem AddItem(string text, params string[] subItems)
    {
        ListViewItem item = new ListViewItem(text, subItems);
        __items.Add(item);
        Changed();
        return item;
    }

    public void Clear()
    {
        __items.Clear();
        __selected = -1;
        Changed();
    }

    // Call after the items or the columns were changed directly.
    public void Changed()
    {
        __rows.Refresh();
        Invalidate();
    }

    public int ColumnsWidth
    {
        get
        {
            int w = 0;
            for (int i = 0; i < __columns.Count; i++)
                w += __columns[i].Width;

            return w;
        }
    }

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= __items.Count ? -1 : value;
            if (v == __selected)
                return;

            __selected = v;
            __rows.Invalidate();
            if (SelectionChanged != null)
                SelectionChanged();
        }
    }

    public ListViewItem? SelectedItem => __selected >= 0 ? __items[__selected] : null;

    public int HeaderHeight => Font.Height + 2 * Theme.Px(4);

    public void Activate()
    {
        if (ItemActivated != null)
            ItemActivated();
    }

    // The rows were scrolled sideways: the header follows.
    internal void RowsScrolled(int x)
    {
        if (x != __seenScroll)
        {
            __seenScroll = x;
            Invalidate();
        }
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(300), Theme.Px(150));

    public override void LayoutChildren()
    {
        int h = HeaderHeight;
        __rows.SetBounds(0, h, Width, Math.Max(0, Height - h));
        __rows.Refresh();
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int h = HeaderHeight;
        g.FillRectangle(t.ButtonFace, 0, 0, Width, h);
        Pen line = new Pen(t.Border, t.BorderWidth);
        int x = -__seenScroll;
        for (int c = 0; c < __columns.Count; c++)
        {
            g.Save();
            g.IntersectClip(new Rectangle(x, 0, __columns[c].Width, h));
            g.DrawString(__columns[c].Title, Font, ForeColor, x + t.Px(6), (h - Font.Height) / 2);
            g.Restore();
            x += __columns[c].Width;
            g.DrawLine(line, x - 1, 0, x - 1, h);
        }

        g.DrawLine(line, 0, h - 1, Width, h - 1);
        g.DrawRectangle(new Pen(__rows.Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
    }
}
