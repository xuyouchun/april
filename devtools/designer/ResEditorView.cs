/*
 *  April.Ide.Designer.dll
 *
 *  ResEditorView: the editor of a `.res` file (the resources of a form), a tab of its own beside the code. A tool strip on top (add an image, a text, a file; remove,
 *  rename, export, copy the name, view the code), the list of the resources on the left (name, type, size; a double click edits), the preview on the right (an image is
 *  drawn with its size, a text is edited in place, other data show their first bytes), and a status bar. The text of the file is the document: every edit is one step
 *  of the undo, and the code of the file (the other tab) shows it at once. The bytes of a file are read as bytes (File.ReadAllBytes) and written once as base64.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Resources;
using System.Text;
using April.DevTools.Processes;
using April.Ide.Core;

// The box of a text of a resource: Ctrl+Enter keeps the text, Escape takes the old one back, and so does a click outside (it keeps it).
internal class ResValueBox : TextBox
{
    public event Action Commit;
    public event Action Revert;

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Enter && e.Control)
        {
            if (Commit != null)
                Commit();

            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (Revert != null)
                Revert();

            e.Handled = true;
        }
        else
            base.OnKeyDown(e);
    }

    public override void OnLostFocus()
    {
        base.OnLostFocus();
        if (Commit != null)
            Commit();
    }
}

// A small window that asks for a name (and for a text, when it is made so).
public class ResNameWindow : Window
{
    private Label __nameLabel = new Label("Name:");
    private TextBox __name = new TextBox();
    private Label __textLabel = new Label("Text:");
    private TextBox __text = new TextBox();
    private Button __ok = new Button("OK");
    private Button __cancel = new Button("Cancel");
    private Label __warning = new Label("");
    private bool __withText;

    public ResNameWindow(string title, string name, bool withText) : this(title, name, withText, null)
    {
    }

    // The window belongs to the window of the editor: it is over it, it has no button of its own in the task bar, and it takes the place of the editor in the focus.
    public ResNameWindow(string title, string name, bool withText, Window? owner) : base(title, 420, withText ? 280 : 130, WindowFlags.Resizable | WindowFlags.NoMinimize, owner)
    {
        __withText = withText;
        MinimumSize = new Size(320, withText ? 200 : 110);
        __name.Text = name;
        __text.Multiline = true;
        __name.Placeholder = "name";
        __ok.Click += Accept;
        __cancel.DialogResult = System.Forms.DialogResult.Cancel;
        Controls.Add(__nameLabel);
        Controls.Add(__name);
        if (withText)
        {
            Controls.Add(__textLabel);
            Controls.Add(__text);
        }

        Controls.Add(__warning);
        Controls.Add(__ok);
        Controls.Add(__cancel);
        __name.EnterPressed += () => { if (!__withText) Accept(); };
        Place();
    }

    // The controls get their first places; then they follow the size of the window by their Anchor (the label and the name keep their distance to the top, the name and the
    // text grow with the width, the text with the height, the buttons stay at the lower right corner above the grip).
    private void Place()
    {
        Theme t = Theme;
        int pad = t.Px(8);
        int rowH = t.Font.Height + 2 * t.Px(5);
        int labelW = t.Px(50);
        int bw = t.Px(80);
        int low = t.Px(18);                     // the buttons keep out of the grip of the corner
        int y = pad;
        __nameLabel.SetBounds(pad, y, labelW, rowH);
        __name.SetBounds(pad + labelW, y, Math.Max(0, Width - 2 * pad - labelW), rowH);
        __nameLabel.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top;
        __name.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top | System.Forms.Anchor.Right;
        y += rowH + pad;
        int by = Height - rowH - low;
        if (__withText)
        {
            __textLabel.SetBounds(pad, y, labelW, rowH);
            __text.SetBounds(pad + labelW, y, Math.Max(0, Width - 2 * pad - labelW), Math.Max(rowH, by - pad - y));
            __textLabel.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top;
            __text.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top | System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        }

        __warning.SetBounds(pad, by, Math.Max(0, Width - 3 * pad - 2 * bw), rowH);
        __cancel.SetBounds(Width - pad - bw, by, bw, rowH);
        __ok.SetBounds(Width - 2 * pad - 2 * bw, by, bw, rowH);
        __warning.Anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Bottom | System.Forms.Anchor.Right;
        __cancel.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
        __ok.Anchor = System.Forms.Anchor.Right | System.Forms.Anchor.Bottom;
    }

    // The window closes with OK when there is a name; without one it says so and stays.
    private void Accept()
    {
        if (__name.Text.Trim().Length == 0)
        {
            __warning.Text = "Enter a name.";
            __name.Focus();
            return;
        }

        DialogResult = System.Forms.DialogResult.OK;
    }

    public string NameText => __name.Text.Trim();
    public string TextValue => __text.Text;

    // The controls of the window (the tests look at how they follow its size).
    public Control NameField => __name;
    public Control TextField => __text;
    public Control OkButton => __ok;
}

// The right part of the editor: the picture (or the text, or the bytes) with a line of details under it.
internal class ResPreview : Panel
{
    public PictureBox Picture;
    public TextBox Value;
    public Label Info;

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int infoH = Font.Height + 2 * pad;
        int inner = Math.Max(0, Height - 3 * pad - infoH);
        int w = Math.Max(0, Width - 2 * pad);
        Picture.SetBounds(pad, pad, w, inner);
        Value.SetBounds(pad, pad, w, inner);
        Info.SetBounds(pad, 2 * pad + inner, w, infoH);
    }
}

public class ResEditorView : Panel
{
    // A file bigger than this (bytes) is asked about before it is added: the text of the file grows by a third, and the code tab shows all of it.
    public const int BigFile = 4 * 1024 * 1024;

    private Document __document;
    private ToolStrip __tool = new ToolStrip();
    private ListView __list = new ListView();
    private ImageList __icons = new ImageList();
    private StatusBar __statusBar = new StatusBar();
    private SplitContainer __split = new SplitContainer();
    private ResPreview __preview = new ResPreview();
    private bool __splitSet;
    private PictureBox __picture = new PictureBox();
    private Label __info = new Label("");
    private ResValueBox __value = new ResValueBox();
    private Dictionary<string, Bitmap> __images = new Dictionary<string, Bitmap>();
    private ResFile __file = new ResFile();
    private string __selected = "";
    private string __parsed = "";
    private bool __parsedOnce;
    private ContextMenu __itemMenu = new ContextMenu();
    private ContextMenu __blankMenu = new ContextMenu();
    private ContextMenu __manyMenu = new ContextMenu();
    private ToolItem __itemRemove;
    private ToolItem __itemRename;
    private ToolItem __itemExport;
    private ToolItem __itemCopy;

    public ResEditorView(Document document)
    {
        __document = document;

        __tool.Add(IconKind.FileImage, "Add Image...", OnAddImage);
        __tool.Add(IconKind.FileText, "Add Text...", OnAddText);
        __tool.Add(IconKind.FileData, "Add File...", OnAddFile);
        __tool.AddSeparator();
        __itemRename = __tool.Add(IconKind.Replace, "Rename (F2)", OnRename);
        __itemRemove = __tool.Add(IconKind.Close, "Remove (Delete)", () => { RemoveSelected(); });
        __tool.AddSeparator();
        __itemExport = __tool.Add(IconKind.Export, "Export to File...", OnExport);
        __itemCopy = __tool.Add(IconKind.Copy, "Copy Name", CopyName);
        __tool.AddSeparator();
        __tool.Add(IconKind.File, "View Code", () => { EditorHost.Open(__document.Path, EditorKinds.Code, 0); });

        // the menu of an item (the one under the pointer is selected by the right button), and the one of the empty part of the list
        __itemMenu.Add("Rename", OnRename).Shortcut = "F2";
        __itemMenu.Add("Delete", () => { RemoveSelected(); }).Shortcut = "Delete";
        __itemMenu.Add("Export...", OnExport).Icon = IconKind.Export;
        __itemMenu.Add("Copy Name", CopyName).Icon = IconKind.Copy;
        __itemMenu.Add("Copy Value", () => { CopyValue(); });
        __itemMenu.AddSeparator();
        __itemMenu.Add("View Code", () => { EditorHost.Open(__document.Path, EditorKinds.Code, 0); });
        AddAddItems(__itemMenu);
        __blankMenu.Add("View Code", () => { EditorHost.Open(__document.Path, EditorKinds.Code, 0); });
        __blankMenu.AddSeparator();
        AddAddItems(__blankMenu);

        // the menu of more than one selected item: what is good for all of them
        __manyMenu.Add("Delete", () => { RemoveSelected(); }).Shortcut = "Delete";
        __manyMenu.Add("Copy Names", () => { CopyNames(); }).Icon = IconKind.Copy;
        __manyMenu.AddSeparator();
        __manyMenu.Add("View Code", () => { EditorHost.Open(__document.Path, EditorKinds.Code, 0); });
        AddAddItems(__manyMenu);
        __list.ContextMenu = __blankMenu;

        __list.AddColumn("Name", 150);
        __list.AddColumn("Variable", 130);
        __list.AddColumn("Size", 90);
        __list.ImageList = __icons;
        __list.MultiSelect = true;
        __list.SelectionChanged += OnSelection;
        __list.ItemActivated += OnActivated;

        __value.Multiline = true;
        __value.ReadOnly = true;
        __value.Commit += CommitValue;
        __value.Revert += () => { Show(__selected); };
        __preview.Picture = __picture;
        __preview.Value = __value;
        __preview.Info = __info;
        __preview.Controls.Add(__picture);
        __preview.Controls.Add(__info);
        __preview.Controls.Add(__value);

        // the list and the preview are the two parts of a container: the bar between them is dragged
        __list.Dock = System.Forms.Dock.Fill;
        __preview.Dock = System.Forms.Dock.Fill;
        __split.Panel1.Controls.Add(__list);
        __split.Panel2.Controls.Add(__preview);
        __split.Panel1MinSize = 120;
        __split.Panel2MinSize = 120;

        Controls.Add(__tool);
        Controls.Add(__split);
        Controls.Add(__statusBar);

        __document.TextEdited += Rebuild;
        __document.Changed += Rebuild;
        Rebuild();
    }

    private void AddAddItems(ContextMenu menu)
    {
        menu.Add("Add Image...", OnAddImage).Icon = IconKind.FileImage;
        menu.Add("Add Text...", OnAddText).Icon = IconKind.FileText;
        menu.Add("Add File...", OnAddFile).Icon = IconKind.FileData;
    }

    public Document Document => __document;
    public ResFile File => __file;
    public string Selected => __selected;
    public string Status => __statusBar.GetSection(0);
    public Bitmap? Image => __picture.Image;
    public string Value => __value.Text;
    public string Info => __info.Text;
    public ToolStrip Tool => __tool;
    public SplitContainer Split => __split;
    public string MenuKind => __list.ContextMenu == __itemMenu ? "item" : "blank";
    public ListView List => __list;

    // The names in the list.
    public List<string> Names()
    {
        List<string> names = new List<string>();
        for (int i = 0; i < __list.Items.Count; i++)
            names.Add(__file.Entries[i].Name);

        return names;
    }

    private void SetStatus(string text)
    {
        __statusBar.SetSection(0, text);
    }

    private IconKind IconOf(ResEntry e) => e.Kind == "image" ? IconKind.FileImage : (e.Kind == "string" ? IconKind.FileText : IconKind.FileData);

    private void MakeIcons()
    {
        if (__icons.Count > 0)
            return;

        Theme t = Theme;
        __icons.ImageWidth = Icons.RowSize(t);
        __icons.ImageHeight = Icons.RowSize(t);
        __icons.Add("image", Icons.Get(IconKind.FileImage, __icons.ImageWidth, t.Text));
        __icons.Add("string", Icons.Get(IconKind.FileText, __icons.ImageWidth, t.Text));
        __icons.Add("bytes", Icons.Get(IconKind.FileData, __icons.ImageWidth, t.Text));
    }

    // Reads the text of the document again (once for a text: the document tells of an edit twice).
    public void Rebuild()
    {
        string text = __document.Text;
        if (__parsedOnce && text == __parsed)
            return;

        __parsedOnce = true;
        __parsed = text;
        __file = ResFile.Parse(text);
        MakeIcons();
        string keep = __selected;
        __list.Clear();
        int chosen = -1;
        List<string> all = new List<string>();
        for (int i = 0; i < __file.Entries.Count; i++)
            all.Add(__file.Entries[i].Name);

        // the name that the code has for a resource (Resources.logo): made from the name, which stays as it is
        List<string> variables = ResNames.Identifiers(all);
        for (int i = 0; i < __file.Entries.Count; i++)
        {
            ResEntry e = __file.Entries[i];
            ListViewItem item = __list.AddItem(e.Name, variables[i], SizeText(e));
            item.ImageKey = e.Kind == "image" ? "image" : (e.Kind == "string" ? "string" : "bytes");
            item.Tag = e.Name;
            if (e.Name == keep)
                chosen = i;
        }

        SetStatus(__file.BodyEnd < 0 ? "the file has no `resources` block" : __file.Entries.Count + " resources");
        __selected = "";
        __list.SelectedIndex = chosen;
        Show(chosen < 0 ? "" : keep);
        __list.Changed();
    }

    // 812 bytes, 3.4 KB, 1.2 MB; a text is counted in characters.
    public static string SizeText(ResEntry e)
    {
        if (e.Kind == "string")
            return e.Size + " chars";

        if (e.Size < 1024)
            return e.Size + " bytes";

        if (e.Size < 1024 * 1024)
            return Math.Round(e.Size / 1024.0, 1) + " KB";

        return Math.Round(e.Size / (1024.0 * 1024.0), 1) + " MB";
    }

    private void OnSelection()
    {
        if (__list.SelectedCount > 1)
        {
            ShowMany();
            return;
        }

        ListViewItem? item = __list.SelectedItem;
        Show(item == null ? "" : (string)item.Tag!);
    }

    // The names of the selected resources, in the order of the list.
    public List<string> SelectedNames()
    {
        List<string> names = new List<string>();
        List<ListViewItem> items = __list.SelectedItems;
        for (int i = 0; i < items.Count; i++)
            names.Add((string)items[i].Tag!);

        return names;
    }

    // More than one resource is selected: nothing is shown on the right but how many, and the menu has what applies to all of them.
    private void ShowMany()
    {
        Show("");
        List<string> names = SelectedNames();
        __info.Text = names.Count + " resources are selected";
        __list.ContextMenu = __manyMenu;
        __itemRemove.Enabled = true;
        SetStatus(names.Count + " of " + __file.Entries.Count + " resources are selected");
    }

    // The resource is shown on the right: the image is drawn (with its size under it), a text is written (and can be edited), other data show their first bytes.
    public void Show(string name)
    {
        __selected = name;
        ResEntry? e = name.Length == 0 ? null : __file.Find(name);
        __picture.Image = null;
        __value.ReadOnly = true;
        __value.Text = "";
        __info.Text = "";
        __picture.Visible = false;
        __value.Visible = false;
        if (e != null)
        {
            if (e.Kind == "image")
            {
                Bitmap? image = ImageOf(e);
                __picture.Image = image;
                __picture.Visible = image != null;
                __value.Visible = image == null;
                if (image == null)
                    __value.Text = "the data is not a PNG or a BMP image";
                else
                {
                    byte[]? data = __file.GetBytes(name);
                    string format = data == null ? "" : ResourceData.ImageFormat(data);
                    __info.Text = image.Width + " x " + image.Height + "   " + format + "   " + SizeText(e);
                }
            }
            else if (e.Kind == "string")
            {
                __value.Text = __file.GetString(name)!;
                __value.ReadOnly = false;
                __value.Visible = true;
                __info.Text = SizeText(e) + "   (Ctrl+Enter keeps the text, Esc takes the old one back)";
            }
            else
            {
                __value.Text = HexHead(__file.GetBytes(name));
                __value.Visible = true;
                __info.Text = SizeText(e);
            }
        }

        __list.ContextMenu = e != null ? __itemMenu : __blankMenu;
        __itemRemove.Enabled = e != null;
        __itemRemove.Enabled = e != null;
        __itemRename.Enabled = e != null;
        __itemExport.Enabled = e != null;
        __itemCopy.Enabled = e != null;
        RequestLayout();
        Invalidate();
    }

    // The first bytes of data: 16 in a line, in hex.
    private static string HexHead(byte[]? data)
    {
        if (data == null)
            return "(the data is not good)";

        StringBuilder sb = new StringBuilder();
        string hex = "0123456789abcdef";
        int n = Math.Min(data.Length, 256);
        for (int i = 0; i < n; i++)
        {
            sb.Append(hex[(data[i] >> 4) & 15]);
            sb.Append(hex[data[i] & 15]);
            sb.Append(i % 16 == 15 ? "\n" : " ");
        }

        if (data.Length > n)
            sb.Append("\n... " + (data.Length - n) + " more bytes");

        return sb.ToString();
    }

    private Bitmap? ImageOf(ResEntry e)
    {
        string key = e.Name + ":" + e.Data.Length + ":" + e.Data.GetHashCode();
        Bitmap? image;
        if (__images.TryGetValue(key, out image))
            return image;

        image = __file.GetImage(e.Name);
        if (image != null)
            __images[key] = image;

        return image;
    }

    // Selects the resource in the list.
    public void Select(string name)
    {
        for (int i = 0; i < __list.Items.Count; i++)
            if ((string)__list.Items[i].Tag! == name)
            {
                __list.SelectedIndex = i;
                return;
            }

        __list.SelectedIndex = -1;
    }

    // The text of the file is changed as one step of the undo.
    private void SetText(string text)
    {
        string old = __document.Text;
        if (text == old)
            return;

        // only what differs is replaced: a file of some MB (an image) is not read, and drawn, again for a change of a line
        int front = 0;
        int most = Math.Min(old.Length, text.Length);
        while (front < most && old[front] == text[front])
            front++;

        int back = 0;
        while (back < most - front && old[old.Length - 1 - back] == text[text.Length - 1 - back])
            back++;

        __document.Buffer.BreakUndo();
        __document.Buffer.Replace(front, old.Length - front - back, text.Substring(front, text.Length - front - back));
    }

    // Asks about a big file; true when it is to be added.
    private bool Allowed(string path)
    {
        long size = new System.IO.FileInfo(path).Length;
        if (size <= BigFile)
            return true;

        string text = System.IO.Path.GetFileName(path) + " is " + Math.Round(size / (1024.0 * 1024.0), 1) + " MB; the text of the file grows by a third. Add it?";
        return MessageBox.Show(null, text, "Add a big file", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == System.Forms.DialogResult.OK;
    }

    private void OnAddImage()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Add an image to the resources";
        dialog.Filter = "Images|*.png;*.bmp|All files|*.*";
        if (dialog.ShowDialog() && Allowed(dialog.FileName))
            AddImage(dialog.FileName);
    }

    private void OnAddFile()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Add a file to the resources";
        dialog.Filter = "All files|*.*";
        if (dialog.ShowDialog() && Allowed(dialog.FileName))
            AddFile(dialog.FileName);
    }

    // Shows the window of a name (and a text); gives it when it was closed with OK, else null. The log of the IDE tells how long it took to make and how long the loop of the
    // window did not run (a window that does not answer the mouse when it is new).
    private ResNameWindow? ShowNameWindow(string title, string name, bool withText)
    {
        DateTime made = DateTime.UtcNow;
        ResNameWindow window = new ResNameWindow(title, name, withText, Window);
        long ready = (long)(DateTime.UtcNow - made).TotalMilliseconds;
        DateTime shown = DateTime.UtcNow;
        DateTime[] last = new DateTime[] { shown };
        long timer = Application.StartTimer(100, true, () =>
        {
            DateTime now = DateTime.UtcNow;
            long gap = (long)(now - last[0]).TotalMilliseconds;
            if (gap > 400)
                IdeLog.Write("resource editor: the window '" + title + "' did not run for " + gap + " ms, " + (long)(now - shown).TotalMilliseconds + " ms after it was shown");

            last[0] = now;
        });

        System.Forms.DialogResult result = window.ShowDialog();
        Application.StopTimer(timer);
        IdeLog.Write("resource editor: the window '" + title + "' made in " + ready + " ms, open for " + (long)(DateTime.UtcNow - shown).TotalMilliseconds + " ms");
        return result == System.Forms.DialogResult.OK ? window : null;
    }

    private void OnAddText()
    {
        if (ShowNameWindow("Add a text", "", true) is ResNameWindow window)
            AddText(window.NameText, window.TextValue);
    }

    private void OnRename()
    {
        if (__selected.Length == 0)
            return;

        if (ShowNameWindow("Rename", __selected, false) is ResNameWindow window)
            Rename(__selected, window.NameText);
    }

    private void CopyName()
    {
        if (__selected.Length > 0)
            Host.SetClipboardText(__selected);
    }

    // The value as a text, by the type: a text is copied as it is; data (an image, bytes) as its base64 text (the clipboard here holds text only). Gives what was copied.
    public string CopyValue()
    {
        ResEntry? e = __selected.Length == 0 ? null : __file.Find(__selected);
        if (e == null)
            return "";

        string value;
        if (e.Kind == "string")
            value = __file.GetString(e.Name)!;
        else
        {
            byte[]? data = __file.GetBytes(e.Name);
            value = data == null ? "" : Convert.ToBase64String(data);
        }

        Host.SetClipboardText(value);
        SetStatus("copied the value of " + e.Name + " (" + (e.Kind == "string" ? "text" : "base64") + ")");
        return value;
    }

    private void OnExport()
    {
        if (__selected.Length == 0)
            return;

        SaveFileDialog dialog = new SaveFileDialog();
        dialog.Title = "Export the resource";
        if (dialog.ShowDialog())
            Export(__selected, dialog.FileName);
    }

    // A double click (or Enter): a text is edited in the preview, an image or data is replaced by a file.
    private void OnActivated()
    {
        ResEntry? e = __selected.Length == 0 ? null : __file.Find(__selected);
        if (e == null)
            return;

        if (e.Kind == "string")
        {
            __value.Focus();
            __value.SelectAll();
            return;
        }

        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Replace " + e.Name + " by a file";
        dialog.Filter = e.Kind == "image" ? "Images|*.png;*.bmp|All files|*.*" : "All files|*.*";
        if (dialog.ShowDialog() && Allowed(dialog.FileName))
            ReplaceFile(e.Name, dialog.FileName);
    }

    // Delete and F2 (the keys of the list come up here; the box of a text keeps its own).
    public override void OnKeyDown(KeyEvent e)
    {
        if (__value.Focused)
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.Key == Key.Delete)
        {
            RemoveSelected();
            e.Handled = true;
        }
        else if (e.Key == Key.F2)
        {
            OnRename();
            e.Handled = true;
        }
        else
            base.OnKeyDown(e);
    }

    // The text of the box is the new value of the selected text.
    private void CommitValue()
    {
        if (__value.ReadOnly || __selected.Length == 0)
            return;

        string? old = __file.GetString(__selected);
        if (old == null || old == __value.Text)
            return;

        SetValue(__selected, __value.Text);
    }

    // The file of an image (PNG or BMP) becomes a resource of the file; its name is the one that the file name gives (and is free). Gives the name, "" when it is not an image.
    public string AddImage(string path)
    {
        byte[] data = System.IO.File.ReadAllBytes(path);
        if (ResourceData.ImageFormat(data).Length == 0)
        {
            SetStatus("the file is not a PNG or a BMP image");
            return "";
        }

        string name = __file.FreeName(ResFile.NameOf(path));
        SetText(__file.AddBytes(name, "image", data));
        Select(name);
        return name;
    }

    // Any file becomes a resource: an image when it is a PNG or a BMP, else data (bytes). Gives the name.
    public string AddFile(string path)
    {
        byte[] data = System.IO.File.ReadAllBytes(path);
        string kind = ResourceData.ImageFormat(data).Length == 0 ? "bytes" : "image";
        string name = __file.FreeName(ResFile.NameOf(path));
        SetText(__file.AddBytes(name, kind, data));
        Select(name);
        return name;
    }

    // The data of a resource is the file (the name stays). False when there is no such resource, or the file is not an image for an image.
    public bool ReplaceFile(string name, string path)
    {
        ResEntry? e = __file.Find(name);
        if (e == null || e.Kind == "string")
            return false;

        byte[] data = System.IO.File.ReadAllBytes(path);
        if (e.Kind == "image" && ResourceData.ImageFormat(data).Length == 0)
        {
            SetStatus("the file is not a PNG or a BMP image");
            return false;
        }

        SetText(__file.AddBytes(name, e.Kind, data));
        Select(name);
        return true;
    }

    // A text becomes a resource (an empty name takes "text"); the name is made free. Gives the name.
    public string AddText(string name, string text)
    {
        string made = __file.FreeName(name.Length == 0 ? "text" : name);
        SetText(__file.AddString(made, text));
        Select(made);
        return made;
    }

    // The value of a text resource is another one.
    public bool SetValue(string name, string text)
    {
        ResEntry? e = __file.Find(name);
        if (e == null || e.Kind != "string")
            return false;

        SetText(__file.AddString(name, text));
        Select(name);
        return true;
    }

    // The resource gets another name (letters, digits and _; not used yet). False when it cannot.
    public bool Rename(string name, string to)
    {
        ResEntry? e = __file.Find(name);
        if (e == null || to.Length == 0 || to == name)
            return false;

        if (__file.Find(to) != null)
        {
            SetStatus("the name " + to + " is used");
            return false;
        }

        SetText(__file.Rename(name, to));
        Select(to);
        return true;
    }

    // The data of a resource is written in a file (the bytes of an image or data, the text of a text). False when there is no such resource.
    public bool Export(string name, string path)
    {
        ResEntry? e = __file.Find(name);
        if (e == null)
            return false;

        if (e.Kind == "string")
            System.IO.File.WriteAllText(path, __file.GetString(name)!);
        else
        {
            byte[]? data = __file.GetBytes(name);
            if (data == null)
                return false;

            System.IO.File.WriteAllBytes(path, data);
        }

        SetStatus("exported " + name + " to " + path);
        return true;
    }

    // The names of the selected resources, one in a line, are copied.
    public string CopyNames()
    {
        string text = "";
        List<string> names = SelectedNames();
        for (int i = 0; i < names.Count; i++)
            text += (i > 0 ? "\n" : "") + names[i];

        if (text.Length > 0)
            Host.SetClipboardText(text);

        return text;
    }

    // The selected resources are taken out (one step of the undo). Gives how many.
    public int RemoveSelected()
    {
        List<string> names = SelectedNames();
        if (names.Count == 0 && __selected.Length > 0)
            names.Add(__selected);

        return RemoveMany(names);
    }

    // Takes the resources out of the file in one change. Gives how many were there.
    public int RemoveMany(List<string> names)
    {
        string path = __document.Path;
        string text = __document.Text;
        int count = 0;
        for (int i = 0; i < names.Count; i++)
        {
            ResFile current = ResFile.Parse(text);
            ResEntry? removed = current.Find(names[i]);
            if (removed == null)
                continue;

            text = current.Remove(names[i]);
            count++;

            // the form of the file (`F.form` for `F.form.res`) does not keep naming the resource
            if (path.EndsWith(".form.res"))
            {
                string name = names[i];
                string className = current.ClassName;
                EditorHost.EditText(path.Substring(0, path.Length - 4), (formText) => FormRefs.ClearResource(formText, name, className));
            }
        }

        if (count > 0)
            SetText(text);

        return count;
    }

    // The resource is taken out of the file; false when there is none of the name.
    public bool Remove(string name)
    {
        if (name.Length == 0 || __file.Find(name) == null)
            return false;

        // the form of the file (`F.form` for `F.form.res`) does not keep naming the resource
        ResEntry? removed = __file.Find(name);
        string text = __file.Remove(name);
        string path = __document.Path;
        if (path.EndsWith(".form.res") && removed != null)
        {
            string className = __file.ClassName;
            EditorHost.EditText(path.Substring(0, path.Length - 4), (formText) => FormRefs.ClearResource(formText, name, className));
        }

        SetText(text);
        return true;
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int toolH = __tool.GetPreferredSize().Height;
        int statusH = __statusBar.GetPreferredSize().Height;
        __tool.SetBounds(0, 0, Width, toolH);
        __statusBar.SetBounds(0, Math.Max(toolH, Height - statusH), Width, statusH);

        int bodyH = Math.Max(0, Height - toolH - statusH);
        __split.SetBounds(0, toolH, Width, bodyH);
        if (!__splitSet && Width > 0)
        {
            // the list has a third of the width at first
            __splitSet = true;
            __split.SplitterDistance = Math.Max(t.Px(260), Width / 3);
        }
    }
}
