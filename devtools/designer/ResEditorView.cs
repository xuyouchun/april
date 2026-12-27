/*
 *  April.Ide.Designer.dll
 *
 *  ResEditorView: the editor of a `.res` file (the resources of a form), a tab of its own beside the code. It lists the resources, shows the selected one (an image is
 *  drawn, a text is shown), and adds images and texts and takes them away. The text of the file is the document: every edit is one step of the undo, and the code of the
 *  file (the other tab) shows it at once.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Resources;
using April.Ide.Core;

public class ResEditorView : Panel
{
    private Document __document;
    private Panel __bar = new Panel();
    private Button __addImage = new Button("Add Image...");
    private Button __addText = new Button("Add Text");
    private Button __remove = new Button("Remove");
    private Button __viewCode = new Button("View Code");
    private TextBox __name = new TextBox();
    private TextBox __text = new TextBox();
    private Label __status = new Label("");
    private TreeView __list = new TreeView();
    private Panel __preview = new Panel();
    private PictureBox __picture = new PictureBox();
    private TextBox __value = new TextBox();
    private Dictionary<string, Bitmap> __images = new Dictionary<string, Bitmap>();
    private ResFile __file = new ResFile();
    private string __selected = "";

    public ResEditorView(Document document)
    {
        __document = document;

        __name.Placeholder = "name";
        __text.Placeholder = "text";
        __addImage.Click += OnAddImage;
        __addText.Click += () => { AddText(__name.Text.Trim(), __text.Text); };
        __remove.Click += () => { Remove(__selected); };
        __viewCode.Click += () => { EditorHost.Open(__document.Path, EditorKinds.Code, 0); };
        __bar.Controls.Add(__addImage);
        __bar.Controls.Add(__name);
        __bar.Controls.Add(__text);
        __bar.Controls.Add(__addText);
        __bar.Controls.Add(__remove);
        __bar.Controls.Add(__viewCode);
        __bar.Controls.Add(__status);

        __list.SelectionChanged += OnSelection;
        __value.ReadOnly = true;
        __preview.Controls.Add(__picture);
        __preview.Controls.Add(__value);

        Controls.Add(__bar);
        Controls.Add(__list);
        Controls.Add(__preview);

        __document.TextEdited += Rebuild;
        __document.Changed += Rebuild;
        Rebuild();
    }

    public Document Document => __document;
    public ResFile File => __file;
    public string Selected => __selected;
    public string Status => __status.Text;
    public Bitmap? Image => __picture.Image;
    public string Value => __value.Text;

    // The names in the list.
    public List<string> Names()
    {
        List<string> names = new List<string>();
        for (int i = 0; i < __list.Nodes.Count; i++)
            names.Add(__file.Entries[i].Name);

        return names;
    }

    // Reads the text of the document again.
    public void Rebuild()
    {
        __file = ResFile.Parse(__document.Text);
        string keep = __selected;
        __list.Nodes.Clear();
        TreeNode? chosen = null;
        for (int i = 0; i < __file.Entries.Count; i++)
        {
            ResEntry e = __file.Entries[i];
            TreeNode node = new TreeNode(e.Name + "    " + e.Kind + "    " + SizeOf(e), e.Name);
            node.Icon = e.Kind == "image" ? IconKind.FileImage : (e.Kind == "string" ? IconKind.FileText : IconKind.FileData);
            __list.Nodes.Add(node);
            if (e.Name == keep)
                chosen = node;
        }

        __status.Text = __file.BodyEnd < 0 ? "the file has no `resources` block" : __file.Entries.Count + " resources";
        __selected = "";
        __list.SelectedNode = chosen;
        Show(chosen == null ? "" : keep);
    }

    private static string SizeOf(ResEntry e)
    {
        if (e.Kind == "string")
            return e.Data.Length + " chars";

        return (e.Data.Length * 3 / 4) + " bytes";
    }

    private void OnSelection()
    {
        TreeNode? node = __list.SelectedNode;
        Show(node == null ? "" : (string)node.Tag!);
    }

    // The resource is shown on the right: the image is drawn, a text is written.
    public void Show(string name)
    {
        __selected = name;
        ResEntry? e = name.Length == 0 ? null : __file.Find(name);
        __picture.Image = null;
        __value.Text = "";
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
                __value.Text = image == null ? "the data is not a PNG or a BMP image" : "";
            }
            else if (e.Kind == "string")
            {
                __value.Text = __file.GetString(name)!;
                __value.Visible = true;
            }
            else
            {
                __value.Text = (e.Data.Length * 3 / 4) + " bytes";
                __value.Visible = true;
            }
        }

        RequestLayout();
        Invalidate();
    }

    private Bitmap? ImageOf(ResEntry e)
    {
        Bitmap? image;
        if (__images.TryGetValue(e.Data, out image))
            return image;

        image = __file.GetImage(e.Name);
        if (image != null)
            __images[e.Data] = image;

        return image;
    }

    // Selects the resource in the list.
    public void Select(string name)
    {
        for (int i = 0; i < __list.Nodes.Count; i++)
            if ((string)__list.Nodes[i].Tag! == name)
            {
                __list.SelectedNode = __list.Nodes[i];
                return;
            }

        __list.SelectedNode = null;
    }

    // The text of the file is changed as one step of the undo.
    private void SetText(string text)
    {
        if (text == __document.Text)
            return;

        __document.Buffer.BreakUndo();
        __document.Buffer.Replace(0, __document.Text.Length, text);
    }

    private void OnAddImage()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Add an image to the resources";
        dialog.Filter = "Images|*.png;*.bmp|All files|*.*";
        if (dialog.ShowDialog())
            AddImage(dialog.FileName);
    }

    // The file of an image (PNG or BMP) becomes a resource of the file; its name is the one that the file name gives (and is free). Gives the name, "" when it is not an image.
    public string AddImage(string path)
    {
        byte[] data = System.IO.File.ReadAllBytes(path);
        if (ResourceData.ImageFormat(data).Length == 0)
        {
            __status.Text = "the file is not a PNG or a BMP image";
            return "";
        }

        string name = __file.FreeName(ResFile.NameOf(path));
        SetText(__file.AddBytes(name, "image", data));
        Select(name);
        return name;
    }

    // A text becomes a resource (an empty name takes "text"); the name is made free. Gives the name.
    public string AddText(string name, string text)
    {
        string made = __file.FreeName(name.Length == 0 ? "text" : name);
        SetText(__file.AddString(made, text));
        Select(made);
        return made;
    }

    // The resource is taken out of the file; false when there is none of the name.
    public bool Remove(string name)
    {
        if (name.Length == 0 || __file.Find(name) == null)
            return false;

        SetText(__file.Remove(name));
        return true;
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int barH = t.Px(30);
        int h = barH - 2 * pad;
        __bar.SetBounds(0, 0, Width, barH);
        int x = pad;
        __addImage.SetBounds(x, pad, t.Px(110), h);
        x += t.Px(110) + pad;
        __name.SetBounds(x, pad, t.Px(110), h);
        x += t.Px(110) + pad;
        __text.SetBounds(x, pad, t.Px(150), h);
        x += t.Px(150) + pad;
        __addText.SetBounds(x, pad, t.Px(80), h);
        x += t.Px(80) + pad;
        __remove.SetBounds(x, pad, t.Px(80), h);
        x += t.Px(80) + pad;
        __viewCode.SetBounds(x, pad, t.Px(90), h);
        x += t.Px(90) + pad;
        __status.SetBounds(x, pad, Math.Max(0, Width - x - pad), h);

        int listW = Math.Max(t.Px(160), Width / 3);
        __list.SetBounds(0, barH, listW, Math.Max(0, Height - barH));
        __preview.SetBounds(listW, barH, Math.Max(0, Width - listW), Math.Max(0, Height - barH));
        __picture.SetBounds(pad, pad, Math.Max(0, __preview.Width - 2 * pad), Math.Max(0, __preview.Height - 2 * pad));
        __value.SetBounds(pad, pad, Math.Max(0, __preview.Width - 2 * pad), Math.Max(0, __preview.Height - 2 * pad));
    }
}
