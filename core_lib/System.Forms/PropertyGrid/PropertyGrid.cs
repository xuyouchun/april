/*
 *  System.Forms.dll
 *
 *  The property editor: a PropertyGrid shows the properties of something and lets the user edit them, as the window of properties of Visual Studio does.
 *
 *    grid.SelectedObject = something;     // the public properties and events of an object (the [Property] attribute tells the group, the text, the default...)
 *    grid.ValueChanged += (key) => ...;   // the user changed a value
 *
 *  What has the properties is not always an object: whatever has properties to edit (the designer of forms, a plugin) gives a PropertySource (grid.Source = ...). A grid that has
 *  neither of them shows the source that is current in PropertyHub (the tool window Properties of the IDE works so).
 *
 *    PropertyItem    one property: its key, the text of its value, its group, and how it is edited (text, or a choice of texts).
 *    PropertySource  what has the properties: a title, the items, and and what to do with an edit (Set).
 *    PropertyHub     which source is the current one.
 *    PropertyGrid    the control that shows the current source, as the window of properties of Visual Studio does: a list of the things that the source has, a bar to choose
 *                    categories or an alphabetical list and the page of properties or of events, the items with an editor each (flat until the pointer or the focus is on them, a swatch of color or image, bold when it is not
 *                    the default), a column of names that is dragged, and a box that says what the selected item is.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Reflection;

public class PropertyItem
{
    public string Key = "";
    public string Value = "";
    public string Group = "";                   // "": the group is not told
    public List<string> Choices = new List<string>();       // when there are some, the value is one of them (a list to choose from)
    public bool ReadOnly;
    public string Button = "";                  // a small button after the editor (its text): it asks for more than the editor says, a dialog (Invoke)
    public bool IsText;                         // the value is a text: it is shown and typed without quotes (the source adds them when it writes)
    public bool IsEvent;                        // an event: it is on the page of events, not on the one of properties
    public bool Modified;                       // its value is not the default one: it is drawn in bold
    public string Description = "";             // what the box under the rows says when the item is selected
    public string DisplayName = "";             // the name that the row shows, when it is not the key
    public bool HasSwatch;                      // a small square of the color (SwatchColor) or of the image (Thumb) before the value
    public Color SwatchColor;
    public Bitmap? Thumb;
    public Type? PropertyType;                  // the type of the property: it tells the editor (PropertyEditors), when Editor is not given
    public IPropertyEditor? Editor;             // the editor of the value, in the place of a text box or a list
    public List<PropertyItem> Children = new List<PropertyItem>();     // the parts of the value (Size: Width, Height): the rows under it, shown when it is opened. Their keys are `Parent.Part`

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

    // The things that the source can show the properties of (the controls of a form): the texts of a list above the rows, and which one is shown. A choice is told to the
    // source (SelectTarget), which makes the current one and tells with Changed.
    public virtual List<string> Targets => new List<string>();
    public virtual int TargetIndex => -1;
    public virtual void SelectTarget(int index) { }

    // The items, in the order that they are shown (the groups are shown in the order that they appear, so the source gives them sorted by group).
    public abstract List<PropertyItem> GetItems();

    // The value of the item is changed to the text; false when it is not accepted.
    public abstract bool Set(PropertyItem item, string value);

    // The small button of the item was pressed.
    public virtual void Invoke(PropertyItem item) { }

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

// The name of a row: the name of an item, or the title of a group (a box with a + or - before it that folds the group).
public class PropertyKeyCell : Label
{
    public bool Header;
    public bool Collapsed;
    public bool Selected;
    public bool Expandable, Expanded;       // the item has parts: a box with + or - before the name
    public bool Dim;                        // the value cannot be edited (a read only property): the name is drawn disabled
    public int Indent;                      // the level of a part
    public event Action Pressed;

    public PropertyKeyCell(string text) : base(text)
    {
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && Pressed != null)
            Pressed();
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int pad = t.Px(4);
        Font f = Font;
        if (Header)
        {
            g.FillRectangle(t.Panel, 0, 0, Width, Height);
            int box = t.Px(9), bx = pad, by = (Height - box) / 2;
            Pen pen = new Pen(t.TextDisabled, 1);
            g.DrawRectangle(pen, bx, by, box - 1, box - 1);
            g.DrawLine(pen, bx + 2, by + box / 2, bx + box - 3, by + box / 2);
            if (Collapsed)
                g.DrawLine(pen, bx + box / 2, by + 2, bx + box / 2, by + box - 3);

            Font bold = new Font(f.Family, f.Size, true, false);
            g.DrawString(Text, bold, t.Text, bx + box + pad, (Height - bold.Height) / 2);
            return;
        }

        Color color = Dim ? t.TextDisabled : t.Text;
        if (Selected)
        {
            g.FillRectangle(t.Selection, 0, 0, Width, Height);
            color = Dim ? t.TextDisabled : t.SelectionText;
        }

        if (Expandable)
        {
            int box = t.Px(9), bx = pad, by = (Height - box) / 2;
            Pen pen = new Pen(Selected ? color : t.TextDisabled, 1);
            g.DrawRectangle(pen, bx, by, box - 1, box - 1);
            g.DrawLine(pen, bx + 2, by + box / 2, bx + box - 3, by + box / 2);
            if (!Expanded)
                g.DrawLine(pen, bx + box / 2, by + 2, bx + box / 2, by + box - 3);
        }

        g.DrawString(Text, f, color, pad + t.Px(10) + Indent * t.Px(14), (Height - f.Height) / 2);
    }
}

// A small square before the value: the color, or the image, of the item.
public class PropertySwatch : Control
{
    public bool HasColor;
    public Color Fill;
    public Bitmap? Image;

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        if (Image != null)
            g.DrawImage(Image, new Rectangle(1, 1, Width - 2, Height - 2), true);
        else
            g.FillRectangle(HasColor ? Fill : t.Field, 1, 1, Width - 2, Height - 2);

        g.DrawRectangle(new Pen(t.Border, 1), 0, 0, Width - 1, Height - 1);
    }
}

// The cell of a value that has more than an editor: the swatch, the editor, and the small button (Tag is the button).
public class PropertyValueCell : Panel
{
    public Control Editor;
    public Button? More;
    public PropertySwatch? Swatch;

    public PropertyValueCell(Control editor)
    {
        Editor = editor;
        Controls.Add(editor);
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int x = 0;
        int right = Width;
        if (More != null)
        {
            int bw = Math.Min(t.Px(28), Width / 3);
            More.SetBounds(Width - bw, 0, bw, Height);
            right = Width - bw - 2;
        }

        if (Swatch != null)
        {
            int s = Math.Max(4, Height - t.Px(8));
            Swatch.SetBounds(t.Px(2), (Height - s) / 2, s, s);
            x = s + t.Px(6);
        }

        Editor.SetBounds(x, 0, Math.Max(0, right - x), Height);
    }
}

// The thin bar between the names and the values: it is dragged to change the width of the names.
public class PropertySplitter : Control
{
    private int __downX;
    private bool __down;
    public event Action<int> Dragged;       // the change of x since the last call

    public PropertySplitter()
    {
        Cursor = CursorKind.SizeWE;
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            __down = true;
            __downX = e.X;
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__down && e.X != __downX && Dragged != null)
        {
            int dx = e.X - __downX;
            Dragged(dx);
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        __down = false;
    }

    public override void OnCaptureLost()
    {
        __down = false;
    }
}

public class PropertyGrid : Panel
{
    private Label __header = new Label("");
    private ComboBox __selector = new ComboBox();
    private ToolStrip __tools = new ToolStrip();
    private ToolItem __categorizedItem, __alphabeticalItem, __propertiesItem, __eventsItem;
    private List<Control> __rows = new List<Control>();
    private List<PropertyItem?> __rowItems = new List<PropertyItem?>();
    private List<string> __collapsed = new List<string>();
    private List<string> __expanded = new List<string>();
    private ScrollView __view = new ScrollView();
    private PropertySplitter __splitter = new PropertySplitter();
    private Panel __describe = new Panel();
    private Label __describeTitle = new Label("");
    private Label __describeText = new Label("");
    private PropertySource? __source;
    private bool __categorized = true;
    private bool __events;
    private bool __filling;
    private int __keyWidth;
    private string __selectedKey = "";
    private Font? __bold;
    private List<string> __rowSigs = new List<string>();
    private string __signature = "";
    private PropertySource? __signatureSource;
    private bool __ownSource;
    private object? __selectedObject;
    private bool __toolbar = true, __help = true;

    // Raised when the user changed the value of a property (its key).
    public event Action<string> ValueChanged;

    public PropertyGrid()
    {
        PropertyEditorDefaults.Register();
        ReleasesFocus = true;
        Controls.Add(__header);
        Controls.Add(__selector);
        __selector.SelectionChanged += OnTargetChosen;

        __categorizedItem = __tools.Add(IconKind.CollapseAll, "Categorized", () => { SetMode(true, __events); });
        __alphabeticalItem = __tools.Add(IconKind.Plus, "Alphabetical", () => { SetMode(false, __events); });
        __alphabeticalItem.Text = "A-Z";
        __alphabeticalItem.ShowIcon = false;
        __tools.AddSeparator();
        __propertiesItem = __tools.Add(IconKind.Settings, "Properties", () => { SetMode(__categorized, false); });
        __eventsItem = __tools.Add(IconKind.Event, "Events", () => { SetMode(__categorized, true); });
        UpdateTools();
        Controls.Add(__tools);

        Controls.Add(__view);

        __splitter.Dragged += OnSplitterDragged;
        Controls.Add(__splitter);

        __describe.Controls.Add(__describeTitle);
        __describe.Controls.Add(__describeText);
        Controls.Add(__describe);

        PropertyHub.CurrentChanged += OnCurrentChanged;
        Attach(PropertyHub.Current);
    }

    // What the grid shows. A source that is given here is the grid's own: the grid does not follow PropertyHub any more (null: it does again).
    public PropertySource? Source
    {
        get => __source;
        set
        {
            __ownSource = value != null;
            __selectedObject = null;
            Attach(value != null ? value : PropertyHub.Current);
        }
    }

    // The public properties and events of the object are shown (null: nothing, or what PropertyHub has).
    public object? SelectedObject
    {
        get => __selectedObject;
        set
        {
            if (value == null)
            {
                Source = null;
                return;
            }

            ObjectPropertySource source = new ObjectPropertySource(value, "" + Type.GetType(value).Name);
            Source = source;
            __selectedObject = value;
        }
    }

    // The bar of the pages (categories, A-Z, properties, events) and the box under the rows that says what the selected row is.
    [Property("The bar with the buttons that group and sort the rows is shown.", Category = "Appearance")]
    public bool ToolbarVisible
    {
        get => __toolbar;
        set { __toolbar = value; __tools.Visible = value; RequestLayout(); Invalidate(); }
    }

    [Property("The box under the rows that describes the selected row is shown.", Category = "Appearance")]
    public bool HelpVisible
    {
        get => __help;
        set { __help = value; __describe.Visible = value; RequestLayout(); Invalidate(); }
    }

    // The value of a row is written (the grid tells ValueChanged when it was taken).
    private bool Write(PropertySource source, PropertyItem item, string text)
    {
        bool ok = source.Set(item, text);
        if (ok && ValueChanged != null)
            ValueChanged(item.Key);

        return ok;
    }

    // The text of the title, and the count of the rows (the titles of the groups are rows).
    public string Title => __header.Text;
    public int RowCount => __rows.Count / 2;
    public Control RowKey(int row) => __rows[row * 2];
    public Control RowValue(int row) => __rows[row * 2 + 1];

    // Categories or an alphabetical list, the page of properties or of events.
    public bool Categorized => __categorized;
    public bool EventsPage => __events;
    public string SelectedKey => __selectedKey;
    public string DescribedTitle => __describeTitle.Text;
    public string DescribedText => __describeText.Text;
    public int TargetCount => __selector.Count;
    public bool SelectorShown => __selector.Visible;
    public int KeyWidth => __keyWidth;

    public void SetMode(bool categorized, bool events)
    {
        __categorized = categorized;
        __events = events;
        UpdateTools();
        Rebuild();
    }

    private void UpdateTools()
    {
        __categorizedItem.Checked = __categorized;
        __alphabeticalItem.Checked = !__categorized;
        __propertiesItem.Checked = !__events;
        __eventsItem.Checked = __events;
    }

    // The group is shown, or folded (its rows are not there).
    public void ToggleGroup(string group)
    {
        int at = __collapsed.IndexOf(group);
        if (at >= 0)
            __collapsed.RemoveAt(at);
        else
            __collapsed.Add(group);

        Rebuild();
    }

    // The row of the key is the selected one: the box under the rows says what it is.
    public void SelectKey(string key)
    {
        __selectedKey = key;
        string title = "", text = "";
        for (int i = 0; i < __rowItems.Count; i++)
        {
            PropertyKeyCell? cell = __rows[i * 2] as PropertyKeyCell;
            PropertyItem? item = __rowItems[i];
            if (cell == null || item == null)
                continue;

            bool on = item.Key == key;
            if (cell.Selected != on)
            {
                cell.Selected = on;
                cell.Invalidate();
            }

            if (on)
            {
                title = cell.Text;
                text = item.Description;
            }
        }

        __describeTitle.Text = title;
        __describeText.Text = text;
    }

    public void SetKeyWidth(int width)
    {
        __keyWidth = Math.Max(Theme.Px(40), width);
        RequestLayout();
        Invalidate();
    }

    private void OnSplitterDragged(int dx)
    {
        SetKeyWidth(KeyColumn() + dx);
    }

    private void OnTargetChosen()
    {
        if (__filling || __source == null)
            return;

        int index = __selector.SelectedIndex;
        if (index >= 0 && index != __source.TargetIndex)
            __source.SelectTarget(index);
    }

    private void OnCurrentChanged()
    {
        if (!__ownSource)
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

    private Font BoldFont()
    {
        Font f = Font;
        if (__bold == null || __bold.Size != f.Size)
            __bold = new Font(f.Family, f.Size, true, false);

        return __bold;
    }

    private static string DisplayKey(PropertyItem item)
    {
        if (item.DisplayName.Length > 0)
            return item.DisplayName;

        if (item.IsEvent && item.Key.Length > 2 && item.Key.StartsWith("on") && item.Key[2] >= 'A' && item.Key[2] <= 'Z')
            return item.Key.Substring(2);

        // a part of a value: its own name
        int dot = item.Key.LastIndexOf('.');
        if (dot >= 0)
            return item.Key.Substring(dot + 1);

        // the name of the property as the class has it: the first letter is a capital
        if (item.Key.Length > 0 && item.Key[0] >= 'a' && item.Key[0] <= 'z')
            return ((char)(item.Key[0] - 32)) + item.Key.Substring(1);

        return item.Key;
    }

    // The items of the page, in the order that they are shown.
    private List<PropertyItem> PageItems(List<PropertyItem> all)
    {
        List<PropertyItem> page = new List<PropertyItem>();
        for (int i = 0; i < all.Count; i++)
            if (all[i].IsEvent == __events)
                page.Add(all[i]);

        if (!__categorized || __events)
        {
            // alphabetical (an insertion sort: the lists are short)
            for (int i = 1; i < page.Count; i++)
            {
                PropertyItem x = page[i];
                string k = DisplayKey(x).ToLower();
                int j = i - 1;
                while (j >= 0 && DisplayKey(page[j]).ToLower().CompareTo(k) > 0)
                {
                    page[j + 1] = page[j];
                    j--;
                }

                page[j + 1] = x;
            }
        }

        return page;
    }

    // The row that the item has now: the editors keep the item that they were made with, the source makes new ones at each change.
    private PropertyItem Live(PropertyItem item)
    {
        for (int i = 0; i < __rowItems.Count; i++)
        {
            PropertyItem? one = __rowItems[i];
            if (one != null && one.Key == item.Key)
                return one;
        }

        return item;
    }

    private string SignatureOf(PropertyItem item)
    {
        string choices = "";
        for (int i = 0; i < item.Choices.Count; i++)
            choices += item.Choices[i] + ",";

        return item.Key + "|" + item.Group + "|" + item.IsEvent + "|" + item.Modified + "|" + item.ReadOnly + "|" + item.Button + "|" + item.HasSwatch + "|" + (item.Thumb != null) + "|" + item.Children.Count + (__expanded.IndexOf(item.Key) >= 0 ? "+" : "-") + "|" + (item.Editor != null) + "|" + (item.PropertyType == null ? "" : item.PropertyType.FullName) + "|" + choices;
    }

    // The rows that are shown for the items: an item, or null for the title of a group (the titles are in `groups`).
    private List<PropertyItem?> Plan(List<PropertyItem> items, List<string> groups)
    {
        List<PropertyItem?> plan = new List<PropertyItem?>();
        bool grouped = __categorized && !__events;
        string group = "";
        bool folded = false;
        for (int i = 0; i < items.Count; i++)
        {
            PropertyItem item = items[i];
            if (grouped && item.Group.Length > 0 && item.Group != group)
            {
                group = item.Group;
                folded = __collapsed.IndexOf(group) >= 0;
                plan.Add(null);
                groups.Add(group + (folded ? "-" : "+"));
            }

            if (grouped && folded)
                continue;

            plan.Add(item);
            groups.Add("");
            if (item.Children.Count > 0 && __expanded.IndexOf(item.Key) >= 0)
                for (int k = 0; k < item.Children.Count; k++)
                {
                    plan.Add(item.Children[k]);
                    groups.Add("");
                }
        }

        return plan;
    }

    // Shows the items of the source again. When the rows are the same ones and only the values are others, the rows stay (the open drop-down areas too) and take the values.
    public void Rebuild()
    {
        PropertySource? source = __source;
        __header.Text = source == null ? "" : source.Title;

        // the list of the things that the source has (the controls of a form), or the title when there is none
        __filling = true;
        __selector.Clear();
        if (source != null)
        {
            List<string> targets = source.Targets;
            for (int i = 0; i < targets.Count; i++)
                __selector.Add(targets[i]);

            if (targets.Count > 0 && source.TargetIndex >= 0 && source.TargetIndex < targets.Count)
                __selector.SelectedIndex = source.TargetIndex;
        }

        __filling = false;
        __selector.Visible = __selector.Count > 0;
        __header.Visible = !__selector.Visible;

        List<string> groups = new List<string>();
        List<PropertyItem?> plan = new List<PropertyItem?>();
        if (source != null)
            plan = Plan(PageItems(source.GetItems()), groups);

        // what each row is made of (the title of a group, or the item with what decides its editor)
        string mode = (__categorized ? "c" : "a") + (__events ? "e" : "p");
        List<string> sigs = new List<string>();
        for (int i = 0; i < plan.Count; i++)
        {
            PropertyItem? one = plan[i];
            sigs.Add(one == null ? "[" + groups[i] : SignatureOf(one));
        }

        // the same rows (the same keys in the same order): the ones that did not change keep their controls and take the values, the others are made again
        bool same = source == __signatureSource && mode == __signature && plan.Count == __rowItems.Count;
        for (int i = 0; same && i < plan.Count; i++)
        {
            PropertyItem? old = __rowItems[i];
            PropertyItem? one = plan[i];
            if ((old == null) != (one == null) || (old != null && one != null && old.Key != one.Key) || (old == null && sigs[i] != __rowSigs[i]))
                same = false;
        }

        if (same)
        {
            __filling = true;
            for (int i = 0; i < plan.Count; i++)
            {
                PropertyItem? one = plan[i];
                if (one == null)
                    continue;

                if (sigs[i] == __rowSigs[i])
                {
                    __rowItems[i] = one;
                    UpdateValue(__rows[i * 2 + 1], one);
                }
                else
                    ReplaceRow(i, source!, one);
            }

            __filling = false;
            __rowSigs = sigs;
            SelectKey(__selectedKey);
            RequestLayout();
            return;
        }

        for (int i = 0; i < __rows.Count; i++)
            __view.Content.Controls.Remove(__rows[i]);

        __rows.Clear();
        __rowItems.Clear();
        __signature = mode;
        __rowSigs = sigs;
        __signatureSource = source;
        for (int i = 0; i < plan.Count; i++)
        {
            PropertyItem? one = plan[i];
            if (one == null)
            {
                string tag = groups[i];
                AddGroupRow(tag.Substring(0, tag.Length - 1), tag.EndsWith("-"));
            }
            else
                AddItemRow(source!, one);
        }

        SelectKey(__selectedKey);
        RequestLayout();
        Invalidate();
    }

    // The row of an item is made again (its editor changed): it takes the place of the old one.
    private void ReplaceRow(int index, PropertySource source, PropertyItem item)
    {
        __view.Content.Controls.Remove(__rows[index * 2]);
        __view.Content.Controls.Remove(__rows[index * 2 + 1]);
        PropertyKeyCell key = KeyOf(item);
        string name = item.Key;
        Control editor = Editor(source, item);
        editor.GotFocus += () => { SelectKey(name); };
        __view.Content.Controls.Add(key);
        __view.Content.Controls.Add(editor);
        __rows[index * 2] = key;
        __rows[index * 2 + 1] = editor;
        __rowItems[index] = item;
    }

    // The editor takes the value of the item (it is the same row).
    private void UpdateValue(Control row, PropertyItem item)
    {
        PropertyCell? cell = row as PropertyCell;
        if (cell != null)
        {
            cell.Value = item.Value;
            return;
        }

        PropertyValueCell? both = row as PropertyValueCell;
        if (both != null)
        {
            UpdateValue(both.Editor, item);
            if (both.Swatch != null)
            {
                both.Swatch.Fill = item.SwatchColor;
                both.Swatch.Image = item.Thumb;
                both.Swatch.Invalidate();
            }

            return;
        }

        ComboBox? box = row as ComboBox;
        if (box != null)
        {
            int selected = -1;
            for (int i = 0; i < item.Choices.Count; i++)
                if (item.Choices[i].ToLower() == item.Value.ToLower())
                    selected = i;

            if (box.SelectedIndex != selected)
                box.SelectedIndex = selected;

            return;
        }

        TextBox? text = row as TextBox;
        if (text != null && text.Text != item.Value)
            text.Text = item.Value;
    }

    private void AddGroupRow(string group, bool folded)
    {
        PropertyKeyCell title = new PropertyKeyCell(group);
        title.Header = true;
        title.Collapsed = folded;
        title.Pressed += () => { ToggleGroup(group); };
        Panel blank = new Panel();
        AddRow(title, blank, null);
    }

    // The name of a row: a click selects it, and opens or closes the parts of the value.
    private PropertyKeyCell KeyOf(PropertyItem item)
    {
        PropertyKeyCell key = new PropertyKeyCell(DisplayKey(item));
        string name = item.Key;
        key.Expandable = item.Children.Count > 0;
        key.Expanded = key.Expandable && __expanded.IndexOf(name) >= 0;
        key.Indent = item.Key.IndexOf('.') >= 0 ? 1 : 0;
        key.Dim = item.ReadOnly && !item.IsEvent;
        key.Pressed += () =>
        {
            SelectKey(name);
            if (item.Children.Count > 0)
                ToggleExpanded(name);
        };
        return key;
    }

    // The parts of the value of the key are shown, or hidden.
    public void ToggleExpanded(string key)
    {
        int at = __expanded.IndexOf(key);
        if (at >= 0)
            __expanded.RemoveAt(at);
        else
            __expanded.Add(key);

        Rebuild();
    }

    private void AddItemRow(PropertySource source, PropertyItem item)
    {
        PropertyKeyCell key = KeyOf(item);
        string name = item.Key;
        Control editor = Editor(source, item);
        editor.GotFocus += () => { SelectKey(name); };
        AddRow(key, editor, item);
    }

    private void AddRow(Control key, Control value, PropertyItem? item)
    {
        __view.Content.Controls.Add(key);
        __view.Content.Controls.Add(value);
        __rows.Add(key);
        __rows.Add(value);
        __rowItems.Add(item);
    }

    // The editor of an item: a list when it has choices, else a box of text; the change is given to the source when it is made (Enter, or a choice). When there is a button
    // or a swatch, the editor is in a cell with them.
    private Control Editor(PropertySource source, PropertyItem item)
    {
        IPropertyEditor? custom = item.Editor;
        if (custom == null && item.PropertyType != null)
            custom = PropertyEditors.EditorForType(item.PropertyType);

        if (custom != null && item.Button.Length == 0)
            return CellOf(source, item, custom);

        Control inner = EditorOf(source, item);
        if (item.Button.Length == 0 && !item.HasSwatch)
            return inner;

        PropertyValueCell both = new PropertyValueCell(inner);
        if (item.Button.Length > 0)
        {
            Button more = new Button(item.Button);
            more.AutoSize = false;
            more.Enabled = !item.ReadOnly || item.IsEvent;
            more.Click += () => { source.Invoke(item); };
            both.Controls.Add(more);
            both.More = more;
            both.Tag = more;
        }

        if (item.HasSwatch)
        {
            PropertySwatch swatch = new PropertySwatch();
            swatch.HasColor = item.Thumb == null;
            swatch.Fill = item.SwatchColor;
            swatch.Image = item.Thumb;
            both.Controls.Add(swatch);
            both.Swatch = swatch;
        }

        return both;
    }

    // The cell of an editor of System.Forms: it builds what it needs, and tells the new values.
    private Control CellOf(PropertySource source, PropertyItem item, IPropertyEditor editor)
    {
        PropertyCell cell = new PropertyCell();
        cell.PropertyName = item.Key;
        cell.PropertyType = item.PropertyType;
        cell.ReadOnly = item.ReadOnly;
        cell.Modified = item.Modified;
        for (int i = 0; i < item.Choices.Count; i++)
            cell.Choices.Add(item.Choices[i]);

        cell.Value = item.Value;
        cell.Committed += (string text) =>
        {
            if (!__filling)
                Write(source, Live(item), text);
        };
        editor.Build(cell);
        return cell;
    }

    private Control EditorOf(PropertySource source, PropertyItem item)
    {
        if (item.Choices.Count > 0)
        {
            ComboBox box = new ComboBox();
            box.Flat = true;
            int selected = -1;
            for (int i = 0; i < item.Choices.Count; i++)
            {
                box.Add(item.Choices[i]);
                if (item.Choices[i].ToLower() == item.Value.ToLower())
                    selected = i;
            }

            if (selected >= 0)
                box.SelectedIndex = selected;

            box.Enabled = !item.ReadOnly;
            if (item.Modified)
                box.Font = BoldFont();

            box.SelectionChanged += () =>
            {
                if (box.SelectedIndex >= 0 && !__filling)
                    Write(source, Live(item), box.TextAt(box.SelectedIndex));
            };
            return box;
        }

        TextBox text = new TextBox();
        text.Flat = true;
        text.Text = item.Value;
        text.ReadOnly = item.ReadOnly;
        text.Enabled = !item.ReadOnly || item.IsEvent;
        if (item.Modified)
            text.Font = BoldFont();

        string last = item.Value;
        text.EnterPressed += () =>
        {
            Window? window = text.Window;
            if (text.Text != last)
            {
                last = text.Text;
                Write(source, Live(item), text.Text);
            }

            if (window != null)
                window.SetFocus(null);
        };
        text.LostFocus += () =>
        {
            if (!item.ReadOnly && text.Text != last)
            {
                last = text.Text;
                Write(source, Live(item), text.Text);
            }
        };
        return text;
    }

    // The height that the rows need.
    public int PreferredHeight
    {
        get
        {
            Theme t = Theme;
            return t.Px(4) + t.Px(26) * (RowCount + 1);
        }
    }

    // The width of the column of names.
    private int KeyColumn()
    {
        Theme t = Theme;
        int width = Width;
        int kw = __keyWidth > 0 ? __keyWidth : t.Px(130);
        return Math.Max(t.Px(40), Math.Min(kw, width - t.Px(60)));
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int rowH = t.Px(24);
        int top = pad;
        __header.SetBounds(pad, top, Math.Max(0, Width - 2 * pad), rowH);
        __selector.SetBounds(pad, top, Math.Max(0, Width - 2 * pad), rowH);
        top += rowH + t.Px(2);

        int toolH = __toolbar ? Math.Max(rowH, __tools.GetPreferredSize().Height) : 0;
        __tools.SetBounds(0, top, Width, toolH);
        top += toolH;

        __view.Content.BackColor = t.Window;
        __describe.BackColor = t.Panel;
        __describeTitle.Font = BoldFont();
        int descH = __help ? t.Px(54) : 0;
        __describe.SetBounds(0, Math.Max(top, Height - descH), Width, Math.Min(descH, Math.Max(0, Height - top)));
        int tw = Math.Max(0, Width - 2 * pad);
        __describeTitle.SetBounds(pad, t.Px(3), tw, t.Px(18));
        __describeText.SetBounds(pad, t.Px(22), tw, Math.Max(0, __describe.Height - t.Px(24)));

        // the rows are in a view that scrolls when they are more than it shows
        int viewH = Math.Max(0, __describe.Y - top);
        __view.SetBounds(0, top, Width, viewH);
        int count = __rows.Count / 2;
        int total = count * rowH + pad;
        int width = Width - (total > viewH ? t.ScrollBarWidth : 0);
        __view.ContentSize = new Size(0, total);

        int y = 0;
        int kw = KeyColumn();
        for (int i = 0; i + 1 < __rows.Count; i += 2)
        {
            PropertyKeyCell? cell = __rows[i] as PropertyKeyCell;
            if (cell != null && cell.Header)
            {
                __rows[i].SetBounds(0, y, width, rowH - 1);
                __rows[i + 1].SetBounds(width, y, 0, rowH - 1);
            }
            else
            {
                __rows[i].SetBounds(0, y, kw, rowH - 1);
                __rows[i + 1].SetBounds(kw, y, Math.Max(0, width - kw - pad), rowH - 1);
            }

            y += rowH;
        }

        __splitter.SetBounds(kw - 2, top, 5, viewH);
    }
}
