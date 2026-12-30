/*
 *  April.DevTools.Workspace.dll
 *
 *  ProjectEditor: changes the text of .solution and .project files in place (insert, remove, rename). The file is not read into a document and written again,
 *  so what the user wrote (comments, empty lines, the order) stays as it is. Every method takes the text and gives the new text; null when the place is not there.
 */

using System;
using System.Collections;
using System.IO;

// An element of a text: Start is its '<', ContentStart is after its start tag, ContentEnd is the '<' of its end tag and End is after it.
public class XmlSpan
{
    public string Name = "";
    public int Start;
    public int ContentStart;
    public int ContentEnd;
    public int End;
}

public static class XmlText
{
    // The next '<' that starts a tag (comments, declarations and CDATA are jumped over); -1 at the end.
    private static bool StartsAt(string t, int p, string what)
    {
        return p + what.Length <= t.Length && t.Substring(p, what.Length) == what;
    }

    private static int NextTag(string t, int begin, int to)
    {
        int i = begin;
        while (i < to)
        {
            int p = t.IndexOf('<', i);
            if (p < 0 || p >= to)
                return -1;

            if (StartsAt(t, p, "<!--"))
            {
                int e = t.IndexOf("-->", p + 4);
                if (e < 0)
                    return -1;

                i = e + 3;
            }
            else if (StartsAt(t, p, "<![CDATA["))
            {
                int e = t.IndexOf("]]>", p + 9);
                if (e < 0)
                    return -1;

                i = e + 3;
            }
            else if (p + 1 < t.Length && (t[p + 1] == '?' || t[p + 1] == '!'))
            {
                int e = t.IndexOf('>', p);
                if (e < 0)
                    return -1;

                i = e + 1;
            }
            else
                return p;
        }

        return -1;
    }

    private static string NameAt(string t, int p)
    {
        int i = p + 1;
        if (i < t.Length && t[i] == '/')
            i++;

        int s = i;
        while (i < t.Length && t[i] != '>' && t[i] != '/' && t[i] != ' ' && t[i] != '\t' && t[i] != '\r' && t[i] != '\n')
            i++;

        return t.Substring(s, i - s);
    }

    // The element whose start tag begins at p; null when it is not closed.
    public static XmlSpan? ElementAt(string t, int p)
    {
        int gt = t.IndexOf('>', p);
        if (gt < 0)
            return null;

        XmlSpan e = new XmlSpan();
        e.Name = NameAt(t, p);
        e.Start = p;
        e.ContentStart = gt + 1;
        if (t[gt - 1] == '/')
        {
            e.ContentEnd = gt + 1;
            e.End = gt + 1;
            return e;
        }

        int depth = 1;
        int i = gt + 1;
        while (true)
        {
            int q = NextTag(t, i, t.Length);
            if (q < 0)
                return null;

            int g = t.IndexOf('>', q);
            if (g < 0)
                return null;

            if (t[q + 1] == '/')
            {
                depth--;
                if (depth == 0)
                {
                    e.ContentEnd = q;
                    e.End = g + 1;
                    return e;
                }
            }
            else if (t[g - 1] != '/')
                depth++;

            i = g + 1;
        }
    }

    // The elements that are directly in the content of the element (all of them when name is "").
    public static List<XmlSpan> Children(string t, XmlSpan parent, string name)
    {
        List<XmlSpan> r = new List<XmlSpan>();
        int i = parent.ContentStart;
        while (i < parent.ContentEnd)
        {
            int q = NextTag(t, i, parent.ContentEnd);
            if (q < 0)
                break;

            XmlSpan? e = ElementAt(t, q);
            if (e == null)
                break;

            if (name.Length == 0 || e.Name == name)
                r.Add(e);

            i = e.End;
        }

        return r;
    }

    public static XmlSpan? Child(string t, XmlSpan parent, string name)
    {
        List<XmlSpan> l = Children(t, parent, name);
        return l.Count > 0 ? l[0] : null;
    }

    public static XmlSpan? Root(string t, string name)
    {
        int i = 0;
        while (true)
        {
            int q = NextTag(t, i, t.Length);
            if (q < 0)
                return null;

            XmlSpan? e = ElementAt(t, q);
            if (e == null)
                return null;

            if (e.Name == name)
                return e;

            i = e.End;
        }
    }

    public static string TextOf(string t, XmlSpan e)
    {
        return Unescape(t.Substring(e.ContentStart, e.ContentEnd - e.ContentStart).Trim());
    }

    public static string Unescape(string s)
    {
        return s.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&apos;", "'").Replace("&amp;", "&");
    }

    public static string Escape(string s)
    {
        return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }

    public static string Eol(string t) => t.Contains("\r\n") ? "\r\n" : "\n";

    // The white space at the start of the line that has the position.
    public static string IndentOf(string t, int pos)
    {
        int ls = t.LastIndexOf('\n', pos > 0 ? pos - 1 : 0) + 1;
        if (pos == 0)
            ls = 0;

        int i = ls;
        while (i < t.Length && (t[i] == ' ' || t[i] == '\t'))
            i++;

        return t.Substring(ls, i - ls);
    }

    // Whether only white space is between the start of the line and the position.
    public static bool StartsLine(string t, int pos)
    {
        int ls = t.LastIndexOf('\n', pos > 0 ? pos - 1 : 0) + 1;
        if (pos == 0)
            return true;

        return t.Substring(ls, pos - ls).Trim().Length == 0;
    }

    // Removes the element, and its line when nothing else is on it (and one empty line that follows it when an empty line is before it).
    public static string Remove(string t, XmlSpan e)
    {
        int start = e.Start;
        int end = e.End;
        if (StartsLine(t, start))
        {
            start = t.LastIndexOf('\n', start > 0 ? start - 1 : 0) + 1;
            if (e.Start == 0)
                start = 0;

            int nl = end;
            while (nl < t.Length && (t[nl] == ' ' || t[nl] == '\t' || t[nl] == '\r'))
                nl++;

            if (nl < t.Length && t[nl] == '\n')
            {
                end = nl + 1;

                // An empty line before and one after: one of them goes too.
                bool emptyBefore = start >= 2 && IsEmptyLineBefore(t, start);
                int after = end;
                while (after < t.Length && (t[after] == ' ' || t[after] == '\t' || t[after] == '\r'))
                    after++;

                if (emptyBefore && after < t.Length && t[after] == '\n')
                    end = after + 1;
            }
        }

        return t.Substring(0, start) + t.Substring(end);
    }

    private static bool IsEmptyLineBefore(string t, int lineStart)
    {
        int prev = t.LastIndexOf('\n', lineStart - 2 >= 0 ? lineStart - 2 : 0);
        string line = t.Substring(prev + 1, lineStart - prev - 1);
        return line.Trim().Length == 0;
    }

    // Puts the lines (each without indentation, relative to the indentation of the closing tag + one level) at the end of the content of the element. When the element
    // is empty (<a/> or <a></a>) it becomes an element with the lines.
    public static string AppendTo(string t, XmlSpan parent, string[] lines)
    {
        string eol = Eol(t);
        string closeIndent = IndentOf(t, parent.Start);
        string inner = closeIndent + "    ";
        string body = "";
        for (int i = 0; i < lines.Length; i++)
            body += inner + lines[i] + eol;

        bool selfClosed = parent.ContentStart == parent.End;
        if (selfClosed)
        {
            string open = t.Substring(parent.Start, parent.ContentStart - parent.Start);
            open = open.Substring(0, open.Length - 2).TrimEnd() + ">";
            return t.Substring(0, parent.Start) + open + eol + body + closeIndent + "</" + parent.Name + ">" + t.Substring(parent.End);
        }

        string content = t.Substring(parent.ContentStart, parent.ContentEnd - parent.ContentStart);
        if (content.Trim().Length == 0)
            return t.Substring(0, parent.ContentStart) + eol + body + closeIndent + t.Substring(parent.ContentEnd);

        // Before the line of the end tag when it is on a line of its own, else before the end tag.
        int at = parent.ContentEnd;
        if (StartsLine(t, at))
            at = t.LastIndexOf('\n', at - 1) + 1;
        else
            body = eol + body + closeIndent;

        return t.Substring(0, at) + body + t.Substring(at);
    }
}

public static class ProjectEditor
{
    private static string Norm(string path) => path.Replace('\\', '/');

    ////////// ////////// ////////// ////////// //////////
    // Solutions

    private static XmlSpan? SolutionRoot(string text) => XmlText.Root(text, "solution");

    // The folder of the path "A/B" (the names of the folders); null when it is not there.
    public static XmlSpan? FindFolder(string text, string folderPath)
    {
        XmlSpan? root = SolutionRoot(text);
        if (root == null)
            return null;

        XmlSpan? scope = root;
        string[] names = folderPath.Split('/');
        for (int i = 0; i < names.Length; i++)
        {
            XmlSpan? list = scope == null ? null : XmlText.Child(text, scope, "folders");
            if (list == null)
                return null;

            XmlSpan? found = null;
            List<XmlSpan> folders = XmlText.Children(text, list, "folder");
            for (int k = 0; k < folders.Count && found == null; k++)
            {
                XmlSpan? n = XmlText.Child(text, folders[k], "name");
                if (n != null && XmlText.TextOf(text, n) == names[i])
                    found = folders[k];
            }

            if (found == null)
                return null;

            scope = found;
        }

        return scope;
    }

    // Adds a project to the solution (the path relative to it); folderPath "" puts it at the top, else into the folder "A/B" of the view.
    public static string? AddProject(string text, string relativePath, string folderPath)
    {
        string? added = ProjectCreator.AddProjectToSolution(text, Norm(relativePath));
        if (added == null)
            return null;

        text = added;
        if (folderPath.Length == 0)
            return text;

        XmlSpan? folder = FindFolder(text, folderPath);
        if (folder == null)
            return text;

        string[] item = new string[] { "<project>", "    <path>" + XmlText.Escape(Norm(relativePath)) + "</path>", "</project>" };
        XmlSpan? projects = XmlText.Child(text, folder, "projects");
        if (projects != null)
            return XmlText.AppendTo(text, projects, item);

        string[] block = new string[] { "<projects>", "    " + item[0], "    " + item[1], "    " + item[2], "</projects>" };
        return XmlText.AppendTo(text, folder, block);
    }

    // A new folder (in the folder "A/B", or at the top when parentPath is ""); null when the place is not there.
    public static string? AddFolder(string text, string parentPath, string name)
    {
        XmlSpan? scope = parentPath.Length == 0 ? SolutionRoot(text) : FindFolder(text, parentPath);
        if (scope == null)
            return null;

        string[] folder = new string[] { "<folder>", "    <name>" + XmlText.Escape(name) + "</name>", "</folder>" };
        XmlSpan? list = XmlText.Child(text, scope, "folders");
        if (list != null)
            return XmlText.AppendTo(text, list, folder);

        string[] block = new string[] { "<folders>", "    " + folder[0], "    " + folder[1], "    " + folder[2], "</folders>" };
        return XmlText.AppendTo(text, scope, block);
    }

    // true when the folder has already a folder with this name.
    public static bool HasFolder(string text, string parentPath, string name)
    {
        return FindFolder(text, parentPath.Length == 0 ? name : parentPath + "/" + name) != null;
    }

    // Takes a folder out of the view (its projects stay in the solution, at the top).
    public static string? RemoveFolder(string text, string folderPath)
    {
        XmlSpan? folder = FindFolder(text, folderPath);
        if (folder == null)
            return null;

        string r = XmlText.Remove(text, folder);

        // An empty <folders> goes too.
        XmlSpan? root = SolutionRoot(r);
        if (root != null)
        {
            XmlSpan? list = XmlText.Child(r, root, "folders");
            if (list != null && XmlText.Children(r, list, "folder").Count == 0)
                r = XmlText.Remove(r, list);
        }

        return r;
    }

    public static string? RenameFolder(string text, string folderPath, string newName)
    {
        XmlSpan? folder = FindFolder(text, folderPath);
        if (folder == null)
            return null;

        XmlSpan? n = XmlText.Child(text, folder, "name");
        if (n == null)
            return null;

        return text.Substring(0, n.ContentStart) + XmlText.Escape(newName) + text.Substring(n.ContentEnd);
    }

    // Takes the project out of the solution and of its folders.
    public static string? RemoveProject(string text, string relativePath)
    {
        string wanted = Norm(relativePath);
        bool any = false;
        while (true)
        {
            XmlSpan? found = FindProject(text, wanted);
            if (found == null)
                break;

            text = XmlText.Remove(text, found);
            any = true;
        }

        return any ? text : null;
    }

    private static XmlSpan? FindProject(string text, string wanted)
    {
        XmlSpan? root = SolutionRoot(text);
        return root == null ? null : FindProjectIn(text, root, wanted);
    }

    private static XmlSpan? FindProjectIn(string text, XmlSpan scope, string wanted)
    {
        XmlSpan? projects = XmlText.Child(text, scope, "projects");
        if (projects != null)
        {
            List<XmlSpan> list = XmlText.Children(text, projects, "project");
            for (int i = 0; i < list.Count; i++)
            {
                XmlSpan? p = XmlText.Child(text, list[i], "path");
                if (p != null && Norm(XmlText.TextOf(text, p)) == wanted)
                    return list[i];
            }
        }

        XmlSpan? folders = XmlText.Child(text, scope, "folders");
        if (folders != null)
        {
            List<XmlSpan> list = XmlText.Children(text, folders, "folder");
            for (int i = 0; i < list.Count; i++)
            {
                XmlSpan? r = FindProjectIn(text, list[i], wanted);
                if (r != null)
                    return r;
            }
        }

        return null;
    }

    ////////// ////////// ////////// ////////// //////////
    // Projects

    // Adds <import>name</import> (the name of a project of the solution, or of an apl); the same name is not added twice.
    public static string? AddImport(string text, string name)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        if (root == null)
            return null;

        string[] item = new string[] { "<import>" + XmlText.Escape(name) + "</import>" };
        XmlSpan? imports = XmlText.Child(text, root, "imports");
        if (imports != null)
        {
            List<XmlSpan> list = XmlText.Children(text, imports, "import");
            for (int i = 0; i < list.Count; i++)
                if (XmlText.TextOf(text, list[i]) == name)
                    return text;

            return XmlText.AppendTo(text, imports, item);
        }

        // A new <imports> after <type> or <name>, as the files of this kind have it.
        XmlSpan? after = XmlText.Child(text, root, "type");
        if (after == null)
            after = XmlText.Child(text, root, "name");

        if (after == null)
            return XmlText.AppendTo(text, root, new string[] { "<imports>", "    " + item[0], "</imports>" });

        string eol = XmlText.Eol(text);
        string indent = XmlText.IndentOf(text, after.Start);
        string block = eol + eol + indent + "<imports>" + eol + indent + "    " + item[0] + eol + indent + "</imports>";
        return text.Substring(0, after.End) + block + text.Substring(after.End);
    }

    public static string? RemoveImport(string text, string name)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? imports = root == null ? null : XmlText.Child(text, root, "imports");
        if (imports == null)
            return null;

        List<XmlSpan> list = XmlText.Children(text, imports, "import");
        for (int i = 0; i < list.Count; i++)
        {
            if (XmlText.TextOf(text, list[i]) != name)
                continue;

            string r = XmlText.Remove(text, list[i]);
            if (list.Count == 1)
            {
                // The last one: the element goes too.
                XmlSpan? root2 = XmlText.Root(r, "project");
                XmlSpan? imports2 = root2 == null ? null : XmlText.Child(r, root2, "imports");
                if (imports2 != null)
                    r = XmlText.Remove(r, imports2);
            }

            return r;
        }

        return null;
    }

    // Adds <language>name</language> to <languages> (a new <languages> goes after <imports>, else after <type>); the same name is not added twice.
    public static string? AddLanguage(string text, string name)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        if (root == null)
            return null;

        string[] item = new string[] { "<language>" + XmlText.Escape(name) + "</language>" };
        XmlSpan? languages = XmlText.Child(text, root, "languages");
        if (languages != null)
        {
            List<XmlSpan> list = XmlText.Children(text, languages, "language");
            for (int i = 0; i < list.Count; i++)
                if (XmlText.TextOf(text, list[i]) == name)
                    return text;

            return XmlText.AppendTo(text, languages, item);
        }

        XmlSpan? after = XmlText.Child(text, root, "imports");
        if (after == null)
            after = XmlText.Child(text, root, "type");

        if (after == null)
            after = XmlText.Child(text, root, "name");

        if (after == null)
            return XmlText.AppendTo(text, root, new string[] { "<languages>", "    " + item[0], "</languages>" });

        string eol = XmlText.Eol(text);
        string indent = XmlText.IndentOf(text, after.Start);
        string block = eol + eol + indent + "<languages>" + eol + indent + "    " + item[0] + eol + indent + "</languages>";
        return text.Substring(0, after.End) + block + text.Substring(after.End);
    }

    // Removes a language; the element goes with the last one. null when it is not there.
    public static string? RemoveLanguage(string text, string name)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? languages = root == null ? null : XmlText.Child(text, root, "languages");
        if (languages == null)
            return null;

        List<XmlSpan> list = XmlText.Children(text, languages, "language");
        for (int i = 0; i < list.Count; i++)
        {
            if (XmlText.TextOf(text, list[i]) != name)
                continue;

            string r = XmlText.Remove(text, list[i]);
            if (list.Count == 1)
            {
                XmlSpan? root2 = XmlText.Root(r, "project");
                XmlSpan? languages2 = root2 == null ? null : XmlText.Child(r, root2, "languages");
                if (languages2 != null)
                    r = XmlText.Remove(r, languages2);
            }

            return r;
        }

        return null;
    }

    // Moves a language `delta` places (-1 up, +1 down; the order of the languages is the order that the compiler merges them in); null when it is not there or cannot move.
    public static string? MoveLanguage(string text, string name, int delta)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? languages = root == null ? null : XmlText.Child(text, root, "languages");
        if (languages == null)
            return null;

        List<XmlSpan> list = XmlText.Children(text, languages, "language");
        int at = -1;
        for (int i = 0; i < list.Count; i++)
            if (XmlText.TextOf(text, list[i]) == name)
                at = i;

        int to = at + delta;
        if (at < 0 || to < 0 || to >= list.Count)
            return null;

        // The two names change places (their elements have the same shape): the later one is rewritten first, so that the offsets of the other stay.
        XmlSpan first = list[at < to ? at : to], second = list[at < to ? to : at];
        string a = text.Substring(first.ContentStart, first.ContentEnd - first.ContentStart);
        string b = text.Substring(second.ContentStart, second.ContentEnd - second.ContentStart);
        string r = text.Substring(0, second.ContentStart) + a + text.Substring(second.ContentEnd);
        return r.Substring(0, first.ContentStart) + b + r.Substring(first.ContentEnd);
    }

    // Another name for an import (the project that it names was renamed); the text when there is no such import.
    public static string ReplaceImport(string text, string oldName, string newName)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? imports = root == null ? null : XmlText.Child(text, root, "imports");
        if (imports == null)
            return text;

        List<XmlSpan> list = XmlText.Children(text, imports, "import");
        for (int i = 0; i < list.Count; i++)
            if (XmlText.TextOf(text, list[i]) == oldName)
                return text.Substring(0, list[i].ContentStart) + XmlText.Escape(newName) + text.Substring(list[i].ContentEnd);

        return text;
    }

    // Sets the <name> of a project.
    public static string? RenameProject(string text, string newName)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? n = root == null ? null : XmlText.Child(text, root, "name");
        if (n == null)
            return null;

        return text.Substring(0, n.ContentStart) + XmlText.Escape(newName) + text.Substring(n.ContentEnd);
    }

    // The same for a solution.
    public static string? RenameSolution(string text, string newName)
    {
        XmlSpan? root = SolutionRoot(text);
        XmlSpan? n = root == null ? null : XmlText.Child(text, root, "name");
        if (n == null)
            return null;

        return text.Substring(0, n.ContentStart) + XmlText.Escape(newName) + text.Substring(n.ContentEnd);
    }

    ////////// ////////// ////////// ////////// //////////
    // Files of a project

    // Adds <file><path>relativePath</path></file> to <files> (made when the project has none); the same path is not added twice.
    public static string? AddFile(string text, string relativePath)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        if (root == null)
            return null;

        string path = Norm(relativePath);
        string[] item = new string[] { "<file>", "    <path>" + XmlText.Escape(path) + "</path>", "</file>" };
        XmlSpan? files = XmlText.Child(text, root, "files");
        if (files == null)
            return XmlText.AppendTo(text, root, new string[] { "<files>", "    " + item[0], "        " + item[1], "    " + item[2], "</files>" });

        List<XmlSpan> list = XmlText.Children(text, files, "file");
        for (int i = 0; i < list.Count; i++)
        {
            XmlSpan? p = XmlText.Child(text, list[i], "path");
            if (p != null && Norm(XmlText.TextOf(text, p)) == path)
                return text;
        }

        return XmlText.AppendTo(text, files, item);
    }

    // Adds <folder><path>relativePath</path></folder> to <folders> (made when the project has none): a folder that the project names is in its tree also when it is empty.
    public static string? AddDirectory(string text, string relativePath)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        if (root == null)
            return null;

        string path = Norm(relativePath).TrimEnd('/');
        string[] item = new string[] { "<folder>", "    <path>" + XmlText.Escape(path) + "</path>", "</folder>" };
        XmlSpan? folders = XmlText.Child(text, root, "folders");
        if (folders == null)
            return XmlText.AppendTo(text, root, new string[] { "<folders>", "    " + item[0], "        " + item[1], "    " + item[2], "</folders>" });

        List<XmlSpan> list = XmlText.Children(text, folders, "folder");
        for (int i = 0; i < list.Count; i++)
        {
            XmlSpan? p = XmlText.Child(text, list[i], "path");
            if (p != null && string.Equals(Norm(XmlText.TextOf(text, p)).TrimEnd('/'), path, StringComparison.OrdinalIgnoreCase))
                return text;
        }

        return XmlText.AppendTo(text, folders, item);
    }

    // Takes the <folder> elements out that name the folder or one below it.
    public static string? RemoveDirectory(string text, string relativePath)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? folders = root == null ? null : XmlText.Child(text, root, "folders");
        if (folders == null)
            return text;

        string path = Norm(relativePath).TrimEnd('/');
        List<XmlSpan> list = XmlText.Children(text, folders, "folder");
        for (int i = list.Count - 1; i >= 0; i--)
        {
            XmlSpan? p = XmlText.Child(text, list[i], "path");
            if (p == null)
                continue;

            string named = Norm(XmlText.TextOf(text, p)).TrimEnd('/');
            if (string.Equals(named, path, StringComparison.OrdinalIgnoreCase) || named.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase))
                text = XmlText.Remove(text, list[i]);
        }

        return text;
    }

    // Takes the <file> elements out that name the file (or a folder: the files below it); a file that only a pattern selects ("*.cs") has no element, so the text is the same (also when the project has no <files>).
    public static string? RemoveFile(string text, string relativePath)
    {
        XmlSpan? root = XmlText.Root(text, "project");
        XmlSpan? files = root == null ? null : XmlText.Child(text, root, "files");
        if (files == null)
            return text;

        string path = Norm(relativePath).TrimEnd('/');
        List<XmlSpan> list = XmlText.Children(text, files, "file");
        // from the last: the offsets of the ones before stay
        for (int i = list.Count - 1; i >= 0; i--)
        {
            XmlSpan? p = XmlText.Child(text, list[i], "path");
            if (p == null)
                continue;

            string named = Norm(XmlText.TextOf(text, p));
            if (string.Equals(named, path, StringComparison.OrdinalIgnoreCase) || named.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase))
                text = XmlText.Remove(text, list[i]);
        }

        return text;
    }

    ////////// ////////// ////////// ////////// //////////
    // Files

    // Edits a file with one of the methods above; false when the place was not there.
    public static bool Apply(string path, Func<string, string?> edit)
    {
        string text = File.ReadAllText(path);
        string? r = edit(text);
        if (r == null)
            return false;

        if (r != text)
            SourceText.Rewrite(path, r);

        return true;
    }
}
