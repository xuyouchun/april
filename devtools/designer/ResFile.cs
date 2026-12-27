/*
 *  April.Ide.Designer.dll
 *
 *  ResFile: the text of a file of resources (`.res`, the language `res` of System.Resources) as a list of entries, with the edits of it: add (or replace) an
 *  entry, remove one. An edit gives the new text; the rest of the text (comments, the order, the blanks) stays as it was. The data of an entry is written
 *  in base64, in lines of about 100 columns that follow each other (texts that follow each other are one text).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Resources;

public class ResEntry
{
    public string Name = "";
    public string Kind = "";            // image, bytes or string
    public string Encoding = "";        // base64 (the default), hex, or "" for a string
    public string Data = "";            // the text that the pieces make (the escapes are not undone)
    public int Start;                   // the first character of the entry in the text, and the one after its last
    public int End;
}

public class ResFile
{
    public string Text = "";
    public string ClassName = "";
    public List<ResEntry> Entries = new List<ResEntry>();
    public int BodyEnd = -1;            // the position of the } that closes the class (-1: the file has no class)

    // The text of a new file for a class.
    public static string NewText(string className)
    {
        return "resources " + className + "\n{\n}\n";
    }

    private static bool IsIdent(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';

    private class Tok
    {
        public char Kind;       // 'i' name, 's' text, 'p' punctuation
        public string Text = "";
        public int Start;
        public int End;
    }

    private static List<Tok> Tokens(string text)
    {
        List<Tok> list = new List<Tok>();
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c <= ' ')
            {
                i++;
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n')
                    i++;
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                int e = text.IndexOf("*/", i + 2);
                i = e < 0 ? text.Length : e + 2;
            }
            else
            {
                Tok t = new Tok();
                t.Start = i;
                if (c == '"')
                {
                    t.Kind = 's';
                    i++;
                    while (i < text.Length && text[i] != '"' && text[i] != '\n')
                        i += text[i] == '\\' ? 2 : 1;

                    i = Math.Min(text.Length, i + 1);
                }
                else if (IsIdent(c))
                {
                    t.Kind = 'i';
                    while (i < text.Length && (IsIdent(text[i]) || text[i] == '.'))
                        i++;
                }
                else
                {
                    t.Kind = 'p';
                    i++;
                }

                t.End = i;
                t.Text = text.Substring(t.Start, t.End - t.Start);
                list.Add(t);
            }
        }

        return list;
    }

    public static ResFile Parse(string text)
    {
        ResFile file = new ResFile();
        file.Text = text;
        List<Tok> t = Tokens(text);
        int i = 0;

        // namespace X;
        if (i < t.Count && t[i].Text == "namespace")
        {
            while (i < t.Count && t[i].Text != ";")
                i++;

            i++;
        }

        if (i + 2 >= t.Count || t[i].Text != "resources" || t[i + 2].Text != "{")
            return file;

        file.ClassName = t[i + 1].Text;
        i += 3;
        while (i < t.Count && t[i].Text != "}")
        {
            ResEntry e = new ResEntry();
            e.Start = t[i].Start;
            e.Name = t[i].Text;
            i++;
            if (i < t.Count && t[i].Kind == 'i')
            {
                e.Kind = t[i].Text;
                i++;
            }

            if (e.Kind != "string" && i < t.Count && t[i].Kind == 'i')
            {
                e.Encoding = t[i].Text;
                i++;
            }

            if (e.Kind != "string" && e.Encoding.Length == 0)
                e.Encoding = "base64";

            e.End = e.Start;
            while (i < t.Count && t[i].Kind == 's')
            {
                e.Data += t[i].Text.Substring(1, Math.Max(0, t[i].Text.Length - 2));
                e.End = t[i].End;
                i++;
            }

            if (i < t.Count && t[i].Text == ";")
            {
                e.End = t[i].End;
                i++;
            }

            file.Entries.Add(e);
        }

        if (i < t.Count)
            file.BodyEnd = t[i].Start;

        return file;
    }

    public ResEntry? Find(string name)
    {
        for (int i = 0; i < Entries.Count; i++)
            if (Entries[i].Name == name)
                return Entries[i];

        return null;
    }

    public List<string> Names(string kind)
    {
        List<string> names = new List<string>();
        for (int i = 0; i < Entries.Count; i++)
            if (kind.Length == 0 || Entries[i].Kind == kind)
                names.Add(Entries[i].Name);

        return names;
    }

    // The bytes of an entry of image or bytes; null when there is none (or the text is not good).
    public byte[]? GetBytes(string name)
    {
        ResEntry? e = Find(name);
        if (e == null || e.Kind == "string")
            return null;

        try
        {
            return e.Encoding == "hex" ? ResourceData.Hex(e.Data) : ResourceData.Base64(e.Data);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public Bitmap? GetImage(string name)
    {
        byte[]? data = GetBytes(name);
        if (data == null || ResourceData.ImageFormat(data).Length == 0)
            return null;

        try
        {
            return ResourceData.Image(data);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public string? GetString(string name)
    {
        ResEntry? e = Find(name);
        return e == null || e.Kind != "string" ? null : e.Data;
    }

    // A name that is not used: base, base2, base3...
    public string FreeName(string name)
    {
        if (Find(name) == null)
            return name;

        int n = 2;
        while (Find(name + n) != null)
            n++;

        return name + n;
    }

    // The name that a file gives to a resource: letters and digits, the first one is a letter in lower case.
    public static string NameOf(string path)
    {
        string file = System.IO.Path.GetFileNameWithoutExtension(path);
        string name = "";
        for (int i = 0; i < file.Length; i++)
        {
            char c = file[i];
            if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                name += c;
        }

        if (name.Length == 0 || (name[0] >= '0' && name[0] <= '9'))
            name = "image" + name;

        return name.Substring(0, 1).ToLower() + name.Substring(1);
    }

    private string Eol() => Text.Contains("\r\n") ? "\r\n" : "\n";

    private string Indent()
    {
        if (Entries.Count > 0)
        {
            int start = Entries[0].Start;
            int lineBegin = start;
            while (lineBegin > 0 && Text[lineBegin - 1] != '\n')
                lineBegin--;

            return Text.Substring(lineBegin, start - lineBegin);
        }

        return "    ";
    }

    // The text of an entry (one line for a short one; a binary one is in lines of about 100 columns).
    private string EntryText(string name, string kind, string text)
    {
        string eol = Eol();
        string indent = Indent();
        if (kind == "string")
            return name + "  string \"" + text + "\"";

        string head = name + "  " + kind + " base64";
        if (text.Length <= 100)
            return head + " \"" + text + "\"";

        string result = head;
        for (int i = 0; i < text.Length; i += 100)
            result += eol + indent + indent + "\"" + text.Substring(i, Math.Min(100, text.Length - i)) + "\"";

        return result;
    }

    private string Put(string name, string kind, string text)
    {
        ResFile current = Parse(Text);
        string source = Text;
        if (current.BodyEnd < 0)
        {
            source = NewText("Resources");
            current = Parse(source);
        }

        string eol = source.Contains("\r\n") ? "\r\n" : "\n";
        ResEntry? old = current.Find(name);
        string entry = current.EntryText(name, kind, text);
        if (old != null)
            return source.Substring(0, old.Start) + entry + source.Substring(old.End);

        // After the last entry; the closing } is at the start of its line.
        int at = current.BodyEnd;
        int lineStart = at;
        while (lineStart > 0 && source[lineStart - 1] != '\n' && source[lineStart - 1] <= ' ')
            lineStart--;

        string indent = current.Indent();
        return source.Substring(0, lineStart) + indent + entry + eol + source.Substring(lineStart);
    }

    public string AddBytes(string name, string kind, byte[] data)
    {
        return Put(name, kind, Convert.ToBase64String(data));
    }

    public string AddString(string name, string text)
    {
        return Put(name, "string", text.Replace("\\", "\\\\").Replace("\"", "\\\""));
    }

    // The text without an entry (and the whole lines that it took).
    public string Remove(string name)
    {
        ResEntry? e = Find(name);
        if (e == null)
            return Text;

        int start = e.Start;
        int end = e.End;
        while (start > 0 && Text[start - 1] != '\n' && Text[start - 1] <= ' ')
            start--;

        while (end < Text.Length && Text[end] != '\n' && Text[end] <= ' ')
            end++;

        if (end < Text.Length && Text[end] == '\n')
            end++;

        return Text.Substring(0, start) + Text.Substring(end);
    }
}
