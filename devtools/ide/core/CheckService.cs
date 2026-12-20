/*
 *  April.Ide.Core.dll
 *
 *  CheckService: asks the april tool for the errors of the code while it is written (april check --diagnostics=json), nothing is built. The texts that the editors hold and
 *  the disk does not are given as an overlay (APRIL_OVERLAY): a file of lines "path<TAB>file that has its text". The texts are taken from the documents with Snapshot (on the
 *  thread of the window); Check can run on another thread.
 */

import System;
import April.DevTools.Processes;
import April.DevTools.Workspace;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Processes;
using April.DevTools.Workspace;

public class CheckService
{
    private string __overlayDirectory;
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
        if (workspace != null && workspace.MainTarget.Length > 0)
            return workspace.MainTarget;

        if (active != null && !active.IsUntitled && IsSource(active.Path))
            return active.Path;

        return "";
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

        ToolResult r = AprilTool.Query(target, map, symbols);
        r.Semantic = SemanticMap.Load(symbols);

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
        string p = PathUtil.Normalize(path);
        for (int i = 0; i < result.Diagnostics.Count; i++)
        {
            Diagnostic d = result.Diagnostics[i];
            if (d.HasLocation && string.Equals(PathUtil.Normalize(d.Path), p, StringComparison.OrdinalIgnoreCase))
                list.Add(d);
        }

        return list;
    }
}
