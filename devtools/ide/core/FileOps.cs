/*
 *  April.Ide.Core.dll
 *
 *  FileOps: what the explorer does to files and folders (new file, new folder, rename, delete). Each method returns null when it worked, or the text of the problem; the
 *  place of the new file or folder is given in `path`. Paths are written with / as the rest of the IDE does.
 */

import System;
import April.DevTools.Workspace;

using System;
using System.IO;
using April.DevTools.Workspace;

public static class FileOps
{
    // null when the name can be the name of a file or folder (a name, not a path).
    public static string? CheckName(string name)
    {
        if (name.Trim().Length == 0)
            return "The name is empty.";

        if (name == "." || name == "..")
            return "The name is not valid.";

        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c == '/' || c == '\\' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|' || c < ' ')
                return "The name has a character that is not allowed: " + c;
        }

        return null;
    }

    private static string Join(string directory, string name)
    {
        return PathUtil.Normalize(directory + "/" + name.Trim());
    }

    public static string? CreateFile(string directory, string name, out string path)
    {
        path = "";
        string? problem = CheckName(name);
        if (problem != null)
            return problem;

        path = Join(directory, name);
        if (File.Exists(path) || Directory.Exists(path))
            return "'" + name.Trim() + "' exists already.";

        try
        {
            File.WriteAllText(path, "");
        }
        catch (Exception e)
        {
            return e.Message;
        }

        return null;
    }

    public static string? CreateFolder(string directory, string name, out string path)
    {
        path = "";
        string? problem = CheckName(name);
        if (problem != null)
            return problem;

        path = Join(directory, name);
        if (File.Exists(path) || Directory.Exists(path))
            return "'" + name.Trim() + "' exists already.";

        try
        {
            Directory.CreateDirectory(path);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        return null;
    }

    public static string? Rename(string path, string newName, out string newPath)
    {
        newPath = path;
        string? problem = CheckName(newName);
        if (problem != null)
            return problem;

        int slash = path.LastIndexOf('/');
        string directory = slash > 0 ? path.Substring(0, slash) : ".";
        string target = Join(directory, newName);

        if (target == path)
            return null;

        if (File.Exists(target) || Directory.Exists(target))
            return "'" + newName.Trim() + "' exists already.";

        try
        {
            File.Move(path, target);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        newPath = target;
        return null;
    }

    // A folder is deleted with what it holds.
    public static string? Delete(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
            return "'" + path + "' does not exist.";

        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
            else
                File.Delete(path);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        return null;
    }
}
