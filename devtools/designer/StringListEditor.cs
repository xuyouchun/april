/*
 *  April.Ide.Designer.dll
 *
 *  StringListEditor: the editor of the items of a list (ComboBox, ListBox, CheckedListBox). The property `items` is written in the form file as ["a" "b"]; the editor shows
 *  it as "(Collection)" with a button, and the dialog has one item a line.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// The type that tells the editor of a property (the value is the source of a list of texts).
public class StringListValue
{
}

public static class StringLists
{
    private static bool __registered;

    // The editor is known to the property grids.
    public static void Register()
    {
        if (!__registered)
        {
            __registered = true;
            PropertyEditors.Register(typeof(StringListValue), typeof(StringListEditor));
        }
    }

    // The texts of a list as the form file writes it: ["a" "b"].
    public static string ToSource(List<string> items)
    {
        string text = "";
        for (int i = 0; i < items.Count; i++)
            text += (i > 0 ? " " : "") + FormKnown.QuoteText(items[i]);

        return "[" + text + "]";
    }

    // The texts of a list that is written as ["a" "b"] (the strings may have \" and \\).
    public static List<string> FromSource(string source)
    {
        List<string> items = new List<string>();
        int i = 0;
        while (i < source.Length)
        {
            if (source[i] != '"')
            {
                i++;
                continue;
            }

            string item = "";
            i++;
            while (i < source.Length && source[i] != '"')
            {
                if (source[i] == '\\' && i + 1 < source.Length && (source[i + 1] == '"' || source[i + 1] == '\\'))
                    i++;

                item += source[i];
                i++;
            }

            items.Add(item);
            i++;
        }

        return items;
    }

    // A text with a line for each item (an item has no line break: it is a line of the dialog), and back.
    public static string ToLines(List<string> items)
    {
        string text = "";
        for (int i = 0; i < items.Count; i++)
            text += (i > 0 ? "\n" : "") + items[i];

        return text;
    }

    public static List<string> FromLines(string text)
    {
        List<string> items = new List<string>();
        string[] lines = text.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
            items.Add(lines[i]);

        // the empty lines at the end are not items
        while (items.Count > 0 && items[items.Count - 1].Length == 0)
            items.RemoveAt(items.Count - 1);

        return items;
    }
}

// The window of the items: the list, a box for the text of an item, and the buttons that add, change, remove and move them.
public class StringListWindow : Window
{
    private Label __label = new Label("Items of the list:");
    private ListBox __list = new ListBox();
    private TextBox __text = new TextBox();
    private Button __add = new Button("Add");
    private Button __update = new Button("Update");
    private Button __remove = new Button("Remove");
    private Button __up = new Button("Up");
    private Button __down = new Button("Down");
    private Button __ok = new Button("OK");
    private Button __cancel = new Button("Cancel");
    private List<string> __items = new List<string>();

    public StringListWindow(string title, List<string> items, Window? owner) : base(title, 460, 380, WindowFlags.Resizable | WindowFlags.NoMinimize, owner)
    {
        MinimumSize = new Size(360, 260);
        for (int i = 0; i < items.Count; i++)
            __items.Add(items[i]);

        __ok.DialogResult = System.Forms.DialogResult.OK;
        __cancel.DialogResult = System.Forms.DialogResult.Cancel;
        __add.Click += AddItem;
        __update.Click += UpdateItem;
        __remove.Click += RemoveItem;
        __up.Click += () => { Move(-1); };
        __down.Click += () => { Move(1); };
        __text.EnterPressed += AddItem;
        __list.SelectionChanged += () =>
        {
            if (__list.SelectedIndex >= 0)
                __text.Text = __items[__list.SelectedIndex];

            Enable();
        };

        Controls.Add(__label);
        Controls.Add(__list);
        Controls.Add(__text);
        Controls.Add(__add);
        Controls.Add(__update);
        Controls.Add(__remove);
        Controls.Add(__up);
        Controls.Add(__down);
        Controls.Add(__ok);
        Controls.Add(__cancel);

        Theme t = Theme;
        int pad = t.Px(8);
        int rowH = t.Font.Height + 2 * t.Px(5);
        int bw = t.Px(80);
        int low = t.Px(18);
        int by = Height - rowH - low;
        int side = pad + bw;
        int listBottom = by - 2 * pad - rowH;
        __label.SetBounds(pad, pad, Math.Max(0, Width - 2 * pad), rowH);
        __list.SetBounds(pad, 2 * pad + rowH, Math.Max(0, Width - 3 * pad - bw), Math.Max(rowH, listBottom - (2 * pad + rowH)));
        __up.SetBounds(Width - pad - bw, 2 * pad + rowH, bw, rowH);
        __down.SetBounds(Width - pad - bw, 2 * pad + 2 * rowH + pad, bw, rowH);
        __remove.SetBounds(Width - pad - bw, 2 * pad + 3 * rowH + 2 * pad, bw, rowH);
        __text.SetBounds(pad, listBottom + pad, Math.Max(0, Width - 4 * pad - 2 * bw), rowH);
        __add.SetBounds(Width - 2 * pad - 2 * bw, listBottom + pad, bw, rowH);
        __update.SetBounds(Width - pad - bw, listBottom + pad, bw, rowH);
        __cancel.SetBounds(Width - pad - bw, by, bw, rowH);
        __ok.SetBounds(Width - 2 * pad - 2 * bw, by, bw, rowH);
        __label.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top | System.Forms.Anchor.Right;
        __list.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top | System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        __up.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Top;
        __down.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Top;
        __remove.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Top;
        __text.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        __add.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        __update.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        __ok.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        __cancel.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        AcceptButton = __ok;
        CancelButton = __cancel;
        Fill(-1);
        __text.Focus();
    }

    private void Fill(int select)
    {
        __list.Clear();
        for (int i = 0; i < __items.Count; i++)
            __list.Add(__items[i]);

        if (select >= 0 && select < __items.Count)
            __list.SelectedIndex = select;

        Enable();
    }

    private void Enable()
    {
        int at = __list.SelectedIndex;
        __update.Enabled = at >= 0;
        __remove.Enabled = at >= 0;
        __up.Enabled = at > 0;
        __down.Enabled = at >= 0 && at < __items.Count - 1;
    }

    // The text of the box is a new item, after the chosen one (at the end when none is chosen).
    public void AddItem()
    {
        if (__text.Text.Length == 0)
            return;

        int at = __list.SelectedIndex >= 0 ? __list.SelectedIndex + 1 : __items.Count;
        __items.Insert(at, __text.Text);
        __text.Text = "";
        Fill(at);
        __text.Focus();
    }

    public void UpdateItem()
    {
        int at = __list.SelectedIndex;
        if (at >= 0 && __text.Text.Length > 0)
        {
            __items[at] = __text.Text;
            Fill(at);
        }
    }

    public void RemoveItem()
    {
        int at = __list.SelectedIndex;
        if (at < 0)
            return;

        __items.RemoveAt(at);
        Fill(Math.Min(at, __items.Count - 1));
    }

    public void Move(int delta)
    {
        int at = __list.SelectedIndex, to = at + delta;
        if (at < 0 || to < 0 || to >= __items.Count)
            return;

        string moved = __items[at];
        __items.RemoveAt(at);
        __items.Insert(to, moved);
        Fill(to);
    }

    public List<string> Items => __items;
    public TextBox Box => __text;
    public ListBox List => __list;
    public Button OkButton => __ok;
}

public class StringListEditor : DialogEditor
{
    public override string Format(PropertyCell cell)
    {
        return "(Collection)";
    }

    public override string? Edit(PropertyCell cell)
    {
        StringListWindow window = new StringListWindow("String Collection Editor", StringLists.FromSource(cell.Value), cell.Window);
        if (window.ShowDialog() != System.Forms.DialogResult.OK)
            return null;

        return StringLists.ToSource(window.Items);
    }
}
