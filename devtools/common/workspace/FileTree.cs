/*
 *  April.DevTools.Workspace.dll
 *
 *  FileNode / FileTree: the files and folders under a root as a tree (folders first, then the files, both by name).
 */

using System;
using System.Collections;
using System.IO;

// What a node of the solution view is. The ones other than Plain are not files of the disk (Path is made up to tell the nodes apart), except the project.
public enum NodeKind
{
    Plain,                  // a file or a folder of the disk
    Solution,               // the solution (the root of the solution view)
    SolutionFolder,         // a group of projects
    Project,                // Path is the project file
    Dependencies,           // the references of a project
    ProjectReference,       // Target is the project file
    AplReference,           // an assembly (Target is its file when it is found, else "")
    LanguageList,           // the languages of a project (<languages>), in Dependencies
    LanguageItem,           // one of them (its name is the Name of the node)
}

public class FileNode
{
    public string Name;
    public string Path;                 // the full path, with "/"
    public bool IsDirectory;
    public List<FileNode> Children = new List<FileNode>();

    public NodeKind Kind = NodeKind.Plain;
    public string? Label;               // shown in place of Name
    public string Language = "";        // of a project: "c", "vb" ...
    public string Target = "";          // of a reference
    public bool IsStartup;              // the project that run and debug start (bold)

    public string Text => Label == null ? Name : Label;

    public FileNode(string name, string path, bool isDirectory)
    {
        Name = name;
        Path = path;
        IsDirectory = isDirectory;
    }

    // The number of the nodes of this one and below.
    public int Count
    {
        get
        {
            int n = 1;
            for (int i = 0; i < Children.Count; i++)
                n += Children[i].Count;

            return n;
        }
    }

    public FileNode? Find(string path)
    {
        string p = PathUtil.Normalize(path);
        if (string.Equals(Path, p, StringComparison.OrdinalIgnoreCase))
            return this;

        for (int i = 0; i < Children.Count; i++)
        {
            FileNode? f = Children[i].Find(p);
            if (f != null)
                return f;
        }

        return null;
    }
}

public static class FileTree
{
    // The names that are not shown: build outputs, version control, caches.
    public static bool IsIgnored(string name, bool isDirectory)
    {
        if (name.StartsWith("."))
            return true;

        if (isDirectory)
            return name == "obj" || name == "bin" || name == "node_modules" || name == "__pycache__";

        return false;
    }

    // The tree of the root directory; maxDepth limits how deep it goes (the folders below are empty then).
    public static FileNode Scan(string root, int maxDepth)
    {
        string r = PathUtil.Normalize(System.IO.Path.GetFullPath(root));
        FileNode node = new FileNode(Name(r), r, true);
        Fill(node, maxDepth);
        return node;
    }

    // Reads the children of a directory node again (one level).
    public static void Reload(FileNode directory)
    {
        directory.Children.Clear();
        Fill(directory, 1);
    }

    private static string Name(string path)
    {
        int i = path.LastIndexOf('/');
        return i < 0 || i == path.Length - 1 ? path : path.Substring(i + 1);
    }

    private static void Fill(FileNode node, int depth)
    {
        if (depth <= 0)
            return;

        string[] dirs;
        string[] files;
        try
        {
            dirs = Directory.GetDirectories(node.Path);
            files = Directory.GetFiles(node.Path);
        }
        catch (Exception)
        {
            return;
        }

        List<FileNode> ds = Make(dirs, true);
        List<FileNode> fs = Make(files, false);
        for (int i = 0; i < ds.Count; i++)
        {
            node.Children.Add(ds[i]);
            Fill(ds[i], depth - 1);
        }

        for (int i = 0; i < fs.Count; i++)
            node.Children.Add(fs[i]);
    }

    private static List<FileNode> Make(string[] paths, bool isDirectory)
    {
        List<FileNode> r = new List<FileNode>();
        for (int i = 0; i < paths.Length; i++)
        {
            string p = PathUtil.Normalize(paths[i]);
            string name = Name(p);
            if (!IsIgnored(name, isDirectory))
                r.Add(new FileNode(name, p, isDirectory));
        }

        r.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return r;
    }
}
