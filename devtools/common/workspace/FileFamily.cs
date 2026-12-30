/*
 *  April.DevTools.Workspace.dll
 *
 *  FileFamily: the files that go together by their names (A.form, A.form.cs, A.form.res, A.form.res.cs): the first one is the top, the others are below it (SolutionTree
 *  shows them so). A rename of one of them changes the name of all, and the end of each name (what comes after the stem of the top: `.form.cs`) is kept.
 */

using System;
using System.Collections;
using System.IO;

public static class FileFamily
{
    // The file that has the others below it (the file itself when nothing is above it).
    public static string Top(string path)
    {
        string current = PathUtil.Normalize(path);
        string dir = Path.GetDirectoryName(current) ?? "";
        if (dir.Length == 0 || !Directory.Exists(dir))
            return current;

        string[] files = Directory.GetFiles(dir);
        Array.Sort(files);
        for (int guard = 0; guard < 10; guard++)
        {
            string? parent = null;
            for (int i = 0; i < files.Length && parent == null; i++)
            {
                string f = PathUtil.Normalize(files[i]);
                if (f != current && SolutionTree.Dependents(f).Contains(current))
                    parent = f;
            }

            if (parent == null)
                break;

            current = parent;
        }

        return current;
    }

    // The top and the files below it: the full paths, with "/".
    public static List<string> Members(string path)
    {
        string top = Top(path);
        List<string> all = new List<string>();
        all.Add(top);
        all.AddRange(SolutionTree.Dependents(top));
        return all;
    }

    // The length of the part of a name that the user changes: the name of the top without its last extension (A of A.form; A.b of A.b.cs).
    public static int StemLength(string topName)
    {
        int dot = topName.LastIndexOf('.');
        return dot > 0 ? dot : topName.Length;
    }

    // The length of the stem of the file (of the family that it is in).
    public static int StemLengthOf(string path)
    {
        return StemLength(Path.GetFileName(Top(path)));
    }

    // The new names of the files of the family when the user typed `typed` for the file. The end of the name of the file that was kept (`.form.cs`) is not changed: the text
    // that has it is the stem + it, a text that has not it is the stem. Null in `problem` when it can be done.
    public static List<string[]> Plan(string path, string typed, out string? problem)
    {
        problem = null;
        List<string[]> pairs = new List<string[]>();
        string full = PathUtil.Normalize(path);
        string top = Top(full);
        int stem = StemLength(Path.GetFileName(top));
        string name = Path.GetFileName(full);
        string suffix = name.Substring(Math.Min(stem, name.Length));

        string text = typed.Trim();
        string newStem = suffix.Length > 0 && text.EndsWith(suffix) && text.Length > suffix.Length ? text.Substring(0, text.Length - suffix.Length) : text;
        if (newStem.Length == 0)
        {
            problem = "The name is empty.";
            return pairs;
        }

        string dir = Path.GetDirectoryName(full) ?? "";
        List<string> members = Members(full);
        for (int i = 0; i < members.Count; i++)
        {
            string old = members[i];
            string rest = Path.GetFileName(old).Substring(stem);
            string target = PathUtil.Normalize(dir + "/" + newStem + rest);
            if (string.Equals(target, old, StringComparison.Ordinal))
                continue;

            pairs.Add(new string[] { old, target });
        }

        return pairs;
    }

    // The stem of the family of the file as it is now (what the user sees selected when the name is edited).
    public static string StemOf(string path)
    {
        string top = Top(path);
        string name = Path.GetFileName(top);
        return name.Substring(0, StemLength(name));
    }
}
