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

    private MenuItem __miNewFile, __miNewFolder, __miRename, __miDelete;

    public ExplorerPanel()
    {
        __title = new Label("No folder");
        __title.Dock = System.Forms.Dock.Top;

        __tree = new FileTreeView();
        __tree.Dock = System.Forms.Dock.Fill;
        __tree.FileActivated += OnFileActivated;

        Controls.Add(__title);
        Controls.Add(__tree);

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

    private void Show()
    {
        if (__workspace == null)
            return;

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
