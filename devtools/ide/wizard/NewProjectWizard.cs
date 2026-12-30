/*
 *  April.Ide.Wizard.dll
 *
 *  NewProjectWizard: the three pages that make a project, as Visual Studio has them, shown over the whole window:
 *    1. Add a new project: the templates (recent ones on the left, a search box and a filter above the list).
 *    2. Configure your new project: the name, the location, the solution (add to the open one, make a new one, or none).
 *    The language of the sources (C# or Visual Basic) is chosen on page 2. Create there makes the project with the default languages (all the small ones: they add words and
 *    forms) and the libraries that the template needs.
 *    3. Additional information (optional, "More options..." of page 2): which of the small languages the project has, and the libraries.
 *  Create makes the project (ProjectCreator) and tells it with Created; Cancel and Escape tell Cancelled.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Workspace;

// What the wizard is given and what it remembers.
public class WizardInput
{
    public List<ProjectTemplate> Templates = new List<ProjectTemplate>();
    public RecentList RecentTemplates = new RecentList(6);      // the ids of the templates
    public string Location = "";                                // the folder that the new project goes in by default
    public string SolutionPath = "";                            // the solution that is open ("" when none)
    public string SolutionName = "";
    public string SolutionFolder = "";                          // the folder of the view of the solution that a new project goes in
}

public class NewProjectWizard : Panel
{
    private WizardInput __input;
    private int __page;

    private Label __title, __subtitle, __recentTitle, __nameLabel, __locationLabel, __solutionLabel, __info, __error, __mainLabel, __languagesLabel, __librariesLabel, __hint;
    private TextBox __search, __name, __location;
    private ComboBox __type, __solution;
    private ListBox __recent;
    private TemplateList __list;
    private Button __browse, __back, __next, __cancel, __more;
    private ComboBox __main;
    private List<CheckBox> __languages = new List<CheckBox>();
    private List<ProjectLanguage> __mainInfo = new List<ProjectLanguage>();      // the languages of the sources (page 2)
    private List<ProjectLanguage> __mainAll = new List<ProjectLanguage>();       // every language of the sources; the combo has the ones that can finish the project of the template
    private List<ProjectLanguage> __languageInfo = new List<ProjectLanguage>();  // the small ones (page 3)
    private List<CheckBox> __libraries = new List<CheckBox>();
    private List<string> __libraryNames = new List<string>();
    private List<ProjectTemplate> __shown = new List<ProjectTemplate>();
    private List<Control>[] __pages = new List<Control>[3];

    private List<Control> __disabled = new List<Control>();
    private Button? __oldAccept, __oldCancel;
    private ModalHost? __host;
    private Control? __oldFocus;
    private bool __open;
    private bool __nameEdited;

    public event Action<NewProjectResult> Created;
    public event Action Cancelled;

    // The folder browser of the shell is asked with this: the shell answers with SetLocation.
    public event Action BrowseRequested;

    public NewProjectResult? Result { get; private set; }

    public NewProjectWizard(WizardInput input)
    {
        __input = input;
        for (int i = 0; i < 3; i++)
            __pages[i] = new List<Control>();

        __title = Add(0, new Label("Add a new project"));
        __subtitle = Add(0, new Label(""));
        __title.Visible = true;

        // page 1
        __recentTitle = Add(1, new Label("Recent project templates"));
        __recent = Add(1, new ListBox());
        __recent.SelectionChanged += OnRecentChanged;
        __search = Add(1, new TextBox());
        __search.Placeholder = "Search for templates";
        __search.TextChanged += OnFilterChanged;
        __type = Add(1, new ComboBox());
        __type.Add("All project types");
        __type.Add("Console");
        __type.Add("Forms");
        __type.Add("Library");
        __type.Add("Empty");
        __type.SelectedIndex = 0;
        __type.SelectionChanged += OnFilterChanged;
        __list = Add(1, new TemplateList());
        __list.SelectionChanged += OnTemplateChanged;
        __list.ItemActivated += OnNext;

        // page 2
        __nameLabel = Add(2, new Label("Project name"));
        __name = Add(2, new TextBox());
        __name.TextChanged += OnNameChanged;
        __locationLabel = Add(2, new Label("Location"));
        __location = Add(2, new TextBox());
        __location.TextChanged += OnConfigChanged;
        __browse = Add(2, new Button("..."));
        __browse.Click += () => { if (BrowseRequested != null) BrowseRequested(); };
        __solutionLabel = Add(2, new Label("Solution"));
        __solution = Add(2, new ComboBox());
        __solution.SelectionChanged += OnConfigChanged;
        __mainLabel = Add(2, new Label("Language"));
        __main = Add(2, new ComboBox());
        List<ProjectLanguage> all = ProjectLanguage.All();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Main)
                __mainAll.Add(all[i]);
            else
                __languageInfo.Add(all[i]);
        }

        FillMain(null);
        __more = Add(2, new Button("More options..."));
        __more.Click += OnMore;
        __info = Add(2, new Label(""));
        __info.Copyable = true;
        __error = Add(2, new Label(""));
        __error.Copyable = true;
        __error.ForeColor = Color.FromArgb(222, 62, 56);

        // page 3
        __languagesLabel = Add(3, new Label("Languages (the words and forms that the project adds to its main language)"));
        for (int i = 0; i < __languageInfo.Count; i++)
        {
            CheckBox c = Add(3, new CheckBox(__languageInfo[i].Title));
            c.Checked = true;
            __languages.Add(c);
        }

        __hint = Add(3, new Label(""));
        __hint.Copyable = true;
        __librariesLabel = Add(3, new Label("Libraries"));
        AddLibrary("System.Forms", "System.Forms (windows and controls)");
        AddLibrary("System.ScientificComputing", "System.ScientificComputing (numbers, vectors and matrices)");

        __cancel = new Button("Cancel");
        __cancel.Click += OnCancel;
        __back = new Button("Back");
        __back.Click += OnBack;
        __next = new Button("Next");
        __next.IsDefault = true;
        __next.Click += OnNext;
        Controls.Add(__cancel);
        Controls.Add(__back);
        Controls.Add(__next);

        Fill();
        ShowPage(0);
    }

    // Puts a control on a page (page 0: all pages); the controls of the pages are made visible by ShowPage.
    private T Add<T>(int page, T control) where T : Control
    {
        Control c = (Control)control;
        Controls.Add(c);
        if (page > 0)
            __pages[page - 1].Add(c);

        return control;
    }

    private void AddLibrary(string name, string text)
    {
        CheckBox c = Add(3, new CheckBox(text));
        __libraries.Add(c);
        __libraryNames.Add(name);
    }

    ////////// ////////// ////////// ////////// //////////
    // Showing

    // Shows the wizard as a modal dialog in the middle of the window: the window behind it is dimmed, and only the dialog takes the mouse and the keys.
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
        __host.Dock = System.Forms.Dock.None;
        __host.SetBounds(0, 0, window.Width, window.Height);
        window.Controls.Add(__host);
        window.Resized += OnWindowResized;

        __oldAccept = window.AcceptButton;
        __oldCancel = window.CancelButton;
        window.AcceptButton = __next;
        window.CancelButton = __cancel;
        window.RequestLayout();
        __search.Focus();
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

    public int Page => __page;

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);

        // The line of the footer, and the tags of the template (pages 2 and 3).
        Theme t = Theme;
        g.FillRectangle(t.Border, 0, FooterTop, Width, Math.Max(1, t.BorderWidth));
        ProjectTemplate? tpl = __list.SelectedTemplate;
        if (__page > 0 && tpl != null)
        {
            Font f = Font;
            TagChips.Draw(g, t, f, tpl.Tags, __subtitle.Bounds.X + __subtitle.Bounds.Width + t.Px(14), __subtitle.Bounds.Y + (__subtitle.Bounds.Height - f.Height - t.Px(6)) / 2, Width - t.Px(17));
        }
    }

    private Font? __big, __mid;

    private int Margin => Theme.Px(17);
    private int FooterTop => Height - Theme.Px(64);

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int m = Margin;
        int rowH = Math.Max(Font.Height + t.Px(12), t.Px(26));
        if (__big == null)
        {
            __big = new Font(Font.Family, t.Px(26));
            __mid = new Font(Font.Family, t.Px(18));
        }

        Font big = __big;
        Font mid = __mid!;
        __title.Font = big;
        __subtitle.Font = mid;
        __title.SetBounds(m, t.Px(12), Width - 2 * m, big.Height + t.Px(6));

        int top = t.Px(12) + big.Height + t.Px(26);
        int bottom = FooterTop - t.Px(12);

        // the footer
        int bw = t.Px(100), bh = rowH;
        int by = FooterTop + (Height - FooterTop - bh) / 2;
        __next.SetBounds(Width - m - bw, by, bw, bh);
        __back.SetBounds(Width - m - 2 * bw - t.Px(8), by, bw, bh);
        __cancel.SetBounds(m, by, bw, bh);

        // page 1
        int leftW = t.Px(280);
        __recentTitle.SetBounds(m, top, leftW, rowH);
        __recent.SetBounds(m, top + rowH + t.Px(6), leftW, bottom - top - rowH - t.Px(6));
        int rx = m + leftW + t.Px(30);
        int rw = Width - rx - m;
        int comboW = t.Px(190);
        __search.SetBounds(rx, top - t.Px(4), Math.Max(t.Px(120), rw - comboW - t.Px(12)), rowH);
        __type.SetBounds(rx + rw - comboW, top - t.Px(4), comboW, rowH);
        __list.SetBounds(rx, top + rowH + t.Px(6), rw, bottom - top - rowH - t.Px(6));

        // page 2 and 3: the name of the template and its tags
        __subtitle.SetBounds(m, top - t.Px(8), mid.MeasureWidth(__subtitle.Text) + t.Px(8), mid.Height + t.Px(6));
        int y = top + mid.Height + t.Px(22);
        int fieldW = Math.Min(t.Px(520), Width - 2 * m - t.Px(60));

        __nameLabel.SetBounds(m, y, fieldW, rowH);
        __name.SetBounds(m, y + rowH, fieldW, rowH);
        y += 2 * rowH + t.Px(14);
        __locationLabel.SetBounds(m, y, fieldW, rowH);
        __location.SetBounds(m, y + rowH, fieldW, rowH);
        __browse.SetBounds(m + fieldW + t.Px(10), y + rowH, t.Px(44), rowH);
        y += 2 * rowH + t.Px(14);
        __solutionLabel.SetBounds(m, y, fieldW, rowH);
        __solution.SetBounds(m, y + rowH, fieldW, rowH);
        y += 2 * rowH + t.Px(14);
        __mainLabel.SetBounds(m, y, fieldW, rowH);
        __main.SetBounds(m, y + rowH, fieldW, rowH);
        __more.SetBounds(m + fieldW + t.Px(10), y + rowH, t.Px(150), rowH);
        y += 2 * rowH + t.Px(20);
        __info.SetBounds(m, y, Width - 2 * m, rowH);
        __error.SetBounds(m, y + rowH, Width - 2 * m, rowH * 2);

        // page 3
        y = top + mid.Height + t.Px(22);
        __languagesLabel.SetBounds(m, y, Width - 2 * m, rowH);
        y += rowH;
        int col = t.Px(230);
        int perCol = 6;
        for (int i = 0; i < __languages.Count; i++)
            __languages[i].SetBounds(m + (i / perCol) * col, y + (i % perCol) * rowH, col, rowH);

        y += Math.Min(__languages.Count, perCol) * rowH + t.Px(14);
        __librariesLabel.SetBounds(m, y, fieldW, rowH);
        y += rowH;
        for (int i = 0; i < __libraries.Count; i++)
            __libraries[i].SetBounds(m, y + i * rowH, Width - 2 * m, rowH);

        y += __libraries.Count * rowH + t.Px(14);
        __hint.SetBounds(m, y, Width - 2 * m, rowH * 2);

        base.LayoutChildren();
    }

    private void ShowPage(int page)
    {
        __page = page;
        for (int p = 0; p < 3; p++)
            for (int i = 0; i < __pages[p].Count; i++)
                __pages[p][i].Visible = p == page;

        __subtitle.Visible = page > 0;
        __title.Text = page == 0 ? "Add a new project" : page == 1 ? "Configure your new project" : "Additional information";
        ProjectTemplate? tpl = __list.SelectedTemplate;
        __subtitle.Text = tpl == null ? "" : tpl.Name;

        __back.Visible = page > 0;
        __next.Text = page >= 1 ? "Create" : "Next";
        UpdateButtons();
        RequestLayout();
        Invalidate();

        if (page == 0)
            __list.Focus();
        else if (page == 1)
        {
            __name.Focus();
            __name.SelectAll();
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // The first page

    private void Fill()
    {
        __recent.Clear();
        for (int i = 0; i < __input.RecentTemplates.Count; i++)
        {
            ProjectTemplate? t = FindTemplate(__input.RecentTemplates[i]);
            if (t != null)
                __recent.Add(t.Name, TemplateList.IconOf(t));
        }

        ApplyFilter();
    }

    private ProjectTemplate? FindTemplate(string id)
    {
        for (int i = 0; i < __input.Templates.Count; i++)
            if (__input.Templates[i].Id == id)
                return __input.Templates[i];

        return null;
    }

    private void OnFilterChanged()
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string type = __type.SelectedIndex <= 0 ? "" : __type.SelectedText!.ToLower();
        List<ProjectTemplate> shown = new List<ProjectTemplate>();
        for (int i = 0; i < __input.Templates.Count; i++)
        {
            ProjectTemplate t = __input.Templates[i];
            if (!t.Matches(__search.Text))
                continue;

            if (type.Length > 0 && (t.Icon.Length == 0 ? "empty" : t.Icon) != type)
                continue;

            shown.Add(t);
        }

        __shown = shown;
        __list.SetItems(shown);
    }

    private bool __recentBusy;

    private void OnRecentChanged()
    {
        if (__recentBusy || __recent.SelectedIndex < 0)
            return;

        // The recent list holds the templates by name: the one that the row tells.
        string? name = __recent.SelectedItem;
        for (int i = 0; i < __input.Templates.Count; i++)
            if (__input.Templates[i].Name == name)
            {
                __search.Text = "";
                __type.SelectedIndex = 0;
                ApplyFilter();
                __list.Select(__input.Templates[i].Id);
            }
    }

    private void OnTemplateChanged()
    {
        ProjectTemplate? t = __list.SelectedTemplate;
        __subtitle.Text = t == null ? "" : t.Name;
        UpdateButtons();
    }

    ////////// ////////// ////////// ////////// //////////
    // Buttons and pages

    private void UpdateButtons()
    {
        if (__page == 0)
            __next.Enabled = __list.SelectedTemplate != null;
        else
            __next.Enabled = Problem().Length == 0;
    }

    private void OnCancel()
    {
        Close();
        if (Cancelled != null)
            Cancelled();
    }

    private void OnBack()
    {
        if (__page > 0)
            ShowPage(__page - 1);
    }

    private void OnNext()
    {
        if (!__next.Enabled)
            return;

        if (__page == 0)
        {
            PrepareConfigure();
            ShowPage(1);
        }
        else
            Create();
    }

    // The optional page: the small languages and the libraries.
    private void OnMore()
    {
        if (__page != 1 || Problem().Length > 0)
            return;

        PrepareAdditional();
        ShowPage(2);
    }

    ////////// ////////// ////////// ////////// //////////
    // The second page

    // The list of the languages of the sources: the ones that the template offers (the language says which types of project it can finish); the chosen one stays when it is still there.
    private void FillMain(ProjectTemplate? t)
    {
        string chosen = __main.SelectedIndex >= 0 && __main.SelectedIndex < __mainInfo.Count ? __mainInfo[__main.SelectedIndex].Key : "";
        __mainInfo.Clear();
        __main.Clear();
        for (int i = 0; i < __mainAll.Count; i++)
        {
            if (t != null && !ProjectTemplate.Offers(t, __mainAll[i]))
                continue;

            __mainInfo.Add(__mainAll[i]);
            __main.Add(__mainAll[i].Title);
        }

        int at = 0;
        for (int i = 0; i < __mainInfo.Count; i++)
            if (__mainInfo[i].Key == chosen)
                at = i;

        if (__mainInfo.Count > 0)
            __main.SelectedIndex = at;
    }

    private void PrepareConfigure()
    {
        ProjectTemplate t = __list.SelectedTemplate!;
        __subtitle.Text = t.Name;
        FillMain(t);

        if (__location.Text.Length == 0)
            __location.Text = ForDisplay(__input.Location);

        __solution.Clear();
        if (__input.SolutionPath.Length > 0)
            __solution.Add("Add to solution '" + __input.SolutionName + "'");

        __solution.Add("Create new solution");
        __solution.Add("No solution");
        __solution.SelectedIndex = 0;

        if (!__nameEdited || __name.Text.Length == 0)
            SetName(DefaultName(t));

        UpdateInfo();
    }

    private string DefaultName(ProjectTemplate t)
    {
        string baseName = t.Name.Replace(" ", "");
        string loc = __location.Text.Length > 0 ? __location.Text : __input.Location;
        for (int i = 1; i < 1000; i++)
        {
            string name = baseName + i;
            if (!System.IO.Directory.Exists(PathUtil.Normalize(loc) + "/" + name))
                return name;
        }

        return baseName;
    }

    private bool __settingName;

    private void SetName(string name)
    {
        __settingName = true;
        __name.Text = name;
        __settingName = false;
    }

    // The location was chosen (the browse button).
    public void SetLocation(string path)
    {
        __location.Text = ForDisplay(path);
    }

    // The folder as the system writes it (the wizard keeps "/" inside).
    private static string ForDisplay(string path)
    {
        return System.IO.Path.DirectorySeparatorChar == '\\' ? path.Replace('/', '\\') : path;
    }

    private void OnNameChanged()
    {
        if (!__settingName)
            __nameEdited = true;

        OnConfigChanged();
    }

    private void OnConfigChanged()
    {
        if (__page == 1)
            UpdateInfo();
    }

    // What is wrong with the name or the place ("" when nothing).
    private string Problem()
    {
        string error = ProjectCreator.ValidateName(__name.Text);
        if (error.Length > 0)
            return error;

        if (__location.Text.Trim().Length == 0)
            return "The location is empty.";

        if (__mainInfo.Count == 0)
            return "No language can make this type of project.";

        NewProjectOptions o = Options();
        string dir = ProjectCreator.ProjectDirectory(o);
        if (System.IO.Directory.Exists(dir) && (System.IO.Directory.GetFiles(dir).Length > 0 || System.IO.Directory.GetDirectories(dir).Length > 0))
            return "The folder exists and is not empty: " + dir;

        return "";
    }

    // 0: add to the open solution, 1: a new one, 2: none (the first of them is missing when no solution is open).
    private int SolutionChoice()
    {
        int i = __solution.SelectedIndex < 0 ? 0 : __solution.SelectedIndex;
        return __input.SolutionPath.Length > 0 ? i : i + 1;
    }

    private void UpdateInfo()
    {
        NewProjectOptions o = Options();
        __info.Text = "Project will be created in \"" + ProjectCreator.ProjectDirectory(o).Replace("/", "\\") + "\\\"";
        __error.Text = Problem();
        UpdateButtons();
    }

    private NewProjectOptions Options()
    {
        NewProjectOptions o = new NewProjectOptions();
        o.Template = __list.SelectedTemplate!;
        o.Name = __name.Text;
        o.Location = __location.Text;
        int choice = SolutionChoice();
        if (choice == 0)
        {
            o.Solution = __input.SolutionPath;
            o.SolutionFolder = __input.SolutionFolder;
        }
        else if (choice == 1)
            o.CreateSolution = true;

        if (__mainInfo.Count > 0)
            o.Languages.Add(__mainInfo[__main.SelectedIndex < 0 ? 0 : __main.SelectedIndex].Key);
        for (int i = 0; i < __languages.Count; i++)
            if (__languages[i].Checked)
                o.Languages.Add(__languageInfo[i].Key);

        for (int i = 0; i < __libraries.Count; i++)
            if (__libraries[i].Checked && !o.Template.Imports.Contains(__libraryNames[i]))
                o.References.Add(__libraryNames[i]);

        return o;
    }

    ////////// ////////// ////////// ////////// //////////
    // The third page

    private void PrepareAdditional()
    {
        ProjectTemplate t = __list.SelectedTemplate!;
        __subtitle.Text = t.Name;
        __hint.ForeColor = Theme.TextDisabled;

        for (int i = 0; i < __libraries.Count; i++)
        {
            bool fixedByTemplate = t.Imports.Contains(__libraryNames[i]);
            if (fixedByTemplate)
                __libraries[i].Checked = true;

            __libraries[i].Enabled = !fixedByTemplate;
        }

        __hint.Text = "";
        UpdateButtons();
    }

    private void Create()
    {
        ProjectTemplate t = __list.SelectedTemplate!;
        NewProjectResult r = ProjectCreator.Create(Options());
        if (!r.Ok)
        {
            Label where = __page == 1 ? __error : __hint;
            where.Text = r.Error;
            where.ForeColor = Color.FromArgb(222, 62, 56);
            return;
        }

        Result = r;
        __input.RecentTemplates.Add(t.Id);
        __input.Location = PathUtil.Normalize(__location.Text);
        Close();
        if (Created != null)
            Created(r);
    }

    ////////// ////////// ////////// ////////// //////////
    // For the tests and the shell

    public TemplateList Templates => __list;
    public TextBox SearchBox => __search;
    public TextBox NameBox => __name;
    public TextBox LocationBox => __location;
    public ComboBox SolutionBox => __solution;
    public ComboBox TypeBox => __type;
    public Button NextButton => __next;
    public Button BackButton => __back;
    public Button Cancel => __cancel;
    public Label ErrorLabel => __error;
    public Label InfoLabel => __info;
    public Label HintLabel => __hint;
    public Label TitleLabel => __title;
    public ListBox Recent => __recent;
    // The window is smaller than the dialog needs: the bars of the host move the dialog.
    public bool HasVerticalBar => __host != null && __host.HasVerticalBar;
    public bool HasHorizontalBar => __host != null && __host.HasHorizontalBar;
    public ComboBox MainBox => __main;
    public Button MoreButton => __more;
    public int LanguageCount => __languages.Count;
    public CheckBox LanguageBox(int i) => __languages[i];
    public int LibraryCount => __libraries.Count;
    public CheckBox LibraryBox(int i) => __libraries[i];
}


// The ground of a modal dialog: it covers the window, dims what is behind and keeps the dialog in the middle (the size of Visual Studio's one, less when the window is small).
// The dialog is never smaller than the size that its layout needs (MinWidth, MinHeight): when the window is smaller, the dialog is moved by bars at the right and below.
internal class ModalHost : Control
{
    private Control __dialog;
    private ScrollBar __vertical = new ScrollBar(Orientation.Vertical);
    private ScrollBar __horizontal = new ScrollBar(Orientation.Horizontal);

    public int MinWidth = 640;      // in the pixels of the theme at 100 %
    public int MinHeight = 480;

    public ModalHost(Control dialog)
    {
        Focusable = false;
        __dialog = dialog;
        Controls.Add(dialog);
        __vertical.Visible = false;
        __vertical.Focusable = false;
        __vertical.ValueChanged += OnScrolled;
        __horizontal.Visible = false;
        __horizontal.Focusable = false;
        __horizontal.ValueChanged += OnScrolled;
        Controls.Add(__vertical);
        Controls.Add(__horizontal);
    }

    public bool HasVerticalBar => __vertical.Visible;
    public bool HasHorizontalBar => __horizontal.Visible;
    public ScrollBar VerticalBar => __vertical;
    public ScrollBar HorizontalBar => __horizontal;

    public override void OnPaint(Graphics g)
    {
        g.FillRectangle(Color.FromArgb(120, 0, 0, 0), 0, 0, Width, Height);
    }

    private void OnScrolled()
    {
        PlaceDialog();
    }

    private int __dialogW, __dialogH, __viewW, __viewH;

    private void PlaceDialog()
    {
        int x = __viewW > __dialogW ? (__viewW - __dialogW) / 2 : -__horizontal.Value;
        int y = __viewH > __dialogH ? (__viewH - __dialogH) / 2 : -__vertical.Value;
        __dialog.SetBounds(x, y, __dialogW, __dialogH);
    }

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int gap = t.Px(28);
        int w = Math.Max(t.Px(320), Math.Min(Width - 2 * gap, t.Px(1080)));
        int h = Math.Max(t.Px(300), Math.Min(Height - 2 * gap, t.Px(700)));
        w = Math.Max(Math.Min(w, Width), t.Px(MinWidth));
        h = Math.Max(Math.Min(h, Height), t.Px(MinHeight));

        // The bars take room from each other, as the ones of the lists do.
        int bar = t.ScrollBarWidth;
        bool needV = h > Height;
        bool needH = w > Width - (needV ? bar : 0);
        if (needH)
            needV = h > Height - bar;

        __viewW = needV ? Width - bar : Width;
        __viewH = needH ? Height - bar : Height;
        __dialogW = w;
        __dialogH = h;

        __vertical.Visible = needV;
        __horizontal.Visible = needH;
        __vertical.SetBounds(Width - bar, 0, bar, __viewH);
        __horizontal.SetBounds(0, Height - bar, __viewW, bar);
        __vertical.SmallChange = t.Px(40);
        __horizontal.SmallChange = t.Px(40);
        __vertical.SetRange(h, __viewH);
        __horizontal.SetRange(w, __viewW);
        PlaceDialog();
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        bool sideways = (e.Modifiers & Modifiers.Shift) != 0 || !__vertical.Visible;
        if (sideways && __horizontal.Visible)
        {
            __horizontal.Value = __horizontal.Value - e.DeltaY / 120 * __horizontal.SmallChange;
            e.Handled = true;
        }
        else if (__vertical.Visible)
        {
            __vertical.Value = __vertical.Value - e.DeltaY / 120 * __vertical.SmallChange;
            e.Handled = true;
        }
    }
}
