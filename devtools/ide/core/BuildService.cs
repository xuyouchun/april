/*
 *  April.Ide.Core.dll
 *
 *  BuildService: builds and runs with the april tool (april build / april run), and keeps the last result. It works on the thread that calls it; the shell
 *  starts a thread for it and brings the lines back to the window.
 */

using System;
using System.Collections;
using System.IO;
using April.DevTools.Processes;
using April.DevTools.Workspace;

public class BuildService
{
    public ToolResult? Last;
    public bool Running { get; private set; }

    public event Action Started;
    public event Action Finished;

    // What is built for the active document and the workspace: the solution or the project of the workspace; else the file of the document when it is a
    // source of april ("" when there is nothing to build). The target of the workspace is for the files that are in it (as for the check): a file that is somewhere
    // else is built and run by itself, with its output in the Output window, and does not start the program of the workspace.
    public static string ChooseTarget(WorkspaceModel? workspace, Document? active)
    {
        if (workspace != null && workspace.MainTarget.Length > 0
            && (active == null || active.IsUntitled || CheckService.IsUnder(workspace.Root, active.Path)))
            return workspace.MainTarget;

        if (active != null && !active.IsUntitled)
        {
            string ext = Path.GetExtension(active.Path).ToLower();
            if (ext == ".cs" || ext == ".project" || ext == ".solution")
                return active.Path;
        }

        return "";
    }

    // The folder where the build puts its files: "bin" next to the target.
    public static string OutputDirectory(string target)
    {
        string? dir = Path.GetDirectoryName(target);
        return PathUtil.Normalize(string.IsNullOrEmpty(dir) ? "bin" : dir + "/bin");
    }

    public ToolResult Build(string target, Action<string> onLine)
    {
        Begin();
        ToolResult r = AprilTool.Build(target, OutputDirectory(target), false, onLine);
        End(r);
        return r;
    }

    // The names of the assemblies that a target makes: the project of a .project file; every project of a .solution file; none for a source file.
    public static string[] AssemblyNames(string target)
    {
        List<string> names = new List<string>();
        string ext = Path.GetExtension(target).ToLower();
        try
        {
            if (ext == ".project")
                names.Add(ProjectName(target));
            else if (ext == ".solution")
            {
                SolutionInfo solution = SolutionInfo.Load(target);
                for (int i = 0; i < solution.Projects.Count; i++)
                    names.Add(ProjectName(solution.ProjectPath(i)));
            }
        }
        catch (Exception)
        {
        }

        return names.ToArray();
    }

    public static string ProjectName(string path)
    {
        string name = ProjectInfo.Load(path).Name;
        return name.Length > 0 ? name : Path.GetFileNameWithoutExtension(path);
    }

    // Rebuild: the caches of the projects of the target are cleared (only these), then it is built.
    public ToolResult Rebuild(string target, Action<string> onLine)
    {
        Begin();
        string[] names = AssemblyNames(target);
        if (names.Length > 0)
        {
            ToolResult c = AprilTool.CleanCache(names, onLine);
            if (!c.Succeeded)
            {
                End(c);
                return c;
            }
        }

        ToolResult r = AprilTool.Build(target, OutputDirectory(target), false, onLine);
        End(r);
        return r;
    }

    public ToolResult Run(string target, string arguments, Action<string> onLine)
    {
        Begin();
        ToolResult r = AprilTool.Run(target, arguments, onLine);
        End(r);
        return r;
    }

    private void Begin()
    {
        Running = true;
        if (Started != null)
            Started();
    }

    private void End(ToolResult r)
    {
        Last = r;
        Running = false;
        if (Finished != null)
            Finished();
    }
}
