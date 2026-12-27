/*
 *  April.Ide.Core.dll
 *
 *  WorkspaceModel: the folder that is open: its file tree, and the solution and the projects that are in it (the files of the top level, or the ones that the
 *  solution lists).
 */

using System;
using System.Collections;
using System.IO;
using April.DevTools.Workspace;

public class WorkspaceModel
{
    public string Root = "";
    public FileNode Tree;
    public string SolutionPath = "";                            // "" when there is no solution
    public string Pinned = "";                                  // a solution or project file that was chosen (it is in Root): it is the target in place of the one that is found
    public string StartupPath = "";                             // the project that run and debug start ("" is the default one)
    public List<string> ProjectPaths = new List<string>();

    public string Name => Tree == null ? "" : Tree.Name;

    public static WorkspaceModel Open(string root)
    {
        return Open(root, "");
    }

    // pinned: a solution or project file of the folder that is the target (see Pinned).
    public static WorkspaceModel Open(string root, string pinned)
    {
        WorkspaceModel w = new WorkspaceModel();
        w.Pinned = pinned.Length == 0 ? "" : PathUtil.Normalize(Path.GetFullPath(pinned));
        w.Root = PathUtil.Normalize(Path.GetFullPath(root));
        w.Refresh();
        return w;
    }

    // Scans the folder again.
    public void Refresh()
    {
        Tree = FileTree.Scan(Root, 6);
        SolutionPath = "";
        ProjectPaths.Clear();

        // The files of the top level; the solution tells its projects (they can be elsewhere).
        for (int i = 0; i < Tree.Children.Count; i++)
        {
            FileNode f = Tree.Children[i];
            if (f.IsDirectory)
                continue;

            string ext = Path.GetExtension(f.Name).ToLower();
            if (ext == ".solution" && SolutionPath.Length == 0)
                SolutionPath = f.Path;
            else if (ext == ".project")
                ProjectPaths.Add(f.Path);
        }

        if (Pinned.Length > 0 && File.Exists(Pinned))
        {
            if (Pinned.ToLower().EndsWith(".solution"))
                SolutionPath = Pinned;
            else
            {
                SolutionPath = "";
                ProjectPaths.Clear();
                ProjectPaths.Add(Pinned);
            }
        }

        if (SolutionPath.Length > 0)
        {
            try
            {
                SolutionInfo s = SolutionInfo.Load(SolutionPath);
                ProjectPaths.Clear();
                for (int i = 0; i < s.Projects.Count; i++)
                    ProjectPaths.Add(s.ProjectPath(i));
            }
            catch (Exception)
            {
            }
        }
    }

    // The solution (or the projects of the folder) and their files, as a tree.
    public FileNode SolutionTree()
    {
        if (SolutionPath.Length > 0)
        {
            try
            {
                FileNode tree = April.DevTools.Workspace.SolutionTree.Build(SolutionPath);
                if (StartupPath.Length > 0)
                    April.DevTools.Workspace.SolutionTree.MarkStartup(tree, StartupPath);

                return tree;
            }
            catch (Exception)
            {
            }
        }

        return April.DevTools.Workspace.SolutionTree.Build(Name, Root, ProjectPaths);
    }

    // The project of the workspace that has the file in its folder ("" when none has it).
    public string ProjectOf(string path)
    {
        string full = PathUtil.Normalize(Path.GetFullPath(path));
        string best = "";
        int bestLength = -1;
        for (int i = 0; i < ProjectPaths.Count; i++)
        {
            string dir = PathUtil.Normalize(Path.GetFullPath(Path.GetDirectoryName(ProjectPaths[i])!));
            if (!dir.EndsWith("/"))
                dir += "/";

            // The innermost folder wins (a project can be in the folder of another).
            if (full.StartsWith(dir, StringComparison.OrdinalIgnoreCase) && dir.Length > bestLength)
            {
                best = ProjectPaths[i];
                bestLength = dir.Length;
            }
        }

        return best;
    }

    // What the build and run commands take: the solution, else the only project, else "".
    public string MainTarget
    {
        get
        {
            if (SolutionPath.Length > 0)
                return SolutionPath;

            return ProjectPaths.Count == 1 ? ProjectPaths[0] : "";
        }
    }
}
