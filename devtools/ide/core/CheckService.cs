/*
 *  April.Ide.Core.dll
 *
 *  CheckService: asks the april tool for the errors of the code while it is written (april check --diagnostics=json), nothing is built. The texts that the editors hold and
 *  the disk does not are given as an overlay (APRIL_OVERLAY): a file of lines "path<TAB>file that has its text". The texts are taken from the documents with Snapshot (on the
 *  thread of the window); Check can run on another thread.
 */

using System;
using System.Collections;
using System.IO;
using April.DevTools.Processes;
using April.DevTools.Workspace;

public class CheckService
{
    private string __overlayDirectory;

    // The files that the names are asked for (the open documents): the compiler tells only the names of these (all of a big solution are too many to read while the
    // program goes on). Set before Check, with the paths of the documents.
    public List<string> Interest = new List<string>();
    private int __count;

    public CheckService(string overlayDirectory)
    {
        __overlayDirectory = overlayDirectory;
    }

    // The folder for the overlay files: next to the settings of the IDE.
    public static string DefaultOverlayDirectory()
    {
        string settings = IdeOptions.DefaultPath();
        int slash = settings.LastIndexOf('/');
        return (slash > 0 ? settings.Substring(0, slash) : ".") + "/overlay";
    }

    // Whether the file is a source that april compiles.
    public static bool IsSource(string path)
    {
        string ext = Path.GetExtension(path).ToLower();
        return ext == ".cs" || ext == ".vb" || ext == ".c" || ext == ".project" || ext == ".solution";
    }

    // What is checked: the target of the build (the solution or the project of the workspace), else the file of the active document when it is a source; "" for nothing.
    public static string ChooseTarget(WorkspaceModel? workspace, Document? active)
    {
        // The target of the workspace is for the files that are in it: a file that is somewhere else (the session opens the files of the last time) is checked
        // with its own project, else alone.
        if (workspace != null && workspace.MainTarget.Length > 0
            && (active == null || active.IsUntitled || IsUnder(workspace.Root, active.Path)))
            return workspace.MainTarget;

        if (active != null && !active.IsUntitled && IsSource(active.Path))
        {
            // A file of a project is checked with its project: it uses the other files of it (and what the project imports). The solution above it is preferred
            // (the projects of it use each other).
            string owner = FindOwner(active.Path);
            return owner.Length > 0 ? owner : active.Path;
        }

        return "";
    }

    // Whether the path is in the folder.
    public static bool IsUnder(string folder, string path)
    {
        string f = SemanticMap.Canonical(Path.GetFullPath(folder));
        string p = SemanticMap.Canonical(Path.GetFullPath(path));
        return p.StartsWith(f.EndsWith("/") ? f : f + "/");
    }

    // The solution, else the project, that is in a folder of the file or above it (up to 4 levels); "" when there is none.
    public static string FindOwner(string path)
    {
        string ext = Path.GetExtension(path).ToLower();
        if (ext == ".project" || ext == ".solution")
            return "";

        string project = "";
        string dir = Path.GetDirectoryName(Path.GetFullPath(path));
        for (int level = 0; level < 4 && dir != null && dir.Length > 0; level++)
        {
            string[] solutions = Directory.GetFiles(dir, "*.solution");
            if (solutions.Length > 0)
                return PathUtil.Normalize(solutions[0]);

            string[] projects = Directory.GetFiles(dir, "*.project");
            if (project.Length == 0 && projects.Length > 0)
                project = projects[0];

            dir = Path.GetDirectoryName(dir);
        }

        return PathUtil.Normalize(project);
    }

    // The paths of the documents that have a file.
    public static List<string> OpenPaths(DocumentManager documents)
    {
        List<string> list = new List<string>();
        for (int i = 0; i < documents.Count; i++)
            if (!documents[i].IsUntitled)
                list.Add(Path.GetFullPath(documents[i].Path));

        return list;
    }

    // The documents that have a file and are changed: {path, text} each.
    public static List<string[]> Snapshot(DocumentManager documents)
    {
        List<string[]> list = new List<string[]>();
        for (int i = 0; i < documents.Count; i++)
        {
            Document d = documents[i];
            if (!d.IsUntitled && d.Modified)
                list.Add(new string[] { d.Path, d.Text });
        }

        return list;
    }

    public ToolResult Check(string target, List<string[]> texts)
    {
        IdeLog.Write("check: target [" + target + "] texts " + texts.Count + " interest " + Interest.Count);

        // In this process: the texts are given in memory, nothing is started or written.
        if (AprilSession.Available)
        {
            ToolResult inside = AprilSession.Check(target, texts, string.Join(";", Interest.ToArray()));
            if (inside.Started)
                return inside;

            IdeLog.Write("check: the session did not run (" + inside.Error + "), the process is used");
        }

        string map = "";
        List<string> made = new List<string>();

        if (texts.Count > 0)
        {
            Directory.CreateDirectory(__overlayDirectory);
            string id = "c" + (__count++);
            string lines = "";
            for (int i = 0; i < texts.Count; i++)
            {
                string shadow = __overlayDirectory + "/" + id + "_" + i + ".txt";
                File.WriteAllText(shadow, texts[i][1]);
                made.Add(shadow);
                lines += Path.GetFullPath(texts[i][0]) + "\t" + Path.GetFullPath(shadow) + "\n";
            }

            map = __overlayDirectory + "/" + id + ".map";
            File.WriteAllText(map, lines);
            made.Add(map);
            map = Path.GetFullPath(map);
        }

        // What the names mean comes with the errors: the hover tips and Go to Definition use it.
        Directory.CreateDirectory(__overlayDirectory);
        string symbols = Path.GetFullPath(__overlayDirectory + "/s" + (__count++) + ".symbols");
        made.Add(symbols);

        ToolResult r = AprilTool.Query(target, map, symbols, string.Join(";", Interest.ToArray()));
        try
        {
            r.Semantic = SemanticMap.Load(symbols);
            IdeLog.Write("check: " + r.Diagnostics.Count + " diagnostics, started " + r.Started + (r.Error.Length > 0 ? ", error " + r.Error : ""));
        }
        catch (Exception e)
        {
            IdeLog.Write("check: symbols: " + e.Message);
        }

        for (int i = 0; i < made.Count; i++)
        {
            try
            {
                File.Delete(made[i]);
            }
            catch (Exception)
            {
            }
        }

        return r;
    }

    // The diagnostics of a file.
    public static List<Diagnostic> For(ToolResult result, string path)
    {
        List<Diagnostic> list = new List<Diagnostic>();
        string p = SemanticMap.Canonical(path);
        for (int i = 0; i < result.Diagnostics.Count; i++)
        {
            Diagnostic d = result.Diagnostics[i];
            if (d.HasLocation && SemanticMap.Canonical(d.Path) == p)
                list.Add(d);
        }

        return list;
    }
}
