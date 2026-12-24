/*
 *  April.Ide.Explorer.dll
 *
 *  ExplorerPanel: the files of the workspace: a title (the name of the folder) and the file tree. A double click on a file asks to open it.
 */

using System;
using System.Forms;
using April.DevTools.Controls;
using April.Ide.Core;

public class ExplorerPanel : Panel
{
    private Label __title;
    private ToolBar __bar;
    private ToolItem __solutionItem, __folderItem;
    private TextBox __search;
    private FileTreeView __tree;
    private WorkspaceModel? __workspace;
    private bool __solutionView = true;

    public event Action<string> FileOpenRequested;

    // The items of the menu of the right button: the folder where a new file or folder goes, or the path of the file or folder that the item is about.
    public event Action<string> NewFileRequested;
    public event Action<string> NewFolderRequested;
    public event Action<string> RenameRequested;
    public event Action<string> DeleteRequested;
    public event Action RefreshRequested;

    // The button that goes to the file of the active document in the tree.
    public event Action SyncRequested;

    // The view was changed with the buttons of the panel.
    public event Action SolutionViewChanged;

    private MenuItem __miNewFile, __miNewFolder, __miRename, __miDelete;

    public ExplorerPanel()
    {
        __title = new Label("No folder");
        __title.Dock = System.Forms.Dock.Top;

        // The bar: the two views, then the commands (the title is not shown: the tab of the panel tells what it is).
        __bar = new ToolBar();
        __bar.Dock = System.Forms.Dock.Top;
        __solutionItem = __bar.Add(new ToolItem(IconKind.Solution, "Solution view: the projects and their files", () => { SetViewByUser(true); }));
        __solutionItem.Text = "Solution";
        __solutionItem.ShowIcon = false;
        __folderItem = __bar.Add(new ToolItem(IconKind.Folder, "Folder view: the files as they are on the disk", () => { SetViewByUser(false); }));
        __folderItem.Text = "File System";
        __folderItem.ShowIcon = false;
        __bar.AddSeparator();
        __bar.Add(IconKind.Refresh, "Refresh", OnRefresh);
        __bar.Add(IconKind.CollapseAll, "Collapse All", () => { __tree.CollapseAll(); });
        __bar.Add(IconKind.Locate, "Show the file of the active document", () => { if (SyncRequested != null) SyncRequested(); });

        __search = new TextBox();
        __search.Dock = System.Forms.Dock.Top;
        __search.Placeholder = "Search Explorer";
        __search.TextChanged += () => { __tree.Filter = __search.Text; };

        __tree = new FileTreeView();
        __tree.Dock = System.Forms.Dock.Fill;
        __tree.FileActivated += OnFileActivated;

        Controls.Add(__bar);
        Controls.Add(__search);
        Controls.Add(__tree);
        UpdateViewItems();

        ContextMenu menu = new ContextMenu();
        __miNewFile = menu.Add("New File...", OnNewFile);
        __miNewFile.Icon = IconKind.NewFile;
        __miNewFolder = menu.Add("New Folder...", OnNewFolder);
        __miNewFolder.Icon = IconKind.Folder;
        menu.AddSeparator();
        __miRename = menu.Add("Rename...", OnRename);
        __miRename.Icon = IconKind.Replace;
        __miDelete = menu.Add("Delete", OnDelete);
        __miDelete.Icon = IconKind.Close;
        menu.AddSeparator();
        menu.Add("Refresh", OnRefresh).Icon = IconKind.Refresh;
        menu.Opening += UpdateMenu;
        __tree.ContextMenu = menu;
    }

    private void UpdateMenu()
    {
        bool folder = __workspace != null;
        bool item = __tree.SelectedPath != null;
        __miNewFile.Enabled = folder;
        __miNewFolder.Enabled = folder;
        __miRename.Enabled = item;
        __miDelete.Enabled = item;
    }

    private void OnNewFile()
    {
        if (NewFileRequested != null)
            NewFileRequested(__tree.SelectedDirectory);
    }

    private void OnNewFolder()
    {
        if (NewFolderRequested != null)
            NewFolderRequested(__tree.SelectedDirectory);
    }

    private void OnRename()
    {
        string? p = __tree.SelectedPath;
        if (p != null && RenameRequested != null)
            RenameRequested(p);
    }

    private void OnDelete()
    {
        string? p = __tree.SelectedPath;
        if (p != null && DeleteRequested != null)
            DeleteRequested(p);
    }

    private void OnRefresh()
    {
        if (RefreshRequested != null)
            RefreshRequested();
        else
            Refresh();
    }

    public FileTreeView Tree => __tree;

    public WorkspaceModel? Workspace => __workspace;

    public string Title => __title.Text;

    // The tree shows the solution: the projects and their files (when the folder has projects); false: the folders as they are on the disk.
    public bool SolutionView
    {
        get => __solutionView;
        set
        {
            if (__solutionView != value)
            {
                __solutionView = value;
                Show();
                UpdateViewItems();
            }
        }
    }

    // Whether the tree shows the projects now.
    public bool ShowsSolution => __solutionView && __workspace != null && __workspace.ProjectPaths.Count > 0;

    public void Load(WorkspaceModel workspace)
    {
        __workspace = workspace;
        Show();
    }

    private void SetViewByUser(bool solution)
    {
        if (__solutionView == solution)
            return;

        SolutionView = solution;
        if (SolutionViewChanged != null)
            SolutionViewChanged();
    }

    // The item of the view that is on has a frame (a folder without projects only has the folder view).
    private void UpdateViewItems()
    {
        bool solution = ShowsSolution;
        __solutionItem.Checked = solution;
        __folderItem.Checked = !solution;
    }

    // Selects the file in the tree (the nodes above it are opened); false when it is not there.
    public bool Reveal(string path)
    {
        return __tree.Select(path);
    }

    private void Show()
    {
        if (__workspace == null)
            return;

        __tree.ShowRoot = ShowsSolution;
        UpdateViewItems();
        __title.Text = ShowsSolution ? __workspace.Name + " (solution)" : __workspace.Name;
        __tree.Load(ShowsSolution ? __workspace.SolutionTree() : __workspace.Tree);
    }

    // Scans the folder again; the open folders and the selection stay.
    public void Refresh()
    {
        if (__workspace == null)
            return;

        __workspace.Refresh();
        Show();
    }

    public void Clear()
    {
        __workspace = null;
        __title.Text = "No folder";
        __tree.Nodes.Clear();
    }

    private void OnFileActivated(string path)
    {
        if (FileOpenRequested != null)
            FileOpenRequested(path);
    }
}
