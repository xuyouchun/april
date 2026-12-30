/*
 *  April.DevTools.Controls.dll
 *
 *  FileTreeView: the files and folders of a workspace (a FileNode tree) in a TreeView. Folders are open or closed; a double click or Enter on a file tells the path.
 */

using System;
using System.Collections;
using System.Forms;
using System.Forms.Platform;
using April.DevTools.Workspace;

public class FileTreeView : TreeView
{
    // The name of a file or a folder was edited in place (F2): the path and the text that was typed. The owner renames (the files that go with it, the projects).
    public event Action<string, string> RenameCommitted;

    // F2 on a node that is not a file or a folder (a project, the solution): the owner renames it its own way.
    public event Action<FileNode> RenameNodeRequested;

    public FileTreeView()
    {
        LabelEdit = true;
        NodeRenamed += OnNodeRenamed;
    }

    // The name of the selected file or folder is edited in place: the stem is selected, the extension (what the files that go with it end with) is not.
    public bool BeginRename()
    {
        TreeNode? node = SelectedNode;
        FileNode? f = node == null ? null : node.Tag as FileNode;
        if (node == null || f == null)
            return false;

        if (f.Kind != NodeKind.Plain)
        {
            if (RenameNodeRequested != null)
                RenameNodeRequested(f);

            return true;
        }

        if (!BeginEdit(node))
            return false;

        EditBox.Select(0, f.IsDirectory ? node.Text.Length : Math.Min(node.Text.Length, FileFamily.StemLengthOf(f.Path)));
        return true;
    }

    private void OnNodeRenamed(TreeNode node)
    {
        FileNode? f = node.Tag as FileNode;
        if (f == null)
            return;

        // the tree shows the new names when the owner has made them (it is built again)
        string typed = node.Text;
        node.Text = f.Name;
        if (RenameCommitted != null)
            RenameCommitted(f.Path, typed);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.F2 && !IsEditing)
        {
            BeginRename();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
    public event Action<string> FileActivated;

    // Whether the file is what the editor shows now (the owner knows: the designer of a form, the code of a file). A double click on it does not open it again.
    public Func<bool, string> IsCurrentEditor = (string path) => false;

    public string RootPath { get; private set; }

    private FileNode? __source;
    private string __filter = "";
    private List<string> __openBeforeFilter = new List<string>();

    // The root is shown as the top node (the solution), else its children are the top level nodes.
    public bool ShowRoot { get; set; }

    // The text that the names must have (case is not told); the nodes that do not match, and have no matching node below them, are not shown. The matches are shown opened.
    public string Filter
    {
        get => __filter;
        set
        {
            string f = value.ToLower();
            if (f == __filter)
                return;

            string? selected = SelectedPath;
            if (__filter.Length == 0)
            {
                __openBeforeFilter.Clear();
                CollectOpen(Nodes, __openBeforeFilter);
            }

            __filter = f;
            if (__source != null)
                Fill(__filter.Length == 0 ? __openBeforeFilter : new List<string>());

            if (selected != null)
                Select(selected);
        }
    }

    // The paths of the nodes that are open now (what a view keeps for the next time).
    public List<string> OpenPaths()
    {
        List<string> open = new List<string>();
        if (__filter.Length > 0)
            open.AddRange(__openBeforeFilter);
        else
            CollectOpen(Nodes, open);

        return open;
    }

    // The nodes that the next Load of another root shows open (kept from an earlier session); used once.
    public List<string>? InitialOpen;

    // The tree of the root; the folders that are open now stay open when the path is the same.
    public void Load(FileNode root)
    {
        List<string> open = new List<string>();
        if (InitialOpen != null)
        {
            open = InitialOpen;
        }
        else if (RootPath == root.Path)
        {
            if (__filter.Length > 0)
                open = __openBeforeFilter;
            else
                CollectOpen(Nodes, open);
        }

        InitialOpen = null;

        string? selected = SelectedPath;
        __source = root;
        RootPath = root.Path;
        if (__filter.Length > 0)
            __openBeforeFilter = open;

        Fill(__filter.Length > 0 ? new List<string>() : open);

        if (selected != null)
            Select(selected);
    }

    private void Fill(List<string> open)
    {
        Nodes.Clear();
        FileNode root = __source;
        if (ShowRoot)
        {
            TreeNode? top = Make(root, open);
            if (top != null)
                Nodes.Add(top);

            return;
        }

        for (int i = 0; i < root.Children.Count; i++)
        {
            TreeNode? n = Make(root.Children[i], open);
            if (n != null)
                Nodes.Add(n);
        }
    }

    public static IconKind IconOf(FileNode f)
    {
        switch (f.Kind)
        {
            case NodeKind.Solution: return IconKind.Solution;
            case NodeKind.SolutionFolder: return IconKind.Folder;
            case NodeKind.Dependencies: return IconKind.Dependencies;
            case NodeKind.ProjectReference: return LanguageProject(f.Language);
            case NodeKind.AplReference: return IconKind.FileApl;
            case NodeKind.LanguageList: return IconKind.Dependencies;
            case NodeKind.LanguageItem: return IconKind.FileText;
            case NodeKind.Project: return LanguageProject(f.Language);
        }

        return Icons.ForPath(f.Path, f.IsDirectory);
    }

    // The icon of a project of a language ("c" is C# and its family).
    private static IconKind LanguageProject(string language)
    {
        switch (language.ToLower())
        {
            case "c": case "cs": case "csharp": return IconKind.ProjectCs;
            case "vb": case "visualbasic": return IconKind.ProjectVb;
        }

        return IconKind.Project;
    }

    // The node of f (and below); null when a filter is on and nothing of it matches.
    private TreeNode? Make(FileNode f, List<string> open)
    {
        TreeNode n = new TreeNode(f.Text, f);
        n.Icon = f.Kind == NodeKind.ProjectReference ? IconKind.ProjectReference : IconOf(f);
        n.Bold = f.IsStartup;
        for (int i = 0; i < f.Children.Count; i++)
        {
            TreeNode? c = Make(f.Children[i], open);
            if (c != null)
                n.Add(c);
        }

        if (__filter.Length > 0)
        {
            if (n.Count == 0 && !f.Text.ToLower().Contains(__filter))
                return null;

            n.Expanded = n.Count > 0;
        }
        else if (f.Kind == NodeKind.Solution || ((f.IsDirectory || f.Children.Count > 0) && open.Contains(f.Path)))
            n.Expanded = true;

        return n;
    }

    private static void CollectOpen(TreeNode parent, List<string> open)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            TreeNode n = parent[i];
            FileNode? f = n.Tag as FileNode;
            if (f != null && n.Expanded)
                open.Add(f.Path);

            CollectOpen(n, open);
        }
    }

    // The node of the selection (a file, a folder, or a node of the solution view).
    public FileNode? SelectedFileNode
    {
        get
        {
            TreeNode? n = SelectedNode;
            return n == null ? null : n.Tag as FileNode;
        }
    }

    // The path of the selected file or folder.
    public string? SelectedPath
    {
        get
        {
            TreeNode? n = SelectedNode;
            FileNode? f = n == null ? null : n.Tag as FileNode;
            if (f == null || !IsOnDisk(f))
                return null;

            return f.Path;
        }
    }

    // The folder of the selection (the selected folder, or the one of the selected file); the root when nothing is selected.
    public string SelectedDirectory
    {
        get
        {
            TreeNode? n = SelectedNode;
            FileNode? f = n == null ? null : n.Tag as FileNode;
            if (f == null)
                return RootPath;

            // The nodes that are not files: the directory of the solution or of the project that they belong to.
            if (!IsOnDisk(f) || f.Kind == NodeKind.Solution)
            {
                int h = f.Path.IndexOf('#');
                string real = h >= 0 ? f.Path.Substring(0, h) : f.Path;
                int k = real.LastIndexOf('/');
                return k > 0 ? real.Substring(0, k) : RootPath;
            }

            // A project of the solution view is a node that has files below it, its path is the file of the project.
            if (f.IsDirectory && !f.Path.EndsWith(".project") && !f.Path.EndsWith(".solution"))
                return f.Path;

            int i = f.Path.LastIndexOf('/');
            return i > 0 ? f.Path.Substring(0, i) : RootPath;
        }
    }

    // Closes all the nodes (the solution stays open).
    public void CollapseAll()
    {
        CollapseUnder(Nodes);
    }

    private static void CollapseUnder(TreeNode parent)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            TreeNode n = parent[i];
            FileNode? f = n.Tag as FileNode;
            CollapseUnder(n);
            n.Expanded = f != null && f.Kind == NodeKind.Solution;
        }
    }

    // Whether the node is a file or folder (the solution and the projects are files too); the others are made up by the view.
    private static bool IsOnDisk(FileNode f) => f.Kind == NodeKind.Plain || f.Kind == NodeKind.Project || f.Kind == NodeKind.Solution;

    // Selects the node of the path (its parents are opened); false when there is none.
    public bool Select(string path)
    {
        TreeNode? n = Find(Nodes, PathUtil.Normalize(path));
        if (n == null)
            return false;

        SelectedNode = n;
        return true;
    }

    private static TreeNode? Find(TreeNode parent, string path)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            TreeNode n = parent[i];
            FileNode? f = n.Tag as FileNode;
            if (f != null && string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase))
                return n;

            TreeNode? found = Find(n, path);
            if (found != null)
                return found;
        }

        return null;
    }

    // A file that has files below it (a form): the double click opens it; when it is open and shown already, it opens or closes the files below it. A folder opens or closes.
    protected override bool ToggleOnDoubleClick(TreeNode node)
    {
        FileNode? f = node.Tag as FileNode;
        if (f != null && f.Kind == NodeKind.Plain && !f.IsDirectory)
            return IsCurrentEditor(f.Path);

        return true;
    }

    protected override void ActivateNode(TreeNode node)
    {
        base.ActivateNode(node);

        FileNode? f = node.Tag as FileNode;
        if (f == null)
            return;

        // A project reference goes to the project.
        if (f.Kind == NodeKind.ProjectReference)
        {
            Select(f.Target);
            return;
        }

        // a file that is shown already stays as it is
        if (f.Kind == NodeKind.Plain && !f.IsDirectory && FileActivated != null && !IsCurrentEditor(f.Path))
            FileActivated(f.Path);
    }
}
