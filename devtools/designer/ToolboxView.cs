/*
 *  April.Ide.Designer.dll
 *
 *  The toolbox of the form designer: a tool window of the IDE (ToolWindows) that is registered by FormDesigner.Register. It lists the controls that can be put on a form, in
 *  categories that open and close, with a box above that filters them by name. The icon of an entry is the one that the control brings (Control.GetIcon), so a control of a
 *  user has its own. What it shows follows the tab that is active: with a designer it chooses the tool of that designer, with another tab it has nothing to offer.
 *
 *    ToolboxEntry    one control: its category, its type name, its title and tip, how to make a sample of it (for the icon).
 *    ToolboxCatalog  the entries (a library may add its own).
 *    ToolboxView     the window: the box of the filter and the list.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Settings;
using April.Ide.Core;

public class ToolboxEntry
{
    public string Category = "";
    public string TypeName = "";
    public string Title = "";
    public string Tip = "";
    public Func<Component> Create = () => new Panel();
    public bool IsComponent;                // it has no face: it goes to the tray of the form
    private Component? __sample;

    // A control of the kind, made once: the source of the icon.
    public Component Sample
    {
        get
        {
            if (__sample == null)
                __sample = Create();

            return __sample;
        }
    }
}

public static class ToolboxCatalog
{
    public const string CommonControls = "Common Controls";
    public const string Containers = "Containers";
    public const string MenusAndToolbars = "Menus & Toolbars";
    public const string Dialogs = "Dialogs";
    public const string Components = "Components";

    public static List<ToolboxEntry> Entries = new List<ToolboxEntry>();
    private static bool __defaults;

    public static void Add(string category, string typeName, string tip, Func<Component> create)
    {
        for (int i = 0; i < Entries.Count; i++)
        {
            if (Entries[i].TypeName == typeName)
            {
                Entries.RemoveAt(i);
                break;
            }
        }

        ToolboxEntry entry = new ToolboxEntry();
        entry.Category = category;
        entry.TypeName = typeName;
        entry.Title = typeName;
        entry.Tip = tip;
        entry.Create = create;
        entry.IsComponent = category == Components;      // KnownComponent sets it for the others
        Entries.Add(entry);
    }

    private static void Known(string category, string typeName, string tip)
    {
        Add(category, typeName, tip, () => FormLoader.KnownControl(typeName)!);
    }

    private static void KnownComponent(string category, string typeName, string tip)
    {
        Add(category, typeName, tip, () => FormLoader.KnownComponent(typeName)!);
        Entries[Entries.Count - 1].IsComponent = true;
    }

    // Whether the type of the toolbox is a component (it has no face).
    public static bool IsComponent(string typeName)
    {
        for (int i = 0; i < Entries.Count; i++)
            if (Entries[i].TypeName == typeName)
                return Entries[i].IsComponent;

        return FormLoader.KnownComponent(typeName) != null;
    }

    // The controls of System.Forms that the designer can make.
    public static void RegisterDefaults()
    {
        if (__defaults)
            return;

        __defaults = true;
        Known(CommonControls, "Button", "Button: a button that raises Click");
        Known(CommonControls, "CheckBox", "CheckBox: a box that is checked or not");
        Known(CommonControls, "CheckedListBox", "CheckedListBox: a list of rows, each with a box that is checked or not");
        Known(CommonControls, "ComboBox", "ComboBox: a list that opens, to choose one");
        Known(CommonControls, "DataGrid", "DataGrid: a table of rows and columns, with a header that sorts");
        Known(CommonControls, "DateTimePicker", "DateTimePicker: a date, chosen from a calendar that drops down");
        Known(CommonControls, "Label", "Label: a text");
        Known(CommonControls, "LinkLabel", "LinkLabel: a text that works as a link");
        Known(CommonControls, "ListBox", "ListBox: a list of rows to choose from");
        Known(CommonControls, "ListView", "ListView: a table of rows with columns and a header");
        Known(CommonControls, "MaskedTextBox", "MaskedTextBox: a text that has a form, as a phone number or a date");
        Known(CommonControls, "MonthCalendar", "MonthCalendar: a month of days to choose one from");
        Known(CommonControls, "NumericUpDown", "NumericUpDown: a number with buttons that add and take away");
        Known(CommonControls, "PictureBox", "PictureBox: an image");
        Known(CommonControls, "PropertyGrid", "PropertyGrid: the properties of an object (SelectedObject), edited by the user");
        Known(CommonControls, "Chart", "Chart: lines, bars, areas, points and pies of series of numbers");
        Known(CommonControls, "PrintPreviewControl", "PrintPreviewControl: shows the pages of a PrintDocument");
        Known(CommonControls, "ProgressBar", "ProgressBar: a bar that is filled as far as a value");
        Known(CommonControls, "RadioButton", "RadioButton: one of a set of choices");
        Known(CommonControls, "RichTextBox", "RichTextBox: a text whose parts have colors, a background, bold, underline");
        Known(CommonControls, "TextBox", "TextBox: a text that is edited");
        Known(CommonControls, "TrackBar", "TrackBar: a slider for a value");
        Known(CommonControls, "TreeView", "TreeView: a tree of nodes");
        Known(Containers, "GroupBox", "GroupBox: a panel with a frame and a caption");
        Known(Containers, "Panel", "Panel: a place for other controls, at the points that they tell");
        Known(Containers, "FlowPanel", "FlowPanel: puts the controls in a row and goes to the next row when they do not fit");
        Known(Containers, "Grid", "Grid: puts the controls in rows and columns");
        Known(Containers, "StackPanel", "StackPanel: puts the controls one after another");
        Known(Containers, "SplitContainer", "SplitContainer: two panels with a bar between them");
        Known(Containers, "TabControl", "TabControl: pages that are chosen by their tabs");
        KnownComponent(MenusAndToolbars, "MenuBar", "MenuBar: the menu bar of the window; its items are edited on the form");
        KnownComponent(MenusAndToolbars, "ContextMenu", "ContextMenu: the menu of the right button; a control uses it with contextMenu: name");
        Known(MenusAndToolbars, "ToolStrip", "ToolStrip: buttons with icons, that are edited on the form");
        Known(MenusAndToolbars, "ToolStripContainer", "ToolStripContainer: a place for the tool strips at the edges and the content in the middle");
        Known(MenusAndToolbars, "StatusBar", "StatusBar: a line of state at the bottom");
        KnownComponent(Dialogs, "OpenFileDialog", "OpenFileDialog: asks the user for the file to open");
        KnownComponent(Dialogs, "SaveFileDialog", "SaveFileDialog: asks the user for the name of a file to save");
        KnownComponent(Dialogs, "FolderBrowserDialog", "FolderBrowserDialog: asks the user for a folder");
        KnownComponent(Dialogs, "ColorDialog", "ColorDialog: asks the user for a color");
        KnownComponent(Dialogs, "FontDialog", "FontDialog: asks the user for a font");
        KnownComponent(Dialogs, "PrintDialog", "PrintDialog: asks the user for the printer, the copies and the pages");
        KnownComponent(Dialogs, "PageSetupDialog", "PageSetupDialog: asks the user for the paper and the margins");
        KnownComponent(Dialogs, "PrintPreviewDialog", "PrintPreviewDialog: shows the pages of a PrintDocument");
        KnownComponent(Components, "Timer", "Timer: raises Tick every Interval milliseconds");
        KnownComponent(Components, "NotifyIcon", "NotifyIcon: an icon in the notification area of the system");
        KnownComponent(Components, "ImageList", "ImageList: pictures of one size, by position and by name");
        KnownComponent(Components, "BindingSource", "BindingSource: a list of objects with a current one; a DataGrid shows it, bound controls follow it");
        KnownComponent(Components, "PrintDocument", "PrintDocument: makes the pages of a document (PrintPage) for a preview or a PDF file");
        KnownComponent(Components, "ToolTip", "ToolTip: the delay of the tool tips (a control has toolTipText)");
        KnownComponent(Components, "BackgroundWorker", "BackgroundWorker: runs DoWork on another thread");
    }
}

// One line of the list: the title of a category, the pointer, or a control.
internal class ToolboxRow
{
    public int Kind;                    // 0 category, 1 pointer, 2 control
    public string Text = "";
    public ToolboxEntry? Entry;
    public bool Open = true;            // of a category
}

internal class ToolboxList : Control
{
    private ToolboxView __owner;
    private List<ToolboxRow> __rows = new List<ToolboxRow>();
    private int __hover = -1;
    private Font? __bold;

    public ToolboxList(ToolboxView owner)
    {
        __owner = owner;
    }

    public int RowHeight => Theme.Px(24);
    public int RowCount => __rows.Count;
    public ToolboxRow RowAt(int index) => __rows[index];

    public void SetRows(List<ToolboxRow> rows)
    {
        __rows = rows;
        __hover = -1;
        Invalidate();
    }

    public int IndexAt(int y) => y < 0 ? -1 : (y / RowHeight < __rows.Count ? y / RowHeight : -1);

    private int __pressRow = -1, __pressX, __pressY;
    private bool __down, __dragging;

    private string PressedType => __pressRow >= 0 && __pressRow < __rows.Count && __rows[__pressRow].Entry != null ? __rows[__pressRow].Entry!.TypeName : "";

    public override void OnMouseDown(MouseEvent e)
    {
        __pressRow = IndexAt(e.Y);
        __pressX = e.X;
        __pressY = e.Y;
        __down = e.Button == MouseButton.Left;
        __dragging = false;
        __owner.Clicked(__pressRow, e.Clicks);
    }

    // A control is dragged out of the list: the form under the mouse shows where it would be put, and takes it when the mouse is let go there.
    private void EndDrag(MouseEvent e, bool drop)
    {
        bool was = __dragging;
        string type = PressedType;
        __down = false;
        __dragging = false;
        Cursor = CursorKind.Arrow;
        if (was && type.Length > 0)
        {
            Rectangle a = AbsoluteBounds;
            if (drop)
                __owner.DragEnd(type, a.X + e.X, a.Y + e.Y);
            else
                __owner.DragMove("", 0, 0);
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        EndDrag(e, true);
    }

    public override void OnCaptureLost()
    {
        EndDrag(new MouseEvent(0, 0, MouseButton.Left, 1, Modifiers.None), false);
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__down && PressedType.Length > 0)
        {
            if (!__dragging && Math.Abs(e.X - __pressX) + Math.Abs(e.Y - __pressY) >= Theme.Px(5))
            {
                __dragging = true;
                Cursor = CursorKind.Cross;
            }

            if (__dragging)
            {
                Rectangle a = AbsoluteBounds;
                __owner.DragMove(PressedType, a.X + e.X, a.Y + e.Y);
                return;
            }
        }

        int i = IndexAt(e.Y);
        if (i != __hover)
        {
            __hover = i;
            ToolTipText = i >= 0 && __rows[i].Entry != null ? __rows[i].Entry!.Tip : null;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        __hover = -1;
        ToolTipText = null;
        Invalidate();
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int h = RowHeight, size = Icons.RowSize(t), pad = t.Px(6);
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        for (int i = 0; i < __rows.Count; i++)
        {
            ToolboxRow row = __rows[i];
            int y = i * h;
            bool armed = row.Kind == 1 ? __owner.ArmedType.Length == 0 : (row.Kind == 2 && row.Entry!.TypeName == __owner.ArmedType);
            if (armed)
                g.FillRectangle(t.Selection, 0, y, Width, h);
            else if (i == __hover)
                g.FillRectangle(t.ButtonHover, 0, y, Width, h);

            int iconY = y + (h - size) / 2, textY = y + (h - t.Font.Height) / 2;
            Color color = armed ? t.SelectionText : t.Text;
            if (row.Kind == 0)
            {
                // the arrow of a category: down when it is open, right when it is closed
                int cx = pad + size / 2, cy = y + h / 2, a = Math.Max(2, size / 5);
                Pen pen = new Pen(t.TextDisabled, 1);
                if (row.Open)
                {
                    g.DrawLine(pen, cx - a, cy - a / 2, cx, cy + a / 2, true);
                    g.DrawLine(pen, cx, cy + a / 2, cx + a, cy - a / 2, true);
                }
                else
                {
                    g.DrawLine(pen, cx - a / 2, cy - a, cx + a / 2, cy, true);
                    g.DrawLine(pen, cx + a / 2, cy, cx - a / 2, cy + a, true);
                }

                // the title of a group is bold
                if (__bold == null || __bold.Size != t.Font.Size)
                    __bold = new Font(t.Font.Family, t.Font.Size, true, false);

                g.DrawString(row.Text, __bold, t.Text, pad * 2 + size, textY);
            }
            else if (row.Kind == 1)
            {
                g.DrawImage(Icons.Get(IconKind.CtlPointer, size, color), pad * 3, iconY);
                g.DrawString(row.Text, t.Font, color, pad * 4 + size, textY);
            }
            else
            {
                g.DrawImage(row.Entry!.Sample.GetIcon(size, t.Text), pad * 3, iconY);
                g.DrawString(row.Text, t.Font, color, pad * 4 + size, textY);
            }
        }
    }
}

// What the toolbox keeps between two runs of the IDE (the categories that the user closed), in .april-ide/toolbox.json beside the settings.
public static class ToolboxState
{
    public static string Path = "";             // "": the file of the user (tests give another)
    private static SettingsStore? __store;
    private static string __loadedFrom = "";

    private static SettingsStore Store
    {
        get
        {
            string path = Path.Length > 0 ? Path : IdeOptions.DefaultPath().Replace("settings.json", "toolbox.json");
            if (__store == null || __loadedFrom != path)
            {
                __store = SettingsStore.Load(path);
                __loadedFrom = path;
            }

            return __store;
        }
    }

    public static string[] Closed
    {
        get
        {
            string text = Store.GetString("closed", "");
            return text.Length == 0 ? new string[0] : text.Split('\n');
        }
    }

    public static void SaveClosed(List<string> closed)
    {
        Store.SetString("closed", string.Join("\n", closed));
        Store.Save();
    }
}

public class ToolboxView : Panel
{
    private TextBox __filter = new TextBox();
    private ScrollView __view = new ScrollView();
    private ToolboxList __list;
    private Label __hint = new Label("Open a form to see its toolbox.");
    private FormDesignerView? __designer;
    private List<string> __closed = new List<string>();         // the categories that the user closed

    public ToolboxView()
    {
        __list = new ToolboxList(this);
        __filter.Placeholder = "Search Toolbox";
        __filter.TextChanged += Refill;
        __hint.ForeColor = Theme.TextDisabled;
        __view.Content.Controls.Add(__list);
        Controls.Add(__filter);
        Controls.Add(__view);
        Controls.Add(__hint);
        EditorHost.ActiveChanged += OnActiveChanged;
        __closed.AddRange(ToolboxState.Closed);
        Focusable = true;
        ToolboxCatalog.RegisterDefaults();
        OnActiveChanged();
    }

    // The designer that the tools go to (null when the tab that is active is not one).
    public FormDesignerView? Designer => __designer;

    public string ArmedType => __designer == null ? "" : __designer.Armed;

    public int RowCount => __list.RowCount;
    public string RowText(int row) => __list.RowAt(row).Text;
    public bool RowIsCategory(int row) => __list.RowAt(row).Kind == 0;
    public bool Showing => __view.Visible;

    public string Filter
    {
        get => __filter.Text;
        set { __filter.Text = value; }
    }

    private void OnActiveChanged()
    {
        FormDesignerView? now = EditorHost.Active as FormDesignerView;
        if (now == __designer && __designer != null)
            return;

        if (__designer != null)
            __designer.ArmedChanged -= OnArmedChanged;

        __designer = now;
        if (now != null)
            now.ArmedChanged += OnArmedChanged;

        __hint.Visible = now == null;
        __view.Visible = now != null;
        __filter.Visible = now != null;
        Refill();
        RequestLayout();
    }

    // Escape: the tool is taken away, the pointer is the tool again.
    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Escape && __designer != null)
        {
            __designer.SetArmed("");
            e.Handled = true;
        }
    }

    public List<string> Closed => __closed;

    private void OnArmedChanged()
    {
        __list.Invalidate();
    }

    // The list again, from the filter and the categories that are open: a filter opens the categories that have what it finds.
    public void Refill()
    {
        List<ToolboxRow> rows = new List<ToolboxRow>();
        string filter = __filter.Text.Trim().ToLower();
        if (filter.Length == 0)
        {
            ToolboxRow pointer = new ToolboxRow();
            pointer.Kind = 1;
            pointer.Text = "Pointer";
            rows.Add(pointer);
        }

        List<string> categories = new List<string>();
        for (int i = 0; i < ToolboxCatalog.Entries.Count; i++)
            if (categories.IndexOf(ToolboxCatalog.Entries[i].Category) < 0)
                categories.Add(ToolboxCatalog.Entries[i].Category);

        for (int c = 0; c < categories.Count; c++)
        {
            List<ToolboxEntry> found = new List<ToolboxEntry>();
            for (int i = 0; i < ToolboxCatalog.Entries.Count; i++)
            {
                ToolboxEntry entry = ToolboxCatalog.Entries[i];
                if (entry.Category == categories[c] && (filter.Length == 0 || entry.Title.ToLower().IndexOf(filter) >= 0))
                    found.Add(entry);
            }

            if (found.Count == 0)
                continue;

            ToolboxRow head = new ToolboxRow();
            head.Kind = 0;
            head.Text = categories[c];
            head.Open = filter.Length > 0 || __closed.IndexOf(categories[c]) < 0;
            rows.Add(head);
            if (!head.Open)
                continue;

            for (int i = 0; i < found.Count; i++)
            {
                ToolboxRow row = new ToolboxRow();
                row.Kind = 2;
                row.Text = found[i].Title;
                row.Entry = found[i];
                rows.Add(row);
            }
        }

        __list.SetRows(rows);
        RequestLayout();
    }

    // The control that is dragged is over the point of the window ("": the drag ended without a drop).
    public void DragMove(string type, int windowX, int windowY)
    {
        if (__designer != null)
            __designer.HintFromToolbox(type, windowX, windowY);
    }

    public void DragEnd(string type, int windowX, int windowY)
    {
        if (__designer != null)
            __designer.DropFromToolbox(type, windowX, windowY);
    }

    // A click on a row (clicks: 2 for a double click): a category opens or closes, the pointer takes the tool away, a control becomes the tool; a double click adds the control
    // to the form at once.
    public void Clicked(int row, int clicks)
    {
        if (row < 0 || row >= __list.RowCount)
            return;

        ToolboxRow r = __list.RowAt(row);
        if (r.Kind == 0)
        {
            int at = __closed.IndexOf(r.Text);
            if (at >= 0)
                __closed.RemoveAt(at);
            else
                __closed.Add(r.Text);

            ToolboxState.SaveClosed(__closed);
            Refill();
            return;
        }

        if (__designer == null)
            return;

        if (r.Kind == 1)
        {
            __designer.SetArmed("");
            return;
        }

        if (clicks >= 2)
        {
            __designer.SetArmed("");
            __designer.AddToSelection(r.Entry!.TypeName);
            return;
        }

        __designer.SetArmed(r.Entry!.TypeName);
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4), boxH = t.Px(26);
        __filter.SetBounds(pad, pad, Math.Max(0, Width - 2 * pad), boxH);
        int top = boxH + 2 * pad;
        __view.SetBounds(0, top, Width, Math.Max(0, Height - top));
        __hint.SetBounds(pad * 2, pad * 2, Math.Max(0, Width - 4 * pad), boxH * 2);
        int total = __list.RowCount * __list.RowHeight;
        int width = Width - (total > Height - top ? t.ScrollBarWidth : 0);
        __view.ContentSize = new Size(0, total);
        __list.SetBounds(0, 0, Math.Max(0, width), total);
    }
}
