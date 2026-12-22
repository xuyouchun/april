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

// What the groups of tabs share.
internal class EditorArea
{
    public DocumentManager Manager;
    public IdeOptions Options;
    public List<DocumentView> Views = new List<DocumentView>();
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

    // The x of a tab was clicked (or the middle button): the owner closes the document (it may ask to save). Only the first group has the event.
    public event Action<Document> CloseRequested;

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
        DocumentView? v = ViewAt(ContextTab);
        if (v == null || v.Document.IsUntitled || v.Document.Path.Length == 0)
            return null;

        return v.Document;
    }

    private void OnTabMenuOpening()
    {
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

    public DocumentView? ActiveView
    {
        get
        {
            Document? d = __area.Manager.Active;
            return d == null ? null : ViewOf(d);
        }
    }

    public DocumentView? ViewOf(Document d)
    {
        for (int i = 0; i < __area.Views.Count; i++)
            if (__area.Views[i].Document == d)
                return __area.Views[i];

        return null;
    }

    // The group of tabs that has the view of the document.
    public EditorTabs? GroupOf(Document d)
    {
        DocumentView? v = ViewOf(d);
        return v == null ? null : GroupOfView(v);
    }

    public string TitleOf(Document d)
    {
        return d.Title + (d.Modified ? "*" : "");
    }

    // The options changed: every view takes them.
    public void ApplyOptions()
    {
        for (int i = 0; i < __area.Views.Count; i++)
            __area.Views[i].ApplyOptions(__area.Options);
    }

    private EditorTabs? GroupOfView(DocumentView v)
    {
        for (int i = 0; i < __area.Groups.Count; i++)
            if (__area.Groups[i].PageOf(v) != null)
                return __area.Groups[i];

        return null;
    }

    private TabPage? PageOf(DocumentView v)
    {
        for (int i = 0; i < PageCount; i++)
            if (GetPage(i).Controls.Count > 0 && GetPage(i).Controls[0] == v)
                return GetPage(i);

        return null;
    }

    private DocumentView? ViewAt(int index)
    {
        if (index < 0 || index >= PageCount || GetPage(index).Controls.Count == 0)
            return null;

        return GetPage(index).Controls[0] as DocumentView;
    }

    private void OnTabCloseRequested(int index)
    {
        DocumentView? v = ViewAt(index);
        if (v != null)
            __area.Primary.RaiseClose(v.Document);
    }

    private void RaiseClose(Document d)
    {
        if (CloseRequested != null)
            CloseRequested(d);
    }

    private void OnOpened(Document d)
    {
        DocumentView v = new DocumentView(d, __area.Options);
        v.Dock = System.Forms.Dock.Fill;
        __area.Views.Add(v);

        TabPage page = new TabPage(TitleOf(d));
        page.Icon = Icons.ForPath(d.Path, false);
        page.Controls.Add(v);
        __area.Current.AddPage(page);

        d.Changed += UpdateTitles;
    }

    private void OnClosed(Document d)
    {
        DocumentView? v = ViewOf(d);
        if (v == null)
            return;

        d.Changed -= UpdateTitles;
        EditorTabs? group = GroupOfView(v);
        TabPage? page = group == null ? null : group.PageOf(v);
        __area.Views.Remove(v);
        if (group != null && page != null)
        {
            group.__syncing = true;
            group.Controls.Remove(page);
            group.__syncing = false;
            group.DropIfEmpty();
        }
    }

    private void OnActiveChanged()
    {
        DocumentView? v = ActiveView;
        if (v == null)
            return;

        EditorTabs? group = GroupOfView(v);
        TabPage? page = group == null ? null : group.PageOf(v);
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
    }

    // A click on a tab: the document of it is the active one.
    private void OnSelected()
    {
        if (__syncing)
            return;

        __area.Current = this;
        DocumentView? v = ViewAt(SelectedIndex);
        if (v != null && __area.Manager.Active != v.Document)
            __area.Manager.Active = v.Document;
    }

    private void UpdateTitles()
    {
        for (int g = 0; g < __area.Groups.Count; g++)
        {
            EditorTabs group = __area.Groups[g];
            for (int i = 0; i < __area.Views.Count; i++)
            {
                TabPage? page = group.PageOf(__area.Views[i]);
                if (page != null)
                {
                    string title = TitleOf(__area.Views[i].Document);
                    if (page.Text != title)
                        page.Text = title;

                    // Saved under another name: the kind of the file may be another.
                    IconKind kind = Icons.ForPath(__area.Views[i].Document.Path, false);
                    if (!page.HasIcon || page.Icon != kind)
                        page.Icon = kind;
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
            DocumentView? v = f as DocumentView;
            if (v != null)
            {
                EditorTabs? group = GroupOfView(v);
                if (group != null)
                    __area.Current = group;

                if (__area.Manager.Active != v.Document)
                    __area.Manager.Active = v.Document;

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
    private void Take(DocumentView v)
    {
        EditorTabs? source = GroupOfView(v);
        if (source == this)
            return;

        TabPage? page = source == null ? null : source.PageOf(v);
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
        if (__area.Manager.Active != v.Document)
            __area.Manager.Active = v.Document;
        else
            OnActiveChanged();

        if (source != null)
            source.DropIfEmpty();
    }

    private void OnDragStarted(int index, int x, int y)
    {
        DocumentView? v = ViewAt(index);
        if (v != null && __area.Host != null)
            __area.Host.BeginDocumentDrag(v, TitleOf(v.Document), PageCount < 2 ? __node : null, x, y);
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
        DocumentView? v = tag as DocumentView;
        EditorTabs? target = node.Document as EditorTabs;
        if (v == null || target == null || __area.Host == null)
            return;

        EditorTabs? source = GroupOfView(v);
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
                DocumentView? v = g.ViewAt(0);
                TabPage page = g.GetPage(0);
                g.__syncing = true;
                g.Controls.Remove(page);
                g.__syncing = false;
                __area.Primary.AddPage(page);
            }
        }
    }
}
