/*
 *  April.DevTools.Controls.dll
 *
 *  FileTreeView: the files and folders of a workspace (a FileNode tree) in a TreeView. Folders are open or closed; a double click or Enter on a file tells the path.
 */

import System;
import System.Forms;
import April.DevTools.Workspace;

using System;
using System.Collections;
using System.Forms;
using April.DevTools.Workspace;

public class FileTreeView : TreeView
{
    public event Action<string> FileActivated;

    public string RootPath { get; private set; }

    // The tree of the root: its children are the top level nodes (the root is not shown); the folders that are open now stay open when the path is the same.
    public void Load(FileNode root)
    {
        List<string> open = new List<string>();
        if (RootPath == root.Path)
            CollectOpen(Nodes, open);

        string? selected = SelectedPath;

        Nodes.Clear();
        RootPath = root.Path;
        for (int i = 0; i < root.Children.Count; i++)
            Nodes.Add(Make(root.Children[i], open));

        if (selected != null)
            Select(selected);
    }

    private static TreeNode Make(FileNode f, List<string> open)
    {
        TreeNode n = new TreeNode(f.Name, f);
        for (int i = 0; i < f.Children.Count; i++)
            n.Add(Make(f.Children[i], open));

        if (f.IsDirectory && open.Contains(f.Path))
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

    // The path of the selected file or folder.
    public string? SelectedPath
    {
        get
        {
            TreeNode? n = SelectedNode;
            FileNode? f = n == null ? null : n.Tag as FileNode;
            return f == null ? null : f.Path;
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

            // A project of the solution view is a node that has files below it, its path is the file of the project.
            if (f.IsDirectory && !f.Path.EndsWith(".project") && !f.Path.EndsWith(".solution"))
                return f.Path;

            int i = f.Path.LastIndexOf('/');
            return i > 0 ? f.Path.Substring(0, i) : RootPath;
        }
    }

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

    protected override void ActivateNode(TreeNode node)
    {
        base.ActivateNode(node);

        FileNode? f = node.Tag as FileNode;
        if (f != null && !f.IsDirectory && FileActivated != null)
            FileActivated(f.Path);
    }
}
