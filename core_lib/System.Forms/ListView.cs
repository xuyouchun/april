/*
 *  System.Forms.dll
 *
 *  ListView: a list of items that is shown in one of five views (View):
 *    Details    rows with columns and a header (the first column is the text of the item, SubItems are the others);
 *    List       the items one under the other, in columns that fill from the top (the view scrolls sideways);
 *    SmallIcon  a small picture and the text, row after row;
 *    LargeIcon  a large picture with the text under it, row after row;
 *    Tile       a large picture, the text and the first of the sub items under it, row after row.
 *  The pictures are those of ImageList (ListViewItem.ImageIndex / ImageKey). With CheckBoxes every item has a box (Checked, ItemChecked). With ShowGroups the items are put
 *  together by their Group (the groups are in the order of their first item, the items of a group keep their order) and every group has a header.
 *
 *  One item is selected (click, the arrows, Home, End); SelectionChanged and ItemActivated (double click, Enter) are raised. The columns are ListViewColumn components, so a form
 *  file lists them: `ListView l (view: details) { ListViewColumn name (title: "Name", width: 120) }`; `items: ["a" "b"]` adds items.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public enum ListViewMode { Details, List, SmallIcon, LargeIcon, Tile }

public class ListViewColumn : Component
{
    private string __title = "";
    private int __width = 100;

    public ListViewColumn() { }

    public ListViewColumn(string title, int width)
    {
        __title = title;
        __width = width;
    }

    [Property("The text of the header of the column.", Category = "Appearance")]
    public string Title
    {
        get => __title;
        set { __title = value == null ? "" : value; }
    }

    [Property("The width of the column, in pixels.", Category = "Layout")]
    public int Width
    {
        get => __width;
        set { __width = Math.Max(10, value); }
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

    // The group of the item (ListView.ShowGroups) and whether its box is checked (ListView.CheckBoxes).
    public string Group = "";
    public bool Checked;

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

    public override int RowCount => __owner.EntryCount;
    public override int ContentWidth => __owner.ColumnsWidth;

    // The width that the box takes before the first column.
    private int Lead => __owner.CheckBoxes ? ListView.BoxSize(Theme) + Theme.Px(8) : 0;

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        int e = __owner.EntryAt(index);
        if (e < 0)
        {
            // the header of a group
            g.DrawString(__owner.GroupName(__owner.EntryValue(index)), Font, t.Accent, r.X + t.Px(6), r.Y + (r.Height - Font.Height) / 2);
            g.DrawLine(new Pen(t.Border, t.BorderWidth), r.X, r.Y + r.Height - 1, r.X + Math.Max(r.Width, ViewWidth), r.Y + r.Height - 1);
            return;
        }

        bool selected = __owner.IsSelected(e);
        if (selected)
            g.FillRectangle(Focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);

        Color color = selected && Focused ? t.SelectionText : ForeColor;
        int x = r.X;
        ListViewItem item = __owner.Items[e];
        int lead = Lead;
        if (lead > 0)
        {
            int box = ListView.BoxSize(t);
            ListView.DrawBox(g, t, x + t.Px(6), r.Y + (r.Height - box) / 2, box, item.Checked, Enabled);
        }

        for (int c = 0; c < __owner.Columns.Count; c++)
        {
            g.Save();
            g.IntersectClip(new Rectangle(x, r.Y, __owner.Columns[c].Width, r.Height));
            int textX = x + t.Px(6) + (c == 0 ? lead : 0);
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
        // The right button selects the item under the pointer before the menu of the list opens (on the empty part of the list nothing is selected).
        if (e.Button == MouseButton.Right)
        {
            int rightRow = RowAt(e.Y);
            int rightItem = rightRow >= 0 ? __owner.EntryAt(rightRow) : -1;
            if (rightItem >= 0)
                __owner.ItemClick(rightItem, e.Modifiers, true);
            else
                __owner.SelectedIndex = -1;
        }

        if (e.Button == MouseButton.Left)
        {
            int row = RowAt(e.Y);
            int item = row >= 0 ? __owner.EntryAt(row) : -1;
            if (row < 0)
                __owner.SelectedIndex = -1;     // a click on the empty part takes the selection away (a click on the header of a group keeps it)

            if (item >= 0)
            {
                __owner.ItemClick(item, e.Modifiers, false);
                if (__owner.CheckBoxes && e.X + ScrollX < Lead + Theme.Px(2))
                    __owner.SetItemChecked(item, !__owner.Items[item].Checked);
            }

            if (e.Clicks >= 2 && item >= 0)
                __owner.Activate();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        e.Handled = __owner.HandleKey(e.Key, PageRows, e.Modifiers);
        if (e.Handled && __owner.SelectedIndex >= 0)
            EnsureVisible(__owner.EntryOf(__owner.SelectedIndex));
    }

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);
        __owner.RowsScrolled(ScrollX);
    }

    public void Refresh() => RefreshRows();
}

// The views that put the items in cells (List, SmallIcon, LargeIcon, Tile).
internal class ListViewCells : Control
{
    private ListView __owner;
    private ScrollBar __vbar;
    private ScrollBar __hbar;
    private List<Rectangle> __cells = new List<Rectangle>();      // of each entry, in the coordinates of the content
    private int __contentW, __contentH;

    public ListViewCells(ListView owner)
    {
        __owner = owner;
        Focusable = true;
        __vbar = new ScrollBar(Orientation.Vertical);
        __vbar.Focusable = false;
        __vbar.ValueChanged += Scrolled;
        Controls.Add(__vbar);
        __hbar = new ScrollBar(Orientation.Horizontal);
        __hbar.Focusable = false;
        __hbar.ValueChanged += Scrolled;
        Controls.Add(__hbar);
    }

    private void Scrolled() { Invalidate(); }

    public int ScrollX => __hbar.Visible ? __hbar.Value : 0;
    public int ScrollY => __vbar.Visible ? __vbar.Value : 0;
    public Size CellSize => CellFor(__owner.View);
    public int ContentWidth => __contentW;
    public int ContentHeight => __contentH;
    public bool HasVerticalBar => __vbar.Visible;
    public bool HasHorizontalBar => __hbar.Visible;

    private Size CellFor(ListViewMode mode)
    {
        Theme t = Theme;
        int row = Math.Max(Font.Height + t.Px(6), Icons.RowSize(t) + t.Px(4));
        int large = t.Px(32);
        switch (mode)
        {
            case ListViewMode.List: return new Size(t.Px(150), row);
            case ListViewMode.SmallIcon: return new Size(t.Px(140), row);
            case ListViewMode.LargeIcon: return new Size(t.Px(92), large + Font.Height + t.Px(16));
            default: return new Size(t.Px(230), large + t.Px(14));
        }
    }

    // The places of the entries (and the bars) for the size of the control.
    public void Relayout()
    {
        int w = Theme.ScrollBarWidth;
        bool list = __owner.View == ListViewMode.List;
        __vbar.Visible = false;
        __hbar.Visible = false;
        Place(Width, Height);
        if (list && __contentW > Width)
        {
            __hbar.Visible = true;
            Place(Width, Height - w);
        }
        else if (!list && __contentH > Height)
        {
            __vbar.Visible = true;
            Place(Width - w, Height);
        }

        int viewW = Width - (__vbar.Visible ? w : 0), viewH = Height - (__hbar.Visible ? w : 0);
        __vbar.SetBounds(Width - w, 0, w, viewH);
        __vbar.SmallChange = CellSize.Height;
        __vbar.SetRange(__contentH, viewH);
        __hbar.SetBounds(0, Height - w, viewW, w);
        __hbar.SmallChange = CellSize.Width;
        __hbar.SetRange(__contentW, viewW);
        Invalidate();
    }

    private void Place(int viewW, int viewH)
    {
        __cells.Clear();
        Size cell = CellSize;
        int n = __owner.EntryCount;
        __contentW = 0;
        __contentH = 0;
        if (__owner.View == ListViewMode.List)
        {
            int rows = Math.Max(1, viewH / cell.Height), k = 0;
            for (int i = 0; i < n; i++)
            {
                if (__owner.EntryAt(i) < 0)
                {
                    __cells.Add(new Rectangle(0, 0, 0, 0));
                    continue;
                }

                __cells.Add(new Rectangle(k / rows * cell.Width, k % rows * cell.Height, cell.Width, cell.Height));
                k++;
            }

            __contentW = (k + rows - 1) / rows * cell.Width;
            __contentH = Math.Min(k, rows) * cell.Height;
            return;
        }

        int x = 0, y = 0, line = 0;
        int header = Font.Height + Theme.Px(10);
        for (int i = 0; i < n; i++)
        {
            if (__owner.EntryAt(i) < 0)
            {
                if (x > 0)
                {
                    y += line;
                    x = 0;
                    line = 0;
                }

                __cells.Add(new Rectangle(0, y, Math.Max(viewW, cell.Width), header));
                y += header;
                continue;
            }

            if (x > 0 && x + cell.Width > viewW)
            {
                y += line;
                x = 0;
            }

            __cells.Add(new Rectangle(x, y, cell.Width, cell.Height));
            x += cell.Width;
            line = cell.Height;
        }

        __contentW = Math.Max(viewW, cell.Width);
        __contentH = y + (x > 0 ? line : 0);
    }

    // The place of an entry in the coordinates of the control (the scroll is taken off).
    public Rectangle EntryBounds(int entry)
    {
        if (entry < 0 || entry >= __cells.Count)
            return new Rectangle(0, 0, 0, 0);

        Rectangle r = __cells[entry];
        return new Rectangle(r.X - ScrollX, r.Y - ScrollY, r.Width, r.Height);
    }

    // The entry at a point of the control (-1: none).
    public int EntryAtPoint(int x, int y)
    {
        for (int i = 0; i < __cells.Count; i++)
        {
            Rectangle r = EntryBounds(i);
            if (r.Width > 0 && x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height)
                return i;
        }

        return -1;
    }

    private Rectangle BoxRect(Rectangle r)
    {
        int box = ListView.BoxSize(Theme);
        if (__owner.View == ListViewMode.LargeIcon)
            return new Rectangle(r.X + Theme.Px(2), r.Y + Theme.Px(2), box, box);

        return new Rectangle(r.X + Theme.Px(4), r.Y + (r.Height - box) / 2, box, box);
    }

    // The place of the box of an item (empty when the view has no boxes).
    public Rectangle BoxBounds(int item)
    {
        if (!__owner.CheckBoxes)
            return new Rectangle(0, 0, 0, 0);

        return BoxRect(EntryBounds(__owner.EntryOf(item)));
    }

    public void EnsureVisible(int entry)
    {
        if (entry < 0 || entry >= __cells.Count)
            return;

        Rectangle r = __cells[entry];
        if (__vbar.Visible)
        {
            if (r.Y < __vbar.Value)
                __vbar.Value = r.Y;
            else if (r.Y + r.Height > __vbar.Value + __vbar.Page)
                __vbar.Value = r.Y + r.Height - __vbar.Page;
        }

        if (__hbar.Visible)
        {
            if (r.X < __hbar.Value)
                __hbar.Value = r.X;
            else if (r.X + r.Width > __hbar.Value + __hbar.Page)
                __hbar.Value = r.X + r.Width - __hbar.Page;
        }
    }

    public override void LayoutChildren()
    {
        Relayout();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left && e.Button != MouseButton.Right)
            return;

        int entry = EntryAtPoint(e.X, e.Y);
        int item = entry >= 0 ? __owner.EntryAt(entry) : -1;
        if (entry < 0)
            __owner.SelectedIndex = -1;         // the empty part of the list

        if (item < 0)
            return;

        __owner.ItemClick(item, e.Modifiers, e.Button == MouseButton.Right);
        if (e.Button != MouseButton.Left)
            return;

        if (__owner.CheckBoxes)
        {
            Rectangle b = BoxRect(EntryBounds(entry));
            if (e.X >= b.X && e.X < b.X + b.Width + Theme.Px(2) && e.Y >= b.Y && e.Y < b.Y + b.Height)
                __owner.SetItemChecked(item, !__owner.Items[item].Checked);
        }

        if (e.Clicks >= 2)
            __owner.Activate();
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        if (__vbar.Visible)
            __vbar.Value = __vbar.Value - e.DeltaY / 120 * CellSize.Height;
        else if (__hbar.Visible)
            __hbar.Value = __hbar.Value - e.DeltaY / 120 * CellSize.Width;

        e.Handled = true;
    }

    public override void OnKeyDown(KeyEvent e)
    {
        int sel = __owner.SelectedIndex;
        int entry = sel >= 0 ? __owner.EntryOf(sel) : -1;
        bool list = __owner.View == ListViewMode.List;
        bool across = list ? (e.Key == Key.Left || e.Key == Key.Right) : (e.Key == Key.Up || e.Key == Key.Down);
        if (entry >= 0 && across)
        {
            // the neighbour across the flow: the cell above, below, before or after in the picture
            Rectangle r = EntryBounds(entry);
            int dx = e.Key == Key.Left ? -1 : (e.Key == Key.Right ? 1 : 0);
            int dy = e.Key == Key.Up ? -1 : (e.Key == Key.Down ? 1 : 0);
            int at = EntryAtPoint(r.X + r.Width / 2 + dx * r.Width, r.Y + r.Height / 2 + dy * r.Height);
            if (at >= 0 && __owner.EntryAt(at) >= 0)
                __owner.SelectedIndex = __owner.EntryAt(at);

            e.Handled = true;
        }
        else
            e.Handled = __owner.HandleKey(e.Key, 1, e.Modifiers);

        if (e.Handled && __owner.SelectedIndex >= 0)
            EnsureVisible(__owner.EntryOf(__owner.SelectedIndex));
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : (Enabled ? t.Field : t.FieldDisabled), 0, 0, Width, Height);
        ListViewMode mode = __owner.View;
        int large = t.Px(32);
        int small = Icons.RowSize(t);
        for (int i = 0; i < __cells.Count; i++)
        {
            Rectangle r = EntryBounds(i);
            if (r.Width == 0 || r.X >= Width || r.Y >= Height || r.X + r.Width <= 0 || r.Y + r.Height <= 0)
                continue;

            int e = __owner.EntryAt(i);
            g.Save();
            g.IntersectClip(r);
            if (e < 0)
            {
                g.DrawString(__owner.GroupName(__owner.EntryValue(i)), Font, t.Accent, r.X + t.Px(6), r.Y + (r.Height - Font.Height) / 2);
                g.DrawLine(new Pen(t.Border, t.BorderWidth), r.X, r.Y + r.Height - 1, r.X + r.Width, r.Y + r.Height - 1);
                g.Restore();
                continue;
            }

            ListViewItem item = __owner.Items[e];
            bool selected = __owner.IsSelected(e);
            if (selected)
                g.FillRectangle(Focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);

            Color color = selected && Focused ? t.SelectionText : ForeColor;
            Bitmap? picture = __owner.ImageList != null ? __owner.ImageList.Find(item.ImageIndex, item.ImageKey) : null;
            int lead = __owner.CheckBoxes && mode != ListViewMode.LargeIcon ? ListView.BoxSize(t) + t.Px(8) : 0;
            if (__owner.CheckBoxes)
            {
                Rectangle b = BoxRect(r);
                ListView.DrawBox(g, t, b.X, b.Y, b.Width, item.Checked, Enabled);
            }

            if (mode == ListViewMode.LargeIcon)
            {
                if (picture != null)
                    g.DrawImage(picture, new Rectangle(r.X + (r.Width - large) / 2, r.Y + t.Px(6), large, large), true);

                g.DrawString(item.Text, Font, color, r.X + t.Px(4), r.Y + t.Px(10) + large);
            }
            else if (mode == ListViewMode.Tile)
            {
                int tx = r.X + lead + t.Px(6);
                if (picture != null)
                    g.DrawImage(picture, new Rectangle(tx, r.Y + (r.Height - large) / 2, large, large), true);

                tx += large + t.Px(8);
                string sub = item.SubItems.Count > 0 ? item.SubItems[0] : "";
                int th = sub.Length > 0 ? Font.Height * 2 : Font.Height;
                int ty = r.Y + (r.Height - th) / 2;
                g.DrawString(item.Text, Font, color, tx, ty);
                if (sub.Length > 0)
                    g.DrawString(sub, Font, selected && Focused ? t.SelectionText : t.TextDisabled, tx, ty + Font.Height);
            }
            else
            {
                int tx = r.X + lead + t.Px(6);
                if (picture != null)
                {
                    g.DrawImage(picture, new Rectangle(tx, r.Y + (r.Height - small) / 2, small, small), true);
                    tx += small + t.Px(5);
                }

                g.DrawString(item.Text, Font, color, tx, r.Y + (r.Height - Font.Height) / 2);
            }

            g.Restore();
        }

        g.DrawRectangle(new Pen(Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
    }
}

public class ListView : Control
{
    public override IconKind DefaultIcon => IconKind.CtlListView;

    private List<ListViewColumn> __columns = new List<ListViewColumn>();
    private List<ListViewItem> __items = new List<ListViewItem>();
    private ListViewRows __rows;
    private ListViewCells __cells;
    private ImageList? __images;
    private int __selected = -1;                          // the item that has the focus (the one that the keys move); with MultiSelect the others are in __marked
    private int __anchor = -1;                           // where a range (Shift) starts
    private List<int> __marked = new List<int>();         // the items that are selected besides... all of them, the focus one included (only with MultiSelect)
    private bool __multi;
    private ListViewMode __view = ListViewMode.Details;
    private bool __checkBoxes;
    private bool __showGroups;
    private List<int> __entries = new List<int>();         // item index, or -1 - group number for a header
    private List<string> __groups = new List<string>();

    // The pictures of the items (ListViewItem.ImageIndex / ImageKey).
    public ImageList? ImageList
    {
        get => __images;
        set { __images = value; Changed(); }
    }

    private int __seenScroll;

    public event Action SelectionChanged;
    public event Action ItemActivated;
    // Raised when the width of a column was changed with the mouse (the column) or by AutoSizeColumn.
    public event Action<int> ColumnWidthChanged;

    private int __resizing = -1;          // the column whose edge is dragged
    private int __resizeStartX, __resizeStartWidth;
    // Raised when the box of an item was turned.
    public event Action<int> ItemChecked;

    public ListView()
    {
        __rows = new ListViewRows(this);
        __cells = new ListViewCells(this);
        __cells.Visible = false;
        Controls.Add(__rows);
        Controls.Add(__cells);
        Focusable = false;
    }

    public List<ListViewColumn> Columns => __columns;
    public List<ListViewItem> Items => __items;

    [Property("How the items are shown: Details (columns), List, SmallIcon, LargeIcon, Tile.", Category = "Appearance")]
    public ListViewMode View
    {
        get => __view;
        set
        {
            if (__view == value)
                return;

            __view = value;
            Changed();
        }
    }

    [Property("Whether every item has a box.", Category = "Appearance")]
    public bool CheckBoxes
    {
        get => __checkBoxes;
        set { __checkBoxes = value; Changed(); }
    }

    [Property("Whether the items are put together by their group, each group with a header.", Category = "Appearance")]
    public bool ShowGroups
    {
        get => __showGroups;
        set { __showGroups = value; Changed(); }
    }

    public ListViewColumn AddColumn(string title, int width)
    {
        return AddColumn(new ListViewColumn(title, width));
    }

    public ListViewColumn AddColumn(ListViewColumn column)
    {
        __columns.Add(column);
        Changed();
        return column;
    }

    public ListViewItem AddItem(string text, params string[] subItems)
    {
        ListViewItem item = new ListViewItem(text, subItems);
        __items.Add(item);
        Changed();
        return item;
    }

    // An item that has only a text (what `items: [...]` of a form file calls).
    public void Add(string text)
    {
        AddItem(text);
    }

    public void Clear()
    {
        __items.Clear();
        __selected = -1;
        __anchor = -1;
        __marked.Clear();
        Changed();
    }

    // Call after the items or the columns were changed directly.
    public void Changed()
    {
        if (__selected >= __items.Count)
            __selected = __items.Count - 1;

        for (int i = __marked.Count - 1; i >= 0; i--)
            if (__marked[i] >= __items.Count)
                __marked.RemoveAt(i);

        if (__anchor >= __items.Count)
            __anchor = __selected;

        BuildEntries();
        bool details = __view == ListViewMode.Details;
        __rows.Visible = details;
        __cells.Visible = !details;
        LayoutChildren();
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

    ////////// ////////// ////////// ////////// //////////
    // The entries: what the view shows in its order (an item or the header of a group)

    private void BuildEntries()
    {
        __entries.Clear();
        __groups.Clear();
        if (!__showGroups)
        {
            for (int i = 0; i < __items.Count; i++)
                __entries.Add(i);

            return;
        }

        for (int i = 0; i < __items.Count; i++)
        {
            string g = __items[i].Group.Length == 0 ? "Default" : __items[i].Group;
            if (!__groups.Contains(g))
                __groups.Add(g);
        }

        for (int g = 0; g < __groups.Count; g++)
        {
            __entries.Add(-1 - g);
            for (int i = 0; i < __items.Count; i++)
            {
                string name = __items[i].Group.Length == 0 ? "Default" : __items[i].Group;
                if (name == __groups[g])
                    __entries.Add(i);
            }
        }
    }

    public int EntryCount => __entries.Count;

    // The item of an entry (-1 for the header of a group).
    public int EntryAt(int entry) => entry >= 0 && entry < __entries.Count && __entries[entry] >= 0 ? __entries[entry] : -1;

    // The raw value of an entry: the item, or -1 - the number of the group.
    internal int EntryValue(int entry) => entry >= 0 && entry < __entries.Count ? __entries[entry] : -1;

    // The place of an item among the entries (-1: none).
    public int EntryOf(int item) => item < 0 ? -1 : __entries.IndexOf(item);

    // The text of the header that a raw value of an entry (negative) is of.
    public string GroupName(int value)
    {
        int g = -1 - value;
        return g >= 0 && g < __groups.Count ? __groups[g] : "";
    }

    public int GroupCount => __groups.Count;

    ////////// ////////// ////////// ////////// //////////
    // Selection and boxes

    // More than one item can be selected: Ctrl+click turns an item, Shift+click (or Shift and the arrows) takes a range, Ctrl+A takes all. SelectedIndex is the item that has
    // the focus then (the one that was clicked last); SelectedIndices has all the selected ones.
    public bool MultiSelect
    {
        get => __multi;
        set
        {
            if (__multi == value)
                return;

            __multi = value;
            if (!value && __marked.Count > 1)
            {
                __marked.Clear();
                if (__selected >= 0)
                    __marked.Add(__selected);

                RaiseSelection();
            }

            Invalidate();
        }
    }

    // The item that has the focus: the only selected item without MultiSelect, the one that was taken last with it. Setting it selects that item alone.
    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= __items.Count ? -1 : value;
            if (v == __selected && __marked.Count == (v < 0 ? 0 : 1))
                return;

            __selected = v;
            __anchor = v;
            __marked.Clear();
            if (v >= 0)
                __marked.Add(v);

            RaiseSelection();
        }
    }

    public ListViewItem? SelectedItem => __selected >= 0 ? __items[__selected] : null;

    // The selected items (in the order of the list).
    public List<int> SelectedIndices
    {
        get
        {
            List<int> list = new List<int>();
            for (int i = 0; i < __items.Count; i++)
                if (__marked.Contains(i))
                    list.Add(i);

            return list;
        }
    }

    public List<ListViewItem> SelectedItems
    {
        get
        {
            List<ListViewItem> list = new List<ListViewItem>();
            for (int i = 0; i < __items.Count; i++)
                if (__marked.Contains(i))
                    list.Add(__items[i]);

            return list;
        }
    }

    public int SelectedCount => __marked.Count;

    public bool IsSelected(int index) => __marked.Contains(index);

    // Turns an item of the selection (MultiSelect); the item becomes the one that has the focus when it is selected.
    public void SetSelected(int index, bool on)
    {
        if (index < 0 || index >= __items.Count)
            return;

        if (!__multi)
        {
            if (on)
                SelectedIndex = index;
            else if (__selected == index)
                SelectedIndex = -1;

            return;
        }

        if (on == __marked.Contains(index))
            return;

        if (on)
        {
            __marked.Add(index);
            __selected = index;
            __anchor = index;
        }
        else
        {
            __marked.Remove(index);
            if (__selected == index)
                __selected = __marked.Count > 0 ? __marked[__marked.Count - 1] : -1;
        }

        RaiseSelection();
    }

    // Selects the items from the anchor (where the last plain click or Ctrl+click was) to the item, in the order that they are shown; the item has the focus.
    public void SelectRange(int index)
    {
        if (!__multi || index < 0 || index >= __items.Count)
        {
            SelectedIndex = index;
            return;
        }

        int start = __anchor >= 0 ? EntryOf(__anchor) : EntryOf(index);
        int stop = EntryOf(index);
        if (start < 0)
            start = stop;

        int low = Math.Min(start, stop), high = Math.Max(start, stop);
        __marked.Clear();
        for (int e = low; e <= high; e++)
            if (__entries[e] >= 0)
                __marked.Add(__entries[e]);

        __selected = index;
        RaiseSelection();
    }

    public void SelectAll()
    {
        if (!__multi)
            return;

        __marked.Clear();
        for (int i = 0; i < __items.Count; i++)
            __marked.Add(i);

        if (__selected < 0 && __items.Count > 0)
            __selected = 0;

        RaiseSelection();
    }

    public void ClearSelection()
    {
        SelectedIndex = -1;
    }

    // The click of the mouse on an item: with Ctrl the item is turned, with Shift a range is taken, else it is the only one. A click on a selected item that is one of
    // many keeps the others when the button is the right one (the menu is for all of them).
    public void ItemClick(int index, Modifiers modifiers, bool rightButton)
    {
        bool ctrl = (modifiers & Modifiers.Control) != 0, shift = (modifiers & Modifiers.Shift) != 0;
        if (!__multi)
        {
            SelectedIndex = index;
            return;
        }

        if (rightButton && __marked.Contains(index))
        {
            if (__selected != index)
            {
                __selected = index;
                RaiseSelection();
            }

            return;
        }

        if (shift)
            SelectRange(index);
        else if (ctrl)
            SetSelected(index, !__marked.Contains(index));
        else
            SelectedIndex = index;
    }

    private void RaiseSelection()
    {
        __rows.Invalidate();
        __cells.Invalidate();
        if (SelectionChanged != null)
            SelectionChanged();
    }

    public bool GetItemChecked(int index) => index >= 0 && index < __items.Count && __items[index].Checked;

    public void SetItemChecked(int index, bool on)
    {
        if (index < 0 || index >= __items.Count || __items[index].Checked == on)
            return;

        __items[index].Checked = on;
        __rows.Invalidate();
        __cells.Invalidate();
        if (ItemChecked != null)
            ItemChecked(index);
    }

    public List<int> CheckedIndices
    {
        get
        {
            List<int> list = new List<int>();
            for (int i = 0; i < __items.Count; i++)
                if (__items[i].Checked)
                    list.Add(i);

            return list;
        }
    }

    // The keys that all the views share (Home, End, Enter, Space, and the arrows along the entries). Gives whether it was one of them.
    internal bool HandleKey(Key key, int page)
    {
        return HandleKey(key, page, Modifiers.None);
    }

    public bool HandleKey(Key key, int page, Modifiers modifiers)
    {
        __extend = __multi && (modifiers & Modifiers.Shift) != 0;
        if (__multi && key == Key.A && (modifiers & Modifiers.Control) != 0)
        {
            SelectAll();
            return true;
        }

        int at = __selected >= 0 ? EntryOf(__selected) : -1;
        switch (key)
        {
            case Key.Up: Step(at, -1); return true;
            case Key.Down: Step(at, 1); return true;
            case Key.Left: Step(at, -1); return true;
            case Key.Right: Step(at, 1); return true;
            case Key.PageUp: Step(at, -Math.Max(1, page)); return true;
            case Key.PageDown: Step(at, Math.Max(1, page)); return true;
            case Key.Home: Step(-1, 1); return true;
            case Key.End: Step(__entries.Count, -1); return true;
            case Key.Enter: Activate(); return true;
            case Key.Space:
                if (__multi && !__checkBoxes && __selected >= 0)
                {
                    if ((modifiers & Modifiers.Control) != 0)
                        SetSelected(__selected, !__marked.Contains(__selected));
                    return (modifiers & Modifiers.Control) != 0;
                }

                if (__checkBoxes && __selected >= 0)
                {
                    SetItemChecked(__selected, !__items[__selected].Checked);
                    return true;
                }

                return false;
        }

        return false;
    }

    // The item that is `delta` items after the entry (the headers are passed over); stays when there is none.
    private void Step(int start, int delta)
    {
        int dir = delta < 0 ? -1 : 1;
        int at = start;
        int left = Math.Abs(delta);
        int found = -1;
        while (left > 0)
        {
            int n = at + dir;
            while (n >= 0 && n < __entries.Count && __entries[n] < 0)
                n += dir;

            if (n < 0 || n >= __entries.Count)
                break;

            at = n;
            found = n;
            left--;
        }

        if (found >= 0)
        {
            if (__extend)
                SelectRange(__entries[found]);
            else
                SelectedIndex = __entries[found];
        }
    }

    private bool __extend;

    public int HeaderHeight => Font.Height + 2 * Theme.Px(4);

    public void Activate()
    {
        if (ItemActivated != null)
            ItemActivated();
    }

    ////////// ////////// ////////// ////////// //////////
    // Places

    // The place of the header of a column (Details), in the coordinates of the list view.
    public Rectangle ColumnBounds(int column)
    {
        if (column < 0 || column >= __columns.Count)
            return new Rectangle(0, 0, 0, 0);

        int x = -__seenScroll;
        for (int i = 0; i < column; i++)
            x += __columns[i].Width;

        return new Rectangle(x, 0, __columns[column].Width, HeaderHeight);
    }

    // The place of an item in the coordinates of the list view (empty when it is not there).
    public Rectangle ItemBounds(int item)
    {
        int entry = EntryOf(item);
        if (entry < 0)
            return new Rectangle(0, 0, 0, 0);

        if (__view != ListViewMode.Details)
            return __cells.EntryBounds(entry);

        int h = __rows.RowHeight;
        return new Rectangle(0, HeaderHeight + entry * h - __rows.ScrollOffset, __rows.ViewWidth, h);
    }

    // The place of the box of an item in the coordinates of the list view.
    public Rectangle BoxBounds(int item)
    {
        if (!__checkBoxes)
            return new Rectangle(0, 0, 0, 0);

        if (__view != ListViewMode.Details)
            return __cells.BoxBounds(item);

        Rectangle r = ItemBounds(item);
        int box = BoxSize(Theme);
        return new Rectangle(r.X + Theme.Px(6) - __rows.ScrollX, r.Y + (r.Height - box) / 2, box, box);
    }

    // The item at a point of the list view (-1: none).
    public int ItemAt(int x, int y)
    {
        if (__view != ListViewMode.Details)
            return EntryAt(__cells.EntryAtPoint(x, y));

        int row = __rows.RowAt(y - HeaderHeight);
        return row < 0 ? -1 : EntryAt(row);
    }

    internal static int BoxSize(Theme t) => Math.Max(12, t.Px(14));

    internal static void DrawBox(Graphics g, Theme t, int bx, int by, int box, bool on, bool enabled)
    {
        g.FillRectangle(enabled ? t.Field : t.Panel, bx, by, box, box);
        g.DrawRectangle(new Pen(on ? t.Accent : t.Border, Math.Max(1, t.BorderWidth)), bx, by, box - 1, box - 1);
        if (on)
        {
            Pen tick = new Pen(t.Accent, Math.Max(2, t.Px(2)));
            int a = Math.Max(2, box / 5);
            g.DrawLine(tick, bx + a, by + box / 2, bx + box / 2 - 1, by + box - a - 2, true);
            g.DrawLine(tick, bx + box / 2 - 1, by + box - a - 2, bx + box - a, by + a + 1, true);
        }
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

    ////////// ////////// ////////// ////////// //////////
    // The widths of the columns: the edge between two headers is dragged, a double click on it fits the column to its content

    // The column whose right edge is at the point of the header (-1: none).
    public int ColumnEdgeAt(int x, int y)
    {
        if (__view != ListViewMode.Details || y < 0 || y >= HeaderHeight)
            return -1;

        int grip = Math.Max(3, Theme.Px(4));
        for (int c = 0; c < __columns.Count; c++)
        {
            Rectangle r = ColumnBounds(c);
            if (Math.Abs(x - (r.X + r.Width)) <= grip)
                return c;
        }

        return -1;
    }

    // The width that the column needs for its header and for the text of all its items.
    public int FitWidth(int column)
    {
        if (column < 0 || column >= __columns.Count)
            return 0;

        Theme t = Theme;
        int w = Font.MeasureWidth(__columns[column].Title);
        for (int i = 0; i < __items.Count; i++)
        {
            int cell = Font.MeasureWidth(__items[i].Cell(column));
            if (column == 0)
            {
                if (__checkBoxes)
                    cell += BoxSize(t) + t.Px(8);

                if (__images != null && __images.Find(__items[i].ImageIndex, __items[i].ImageKey) != null)
                    cell += Math.Min(Icons.RowSize(t), HeaderHeight) + t.Px(5);
            }

            w = Math.Max(w, cell);
        }

        return w + 2 * t.Px(6);
    }

    // The column is made as wide as its content needs.
    public void AutoSizeColumn(int column)
    {
        if (column < 0 || column >= __columns.Count)
            return;

        __columns[column].Width = FitWidth(column);
        ColumnsResized(column);
    }

    private void ColumnsResized(int column)
    {
        __rows.Refresh();
        Invalidate();
        if (ColumnWidthChanged != null)
            ColumnWidthChanged(column);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        int c = e.Button == MouseButton.Left ? ColumnEdgeAt(e.X, e.Y) : -1;
        if (c < 0)
        {
            base.OnMouseDown(e);
            return;
        }

        if (e.Clicks >= 2)
        {
            __resizing = -1;
            AutoSizeColumn(c);
            return;
        }

        __resizing = c;
        __resizeStartX = e.X;
        __resizeStartWidth = __columns[c].Width;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__resizing >= 0)
        {
            __columns[__resizing].Width = Math.Max(Theme.Px(24), __resizeStartWidth + e.X - __resizeStartX);
            ColumnsResized(__resizing);
            return;
        }

        Cursor = ColumnEdgeAt(e.X, e.Y) >= 0 ? CursorKind.SizeWE : CursorKind.Arrow;
    }

    public override void OnMouseUp(MouseEvent e)
    {
        __resizing = -1;
    }

    public override void OnCaptureLost()
    {
        __resizing = -1;
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(300), Theme.Px(150));

    public override void LayoutChildren()
    {
        if (__view == ListViewMode.Details)
        {
            int h = HeaderHeight;
            __rows.SetBounds(0, h, Width, Math.Max(0, Height - h));
            __rows.Refresh();
        }
        else
        {
            __cells.SetBounds(0, 0, Width, Height);
            __cells.Relayout();
        }
    }

    public override void OnPaint(Graphics g)
    {
        if (__view != ListViewMode.Details)
            return;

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
