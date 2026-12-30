/*
 *  April.DevTools.Workspace.dll
 *
 *  SolutionTree: the view of a solution: the solution, its projects, and the files of each project (the patterns of the project file are expanded) in the folders that
 *  they are in. The nodes are FileNodes: a project is a node whose Path is the project file.
 */

using System;
using System.Collections;
using System.IO;

public static class SolutionTree
{
    // Whether the name matches the pattern (* is any text, ? is a character); case is not told.
    public static bool Match(string name, string pattern)
    {
        return Match(name, 0, pattern, 0);
    }

    private static bool Match(string name, int n, string pattern, int p)
    {
        while (p < pattern.Length)
        {
            char c = pattern[p];
            if (c == '*')
            {
                while (p < pattern.Length && pattern[p] == '*')
                    p++;

                if (p == pattern.Length)
                    return true;

                for (int k = n; k <= name.Length; k++)
                    if (Match(name, k, pattern, p))
                        return true;

                return false;
            }

            if (n >= name.Length)
                return false;

            if (c != '?' && char.ToLower(c) != char.ToLower(name[n]))
                return false;

            n++;
            p++;
        }

        return n == name.Length;
    }

    // The files that the patterns of the project select ("*.cs", "Text/*.cs", "**/*.cs"): the full paths, in order, without repeats.
    public static List<string> Expand(ProjectInfo project)
    {
        List<string> result = new List<string>();
        string dir = project.Directory;

        for (int i = 0; i < project.Files.Count; i++)
        {
            string[] parts = project.Files[i].Replace("\\", "/").Split('/');
            ExpandParts(dir, parts, 0, result);
        }

        return result;
    }

    private static void ExpandParts(string dir, string[] parts, int index, List<string> result)
    {
        if (!Directory.Exists(dir))
            return;

        string part = parts[index];
        bool last = index == parts.Length - 1;

        if (last)
        {
            string[] files = Directory.GetFiles(dir);
            Array.Sort(files);
            for (int i = 0; i < files.Length; i++)
            {
                string f = PathUtil.Normalize(files[i]);
                if (Match(Path.GetFileName(f), part) && !result.Contains(f))
                    result.Add(f);
            }

            return;
        }

        // ** is the folder and the ones below it.
        if (part == "**")
        {
            ExpandParts(dir, parts, index + 1, result);
            string[] subs = Directory.GetDirectories(dir);
            Array.Sort(subs);
            for (int i = 0; i < subs.Length; i++)
                if (!FileTree.IsIgnored(Path.GetFileName(subs[i]), true))
                    ExpandParts(subs[i], parts, index, result);

            return;
        }

        string[] dirs = Directory.GetDirectories(dir);
        Array.Sort(dirs);
        for (int i = 0; i < dirs.Length; i++)
            if (Match(Path.GetFileName(dirs[i]), part))
                ExpandParts(dirs[i], parts, index + 1, result);
    }

    // The tree of a solution file; a project that cannot be read is a node without files. The solution folders group the projects, the other projects are at the top.
    public static FileNode Build(string solutionPath)
    {
        SolutionInfo s = SolutionInfo.Load(solutionPath);
        string name = s.Name.Length > 0 ? s.Name : Path.GetFileNameWithoutExtension(solutionPath);
        List<string> projects = new List<string>();
        for (int i = 0; i < s.Projects.Count; i++)
            projects.Add(s.ProjectPath(i));

        string path = PathUtil.Normalize(solutionPath);
        List<FileNode> nodes = new List<FileNode>();
        FileNode root = NewRoot(name, path, projects.Count);
        List<ProjectInfo?> infos = LoadProjects(projects, nodes);
        AddDependencies(nodes, infos);

        // The projects that are in a folder are below it.
        List<FileNode> placed = new List<FileNode>();
        AddFolders(root, path, s.Folders, s.Directory, nodes, placed);
        for (int i = 0; i < nodes.Count; i++)
            if (!placed.Contains(nodes[i]))
                root.Children.Add(nodes[i]);

        SortFolders(root);
        return root;
    }

    // The tree of projects (the files of a folder that has no solution).
    public static FileNode Build(string name, string path, List<string> projectPaths)
    {
        List<FileNode> nodes = new List<FileNode>();
        FileNode root = NewRoot(name, path, projectPaths.Count);
        List<ProjectInfo?> infos = LoadProjects(projectPaths, nodes);
        AddDependencies(nodes, infos);
        root.Children.AddRange(nodes);
        SortFolders(root);
        return root;
    }

    private static FileNode NewRoot(string name, string path, int count)
    {
        FileNode root = new FileNode(name, path, true);
        root.Kind = NodeKind.Solution;
        root.Label = "Solution '" + name + "' (" + count + " of " + count + " projects)";
        return root;
    }

    // The nodes of the projects (with their files); infos has the project of each node (null when it could not be read).
    private static List<ProjectInfo?> LoadProjects(List<string> projectPaths, List<FileNode> nodes)
    {
        List<ProjectInfo?> infos = new List<ProjectInfo?>();
        for (int i = 0; i < projectPaths.Count; i++)
        {
            string pp = projectPaths[i];
            ProjectInfo? p = null;
            try
            {
                p = ProjectInfo.Load(pp);
            }
            catch (Exception)
            {
            }

            string pname = p != null && p.Name.Length > 0 ? p.Name : Path.GetFileNameWithoutExtension(pp);
            FileNode node = new FileNode(pname, PathUtil.Normalize(pp), true);
            node.Kind = NodeKind.Project;
            nodes.Add(node);
            infos.Add(p);

            if (p == null)
                continue;

            if (p.Languages.Count > 0)
                node.Language = p.Languages[0];

            // The first program of the solution is what run and debug start (until another one is chosen).
            if (p.Type.Length > 0 && p.Type != "library" && !nodes.Exists(n => n.IsStartup))
                node.IsStartup = true;

            List<string> files = Expand(p);
            string baseDir = PathUtil.Normalize(p.Directory);

            for (int k = 0; k < files.Count; k++)
                AddFile(node, baseDir, files[k]);

            // the folders that the project names (they are there when they are empty)
            for (int k = 0; k < p.Folders.Count; k++)
                if (Directory.Exists(baseDir + "/" + p.Folders[k].Replace("\\", "/")))
                    AddFolderNode(node, baseDir, p.Folders[k].Replace("\\", "/").TrimEnd('/'));

            SortNode(node);
        }

        return infos;
    }

    // The Dependencies node of the projects that import something: the projects of the solution first, then the assemblies.
    private static void AddDependencies(List<FileNode> nodes, List<ProjectInfo?> infos)
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            ProjectInfo? p = infos[i];
            if (p == null || (p.Imports.Count == 0 && p.Languages.Count == 0))
                continue;

            FileNode deps = new FileNode("Dependencies", nodes[i].Path + "#deps", true);
            deps.Kind = NodeKind.Dependencies;
            List<FileNode> projects = new List<FileNode>();
            List<FileNode> apls = new List<FileNode>();

            for (int k = 0; k < p.Imports.Count; k++)
            {
                string imp = p.Imports[k];
                int target = -1;
                for (int m = 0; m < nodes.Count; m++)
                    if (m != i && nodes[m].Name == imp)
                        target = m;

                FileNode r = new FileNode(imp, nodes[i].Path + "#ref/" + imp, false);
                if (target >= 0)
                {
                    r.Kind = NodeKind.ProjectReference;
                    r.Target = nodes[target].Path;
                    r.Language = nodes[target].Language;
                    projects.Add(r);
                }
                else
                {
                    r.Kind = NodeKind.AplReference;
                    apls.Add(r);
                }
            }

            deps.Children.AddRange(projects);
            deps.Children.AddRange(apls);

            // The languages of the project, in the order of the file.
            if (p.Languages.Count > 0)
            {
                FileNode langs = new FileNode("Languages", nodes[i].Path + "#langs", true);
                langs.Kind = NodeKind.LanguageList;
                for (int k = 0; k < p.Languages.Count; k++)
                {
                    FileNode l = new FileNode(p.Languages[k], nodes[i].Path + "#lang/" + p.Languages[k], false);
                    l.Kind = NodeKind.LanguageItem;
                    langs.Children.Add(l);
                }

                deps.Children.Add(langs);
            }
            nodes[i].Children.Insert(0, deps);
        }
    }

    // The folders of the solution as nodes (path of a folder: <solution>#folder/<name>/<name>); the projects in them are moved from nodes into them.
    private static void AddFolders(FileNode parent, string path, List<SolutionFolder> folders, string baseDir, List<FileNode> nodes, List<FileNode> placed)
    {
        for (int i = 0; i < folders.Count; i++)
        {
            SolutionFolder f = folders[i];
            FileNode node = new FileNode(f.Name, path + (path.Contains("#folder/") ? "/" : "#folder/") + f.Name, true);
            node.Kind = NodeKind.SolutionFolder;
            parent.Children.Add(node);

            AddFolders(node, node.Path, f.Folders, baseDir, nodes, placed);
            for (int k = 0; k < f.Projects.Count; k++)
            {
                string full = PathUtil.Normalize(PathUtil.Resolve(baseDir, f.Projects[k]));
                for (int m = 0; m < nodes.Count; m++)
                    if (string.Equals(nodes[m].Path, full, StringComparison.OrdinalIgnoreCase) && !placed.Contains(nodes[m]))
                    {
                        node.Children.Add(nodes[m]);
                        placed.Add(nodes[m]);
                    }
            }
        }
    }

    // The solution folders first (by name), then the projects (by name).
    private static void SortFolders(FileNode node)
    {
        List<FileNode> folders = new List<FileNode>();
        List<FileNode> projects = new List<FileNode>();
        for (int i = 0; i < node.Children.Count; i++)
        {
            FileNode c = node.Children[i];
            if (c.Kind == NodeKind.SolutionFolder)
            {
                SortFolders(c);
                folders.Add(c);
            }
            else
                projects.Add(c);
        }

        folders.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        projects.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        node.Children.Clear();
        node.Children.AddRange(folders);
        node.Children.AddRange(projects);
    }

    // The path of the project that is marked as the one that starts ("" when there is none).
    public static string FindStartup(FileNode root)
    {
        if (root.Kind == NodeKind.Project)
            return root.IsStartup ? root.Path : "";

        for (int i = 0; i < root.Children.Count; i++)
        {
            string found = FindStartup(root.Children[i]);
            if (found.Length > 0)
                return found;
        }

        return "";
    }

    // Marks the project of the path as the one that starts (and clears the others); false when it is not in the tree.
    public static bool MarkStartup(FileNode root, string projectPath)
    {
        string p = PathUtil.Normalize(projectPath);
        if (root.Find(p) == null)
            return false;

        bool found = false;
        MarkStartup(root, p, ref found);
        return found;
    }

    private static void MarkStartup(FileNode node, string path, ref bool found)
    {
        if (node.Kind == NodeKind.Project)
        {
            node.IsStartup = string.Equals(node.Path, path, StringComparison.OrdinalIgnoreCase);
            found = found || node.IsStartup;
            return;
        }

        for (int i = 0; i < node.Children.Count; i++)
            MarkStartup(node.Children[i], path, ref found);
    }

    private static void AddFile(FileNode project, string baseDir, string file)
    {
        string relative = file.StartsWith(baseDir + "/", StringComparison.OrdinalIgnoreCase) ? file.Substring(baseDir.Length + 1) : file;
        string[] parts = relative.Split('/');
        FileNode parent = project;
        string path = baseDir;

        for (int i = 0; i < parts.Length - 1; i++)
        {
            path = path + "/" + parts[i];
            FileNode? next = null;
            for (int k = 0; k < parent.Children.Count; k++)
                if (parent.Children[k].IsDirectory && parent.Children[k].Name == parts[i])
                    next = parent.Children[k];

            if (next == null)
            {
                next = new FileNode(parts[i], path, true);
                parent.Children.Add(next);
            }

            parent = next;
        }

        parent.Children.Add(new FileNode(parts[parts.Length - 1], file, false));
    }

    // The nodes of a folder (and of the ones above it) below the project.
    private static void AddFolderNode(FileNode project, string baseDir, string relative)
    {
        string[] parts = relative.Split('/');
        FileNode parent = project;
        string path = baseDir;
        for (int i = 0; i < parts.Length; i++)
        {
            path = path + "/" + parts[i];
            FileNode? next = null;
            for (int k = 0; k < parent.Children.Count; k++)
                if (parent.Children[k].IsDirectory && parent.Children[k].Name == parts[i])
                    next = parent.Children[k];

            if (next == null)
            {
                next = new FileNode(parts[i], path, true);
                parent.Children.Add(next);
            }

            parent = next;
        }
    }

    // Folders first, then the files, both by name.
    private static void SortNode(FileNode node)
    {
        List<FileNode> dirs = new List<FileNode>();
        List<FileNode> files = new List<FileNode>();
        for (int i = 0; i < node.Children.Count; i++)
        {
            FileNode c = node.Children[i];
            if (c.IsDirectory)
            {
                SortNode(c);
                dirs.Add(c);
            }
            else
                files.Add(c);
        }

        dirs.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        files.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        node.Children.Clear();
        node.Children.AddRange(dirs);
        node.Children.AddRange(Nest(files));
    }

    // The name of the file that the file belongs to: the longest name that is one of the files and is the name of this one without some of the segments that
    // follow its first dot (A.form.cs and A.form.res belong to A.form; A.form.zh.res to A.form too); "" when there is none. Control.cs and Control.Events.cs
    // are apart: Control is not a file.
    public static string ParentName(string name, List<string> names)
    {
        int at = name.LastIndexOf('.');
        while (at > 0)
        {
            string head = name.Substring(0, at);
            for (int i = 0; i < names.Count; i++)
                if (string.Equals(names[i], head, StringComparison.OrdinalIgnoreCase))
                    return names[i];

            at = head.LastIndexOf('.');
        }

        return "";
    }

    // The files that belong to another one of the list are moved below it (the others stay, in order).
    public static List<FileNode> Nest(List<FileNode> files)
    {
        List<string> names = new List<string>();
        for (int i = 0; i < files.Count; i++)
            names.Add(files[i].Name);

        List<FileNode> top = new List<FileNode>();
        for (int i = 0; i < files.Count; i++)
        {
            string parent = ParentName(files[i].Name, names);
            if (parent.Length == 0)
            {
                top.Add(files[i]);
                continue;
            }

            for (int k = 0; k < files.Count; k++)
                if (string.Equals(files[k].Name, parent, StringComparison.OrdinalIgnoreCase))
                    files[k].Children.Add(files[i]);
        }

        return top;
    }

    // The files of the folder that are below the file (A.form.cs and A.form.res of A.form), directly or not: the full paths, with "/", in order.
    public static List<string> Dependents(string path)
    {
        List<string> result = new List<string>();
        string p = PathUtil.Normalize(path);
        int slash = p.LastIndexOf('/');
        if (slash < 0 || !File.Exists(p))
            return result;

        string dir = p.Substring(0, slash);
        string name = p.Substring(slash + 1);
        string[] all = Directory.GetFiles(dir);
        Array.Sort(all);
        List<string> names = new List<string>();
        for (int i = 0; i < all.Length; i++)
            names.Add(Path.GetFileName(all[i]));

        for (int i = 0; i < names.Count; i++)
            if (Under(names[i], name, names))
                result.Add(PathUtil.Normalize(all[i]));

        return result;
    }

    // Whether the file is below the one of the name (directly or below a file that is).
    private static bool Under(string name, string top, List<string> names)
    {
        string at = name;
        while (at.Length > 0)
        {
            at = ParentName(at, names);
            if (string.Equals(at, top, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
