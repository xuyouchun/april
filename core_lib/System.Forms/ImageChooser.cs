/*
 *  System.Forms.dll
 *
 *  ImageChooserWindow: the dialog that chooses a picture (the icon or the image of a control) from where the pictures are: a file (that is imported into the resources of the form
 *  or into the ones of the project), the resources of the form, the resources of the project, and the icons of the library. It is the "Select Resource" dialog of Visual Studio.
 *  The dialog knows nothing of resource files: the caller gives the groups (a name and a way to load the picture of a name) and does what the choice says.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

// A place where pictures are: a list of names and the way to get the picture of a name. A group that is FromFile has no names: the user chooses a file.
public class ImageChoiceGroup
{
    public string Title;
    public bool FromFile;
    public List<string> Names = new List<string>();
    public Func<Bitmap?, string> Load = (name) => null;

    public ImageChoiceGroup(string title)
    {
        Title = title;
    }
}

public class ImageChooserWindow : Window
{
    private List<ImageChoiceGroup> __groups;
    private List<RadioButton> __radios = new List<RadioButton>();
    private List<RadioButton> __places = new List<RadioButton>();
    private Panel __sources = new Panel();
    private Panel __where = new Panel();
    private Label __whereLabel;
    private ListBox __names = new ListBox();
    private TextBox __path = new TextBox();
    private Button __browse = new Button("Browse...");
    private Button __clear = new Button("Clear");
    private Button __ok = new Button("OK");
    private Button __cancel = new Button("Cancel");
    private Panel __stage = new Panel();
    private PictureBox __preview = new PictureBox();
    private Label __caption = new Label("");
    private int __group = -1;
    private bool __cleared;
    private string __file = "";
    private Bitmap? __fileImage;

    // The picture of a file (the caller knows the formats): null when the file is not a picture.
    public Func<Bitmap?, string> FileLoader = (path) => null;

    // The dialog that asks for the path of a file: the caller gives it (the library has the file dialogs of the system).
    public Func<string> FileAsker = () => "";

    public ImageChooserWindow(string title, List<ImageChoiceGroup> groups, List<string> places, Window? owner) : base(title, 640, 420, WindowFlags.NoMinimize, owner)
    {
        __groups = groups;
        Theme t = Theme;
        int m = t.Px(12), left = t.Px(250), fh = t.Px(26);

        __sources.SetBounds(m, m, left, groups.Count * fh + t.Px(8));
        Controls.Add(__sources);
        for (int i = 0; i < groups.Count; i++)
        {
            RadioButton r = new RadioButton(groups[i].Title);
            r.SetBounds(t.Px(4), t.Px(4) + i * fh, left - t.Px(8), fh);
            int at = i;
            r.CheckedChanged += () => { if (r.Checked) ChooseGroup(at); };
            __sources.Controls.Add(r);
            __radios.Add(r);
        }

        int top = m + groups.Count * fh + t.Px(16);
        __names.SetBounds(m, top, left, Height - top - t.Px(60));
        __names.SelectionChanged += OnNameChosen;
        Controls.Add(__names);

        // the file: its path and the place where it is kept
        __path.SetBounds(m, top, left - t.Px(84), fh);
        __path.ReadOnly = true;
        __browse.AutoSize = false;
        __browse.SetBounds(m + left - t.Px(80), top, t.Px(80), fh);
        __browse.Click += Browse;
        Controls.Add(__path);
        Controls.Add(__browse);
        __whereLabel = new Label("Keep it in");
        __whereLabel.SetBounds(m, top + fh + t.Px(10), left, fh);
        Controls.Add(__whereLabel);
        __where.SetBounds(m, top + 2 * fh + t.Px(10), left, places.Count * fh + t.Px(8));
        Controls.Add(__where);
        for (int i = 0; i < places.Count; i++)
        {
            RadioButton r = new RadioButton(places[i]);
            r.SetBounds(t.Px(4), t.Px(4) + i * fh, left - t.Px(8), fh);
            __where.Controls.Add(r);
            __places.Add(r);
        }

        if (__places.Count > 0)
            __places[0].Checked = true;

        // the picture, on a gray ground
        __stage.BackColor = Color.FromArgb(160, 163, 170);
        __stage.SetBounds(m * 2 + left, m, Width - 3 * m - left, Height - 2 * m - t.Px(48) - fh);
        Controls.Add(__stage);
        __preview.SizeMode = ImageMode.Zoom;
        __stage.Controls.Add(__preview);
        __preview.SetBounds(t.Px(8), t.Px(8), __stage.Width - t.Px(16), __stage.Height - t.Px(16));
        __caption.SetBounds(m * 2 + left, __stage.Y + __stage.Height + t.Px(4), Width - 3 * m - left, fh);
        Controls.Add(__caption);

        int bw = t.Px(80), bh = __ok.GetPreferredSize().Height, by = Height - bh - m;
        __ok.AutoSize = false;
        __cancel.AutoSize = false;
        __clear.AutoSize = false;
        __cancel.SetBounds(Width - bw - m, by, bw, bh);
        __ok.SetBounds(Width - 2 * bw - m - t.Px(8), by, bw, bh);
        __clear.SetBounds(m, by, bw, bh);
        __ok.DialogResult = System.Forms.DialogResult.OK;
        __cancel.DialogResult = System.Forms.DialogResult.Cancel;
        __ok.IsDefault = true;
        __clear.Click += () => { __cleared = true; DialogResult = System.Forms.DialogResult.OK; };
        Controls.Add(__ok);
        Controls.Add(__cancel);
        Controls.Add(__clear);
        AcceptButton = __ok;
        CancelButton = __cancel;

        ChooseGroup(0);
    }

    // The group that is shown (an index of the groups that the caller gave).
    public int SelectedGroup => __group;

    public bool FromFile => __group >= 0 && __groups[__group].FromFile;

    // The name that is chosen in a group of names ("" when there is none).
    public string SelectedName => FromFile || __names.SelectedIndex < 0 ? "" : __names[__names.SelectedIndex];

    // The file that is chosen in the group of the file.
    public string FilePath => __file;

    // Where the file goes: the index of the places that the caller gave.
    public int Place
    {
        get
        {
            for (int i = 0; i < __places.Count; i++)
                if (__places[i].Checked)
                    return i;

            return 0;
        }
        set
        {
            if (value >= 0 && value < __places.Count)
                __places[value].Checked = true;
        }
    }

    // The user pressed Clear: the control has no picture.
    public bool Cleared => __cleared;

    // What the user chose can be used: a name of a group, or a file that is a picture.
    public bool HasChoice => FromFile ? __fileImage != null : SelectedName.Length > 0;

    public PictureBox Preview => __preview;
    public ListBox Names => __names;
    public Button OkButton => __ok;
    public Label Caption => __caption;

    public void ChooseGroup(int index)
    {
        if (index < 0 || index >= __groups.Count || index == __group)
            return;

        __group = index;
        if (!__radios[index].Checked)
            __radios[index].Checked = true;

        ImageChoiceGroup g = __groups[index];
        bool file = g.FromFile;
        __names.Visible = !file;
        __path.Visible = file;
        __browse.Visible = file;
        __whereLabel.Visible = file;
        __where.Visible = file;
        if (!file)
        {
            __names.Clear();
            for (int i = 0; i < g.Names.Count; i++)
                __names.Add(g.Names[i]);
        }

        ShowPicture(file ? __fileImage : null, file ? __file : "");
    }

    // The name at the position is chosen in the group.
    public void ChooseName(int index)
    {
        __names.SelectedIndex = index;
    }

    private void OnNameChosen()
    {
        if (__group < 0 || FromFile)
            return;

        string name = SelectedName;
        ShowPicture(name.Length == 0 ? null : __groups[__group].Load(name), name);
    }

    // The file is chosen (the picture of it is shown); false when it is not a picture.
    public bool ChooseFile(string path)
    {
        Bitmap? image = FileLoader(path);
        if (image == null)
        {
            __caption.Text = "the file is not a picture that can be used (PNG or BMP)";
            return false;
        }

        __file = path;
        __fileImage = image;
        __path.Text = path;
        ShowPicture(image, path);
        return true;
    }

    private void Browse()
    {
        string path = FileAsker();
        if (path.Length > 0)
            ChooseFile(path);
    }

    private void ShowPicture(Bitmap? image, string caption)
    {
        __preview.Image = image;
        __caption.Text = image == null ? caption : caption + "   " + image.Width + " x " + image.Height;
        __stage.Invalidate();
        __caption.Invalidate();
    }
}
