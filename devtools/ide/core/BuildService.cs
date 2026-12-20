/*
 *  April.Ide.Core.dll
 *
 *  BuildService: builds and runs with the april tool (april build / april run), and keeps the last result. It works on the thread that calls it; the shell
 *  starts a thread for it and brings the lines back to the window.
 */

import System;
import April.DevTools.Processes;
import April.DevTools.Workspace;

using System;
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
    // source of april ("" when there is nothing to build).
    public static string ChooseTarget(WorkspaceModel? workspace, Document? active)
    {
        if (workspace != null && workspace.MainTarget.Length > 0)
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
