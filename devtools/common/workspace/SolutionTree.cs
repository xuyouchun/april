/*
 *  April.DevTools.Workspace.dll
 *
 *  SolutionTree: the view of a solution: the solution, its projects, and the files of each project (the patterns of the project file are expanded) in the folders that
 *  they are in. The nodes are FileNodes: a project is a node whose Path is the project file.
 */

import System;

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

    // The tree of a solution file; a project that cannot be read is a node without files.
    public static FileNode Build(string solutionPath)
    {
        SolutionInfo s = SolutionInfo.Load(solutionPath);
        string name = s.Name.Length > 0 ? s.Name : Path.GetFileNameWithoutExtension(solutionPath);
        List<string> projects = new List<string>();
        for (int i = 0; i < s.Projects.Count; i++)
            projects.Add(s.ProjectPath(i));

        return Build(name, PathUtil.Normalize(solutionPath), projects);
    }

    // The tree of projects (the files of a folder that has no solution).
    public static FileNode Build(string name, string path, List<string> projectPaths)
    {
        FileNode root = new FileNode(name, path, true);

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
            root.Children.Add(node);

            if (p == null)
                continue;

            List<string> files = Expand(p);
            string baseDir = PathUtil.Normalize(p.Directory);

            for (int k = 0; k < files.Count; k++)
                AddFile(node, baseDir, files[k]);

            SortNode(node);
        }

        return root;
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
        node.Children.AddRange(files);
    }
}
