/*
 *  April.Ide.Core.dll
 *
 *  WorkspaceModel: the folder that is open: its file tree, and the solution and the projects that are in it (the files of the top level, or the ones that the
 *  solution lists).
 */

import System;
import April.DevTools.Workspace;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Workspace;

public class WorkspaceModel
{
    public string Root = "";
    public FileNode Tree;
    public string SolutionPath = "";                            // "" when there is no solution
    public List<string> ProjectPaths = new List<string>();

    public string Name => Tree == null ? "" : Tree.Name;

    public static WorkspaceModel Open(string root)
    {
        WorkspaceModel w = new WorkspaceModel();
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
                return April.DevTools.Workspace.SolutionTree.Build(SolutionPath);
            }
            catch (Exception)
            {
            }
        }

        return April.DevTools.Workspace.SolutionTree.Build(Name, Root, ProjectPaths);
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
