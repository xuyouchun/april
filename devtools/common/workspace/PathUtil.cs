/*
 *  April.DevTools.Workspace.dll
 *
 *  PathUtil: paths with "/" as the separator (the project files and the settings use them on every system) and relative paths.
 */

import System;

using System;

public static class PathUtil
{
    // The path with "/" instead of "\" and without a "/" at the end (except for a root).
    public static string Normalize(string path)
    {
        string p = path.Replace('\\', '/');
        while (p.Length > 1 && p.EndsWith("/") && !(p.Length == 3 && p[1] == ':'))
            p = p.Substring(0, p.Length - 1);

        return p;
    }

    public static bool IsAbsolute(string path)
    {
        string p = Normalize(path);
        return p.StartsWith("/") || (p.Length >= 2 && p[1] == ':');
    }

    // path against baseDirectory (when it is not absolute), with "." and ".." folded.
    public static string Resolve(string baseDirectory, string path)
    {
        string p = Normalize(path);
        if (!IsAbsolute(p))
            p = Normalize(baseDirectory) + "/" + p;

        string prefix = "";
        if (p.Length >= 2 && p[1] == ':')
        {
            prefix = p.Substring(0, 2);
            p = p.Substring(2);
        }

        string[] parts = p.Split('/');
        string[] stack = new string[parts.Length];
        int n = 0;
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            if (part.Length == 0 || part == ".")
                continue;

            if (part == ".." && n > 0 && stack[n - 1] != "..")
                n--;
            else
                stack[n++] = part;
        }

        string r = prefix + "/";
        for (int i = 0; i < n; i++)
            r += (i > 0 ? "/" : "") + stack[i];

        return r;
    }

    // The path of target seen from the directory baseDirectory: "../x/y.cs". The target itself when there is no way (other drives).
    public static string Relative(string baseDirectory, string target)
    {
        string a = Resolve("/", baseDirectory);
        string b = Resolve("/", target);

        string[] pa = a.Split('/');
        string[] pb = b.Split('/');
        int same = 0;
        while (same < pa.Length && same < pb.Length && string.Equals(pa[same], pb[same], StringComparison.OrdinalIgnoreCase))
            same++;

        if (same == 0 || (same == 1 && pa[0].Length > 0 && pa[0] != pb[0]))
            return b;

        string r = "";
        for (int i = same; i < pa.Length; i++)
            if (pa[i].Length > 0)
                r += (r.Length > 0 ? "/" : "") + "..";

        for (int i = same; i < pb.Length; i++)
            if (pb[i].Length > 0)
                r += (r.Length > 0 ? "/" : "") + pb[i];

        return r.Length == 0 ? "." : r;
    }
}
