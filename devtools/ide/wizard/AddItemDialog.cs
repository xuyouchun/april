/*
 *  April.Ide.Wizard.dll
 *
 *  AddItemDialog: "Add New Item", as Visual Studio has it, shown over the whole window: the groups of the languages and their categories on the left, the templates in the middle,
 *  the search box and the description on the right, the name below. The templates are what the languages offer (LanguageSupport.GetItemTemplates): the dialog does not know a language.
 *  Add asks the language for the files (CreateItem), checks that none exists, and tells it with Chosen; the shell writes the files.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using April.DevTools.Languages;

// What the dialog is given: the languages that are asked for templates, and where the item is added.
public class AddItemInput
{
    public List<LanguageSupport> Languages = new List<LanguageSupport>();
    public ItemContext Context;

    public AddItemInput(ItemContext context)
    {
        Context = context;
    }
}

// What the dialog tells when Add is done.
public class AddItemResult
{
    public LanguageSupport Language;
    public ItemTemplate Template;
    public string Name;
    public List<ItemFile> Files;

    public AddItemResult(LanguageSupport language, ItemTemplate template, string name, List<ItemFile> files)
    {
        Language = language;
        Template = template;
        Name = name;
        Files = files;
    }
}

// A template with the language that offers it.
public class OfferedTemplate
{
    public LanguageSupport Language;
    public ItemTemplate Template;
    public string Group;

    public OfferedTemplate(LanguageSupport language, ItemTemplate template, string group)
    {
        Language = language;
        Template = template;
        Group = group;
    }
}

// The templates in the middle: an icon, the name, and the category at the right.
public class ItemTemplateList : RowsControl
{
    private List<OfferedTemplate> __items = new List<OfferedTemplate>();
    private int __selected = -1;

    public event Action SelectionChanged;
    public event Action ItemActivated;

    public ItemTemplateList()
    {
        Border = true;
    }

    public override int RowCount => __items.Count;

    public int Count => __items.Count;

    public OfferedTemplate this[int index] => __items[index];

    public override string? GetCopyText() => Selected == null ? null : Selected.Template.Name;

    public OfferedTemplate? Selected => __selected >= 0 && __selected < __items.Count ? __items[__selected] : null;

    public void SetItems(List<OfferedTemplate> items)
    {
        OfferedTemplate? keep = Selected;
        __items = items;
        __selected = -1;
        for (int i = 0; i < __items.Count; i++)
        {
            if (keep != null && __items[i].Language == keep.Language && __items[i].Template.Id == keep.Template.Id)
                __selected = i;
        }

        if (__selected < 0 && __items.Count > 0)
            __selected = 0;

        RefreshRows();
        if (SelectionChanged != null)
            SelectionChanged();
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
                if (SelectionChanged != null)
                    SelectionChanged();
            }
        }
    }

    // The icon of a template: the one of the kind of file that it makes.
    public static IconKind IconOf(ItemTemplate t)
    {
        return Icons.ForPath(t.DefaultName, false);
    }

    // The images of the templates that have their own (ItemTemplate.Icon, a PNG), made once; null for one that has none or cannot be read.
    private static Dictionary<ItemTemplate, Bitmap?> __images = new Dictionary<ItemTemplate, Bitmap?>();

    public static Bitmap? ImageOf(ItemTemplate t)
    {
        if (t.Icon.Length == 0)
            return null;

        Bitmap? image;
        if (__images.TryGetValue(t, out image))
            return image;

        try
        {
            image = Png.Decode(t.Icon);
        }
        catch (Exception)
        {
            image = null;
        }

        __images[t] = image;
        return image;
    }

    public override void LayoutChildren()
    {
        int h = Math.Max(Font.Height + Theme.Px(14), Theme.Px(30));
        if (RowHeight != h)
            RowHeight = h;

        base.LayoutChildren();
    }

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Theme t = Theme;
        OfferedTemplate item = __items[index];
        Font f = Font;
        if (index == __selected)
            g.FillRectangle(Focused ? t.Accent : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);

        int icon = t.Px(18);
        int pad = t.Px(8);
        Bitmap? image = ImageOf(item.Template);
        if (image != null)
            g.DrawImage(image, new Rectangle(r.X + pad, r.Y + (r.Height - icon) / 2, icon, icon), true);
        else
            Icons.Draw(g, IconOf(item.Template), r.X + pad, r.Y + (r.Height - icon) / 2, icon, t.Text);
        int tx = r.X + pad + icon + pad;
        int catW = f.MeasureWidth(item.Template.Category);
        g.DrawString(item.Template.Name, f, t.Text, tx, r.Y + (r.Height - f.Height) / 2);
        g.DrawString(item.Template.Category, f, t.TextDisabled, r.X + r.Width - catW - pad, r.Y + (r.Height - f.Height) / 2);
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

    public override void OnKeyDown(KeyEvent e)
    {
        int n = __items.Count;
        if (n == 0)
            return;

        switch (e.Key)
        {
            case Key.Up: SelectedIndex = Math.Max(0, __selected - 1); break;
            case Key.Down: SelectedIndex = Math.Min(n - 1, __selected + 1); break;
            case Key.Home: SelectedIndex = 0; break;
            case Key.End: SelectedIndex = n - 1; break;
            default:
                return;
        }

        e.Handled = true;
    }
}

public class AddItemDialog : Panel
{
    private AddItemInput __input;
    private List<OfferedTemplate> __all = new List<OfferedTemplate>();
    private List<string> __groups = new List<string>();

    private Label __title, __nameLabel, __typeLabel, __descLabel, __error;
    private TextBox __search, __name;
    private TreeView __tree;
    private ItemTemplateList __list;
    private Button __add, __cancel;

    private List<Control> __disabled = new List<Control>();
    private Button? __oldAccept, __oldCancel;
    private ModalHost? __host;
    private Control? __oldFocus;
    private bool __open;
    private bool __nameEdited;
    private bool __busy;

    public bool HasVerticalBar => __host != null && __host.HasVerticalBar;
    public bool HasHorizontalBar => __host != null && __host.HasHorizontalBar;

    public event Action<AddItemResult> Chosen;
    public event Action Cancelled;

    public AddItemDialog(AddItemInput input)
    {
        __input = input;
        __title = new Label("Add New Item - " + input.Context.ProjectName);
        __tree = new TreeView();
        __tree.SelectionChanged += OnCategoryChanged;
        __list = new ItemTemplateList();
        __list.SelectionChanged += OnTemplateChanged;
        __list.ItemActivated += OnAdd;
        __search = new TextBox();
        __search.Placeholder = "Search";
        __search.TextChanged += OnCategoryChanged;
        __typeLabel = new Label("");
        __descLabel = new Label("");
        __descLabel.Copyable = true;
        __nameLabel = new Label("Name:");
        __name = new TextBox();
        __name.TextChanged += OnNameChanged;
        __error = new Label("");
        __error.Copyable = true;
        __error.ForeColor = Color.FromArgb(222, 62, 56);
        __add = new Button("Add");
        __add.IsDefault = true;
        __add.Click += OnAdd;
        __cancel = new Button("Cancel");
        __cancel.Click += OnCancel;

        Controls.Add(__title);
        Controls.Add(__tree);
        Controls.Add(__list);
        Controls.Add(__search);
        Controls.Add(__typeLabel);
        Controls.Add(__descLabel);
        Controls.Add(__nameLabel);
        Controls.Add(__name);
        Controls.Add(__error);
        Controls.Add(__add);
        Controls.Add(__cancel);

        Collect();
        BuildTree();
    }

    // Asks each language for its templates; a language that has none is not in the dialog.
    private void Collect()
    {
        for (int i = 0; i < __input.Languages.Count; i++)
        {
            LanguageSupport language = __input.Languages[i];
            List<ItemTemplate> templates = language.GetItemTemplates(__input.Context);
            if (templates.Count == 0)
                continue;

            string group = language.ItemGroupTitle;
            if (!__groups.Contains(group))
                __groups.Add(group);

            for (int k = 0; k < templates.Count; k++)
                __all.Add(new OfferedTemplate(language, templates[k], group));
        }
    }

    private void BuildTree()
    {
        for (int g = 0; g < __groups.Count; g++)
        {
            TreeNode node = new TreeNode(__groups[g], new string[] { __groups[g], "" });
            node.Icon = IconKind.Folder;
            List<string> categories = new List<string>();
            for (int i = 0; i < __all.Count; i++)
            {
                if (__all[i].Group == __groups[g] && !categories.Contains(__all[i].Template.Category))
                    categories.Add(__all[i].Template.Category);
            }

            __tree.Nodes.Add(node);
            if (categories.Count > 1)
            {
                for (int c = 0; c < categories.Count; c++)
                {
                    TreeNode child = new TreeNode(categories[c], new string[] { __groups[g], categories[c] });
                    child.Icon = IconKind.Folder;
                    node.Add(child);
                }
            }

            node.Expanded = true;
        }

        if (__tree.Nodes.Count > 0)
            __tree.SelectedNode = __tree.Nodes[0];
    }

    public List<OfferedTemplate> Offered => __all;

    public int GroupCount => __groups.Count;

    public string GroupTitle(int i) => __groups[i];

    // The templates of what is selected in the tree, that the search text finds.
    private void OnCategoryChanged()
    {
        if (__busy)
            return;

        string[]? key = __tree.SelectedNode == null ? null : (string[]?)__tree.SelectedNode.Tag;
        string search = __search.Text.Trim().ToLower();
        List<OfferedTemplate> shown = new List<OfferedTemplate>();
        for (int i = 0; i < __all.Count; i++)
        {
            OfferedTemplate o = __all[i];
            if (key != null && (o.Group != key[0] || (key[1].Length > 0 && o.Template.Category != key[1])))
                continue;

            if (search.Length > 0 && o.Template.Name.ToLower().IndexOf(search) < 0)
                continue;

            shown.Add(o);
        }

        __list.SetItems(shown);
        if (shown.Count == 0)
            OnTemplateChanged();
    }

    private void OnTemplateChanged()
    {
        OfferedTemplate? o = __list.Selected;
        __typeLabel.Text = o == null ? "" : "Type: " + o.Group;
        __descLabel.Text = o == null ? "" : o.Template.Description;
        __add.Enabled = o != null;
        if (o != null && !__nameEdited)
        {
            __busy = true;
            __name.Text = ProposeName(o);
            __busy = false;
        }

        __error.Text = "";
        Invalidate();
    }

    private void OnNameChanged()
    {
        if (!__busy)
        {
            __nameEdited = true;
            __error.Text = "";
        }
    }

    // The default name of the template, with its number made greater while the file exists (Class1.cs, Class2.cs ...).
    public string ProposeName(OfferedTemplate o)
    {
        string name = o.Template.DefaultName;
        int dot = name.LastIndexOf('.');
        string ext = dot >= 0 ? name.Substring(dot) : "";
        string stem = dot >= 0 ? name.Substring(0, dot) : name;
        int digits = stem.Length;
        while (digits > 0 && char.IsDigit(stem[digits - 1]))
            digits--;

        string baseName = stem.Substring(0, digits);
        int number = digits < stem.Length ? int.Parse(stem.Substring(digits)) : 0;
        for (int n = 0; n < 10000; n++)
        {
            string candidate = digits < stem.Length || n > 0 ? baseName + (number + n).ToString() + ext : name;
            if (!FirstFileExists(o, candidate))
                return candidate;
        }

        return name;
    }

    private bool FirstFileExists(OfferedTemplate o, string name)
    {
        List<ItemFile> files = o.Language.CreateItem(new ItemRequest(o.Template.Id, name, __input.Context));
        if (files.Count == 0)
            return false;

        return File.Exists(Path.Combine(__input.Context.TargetFolder, files[0].Path));
    }

    private void OnAdd()
    {
        OfferedTemplate? o = __list.Selected;
        if (o == null)
            return;

        string name = __name.Text.Trim();
        if (name.Length == 0)
        {
            __error.Text = "Enter a name.";
            return;
        }

        if (name.IndexOfAny(new char[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' }) >= 0)
        {
            __error.Text = "The name cannot have any of: \\ / : * ? \" < > |";
            return;
        }

        List<ItemFile> files = o.Language.CreateItem(new ItemRequest(o.Template.Id, name, __input.Context));
        if (files.Count == 0)
        {
            __error.Text = "The template made no file.";
            return;
        }

        for (int i = 0; i < files.Count; i++)
        {
            if (File.Exists(Path.Combine(__input.Context.TargetFolder, files[i].Path)) || Directory.Exists(Path.Combine(__input.Context.TargetFolder, files[i].Path)))
            {
                __error.Text = files[i].Path + " exists already.";
                return;
            }
        }

        AddItemResult result = new AddItemResult(o.Language, o.Template, name, files);
        Close();
        if (Chosen != null)
            Chosen(result);
    }

    private void OnCancel()
    {
        Close();
        if (Cancelled != null)
            Cancelled();
    }

    ////////// ////////// ////////// ////////// //////////
    // Showing

    // Shows the dialog as a modal one in the middle of the window.
    public void Show(Window window)
    {
        if (__open)
            return;

        __open = true;
        __oldFocus = window.FocusedControl;
        __disabled.Clear();
        for (int i = 0; i < window.Controls.Count; i++)
            if (window.Controls[i].Enabled)
                __disabled.Add(window.Controls[i]);

        for (int i = 0; i < __disabled.Count; i++)
            __disabled[i].Enabled = false;

        Border = true;
        Dock = System.Forms.Dock.None;
        __host = new ModalHost(this);
        __host.MinWidth = 700;
        __host.MinHeight = 420;
        __host.Dock = System.Forms.Dock.None;
        __host.SetBounds(0, 0, window.Width, window.Height);
        window.Controls.Add(__host);
        window.Resized += OnWindowResized;

        __oldAccept = window.AcceptButton;
        __oldCancel = window.CancelButton;
        window.AcceptButton = __add;
        window.CancelButton = __cancel;
        window.RequestLayout();
        __name.Focus();
        __name.SelectAll();
    }

    private void OnWindowResized()
    {
        Window? w = __host == null ? null : __host.Window;
        if (w != null)
            __host!.SetBounds(0, 0, w.Width, w.Height);
    }

    private void Close()
    {
        if (!__open)
            return;

        __open = false;
        ModalHost? host = __host;
        Window? w = host == null ? null : host.Window;
        if (w != null)
        {
            w.Resized -= OnWindowResized;
            w.AcceptButton = __oldAccept;
            w.CancelButton = __oldCancel;
            w.Controls.Remove(host!);
        }

        for (int i = 0; i < __disabled.Count; i++)
            __disabled[i].Enabled = true;

        __disabled.Clear();
        __host = null;
        if (__oldFocus != null)
            __oldFocus.Focus();
    }

    public bool IsOpen => __open;

    public string TargetFolder => __input.Context.TargetFolder;

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);
        Theme t = Theme;
        g.FillRectangle(t.Border, 0, FooterTop, Width, Math.Max(1, t.BorderWidth));
    }

    private int FooterTop => Height - Theme.Px(112);

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int m = t.Px(17);
        int rowH = Math.Max(Font.Height + t.Px(12), t.Px(26));
        __title.SetBounds(m, t.Px(12), Width - 2 * m, rowH);
        int top = t.Px(12) + rowH + t.Px(10);
        int bottom = FooterTop - t.Px(10);

        int leftW = Math.Max(t.Px(150), (Width - 2 * m) / 4);
        int rightW = Math.Max(t.Px(170), (Width - 2 * m) / 3);
        int midW = Width - 2 * m - leftW - rightW - 2 * t.Px(10);
        __tree.SetBounds(m, top, leftW, bottom - top);
        __list.SetBounds(m + leftW + t.Px(10), top, midW, bottom - top);
        int rx = m + leftW + midW + 2 * t.Px(10);
        __search.SetBounds(rx, top, rightW, rowH);
        __typeLabel.SetBounds(rx, top + rowH + t.Px(14), rightW, rowH);
        __descLabel.SetBounds(rx, top + 2 * rowH + t.Px(14), rightW, Math.Max(rowH, bottom - top - 2 * rowH - t.Px(14)));

        // the footer: the name, the error and the buttons
        int y = FooterTop + t.Px(12);
        int labelW = t.Px(70);
        __nameLabel.SetBounds(m, y, labelW, rowH);
        __name.SetBounds(m + labelW, y, Width - 2 * m - labelW, rowH);
        __error.SetBounds(m + labelW, y + rowH + t.Px(2), Width - 2 * m - labelW, rowH);
        int bw = t.Px(100);
        int by = Height - rowH - t.Px(12);
        __cancel.SetBounds(Width - m - bw, by, bw, rowH);
        __add.SetBounds(Width - m - 2 * bw - t.Px(8), by, bw, rowH);
        base.LayoutChildren();
    }

    ////////// ////////// ////////// ////////// //////////
    // For tests

    public TextBox NameBox => __name;
    public TextBox SearchBox => __search;
    public TreeView Tree => __tree;
    public ItemTemplateList List => __list;
    public Button AddButton => __add;
    public Button CancelButton => __cancel;
    public Label ErrorLabel => __error;
    public Label DescriptionLabel => __descLabel;
    public Label TypeLabel => __typeLabel;
}
