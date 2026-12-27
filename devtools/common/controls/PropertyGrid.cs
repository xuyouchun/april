/*
 *  April.DevTools.Controls.dll
 *
 *  The property editor of the IDE. It is not the one of a kind of document: whatever has properties to edit (the designer of forms, a plugin) gives a PropertySource, and
 *  the IDE shows the source that is current (PropertyHub) in the tool window Properties (PropertyGrid).
 *
 *    PropertyItem    one property: its key, the text of its value, its group, and how it is edited (text, or a choice of texts).
 *    PropertySource  what has the properties: a title, the items, and what to do with an edit (Set) and with a new property (Add).
 *    PropertyHub     which source is the current one.
 *    PropertyGrid    the control that shows the current source: the items in groups, an editor for each, and a box for a new property.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;

public class PropertyItem
{
    public string Key = "";
    public string Value = "";
    public string Group = "";                   // "": the group is not told
    public List<string> Choices = new List<string>();       // when there are some, the value is one of them (a list to choose from)
    public bool ReadOnly;
    public string Button = "";                  // a small button after the editor (its text): it asks for more than the editor says, a dialog (Invoke)

    public PropertyItem(string key, string value, string group)
    {
        Key = key;
        Value = value;
        Group = group;
    }
}

// What shows the properties of something when it is active: a view that has them (a designer beside a document) gives its source.
public interface IPropertyProvider
{
    PropertySource Properties { get; }
}

public abstract class PropertySource
{
    // A change of what the source has (the items, the title): the grid reads them again.
    public event Action Changed;

    public virtual string Title => "";

    // The items, in the order that they are shown (the groups are shown in the order that they appear, so the source gives them sorted by group).
    public abstract List<PropertyItem> GetItems();

    // The value of the item is changed to the text; false when it is not accepted.
    public abstract bool Set(PropertyItem item, string value);

    // The small button of the item was pressed.
    public virtual void Invoke(PropertyItem item) { }

    // Whether the source takes new properties (`key: value`), and how it tells that it has one.
    public virtual bool CanAdd => false;
    public virtual string AddHint => "";
    public virtual bool Add(string text) => false;

    public void RaiseChanged()
    {
        if (Changed != null)
            Changed();
    }
}

public static class PropertyHub
{
    private static PropertySource? __current;

    // The current source changed (or was taken away).
    public static event Action CurrentChanged;

    public static PropertySource? Current => __current;

    // Makes the source the current one (null: there is none).
    public static void Show(PropertySource? source)
    {
        if (__current == source)
            return;

        __current = source;
        if (CurrentChanged != null)
            CurrentChanged();
    }

    // The public properties and events of the object are the current ones (the owner may listen to EventActivated of the source that it gets back).
    public static ObjectPropertySource ShowObject(Object target, string title)
    {
        ObjectPropertySource source = new ObjectPropertySource(target, title);
        Show(source);
        return source;
    }

    // The source is not wanted any more: when it is the current one, there is none.
    public static void Release(PropertySource source)
    {
        if (__current == source)
            Show(null);
    }
}

public class PropertyGrid : Panel
{
    private Label __header = new Label("");
    private List<Control> __rows = new List<Control>();
    private TextBox __add = new TextBox();
    private ScrollView __view = new ScrollView();
    private PropertySource? __source;

    public PropertyGrid()
    {
        Controls.Add(__header);
        __add.EnterPressed += OnAdd;
        __view.Content.Controls.Add(__add);
        Controls.Add(__view);
        PropertyHub.CurrentChanged += OnCurrentChanged;
        Attach(PropertyHub.Current);
    }

    public PropertySource? Source => __source;

    // The text of the title, and the count of the rows (the titles of the groups are rows).
    public string Title => __header.Text;
    public int RowCount => __rows.Count / 2;
    public Control RowKey(int row) => __rows[row * 2];
    public Control RowValue(int row) => __rows[row * 2 + 1];

    private void OnCurrentChanged()
    {
        Attach(PropertyHub.Current);
    }

    private void Attach(PropertySource? source)
    {
        if (__source != null)
            __source.Changed -= Rebuild;

        __source = source;
        if (source != null)
            source.Changed += Rebuild;

        Rebuild();
    }

    // Shows the items of the source again.
    public void Rebuild()
    {
        for (int i = 0; i < __rows.Count; i++)
            __view.Content.Controls.Remove(__rows[i]);

        __rows.Clear();
        PropertySource? source = __source;
        __header.Text = source == null ? "" : source.Title;
        __add.Visible = source != null && source.CanAdd;
        __add.Placeholder = source == null ? "" : source.AddHint;
        if (source != null)
        {
            List<PropertyItem> items = source.GetItems();
            string group = "";
            for (int i = 0; i < items.Count; i++)
            {
                PropertyItem item = items[i];
                if (item.Group.Length > 0 && item.Group != group)
                {
                    // the title of a group is a row of its own (the second control of the pair is empty)
                    group = item.Group;
                    Label title = new Label(group);
                    title.ForeColor = Theme.TextDisabled;
                    AddRow(title, new Panel());
                }

                AddRow(new Label(item.Key), Editor(source, item));
            }
        }

        RequestLayout();
        Invalidate();
    }

    private void AddRow(Control key, Control value)
    {
        __view.Content.Controls.Add(key);
        __view.Content.Controls.Add(value);
        __rows.Add(key);
        __rows.Add(value);
    }

    // The editor of an item: a list when it has choices, else a box of text; the change is given to the source when it is made (Enter, or a choice).
    private Control Editor(PropertySource source, PropertyItem item)
    {
        if (item.Button.Length > 0)
        {
            // the editor and a button that is beside it
            Panel both = new Panel();
            Control inner = EditorOf(source, item);
            Button more = new Button(item.Button);
            more.AutoSize = false;
            more.Click += () => { source.Invoke(item); };
            both.Controls.Add(inner);
            both.Controls.Add(more);
            both.Tag = more;
            return both;
        }

        return EditorOf(source, item);
    }

    private Control EditorOf(PropertySource source, PropertyItem item)
    {
        if (item.Choices.Count > 0)
        {
            ComboBox box = new ComboBox();
            int selected = -1;
            for (int i = 0; i < item.Choices.Count; i++)
            {
                box.Add(item.Choices[i]);
                if (item.Choices[i] == item.Value)
                    selected = i;
            }

            if (selected >= 0)
                box.SelectedIndex = selected;

            box.Enabled = !item.ReadOnly;
            box.SelectionChanged += () =>
            {
                if (box.SelectedIndex >= 0)
                    source.Set(item, box[box.SelectedIndex]);
            };
            return box;
        }

        TextBox text = new TextBox();
        text.Text = item.Value;
        text.ReadOnly = item.ReadOnly;
        text.EnterPressed += () => { source.Set(item, text.Text); };
        return text;
    }

    private void OnAdd()
    {
        string text = __add.Text.Trim();
        if (__source != null && text.Length > 0 && __source.Add(text))
            __add.Text = "";
    }

    // The height that the rows need.
    public int PreferredHeight
    {
        get
        {
            Theme t = Theme;
            return t.Px(4) + t.Px(26) * (RowCount + 1 + (__add.Visible ? 1 : 0));
        }
    }

    // An editor with a button: the button at the right end, the editor takes the rest.
    private void LayoutButton(Control both)
    {
        Button? more = both.Tag as Button;
        if (more == null || both.Controls.Count < 2)
            return;

        int bw = Math.Min(Theme.Px(28), both.Width / 3);
        both.Controls[0].SetBounds(0, 0, Math.Max(0, both.Width - bw - 2), both.Height);
        more.SetBounds(both.Width - bw, 0, bw, both.Height);
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int rowH = t.Px(26);
        __header.SetBounds(pad, pad, Math.Max(0, Width - 2 * pad), rowH);

        // the rows are in a view that scrolls when they are more than it shows
        int top = pad + rowH;
        __view.SetBounds(0, top, Width, Math.Max(0, Height - top));
        int count = __rows.Count / 2 + (__add.Visible ? 1 : 0);
        int total = count * rowH + pad;
        int width = Width - (total > Height - top ? t.ScrollBarWidth : 0);
        __view.ContentSize = new Size(0, total);

        int y = 0;
        int kw = Math.Min(t.Px(110), width / 2);
        for (int i = 0; i + 1 < __rows.Count; i += 2)
        {
            __rows[i].SetBounds(pad, y, kw, rowH - 2);
            __rows[i + 1].SetBounds(pad + kw, y, Math.Max(0, width - kw - 2 * pad), rowH - 2);
            LayoutButton(__rows[i + 1]);
            y += rowH;
        }

        __add.SetBounds(pad, y, Math.Max(0, width - 2 * pad), rowH - 2);
    }
}
