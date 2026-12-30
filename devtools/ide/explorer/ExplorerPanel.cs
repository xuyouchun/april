/*
 *  April.Ide.Explorer.dll
 *
 *  ExplorerPanel: the files of the workspace: a title (the name of the folder) and the file tree. A double click on a file asks to open it.
 */

using System;
using System.Collections;
using System.Forms;
using System.Forms.ToolItems;
using April.DevTools.Controls;
using April.DevTools.Workspace;
using April.Ide.Core;

public class ExplorerPanel : Panel
{
    private Label __title;
    private ToolStrip __bar;
    private ToolItem __solutionItem, __folderItem;
    private TextBox __search;
    private FileTreeView __tree;
    private WorkspaceModel? __workspace;
    private bool __solutionView = true;

    public event Action<string> FileOpenRequested;

    // The items of the menu of the right button: the folder where a new file or folder goes, or the path of the file or folder that the item is about.
    public event Action<string> NewFileRequested;
    public event Action<string> NewItemRequested;           // a new item (from a template) in the folder
    public event Action<string> ExistingItemRequested;      // files that are chosen are put in the folder
    public event Action<string> NewFolderRequested;
    public event Action<string> RenameRequested;
    public event Action<string, string> RenameCommitted;      // the name of a file or a folder was edited in place: the path, the text
    public event Action<string> DeleteRequested;
    public event Action RefreshRequested;

    // The button that goes to the file of the active document in the tree.
    public event Action SyncRequested;

    // The view was changed with the buttons of the panel.
    public event Action SolutionViewChanged;

    public ExplorerPanel()
    {
        __title = new Label("No folder");
        __title.Dock = System.Forms.Dock.Top;

        // The bar: the two views, then the commands (the title is not shown: the tab of the panel tells what it is).
        __bar = new ToolStrip();
        __bar.Dock = System.Forms.Dock.Top;
        __solutionItem = __bar.Add(new ToolButton(IconKind.Solution, "Solution view: the projects and their files", () => { SetViewByUser(true); }));
        __solutionItem.Text = "Solution";
        __solutionItem.ShowIcon = false;
        __folderItem = __bar.Add(new ToolButton(IconKind.Folder, "Folder view: the files as they are on the disk", () => { SetViewByUser(false); }));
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
        __tree.RenameCommitted += (string path, string typed) => { if (RenameCommitted != null) RenameCommitted(path, typed); };
        __tree.RenameNodeRequested += (FileNode node) => { if (CommandRequested != null) CommandRequested("rename", node); };

        Controls.Add(__bar);
        Controls.Add(__search);
        Controls.Add(__tree);
        UpdateViewItems();

        __menu = new ContextMenu();
        __menu.Opening += UpdateMenu;
        __tree.ContextMenu = __menu;
    }

    private ContextMenu __menu;

    // A command of the menu of the right button on a node of the solution (action: build, rebuild, addNewProject, addExistingProject, addSolutionFolder, addNewItem,
    // addExistingItem, addNewDirectory, addReference, removeReference, setStartup, openFolder, copyPath, remove, rename); the shell does it.
    public event Action<string, FileNode> CommandRequested;

    public ContextMenu Menu => __menu;

    private MenuItem Command(MenuItem parent, string text, string action, FileNode node, IconKind icon)
    {
        MenuItem item = parent.Add(new MenuItem(text, () => { if (CommandRequested != null) CommandRequested(action, node); }));
        if (icon != IconKind.AppLogo)
            item.Icon = icon;

        return item;
    }

    private MenuItem AddMenu(MenuItem parent, string text, IconKind icon)
    {
        MenuItem item = parent.Add(new MenuItem(text));
        if (icon != IconKind.AppLogo)
            item.Icon = icon;

        return item;
    }

    // The menu is made again for the node that the right click is on.
    public void UpdateMenu()
    {
        MenuItem root = __menu.Items;
        root.Clear();

        // the menu is about a node: the empty part of the tree has none
        if (!__tree.RightClickOnNode)
            return;

        FileNode? node = __tree.SelectedFileNode;
        NodeKind kind = node == null ? NodeKind.Plain : node.Kind;
        if (node != null && kind != NodeKind.Plain)
        {
            switch (kind)
            {
                case NodeKind.Solution:
                    Command(root, "Build Solution", "build", node, IconKind.Build);
                    Command(root, "Rebuild Solution", "rebuild", node, IconKind.Build);
                    root.AddSeparator();
                    AddMenuOfSolution(root, node, true);
                    root.AddSeparator();
                    Command(root, "Open Folder in File Explorer", "openFolder", node, IconKind.OpenFolder);
                    Command(root, "Copy Full Path", "copyPath", node, IconKind.Copy);
                    root.AddSeparator();
                    Command(root, "Rename...", "rename", node, IconKind.Replace);
                    break;

                case NodeKind.SolutionFolder:
                    AddMenuOfSolution(root, node, true);
                    root.AddSeparator();
                    Command(root, "Remove", "remove", node, IconKind.Close);
                    Command(root, "Rename...", "rename", node, IconKind.Replace);
                    break;

                case NodeKind.Project:
                    Command(root, "Build", "build", node, IconKind.Build);
                    Command(root, "Rebuild", "rebuild", node, IconKind.Build);
                    root.AddSeparator();
                    MenuItem add = AddMenu(root, "Add", IconKind.Plus);
                    Command(add, "New Item...", "addNewItem", node, IconKind.NewFile);
                    Command(add, "Existing Item...", "addExistingItem", node, IconKind.File);
                    Command(add, "New Folder", "addNewDirectory", node, IconKind.Folder);
                    add.AddSeparator();
                    Command(add, "Reference...", "addReference", node, IconKind.ProjectReference);
                    Command(add, "Language...", "addLanguage", node, IconKind.Plus);
                    MenuItem startup = Command(root, "Set as Startup Project", "setStartup", node, IconKind.Run);
                    startup.Enabled = !node.IsStartup;
                    root.AddSeparator();
                    Command(root, "Open Folder in File Explorer", "openFolder", node, IconKind.OpenFolder);
                    Command(root, "Copy Full Path", "copyPath", node, IconKind.Copy);
                    root.AddSeparator();
                    Command(root, "Remove", "remove", node, IconKind.Close);
                    Command(root, "Rename...", "rename", node, IconKind.Replace);
                    break;

                case NodeKind.Dependencies:
                    Command(root, "Add Reference...", "addReference", node, IconKind.ProjectReference);
                    Command(root, "Add Language...", "addLanguage", node, IconKind.Plus);
                    break;

                case NodeKind.LanguageList:
                    Command(root, "Add Language...", "addLanguage", node, IconKind.Plus);
                    break;

                case NodeKind.LanguageItem:
                    Command(root, "Move Up", "moveLanguageUp", node, IconKind.Keyword);
                    Command(root, "Move Down", "moveLanguageDown", node, IconKind.Keyword);
                    root.AddSeparator();
                    Command(root, "Remove", "removeLanguage", node, IconKind.Close);
                    break;

                case NodeKind.ProjectReference:
                case NodeKind.AplReference:
                    Command(root, "Remove", "removeReference", node, IconKind.Close);
                    break;
            }

            return;
        }

        bool folder = __workspace != null;
        bool item = __tree.SelectedPath != null;

        // what the libraries add for the file (the designer of a form: open it as a design or as code)
        string? selected = __tree.SelectedPath;
        if (selected != null && System.IO.File.Exists(selected))
        {
            List<FileMenuItem> extra = FileMenu.ItemsFor(selected);
            for (int i = 0; i < extra.Count; i++)
            {
                AddFileMenuItem(root, extra[i], selected);
            }

            if (extra.Count > 0)
                root.AddSeparator();
        }

        // New File and New Folder are for a folder (or the empty part of the tree), not for a file
        bool onFile = selected != null && System.IO.File.Exists(selected);
        if (!onFile)
        {
            MenuItem newItem = root.Add("New Item...", OnNewItem);
            newItem.Icon = IconKind.NewFile;
            newItem.Enabled = folder;
            MenuItem existing = root.Add("Existing Item...", OnExistingItem);
            existing.Icon = IconKind.File;
            existing.Enabled = folder;
            MenuItem newFolder = root.Add("New Folder...", OnNewFolder);
            newFolder.Icon = IconKind.Folder;
            newFolder.Enabled = folder;
            root.AddSeparator();
        }

        MenuItem rename = root.Add("Rename...", OnRename);
        rename.Icon = IconKind.Replace;
        rename.Enabled = item;
        MenuItem delete = root.Add("Delete", OnDelete);
        delete.Icon = IconKind.Close;
        delete.Enabled = item;
        root.AddSeparator();
        if (node != null && item)
        {
            Command(root, "Copy Full Path", "copyPath", node, IconKind.Copy);
            Command(root, "Open Containing Folder", "openFolder", node, IconKind.OpenFolder);
            root.AddSeparator();
        }

        root.Add("Refresh", OnRefresh).Icon = IconKind.Refresh;
    }

    // An item that a library adds for the file; one that has children is a submenu.
    private void AddFileMenuItem(MenuItem parent, FileMenuItem add, string file)
    {
        if (add.Children.Count > 0)
        {
            MenuItem sub = AddMenu(parent, add.Text, add.Icon);
            for (int i = 0; i < add.Children.Count; i++)
                AddFileMenuItem(sub, add.Children[i], file);

            return;
        }

        MenuItem made = parent.Add(add.Text, () => { add.Run(file); });
        made.Icon = add.Icon;
    }

    private void AddMenuOfSolution(MenuItem root, FileNode node, bool folders)
    {
        MenuItem add = AddMenu(root, "Add", IconKind.Plus);
        Command(add, "New Project...", "addNewProject", node, IconKind.Project);
        Command(add, "Existing Project...", "addExistingProject", node, IconKind.OpenFolder);
        add.AddSeparator();
        Command(add, "New Solution Folder", "addSolutionFolder", node, IconKind.Folder);
    }

    private void OnNewItem()
    {
        if (NewItemRequested != null)
            NewItemRequested(__tree.SelectedDirectory);
    }

    private void OnExistingItem()
    {
        if (ExistingItemRequested != null)
            ExistingItemRequested(__tree.SelectedDirectory);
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
        // the name is edited where it is (F2 does the same)
        if (__tree.BeginRename())
            return;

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
