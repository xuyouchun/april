/*
 *  April.Ide.Editor.dll
 *
 *  EditorTabs: the tabs of the open documents, one DocumentView each. It follows the DocumentManager (a document opens: a tab; closes: the tab goes; the active
 *  one is the selected tab) and the other way round (a click on a tab makes its document active). A tab that has a modified document shows a star.
 *
 *  There can be more than one group of tabs: a tab dragged on the side of a group of documents (the compass of the DockHost) makes a new group there, a tab dropped on the
 *  middle of a group goes to it. The first EditorTabs is the one that the owner makes (the DocumentManager is followed by it); the other groups are made by it and share its
 *  state (EditorArea): the views, the group that was used last (where a new document opens) and the host.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using April.Ide.Core;

// A tab: a document seen in a kind of editor (EditorKinds.Code: the text, else a kind that a library adds). A document has one page for each kind that is open.
public class EditorPage
{
    public Document Document;
    public string Kind = "";
    public Control Content;
    public DocumentView? Code;              // the code editor, when the kind is the code

    public EditorPage(Document document, string kind, Control content)
    {
        Document = document;
        Kind = kind;
        Content = content;
        Code = content as DocumentView;
    }
}

// What the groups of tabs share.
internal class EditorArea
{
    public DocumentManager Manager;
    public IdeOptions Options;
    public List<EditorPage> Pages = new List<EditorPage>();
    public EditorPage? Active;
    public string PendingKind = "";
    public List<EditorTabs> Groups = new List<EditorTabs>();
    public EditorTabs Primary;
    public EditorTabs Current;
    public DockHost? Host;
    public bool Hooked;
}

public class EditorTabs : TabControl
{
    private EditorArea __area;
    private bool __syncing;
    private DockGroupNode? __node;

    // The x of the last tab of a document was clicked (or the middle button): the owner closes the document (it may ask to save). Only the first group has the event.
    public event Action<Document> CloseRequested;

    // The tab that is shown changed (another tab, or the same document in another kind). Only the first group has the event.
    public event Action ActivePageChanged;

    // A tab was made (the first group has the event).
    public event Action<EditorPage> PageAdded;

    public EditorTabs(DocumentManager manager, IdeOptions options)
    {
        __area = new EditorArea();
        __area.Manager = manager;
        __area.Options = options;
        __area.Primary = this;
        __area.Current = this;
        __area.Groups.Add(this);

        manager.Opened += OnOpened;
        manager.Closed += OnClosed;
        manager.ActiveChanged += OnActiveChanged;
        Setup();
    }

    // A group that the first one makes.
    private EditorTabs(EditorArea area)
    {
        __area = area;
        area.Groups.Add(this);
        Setup();
    }

    private void Setup()
    {
        this.SelectedIndexChanged += OnSelected;
        this.TabCloseRequested += OnTabCloseRequested;
        this.TabDragStarted += OnDragStarted;
        this.TabDragMoved += OnDragMoved;
        this.TabDragEnded += OnDragEnded;
        this.TabDragCanceled += OnDragCanceled;
        this.ShowCloseButtons = true;

        // The menu of a tab (the right button): where the file is, and its path.
        __tabMenu = new ContextMenu();
        __tabMenu.Opening += OnTabMenuOpening;
        __miReveal = __tabMenu.Add("Open Containing Folder", OnRevealFile);
        __miReveal.Icon = IconKind.Folder;
        __miCopyPath = __tabMenu.Add("Copy Path", OnCopyPath);
        __miCopyPath.Icon = IconKind.Copy;
        ContextMenu = __tabMenu;
    }

    private ContextMenu __tabMenu;
    private MenuItem __miReveal;
    private MenuItem __miCopyPath;

    // The document of the tab that the menu was opened on (null: elsewhere, or a document that is not saved: it has no file).
    private Document? MenuDocument()
    {
        EditorPage? v = PageAt(ContextTab);
        if (v == null || v.Document.IsUntitled || v.Document.Path.Length == 0)
            return null;

        return v.Document;
    }

    private void OnTabMenuOpening()
    {
        // the menu is for a tab: the page under the tabs has none
        __tabMenu.Items.Clear();
        if (ContextTab < 0 || TabAtPointer() < 0)
            return;

        __tabMenu.Items.Add(__miReveal);
        __tabMenu.Items.Add(__miCopyPath);
        bool file = MenuDocument() != null;
        __miReveal.Enabled = file;
        __miCopyPath.Enabled = file;
    }

    private void OnCopyPath()
    {
        Document? d = MenuDocument();
        if (d != null)
            FileActions.CopyPath(d.Path);
    }

    private void OnRevealFile()
    {
        Document? d = MenuDocument();
        if (d != null)
            FileActions.Reveal(d.Path);
    }

    // The group of documents of the layout where the tabs are: the owner gives the host so that the tabs can be dragged to the sides.
    public void Attach(DockHost host)
    {
        __area.Host = host;
        __node = host.Layout.Documents;
        host.DocumentDropped += OnDropped;
        host.Layout.Changed += OnLayoutChanged;
    }

    public int GroupCount => __area.Groups.Count;

    // The tab that is shown (of the active document).
    public EditorPage? ActivePage => __area.Active;

    // The code editor of the active tab; null when the tab is of another kind (a designer): the commands of the text do nothing then.
    public DocumentView? ActiveView
    {
        get
        {
            EditorPage? p = __area.Active;
            return p == null ? null : p.Code;
        }
    }

    // The code editor of the document (null when the document is not open as code).
    public DocumentView? ViewOf(Document d)
    {
        EditorPage? p = PageFor(d, EditorKinds.Code);
        return p == null ? null : p.Code;
    }

    // The tab of the document in the kind.
    public EditorPage? PageFor(Document d, string kind)
    {
        for (int i = 0; i < __area.Pages.Count; i++)
            if (__area.Pages[i].Document == d && __area.Pages[i].Kind == kind)
                return __area.Pages[i];

        return null;
    }

    public List<EditorPage> PagesOf(Document d)
    {
        List<EditorPage> list = new List<EditorPage>();
        for (int i = 0; i < __area.Pages.Count; i++)
            if (__area.Pages[i].Document == d)
                list.Add(__area.Pages[i]);

        return list;
    }

    // The group of tabs that has a tab of the document.
    public EditorTabs? GroupOf(Document d)
    {
        List<EditorPage> list = PagesOf(d);
        return list.Count == 0 ? null : GroupOfPage(list[0]);
    }

    // The text of a tab: the name of the file, and the kind of the editor when it is not the code ("MainForm.form [Design]").
    public string TitleOf(EditorPage p)
    {
        string kind = EditorKinds.TitleOf(p.Kind);
        return p.Document.Title + (kind.Length > 0 ? " [" + kind + "]" : "") + (p.Document.Modified ? "*" : "");
    }

    // The options changed: every view takes them.
    public void ApplyOptions()
    {
        for (int i = 0; i < __area.Pages.Count; i++)
            if (__area.Pages[i].Code != null)
                __area.Pages[i].Code!.ApplyOptions(__area.Options);
    }

    private EditorTabs? GroupOfPage(EditorPage v)
    {
        for (int i = 0; i < __area.Groups.Count; i++)
            if (__area.Groups[i].TabOf(v) != null)
                return __area.Groups[i];

        return null;
    }

    private TabPage? TabOf(EditorPage v)
    {
        for (int i = 0; i < PageCount; i++)
            if (GetPage(i).Controls.Count > 0 && GetPage(i).Controls[0] == v.Content)
                return GetPage(i);

        return null;
    }

    private EditorPage? PageAt(int index)
    {
        if (index < 0 || index >= PageCount || GetPage(index).Controls.Count == 0)
            return null;

        Control c = GetPage(index).Controls[0];
        for (int i = 0; i < __area.Pages.Count; i++)
            if (__area.Pages[i].Content == c)
                return __area.Pages[i];

        return null;
    }

    // The x of a tab: the tab goes; when it was the last one of its document, the owner closes the document (it may ask to save).
    private void OnTabCloseRequested(int index)
    {
        EditorPage? v = PageAt(index);
        if (v == null)
            return;

        if (PagesOf(v.Document).Count > 1)
            ClosePage(v);
        else
            __area.Primary.RaiseClose(v.Document);
    }

    // The tab goes, the document stays (it has other tabs).
    public void ClosePage(EditorPage v)
    {
        EditorTabs? group = GroupOfPage(v);
        TabPage? tab = group == null ? null : group.TabOf(v);
        bool wasActive = __area.Active == v;
        __area.Pages.Remove(v);
        if (group != null && tab != null)
        {
            group.__syncing = true;
            group.Controls.Remove(tab);
            group.__syncing = false;
            group.DropIfEmpty();
        }

        if (wasActive)
        {
            __area.Active = null;
            OnActiveChanged();
        }
    }

    // The tab of the document in the kind is shown (made when the document has none).
    public EditorPage? Show(Document d, string kind)
    {
        EditorPage? p = PageFor(d, kind);
        if (p == null)
            p = AddPage(d, kind);

        if (p == null)
            return null;

        __area.Active = p;
        if (__area.Manager.Active != d)
            __area.Manager.Active = d;
        else
            OnActiveChanged();

        return p;
    }

    // The kind that the tab of the next document that opens has (instead of the default one of its file).
    public string PendingKind
    {
        get => __area.PendingKind;
        set { __area.PendingKind = value; }
    }

    private void RaiseActivePage()
    {
        EditorTabs first = __area.Primary;
        if (first.ActivePageChanged != null)
            first.ActivePageChanged();
    }

    private void RaiseClose(Document d)
    {
        if (CloseRequested != null)
            CloseRequested(d);
    }

    private void OnOpened(Document d)
    {
        string kind = __area.PendingKind;
        __area.PendingKind = "";
        if (kind.Length == 0)
            kind = d.IsUntitled ? EditorKinds.Code : EditorKinds.DefaultFor(d.Path);

        d.Changed += UpdateTitles;
        EditorPage? p = AddPage(d, kind);
        if (p == null && kind != EditorKinds.Code)
            AddPage(d, EditorKinds.Code);
    }

    // A tab for the document in the kind, in the group that was used last.
    private EditorPage? AddPage(Document d, string kind)
    {
        Control content;
        if (kind == EditorKinds.Code)
        {
            DocumentView v = new DocumentView(d, __area.Options);
            v.Dock = System.Forms.Dock.Fill;
            content = v;
        }
        else
        {
            EditorKind? k = EditorKinds.Find(kind);
            if (k == null)
                return null;

            content = k.Create(d);
            content.Dock = System.Forms.Dock.Fill;
        }

        EditorPage p = new EditorPage(d, kind, content);
        __area.Pages.Add(p);

        TabPage page = new TabPage(TitleOf(p));
        page.Icon = kind == EditorKinds.Code ? Icons.ForPath(d.Path, false) : EditorKinds.Find(kind)!.Icon;
        page.Controls.Add(content);
        __area.Current.AddPage(page);
        EditorTabs first = __area.Primary;
        if (first.PageAdded != null)
            first.PageAdded(p);

        return p;
    }

    private void OnClosed(Document d)
    {
        d.Changed -= UpdateTitles;
        List<EditorPage> list = PagesOf(d);
        for (int i = 0; i < list.Count; i++)
        {
            EditorPage v = list[i];
            EditorTabs? group = GroupOfPage(v);
            TabPage? page = group == null ? null : group.TabOf(v);
            __area.Pages.Remove(v);
            if (__area.Active == v)
                __area.Active = null;

            if (group != null && page != null)
            {
                group.__syncing = true;
                group.Controls.Remove(page);
                group.__syncing = false;
                group.DropIfEmpty();
            }
        }
    }

    // The active document changed: its tab is shown (the one that was shown when it is of the document, else the first one it has).
    private void OnActiveChanged()
    {
        Document? d = __area.Manager.Active;
        if (d == null)
        {
            __area.Active = null;
            RaiseActivePage();
            return;
        }

        EditorPage? v = __area.Active;
        if (v == null || v.Document != d)
        {
            List<EditorPage> list = PagesOf(d);
            v = list.Count == 0 ? null : list[0];
        }

        if (v == null)
            return;

        __area.Active = v;
        EditorTabs? group = GroupOfPage(v);
        TabPage? page = group == null ? null : group.TabOf(v);
        if (group == null || page == null)
            return;

        __area.Current = group;
        for (int i = 0; i < group.PageCount; i++)
        {
            if (group.GetPage(i) == page)
            {
                group.__syncing = true;
                group.SelectedIndex = i;
                group.__syncing = false;
                break;
            }
        }

        RaiseActivePage();
    }

    // A click on a tab: the tab and its document are the active ones.
    private void OnSelected()
    {
        if (__syncing)
            return;

        __area.Current = this;
        EditorPage? v = PageAt(SelectedIndex);
        if (v == null)
            return;

        __area.Active = v;
        if (__area.Manager.Active != v.Document)
            __area.Manager.Active = v.Document;
        else
            RaiseActivePage();
    }

    private void UpdateTitles()
    {
        for (int g = 0; g < __area.Groups.Count; g++)
        {
            EditorTabs group = __area.Groups[g];
            for (int i = 0; i < __area.Pages.Count; i++)
            {
                EditorPage p = __area.Pages[i];
                TabPage? page = group.TabOf(p);
                if (page != null)
                {
                    string title = TitleOf(p);
                    if (page.Text != title)
                        page.Text = title;

                    // Saved under another name: the kind of the file may be another.
                    if (p.Kind == EditorKinds.Code)
                    {
                        IconKind kind = Icons.ForPath(p.Document.Path, false);
                        if (!page.HasIcon || page.Icon != kind)
                            page.Icon = kind;
                    }
                }
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // The groups

    public override void LayoutChildren()
    {
        base.LayoutChildren();

        // The focus in an editor of another group: its document is the active one.
        Window? w = Window;
        if (this == __area.Primary && w != null && !__area.Hooked)
        {
            __area.Hooked = true;
            w.FocusChanged += OnFocusChanged;
        }
    }

    private void OnFocusChanged()
    {
        Window? w = Window;
        Control? f = w == null ? null : w.FocusedControl;
        while (f != null)
        {
            EditorPage? v = null;
            for (int i = 0; i < __area.Pages.Count; i++)
                if (__area.Pages[i].Content == f)
                    v = __area.Pages[i];

            if (v != null)
            {
                EditorTabs? group = GroupOfPage(v);
                if (group != null)
                    __area.Current = group;

                bool changed = __area.Active != v;
                __area.Active = v;
                if (__area.Manager.Active != v.Document)
                    __area.Manager.Active = v.Document;
                else if (changed)
                    RaiseActivePage();

                return;
            }

            f = f.Parent;
        }
    }

    // A group that has no tab goes (the first one stays).
    private void DropIfEmpty()
    {
        if (this == __area.Primary || PageCount > 0)
            return;

        __area.Groups.Remove(this);
        if (__area.Current == this)
            __area.Current = __area.Primary;

        if (__area.Host != null && __node != null)
            __area.Host.Layout.RemoveDocumentGroup(__node);
    }

    // A tab of another group, or of this one, goes to this group at the end.
    private void Take(EditorPage v)
    {
        EditorTabs? source = GroupOfPage(v);
        if (source == this)
            return;

        TabPage? page = source == null ? null : source.TabOf(v);
        if (source != null && page != null)
        {
            source.__syncing = true;
            source.Controls.Remove(page);
            source.__syncing = false;
        }

        if (page == null)
            return;

        __syncing = true;
        AddPage(page);
        SelectedIndex = PageCount - 1;
        __syncing = false;

        __area.Current = this;
        __area.Active = v;
        if (__area.Manager.Active != v.Document)
            __area.Manager.Active = v.Document;
        else
            OnActiveChanged();

        if (source != null)
            source.DropIfEmpty();
    }

    private void OnDragStarted(int index, int x, int y)
    {
        EditorPage? v = PageAt(index);
        if (v != null && __area.Host != null)
            __area.Host.BeginDocumentDrag(v, TitleOf(v), PageCount < 2 ? __node : null, x, y);
    }

    private void OnDragMoved(int x, int y)
    {
        if (__area.Host != null)
            __area.Host.MoveDrag(x, y);
    }

    private void OnDragCanceled()
    {
        if (__area.Host != null)
            __area.Host.EndDrag(false);
    }

    private void OnDragEnded(int x, int y)
    {
        if (__area.Host != null)
            __area.Host.EndDrag(true);
    }

    // Only the first group listens (the event of the host is one).
    private void OnDropped(object tag, DockGroupNode node, DockPosition position)
    {
        EditorPage? v = tag as EditorPage;
        EditorTabs? target = node.Document as EditorTabs;
        if (v == null || target == null || __area.Host == null)
            return;

        EditorTabs? source = GroupOfPage(v);
        if (position == DockPosition.Center)
        {
            target.Take(v);
            return;
        }

        // The only tab of a group dropped on the side of its own group: nothing to split.
        if (source == target && target.PageCount < 2)
            return;

        EditorTabs made = new EditorTabs(__area);
        made.__node = __area.Host.Layout.SplitDocument(node, position, made, 0.5f);
        made.Take(v);
    }

    // The layout changed (a new layout was taken): the groups that are not in it any more give their tabs to the first group.
    private void OnLayoutChanged()
    {
        if (__area.Host == null)
            return;

        List<DockGroupNode> nodes = __area.Host.Layout.DocumentGroups();
        for (int i = __area.Groups.Count - 1; i >= 0; i--)
        {
            EditorTabs g = __area.Groups[i];
            // A group that is being made has no node yet.
            if (g == __area.Primary || g.__node == null || nodes.IndexOf(g.__node) >= 0)
                continue;

            __area.Groups.RemoveAt(i);
            if (__area.Current == g)
                __area.Current = __area.Primary;

            while (g.PageCount > 0)
            {
                TabPage page = g.GetPage(0);
                g.__syncing = true;
                g.Controls.Remove(page);
                g.__syncing = false;
                __area.Primary.AddPage(page);
            }
        }
    }
}
