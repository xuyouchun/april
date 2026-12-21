/*
 *  April.Ide.Editor.dll
 *
 *  EditorTabs: the tabs of the open documents, one DocumentView each. It follows the DocumentManager (a document opens: a tab; closes: the tab goes; the active
 *  one is the selected tab) and the other way round (a click on a tab makes its document active). A tab that has a modified document shows a star.
 */

using System;
using System.Collections;
using System.Forms;
using April.Ide.Core;

public class EditorTabs : TabControl
{
    private DocumentManager __manager;
    private IdeOptions __options;
    private List<DocumentView> __views = new List<DocumentView>();
    private bool __syncing;

    // The x of a tab was clicked (or the middle button): the owner closes the document (it may ask to save).
    public event Action<Document> CloseRequested;

    public EditorTabs(DocumentManager manager, IdeOptions options)
    {
        __manager = manager;
        __options = options;

        manager.Opened += OnOpened;
        manager.Closed += OnClosed;
        manager.ActiveChanged += OnActiveChanged;
        this.SelectedIndexChanged += OnSelected;
        this.TabCloseRequested += OnTabCloseRequested;
        this.ShowCloseButtons = true;
    }

    private void OnTabCloseRequested(int index)
    {
        if (index < 0 || index >= PageCount || GetPage(index).Controls.Count == 0 || CloseRequested == null)
            return;

        DocumentView? v = GetPage(index).Controls[0] as DocumentView;
        if (v != null)
            CloseRequested(v.Document);
    }

    public DocumentView? ActiveView
    {
        get
        {
            Document? d = __manager.Active;
            return d == null ? null : ViewOf(d);
        }
    }

    public DocumentView? ViewOf(Document d)
    {
        for (int i = 0; i < __views.Count; i++)
            if (__views[i].Document == d)
                return __views[i];

        return null;
    }

    public string TitleOf(Document d)
    {
        return d.Title + (d.Modified ? "*" : "");
    }

    // The options changed: every view takes them.
    public void ApplyOptions()
    {
        for (int i = 0; i < __views.Count; i++)
            __views[i].ApplyOptions(__options);
    }

    private TabPage? PageOf(DocumentView v)
    {
        for (int i = 0; i < PageCount; i++)
            if (GetPage(i).Controls.Count > 0 && GetPage(i).Controls[0] == v)
                return GetPage(i);

        return null;
    }

    private void OnOpened(Document d)
    {
        DocumentView v = new DocumentView(d, __options);
        v.Dock = System.Forms.Dock.Fill;
        __views.Add(v);

        TabPage page = new TabPage(TitleOf(d));
        page.Icon = Icons.ForPath(d.Path, false);
        page.Controls.Add(v);
        AddPage(page);

        d.Changed += UpdateTitles;
    }

    private void OnClosed(Document d)
    {
        DocumentView? v = ViewOf(d);
        if (v == null)
            return;

        d.Changed -= UpdateTitles;
        TabPage? page = PageOf(v);
        __views.Remove(v);
        if (page != null)
        {
            __syncing = true;
            Controls.Remove(page);
            __syncing = false;
        }
    }

    private void OnActiveChanged()
    {
        DocumentView? v = ActiveView;
        if (v == null)
            return;

        TabPage? page = PageOf(v);
        if (page == null)
            return;

        for (int i = 0; i < PageCount; i++)
        {
            if (GetPage(i) == page)
            {
                __syncing = true;
                SelectedIndex = i;
                __syncing = false;
                break;
            }
        }
    }

    // A click on a tab: the document of it is the active one.
    private void OnSelected()
    {
        if (__syncing)
            return;

        TabPage? page = SelectedPage;
        if (page == null || page.Controls.Count == 0)
            return;

        DocumentView? v = page.Controls[0] as DocumentView;
        if (v != null && __manager.Active != v.Document)
            __manager.Active = v.Document;
    }

    private void UpdateTitles()
    {
        for (int i = 0; i < __views.Count; i++)
        {
            TabPage? page = PageOf(__views[i]);
            if (page != null)
            {
                string title = TitleOf(__views[i].Document);
                if (page.Text != title)
                    page.Text = title;

                // Saved under another name: the kind of the file may be another.
                IconKind kind = Icons.ForPath(__views[i].Document.Path, false);
                if (!page.HasIcon || page.Icon != kind)
                    page.Icon = kind;
            }
        }
    }
}
