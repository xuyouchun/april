/*
 *  April.Ide.Core.dll
 *
 *  FileOps: what the explorer does to files and folders (new file, new folder, rename, delete). Each method returns null when it worked, or the text of the problem; the
 *  place of the new file or folder is given in `path`. Paths are written with / as the rest of the IDE does.
 */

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

    // What is wrong with the name of a new folder in `directory` (null: it can be made): the name rules of CheckName, a name that Windows keeps (CON, NUL ...) or that ends
    // with a dot or a space, and a name that is taken.
    public static string? CheckFolderName(string directory, string name)
    {
        string? problem = CheckName(name);
        if (problem != null)
            return problem;

        string trimmed = name.Trim();
        if (trimmed.EndsWith("."))
            return "The name cannot end with a dot.";

        string stem = trimmed.IndexOf('.') >= 0 ? trimmed.Substring(0, trimmed.IndexOf('.')) : trimmed;
        string upper = stem.ToUpper();
        string[] reserved = new string[] { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
        for (int i = 0; i < reserved.Length; i++)
            if (reserved[i] == upper)
                return "'" + stem + "' is a name that the system keeps.";

        string path = Join(directory, name);
        if (File.Exists(path) || Directory.Exists(path))
            return "'" + trimmed + "' exists already.";

        return null;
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
            SourceText.WriteNew(path, "");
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
