/*
 *  System.Forms.dll
 *
 *  DataGrid: a table of rows and columns with a header. The rows come from one of three places:
 *    - the rows of the grid itself: AddRow("Ann", 31, true);
 *    - a list of objects: SetDataSource(list); a column shows the property that its DataProperty names (an edit writes it back);
 *    - the program, when VirtualMode is on: RowCount says how many rows there are and CellValueNeeded(row, column) gives the text of a cell (nothing is kept, nothing is sorted).
 *
 *  A click on a header sorts by the column (again: the other way), the border between two headers is dragged to change the width. A cell is edited in place (F2, Enter, or a double
 *  click) unless the column or the grid is ReadOnly; a column of kind CheckBox is a box that a click or Space turns. The row that is selected is SelectedIndex, the column that
 *  has the cell is CurrentColumn.
 *
 *  The columns are DataGridColumn components, so a form file lists them: `DataGrid g (...) { DataGridColumn name (title: "Name", width: 120, dataProperty: "Name") }`.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;
using System.Reflection;

public enum DataGridColumnKind { Text, CheckBox }

public class DataGridColumn : Component
{
    private string __title = "";
    private string __dataProperty = "";
    private int __width = 100;
    private bool __readOnly;
    private DataGridColumnKind __kind = DataGridColumnKind.Text;

    public DataGridColumn() { }

    public DataGridColumn(string title, int width)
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

    [Property("The width of the column in pixels.", Category = "Layout", Default = 100)]
    public int Width
    {
        get => __width;
        set { __width = Math.Max(8, value); }
    }

    [Property("The name of the property of the objects of the data source that the column shows.", Category = "Data")]
    public string DataProperty
    {
        get => __dataProperty;
        set { __dataProperty = value == null ? "" : value; }
    }

    [Property("Whether a cell of the column cannot be edited.", Category = "Behavior", Default = false)]
    public bool ReadOnly
    {
        get => __readOnly;
        set { __readOnly = value; }
    }

    [Property("What a cell is: a text, or a box that is checked or not.", Category = "Appearance", Default = "Text")]
    public DataGridColumnKind Kind
    {
        get => __kind;
        set { __kind = value; }
    }
}

internal class DataGridRows : RowsControl
{
    private DataGrid __owner;

    public DataGridRows(DataGrid owner)
    {
        __owner = owner;
        Border = false;
        Focusable = true;
    }

    public override int RowCount => __owner.RowCount;
    public override int ContentWidth => __owner.ColumnsWidth;

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        __owner.DrawGridRow(g, index, r, Focused);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        __owner.EndEdit(true);
        int row = RowAt(e.Y);
        int col = __owner.ColumnAtX(e.X + ScrollX);
        if (row >= 0)
        {
            __owner.SelectedIndex = row;
            if (col >= 0)
                __owner.CurrentColumn = col;

            if (col >= 0 && __owner.Columns[col].Kind == DataGridColumnKind.CheckBox)
                __owner.Toggle(row, col);
            else if (e.Clicks >= 2)
                __owner.BeginEdit();
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        __owner.HandleKey(e);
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

internal class DataGridEditBox : TextBox
{
    public event Action Cancelled;

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (Cancelled != null)
                Cancelled();

            return;
        }

        base.OnKeyDown(e);
    }
}

public class DataGrid : Control
{
    public override IconKind DefaultIcon => IconKind.CtlDataGrid;

    private List<DataGridColumn> __columns = new List<DataGridColumn>();
    private List<List<string>> __own = new List<List<string>>();       // the rows of the grid: the text of each cell
    private List<Object?> __items = new List<Object?>();              // the objects of the data source
    private bool __useItems;
    private bool __virtual;
    private int __virtualCount;
    private List<int> __order = new List<int>();                       // the row of the data at each row that is shown
    private DataGridRows __rows;
    private DataGridEditBox __box = new DataGridEditBox();
    private int __selected = -1;
    private int __column;
    private int __sortColumn = -1;
    private bool __ascending = true;
    private int __seenScroll;
    private int __editRow = -1, __editColumn = -1;
    private int __resizing = -1, __resizeX, __resizeWidth;
    private bool __allowSort = true;
    private bool __readOnly;
    private bool __alternate = true;

    public event Action SelectionChanged;
    public event Action<int, int> CellValueChanged;
    public event Action<int> ColumnClick;
    public event Action Sorted;

    // The text of a cell when VirtualMode is on (row, column).
    public Func<string, int, int> CellValueNeeded = (row, column) => "";

    public DataGrid()
    {
        Focusable = false;
        __rows = new DataGridRows(this);
        Controls.Add(__rows);
        __box.Visible = false;
        __box.Flat = false;
        __box.EnterPressed += CommitEdit;
        __box.LostFocus += CommitEdit;
        __box.Cancelled += CancelEdit;
        Controls.Add(__box);
    }

    ////////// ////////// ////////// ////////// //////////
    // The columns

    public List<DataGridColumn> Columns => __columns;

    public DataGridColumn AddColumn(string title, int width)
    {
        return AddColumn(new DataGridColumn(title, width));
    }

    public DataGridColumn AddColumn(DataGridColumn column)
    {
        __columns.Add(column);
        Changed();
        return column;
    }

    public void ClearColumns()
    {
        __columns.Clear();
        __sortColumn = -1;
        Changed();
    }

    public int ColumnsWidth
    {
        get
        {
            int w = 0;
            for (int i = 0; i < __columns.Count; i++)
                w += Theme.Px(__columns[i].Width);

            return w;
        }
    }

    // The place of the header of a column, in the coordinates of the grid (scrolled with the rows).
    public Rectangle ColumnBounds(int index)
    {
        int x = -__seenScroll;
        for (int i = 0; i < index && i < __columns.Count; i++)
            x += Theme.Px(__columns[i].Width);

        return new Rectangle(x, 0, index < __columns.Count ? Theme.Px(__columns[index].Width) : 0, HeaderHeight);
    }

    // The column at the x of the content of the rows (not scrolled); -1: none.
    public int ColumnAtX(int x)
    {
        int pos = 0;
        for (int i = 0; i < __columns.Count; i++)
        {
            int w = Theme.Px(__columns[i].Width);
            if (x >= pos && x < pos + w)
                return i;

            pos += w;
        }

        return -1;
    }

    ////////// ////////// ////////// ////////// //////////
    // The rows

    [Property("Whether the cells cannot be edited.", Category = "Behavior", Default = false)]
    public bool ReadOnly
    {
        get => __readOnly;
        set { __readOnly = value; }
    }

    [Property("Whether a click on a header sorts the rows.", Category = "Behavior", Default = true)]
    public bool AllowSort
    {
        get => __allowSort;
        set { __allowSort = value; }
    }

    [Property("Whether every second row has another ground.", Category = "Appearance", Default = true)]
    public bool AlternatingRows
    {
        get => __alternate;
        set { __alternate = value; Invalidate(); }
    }

    // The number of the rows that are shown.
    public int RowCount => __virtual ? __virtualCount : (__useItems ? __items.Count : __own.Count);

    // The program gives the cells (CellValueNeeded) and the number of the rows (RowCount is set by VirtualRowCount).
    public bool VirtualMode
    {
        get => __virtual;
        set { __virtual = value; __sortColumn = -1; Rebuild(); }
    }

    public int VirtualRowCount
    {
        get => __virtualCount;
        set { __virtualCount = Math.Max(0, value); Rebuild(); }
    }

    // A row of the grid itself; the values are shown with ToString (a check box column: True or False).
    public int AddRow(params Object?[] values)
    {
        __useItems = false;
        List<string> row = new List<string>();
        for (int i = 0; i < values.Length; i++)
            row.Add(values[i] == null ? "" : "" + values[i]);

        __own.Add(row);
        Rebuild();
        return __own.Count - 1;
    }

    public void ClearRows()
    {
        __own.Clear();
        __items.Clear();
        __selected = -1;
        Rebuild();
    }

    // The rows are the objects of the list; a column shows the property of its DataProperty.
    public void SetDataSource<T>(List<T> list)
    {
        __items.Clear();
        for (int i = 0; i < list.Count; i++)
            __items.Add((Object?)list[i]);

        __useItems = true;
        __selected = -1;
        Rebuild();
    }

    private BindingSource? __source;
    private bool __syncing;

    // The rows are the objects of a BindingSource: the row that is selected is its current object, and the grid follows its changes.
    public BindingSource? DataSource
    {
        get => __source;
        set
        {
            if (__source == value)
                return;

            if (__source != null)
            {
                __source.ListChanged -= SourceListChanged;
                __source.CurrentChanged -= SourceCurrentChanged;
                __source.ItemChanged -= SourceItemChanged;
            }

            __source = value;
            if (value == null)
            {
                ClearRows();
                return;
            }

            value.ListChanged += SourceListChanged;
            value.CurrentChanged += SourceCurrentChanged;
            value.ItemChanged += SourceItemChanged;
            SourceListChanged();
            SourceCurrentChanged();
        }
    }

    private void SourceListChanged()
    {
        if (__source == null)
            return;

        __items.Clear();
        for (int i = 0; i < __source.Count; i++)
            __items.Add(__source[i]);

        __useItems = true;
        __virtual = false;
        __selected = -1;
        Rebuild();
        SourceCurrentChanged();
    }

    private void SourceCurrentChanged()
    {
        if (__source == null || __syncing)
            return;

        __syncing = true;
        SelectedIndex = __source.Position < 0 ? -1 : __order.IndexOf(__source.Position);
        __syncing = false;
    }

    private void SourceItemChanged(int index)
    {
        Invalidate();
        __rows.Invalidate();
    }

    // The object of a row of a data source (null when the rows are not objects).
    public Object? ItemAt(int row)
    {
        int d = DataRow(row);
        return __useItems && d >= 0 && d < __items.Count ? __items[d] : null;
    }

    // The row of the data that is shown at the row.
    private int DataRow(int row) => !__virtual && row >= 0 && row < __order.Count ? __order[row] : row;

    private void Rebuild()
    {
        __order.Clear();
        int n = __virtual ? 0 : (__useItems ? __items.Count : __own.Count);
        for (int i = 0; i < n; i++)
            __order.Add(i);

        if (__sortColumn >= 0 && !__virtual)
            SortOrder();

        if (__selected >= RowCount)
            __selected = RowCount - 1;

        Changed();
    }

    public void Changed()
    {
        __rows.Refresh();
        Invalidate();
    }

    private static Property? FindProperty(Type? type, string name)
    {
        while (type != null)
        {
            Property? p = type.GetProperty(name);
            if (p != null)
                return p;

            type = type.BaseType;
        }

        return null;
    }

    // The text of a cell of the row that is shown.
    public string CellText(int row, int column)
    {
        if (row < 0 || row >= RowCount || column < 0 || column >= __columns.Count)
            return "";

        if (__virtual)
            return CellValueNeeded(row, column);

        return DataText(DataRow(row), column);
    }

    private string DataText(int d, int column)
    {
        if (__useItems)
        {
            Object? item = d < __items.Count ? __items[d] : null;
            string name = __columns[column].DataProperty;
            if (item == null || name.Length == 0)
                return "";

            Property? p = FindProperty(Type.GetType(item), name);
            if (p == null)
                return "";

            Object? v = p.GetValue(item);
            return v == null ? "" : "" + v;
        }

        List<string> row = __own[d];
        return column < row.Count ? row[column] : "";
    }

    // A cell is given a text (the value of a property is converted from it); gives whether it was written.
    public bool SetCellText(int row, int column, string text)
    {
        if (__virtual || row < 0 || row >= RowCount || column < 0 || column >= __columns.Count)
            return false;

        int d = DataRow(row);
        if (__useItems)
        {
            Object? item = d < __items.Count ? __items[d] : null;
            Property? p = item == null ? null : FindProperty(Type.GetType(item), __columns[column].DataProperty);
            if (p == null || !p.CanWrite)
                return false;

            Object? value;
            if (!ConvertTo(p.PropertyType!.NameInAssembly, text, out value))
                return false;

            p.SetValue(item, value);
            if (__source != null)
                __source.ResetItem(d);
        }
        else
        {
            List<string> cells = __own[d];
            while (cells.Count <= column)
                cells.Add("");

            cells[column] = text;
        }

        Invalidate();
        __rows.Invalidate();
        if (CellValueChanged != null)
            CellValueChanged(row, column);

        return true;
    }

    private static bool ConvertTo(string type, string text, out Object? value)
    {
        value = null;
        switch (type)
        {
            case "String": value = text; return true;
            case "Int32": { int v; if (!Int32.TryParse(text, out v)) return false; value = v; return true; }
            case "Int64": { long v; if (!Int64.TryParse(text, out v)) return false; value = v; return true; }
            case "Double": { double v; if (!Double.TryParse(text, out v)) return false; value = v; return true; }
            case "Boolean": { bool v; if (!Boolean.TryParse(text, out v)) return false; value = v; return true; }
        }

        return false;
    }

    ////////// ////////// ////////// ////////// //////////
    // The order

    public int SortColumn => __sortColumn;
    public bool SortAscending => __ascending;

    // The rows are sorted by the column (not in virtual mode).
    public void SortBy(int column, bool ascending)
    {
        if (__virtual || column < 0 || column >= __columns.Count)
            return;

        __sortColumn = column;
        __ascending = ascending;
        Rebuild();
        if (Sorted != null)
            Sorted();
    }

    private int Compare(string a, string b)
    {
        double x, y;
        if (Double.TryParse(a, out x) && Double.TryParse(b, out y))
            return x < y ? -1 : (x > y ? 1 : 0);

        return a.ToLower().CompareTo(b.ToLower());
    }

    // The order of the rows of the data by the text of the column (a merge sort: the rows that are equal stay in their order).
    private void SortOrder()
    {
        int n = __order.Count;
        List<string> keys = new List<string>();
        for (int i = 0; i < n; i++)
            keys.Add(DataText(i, __sortColumn));

        List<int> a = __order, b = new List<int>();
        for (int i = 0; i < n; i++)
            b.Add(0);

        for (int width = 1; width < n; width *= 2)
        {
            for (int lo = 0; lo < n; lo += 2 * width)
            {
                int mid = Math.Min(lo + width, n), hi = Math.Min(lo + 2 * width, n);
                int l = lo, r = mid, k = lo;
                while (l < mid && r < hi)
                {
                    int c = Compare(keys[a[l]], keys[a[r]]);
                    if (!__ascending)
                        c = -c;

                    if (c <= 0)
                        b[k++] = a[l++];
                    else
                        b[k++] = a[r++];
                }

                while (l < mid)
                    b[k++] = a[l++];

                while (r < hi)
                    b[k++] = a[r++];
            }

            List<int> t = a;
            a = b;
            b = t;
        }

        for (int i = 0; i < n; i++)
            __order[i] = a[i];
    }

    ////////// ////////// ////////// ////////// //////////
    // Selection and edit

    public int SelectedIndex
    {
        get => __selected;
        set
        {
            int v = value < 0 || value >= RowCount ? -1 : value;
            if (v == __selected)
                return;

            EndEdit(true);
            __selected = v;
            __rows.Invalidate();
            if (__source != null && !__syncing)
            {
                __syncing = true;
                __source.Position = v < 0 ? -1 : DataRow(v);
                __syncing = false;
            }

            if (SelectionChanged != null)
                SelectionChanged();
        }
    }

    public int CurrentColumn
    {
        get => __column;
        set
        {
            int v = Math.Max(0, Math.Min(value, __columns.Count - 1));
            if (v != __column)
            {
                EndEdit(true);
                __column = v;
                __rows.Invalidate();
            }
        }
    }

    public bool IsEditing => __box.Visible;
    public TextBox EditBox => __box;

    public int HeaderHeight => Font.Height + 2 * Theme.Px(4);

    // A box of a column of kind CheckBox is turned.
    public void Toggle(int row, int column)
    {
        if (__readOnly || __columns[column].ReadOnly || __virtual)
            return;

        SetCellText(row, column, CellText(row, column) == "True" ? "False" : "True");
    }

    // The cell at the selected row and the current column is edited in place.
    public bool BeginEdit()
    {
        if (__readOnly || __virtual || __selected < 0 || __column < 0 || __column >= __columns.Count)
            return false;

        DataGridColumn c = __columns[__column];
        if (c.ReadOnly || c.Kind == DataGridColumnKind.CheckBox)
            return false;

        int h = __rows.RowHeight;
        int y = HeaderHeight + __selected * h - __rows.ScrollOffset;
        if (y < HeaderHeight || y + h > Height)
            return false;

        Rectangle col = ColumnBounds(__column);
        __editRow = __selected;
        __editColumn = __column;
        __box.Text = CellText(__editRow, __editColumn);
        __box.SetBounds(col.X, y, Math.Max(col.Width, Theme.Px(40)), h);
        __box.Visible = true;
        Window? w = Window;
        if (w != null)
            w.SetFocus(__box);

        __box.SelectAll();
        return true;
    }

    private void CommitEdit()
    {
        EndEdit(true);
    }

    private void CancelEdit()
    {
        EndEdit(false);
    }

    // The edit ends: the text is written (commit) or thrown away.
    public void EndEdit(bool commit)
    {
        if (!__box.Visible)
            return;

        int row = __editRow, col = __editColumn;
        string text = __box.Text;
        __box.Visible = false;
        __editRow = -1;
        Window? w = Window;
        if (w != null && w.FocusedControl == __box)
            w.SetFocus(__rows);

        if (commit && row >= 0 && text != CellText(row, col))
            SetCellText(row, col, text);
    }

    internal void HandleKey(KeyEvent e)
    {
        int n = RowCount;
        switch (e.Key)
        {
            case Key.Up: SelectedIndex = Math.Max(0, __selected - 1); e.Handled = true; break;
            case Key.Down: SelectedIndex = Math.Min(n - 1, __selected + 1); e.Handled = true; break;
            case Key.PageUp: SelectedIndex = Math.Max(0, __selected - __rows.PageRows); e.Handled = true; break;
            case Key.PageDown: SelectedIndex = Math.Min(n - 1, __selected + __rows.PageRows); e.Handled = true; break;
            case Key.Home: SelectedIndex = n > 0 ? 0 : -1; e.Handled = true; break;
            case Key.End: SelectedIndex = n - 1; e.Handled = true; break;
            case Key.Left: CurrentColumn = __column - 1; e.Handled = true; break;
            case Key.Right: CurrentColumn = __column + 1; e.Handled = true; break;
            case Key.F2:
            case Key.Enter:
                BeginEdit();
                e.Handled = true;
                break;
            case Key.Space:
                if (__selected >= 0 && __column < __columns.Count && __columns[__column].Kind == DataGridColumnKind.CheckBox)
                    Toggle(__selected, __column);

                e.Handled = true;
                break;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Drawing and the header

    internal void RowsScrolled(int x)
    {
        if (x != __seenScroll)
        {
            __seenScroll = x;
            Invalidate();
            EndEdit(true);
        }
    }

    internal void DrawGridRow(Graphics g, int index, Rectangle r, bool focused)
    {
        Theme t = Theme;
        bool selected = index == __selected;
        if (selected)
            g.FillRectangle(focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);
        else if (__alternate && index % 2 == 1)
            g.FillRectangle(t.Panel, r.X, r.Y, r.Width, r.Height);

        Color color = selected && focused ? t.SelectionText : ForeColor;
        Pen line = new Pen(t.Border, t.BorderWidth);
        int x = r.X;
        for (int c = 0; c < __columns.Count; c++)
        {
            int w = t.Px(__columns[c].Width);
            g.Save();
            g.IntersectClip(new Rectangle(x, r.Y, w, r.Height));
            string text = CellText(index, c);
            if (__columns[c].Kind == DataGridColumnKind.CheckBox)
            {
                int box = Math.Max(10, t.Px(14));
                int bx = x + (w - box) / 2, by = r.Y + (r.Height - box) / 2;
                g.DrawRectangle(new Pen(text == "True" ? t.Accent : t.Border, Math.Max(1, t.BorderWidth)), bx, by, box - 1, box - 1);
                if (text == "True")
                {
                    Pen tick = new Pen(selected && focused ? t.SelectionText : t.Accent, Math.Max(2, t.Px(2)));
                    int a = Math.Max(2, box / 5);
                    g.DrawLine(tick, bx + a, by + box / 2, bx + box / 2 - 1, by + box - a - 2, true);
                    g.DrawLine(tick, bx + box / 2 - 1, by + box - a - 2, bx + box - a, by + a + 1, true);
                }
            }
            else
                g.DrawString(text, Font, color, x + t.Px(6), r.Y + (r.Height - Font.Height) / 2);

            g.Restore();
            x += w;
            g.DrawLine(line, x - 1, r.Y, x - 1, r.Y + r.Height);
        }

        if (selected && __column < __columns.Count)
        {
            int cx = r.X;
            for (int c = 0; c < __column; c++)
                cx += t.Px(__columns[c].Width);

            g.DrawRectangle(new Pen(t.BorderFocus, 1), cx, r.Y, t.Px(__columns[__column].Width) - 1, r.Height - 1);
        }
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(360), Theme.Px(180));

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
            int w = t.Px(__columns[c].Width);
            g.Save();
            g.IntersectClip(new Rectangle(x, 0, w, h));
            g.DrawString(__columns[c].Title, Font, ForeColor, x + t.Px(6), (h - Font.Height) / 2);
            if (c == __sortColumn)
            {
                // a small arrow at the right of the header: up for the order that goes up
                int ax = x + w - t.Px(14), ay = h / 2, a = Math.Max(3, t.Px(3));
                Pen arrow = new Pen(t.TextDisabled, 1);
                if (__ascending)
                {
                    g.DrawLine(arrow, ax - a, ay + a / 2, ax, ay - a / 2, true);
                    g.DrawLine(arrow, ax, ay - a / 2, ax + a, ay + a / 2, true);
                }
                else
                {
                    g.DrawLine(arrow, ax - a, ay - a / 2, ax, ay + a / 2, true);
                    g.DrawLine(arrow, ax, ay + a / 2, ax + a, ay - a / 2, true);
                }
            }

            g.Restore();
            x += w;
            g.DrawLine(line, x - 1, 0, x - 1, h);
        }

        g.DrawLine(line, 0, h - 1, Width, h - 1);
        g.DrawRectangle(new Pen(__rows.Focused ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);
    }

    ////////// ////////// ////////// ////////// //////////
    // The mouse on the header

    // The column whose right border is at the x (the header is dragged there to change the width); -1: none.
    private int BorderAt(int x, int y)
    {
        if (y < 0 || y >= HeaderHeight)
            return -1;

        for (int i = 0; i < __columns.Count; i++)
        {
            Rectangle r = ColumnBounds(i);
            if (Math.Abs(x - r.Right) <= Theme.Px(3))
                return i;
        }

        return -1;
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left || e.Y >= HeaderHeight)
            return;

        EndEdit(true);
        int border = BorderAt(e.X, e.Y);
        if (border >= 0)
        {
            __resizing = border;
            __resizeX = e.X;
            __resizeWidth = __columns[border].Width;
            return;
        }

        int col = ColumnAtX(e.X + __seenScroll);
        if (col < 0)
            return;

        if (ColumnClick != null)
            ColumnClick(col);

        if (__allowSort)
            SortBy(col, __sortColumn == col ? !__ascending : true);
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__resizing >= 0)
        {
            __columns[__resizing].Width = __resizeWidth + (e.X - __resizeX) * 100 / Math.Max(1, Theme.Px(100));
            Changed();
            return;
        }

        Cursor = BorderAt(e.X, e.Y) >= 0 ? CursorKind.SizeWE : CursorKind.Arrow;
    }

    public override void OnMouseUp(MouseEvent e)
    {
        __resizing = -1;
    }

    public override void OnCaptureLost()
    {
        __resizing = -1;
    }
}
