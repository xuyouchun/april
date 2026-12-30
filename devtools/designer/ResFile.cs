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
using System.Text;

public class ResEntry
{
    public string Name = "";             // as it is (a name that is written as a text has no quotes here)
    public int NameEnd;                 // the end of the name in the text (with its quotes, when it has them)
    public string Kind = "";            // image, bytes or string
    public string Encoding = "";        // base64 (the default), hex, or "" for a string
    public string Data = "";            // the text that the pieces make (the escapes are not undone)
    public int Size;                    // the bytes of an image or bytes entry, the characters of a string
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
        public char Kind;       // 'i' name, 's' text, 'q' name between backticks, 'p' punctuation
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
                else if (c == '`')
                {
                    t.Kind = 'q';       // a name that is not a word: `my-name`
                    i++;
                    while (i < text.Length && text[i] != '`' && text[i] != '\n')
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
            e.Name = t[i].Kind == 'q' ? Unescape(t[i].Text.Substring(1, Math.Max(0, t[i].Text.Length - 2))) : t[i].Text;
            e.NameEnd = t[i].End;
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

            // the pieces are joined once (a picture is some hundred thousand characters in lines of 100: `+=` would copy all of it for every line)
            e.End = e.Start;
            int pieces = 0;
            StringBuilder data = new StringBuilder();
            while (i < t.Count && t[i].Kind == 's')
            {
                data.Append(t[i].Text, 1, Math.Max(0, t[i].Text.Length - 2));
                e.End = t[i].End;
                pieces++;
                i++;
            }

            if (pieces > 0)
                e.Data = data.ToString();

            e.Size = SizeOfData(e);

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

    // The bytes that the text of a binary entry makes (without decoding it), or the characters of a string.
    private static int SizeOfData(ResEntry e)
    {
        int n = e.Data.Length;
        if (e.Kind == "string")
            return e.Data.IndexOf('\\') < 0 ? n : Unescape(e.Data).Length;

        if (e.Encoding == "hex")
            return n / 2;

        int pad = 0;
        if (n > 0 && e.Data[n - 1] == '=')
            pad++;

        if (n > 1 && e.Data[n - 2] == '=')
            pad++;

        return n / 4 * 3 - pad;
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
        return e == null || e.Kind != "string" ? null : Unescape(e.Data);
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

    private static bool IsWord(string name)
    {
        if (name.Length == 0)
            return false;

        // a word of the language (image, bytes...) as a name needs its backticks
        switch (name)
        {
            case "resources": case "namespace": case "image": case "bytes": case "string": case "base64": case "hex":
                return false;
        }

        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            bool digit = c >= '0' && c <= '9';
            if (!(IsIdent(c) || (c == '.' && i > 0 && i + 1 < name.Length && name[i - 1] != '.')) || (i == 0 && digit))
                return false;
        }

        return true;
    }

    // A name as it is written in the file: a word as it is, any other name between backticks (`my-name`).
    public static string NameText(string name)
    {
        return IsWord(name) ? name : "`" + Escape(name).Replace("\\\"", "\"").Replace("`", "\\`") + "`";
    }

    // The text of an entry (one line for a short one; a binary one is in lines of about 100 columns).
    private string EntryText(string name, string kind, string text)
    {
        string eol = Eol();
        string indent = Indent();
        name = NameText(name);
        if (kind == "string")
            return name + "  string \"" + text + "\"";

        string head = name + "  " + kind + " base64";
        if (text.Length <= 100)
            return head + " \"" + text + "\"";

        StringBuilder result = new StringBuilder(text.Length + text.Length / 100 * (eol.Length + 2 * indent.Length + 2) + head.Length + 16);
        result.Append(head);
        for (int i = 0; i < text.Length; i += 100)
        {
            result.Append(eol);
            result.Append(indent);
            result.Append(indent);
            result.Append('"');
            result.Append(text, i, Math.Min(100, text.Length - i));
            result.Append('"');
        }

        return result.ToString();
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

    // The text as it is written between quotes: a text of many lines is still one line in the file.
    public static string Escape(string text)
    {
        StringBuilder sb = new StringBuilder(text.Length + 16);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ')
                    {
                        string hex = "0123456789abcdef";
                        int code = (int)c;
                        sb.Append("\\u00");
                        sb.Append(hex[(code >> 4) & 15]);
                        sb.Append(hex[code & 15]);
                    }
                    else
                        sb.Append(c);

                    break;
            }
        }

        return sb.ToString();
    }

    private static int HexValue(char c)
    {
        if (c >= '0' && c <= '9')
            return c - '0';

        if (c >= 'a' && c <= 'f')
            return c - 'a' + 10;

        if (c >= 'A' && c <= 'F')
            return c - 'A' + 10;

        return -1;
    }

    // The text that the characters between quotes mean (the escapes of C#: \\ \" \' \n \r \t \0 \uXXXX \xH..).
    public static string Unescape(string text)
    {
        if (text.IndexOf('\\') < 0)
            return text;

        StringBuilder sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (c != '\\' || i + 1 >= text.Length)
            {
                sb.Append(c);
                i++;
                continue;
            }

            char n = text[i + 1];
            i += 2;
            switch (n)
            {
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case '0': sb.Append('\0'); break;
                case 'u':
                case 'x':
                {
                    int max = n == 'u' ? 4 : 4;
                    int value = 0;
                    int digits = 0;
                    while (digits < max && i < text.Length && HexValue(text[i]) >= 0)
                    {
                        value = value * 16 + HexValue(text[i]);
                        i++;
                        digits++;
                    }

                    if (digits == 0)
                        sb.Append(n);
                    else
                        sb.Append((char)value);

                    break;
                }
                default: sb.Append(n); break;
            }
        }

        return sb.ToString();
    }

    public string AddBytes(string name, string kind, byte[] data)
    {
        return Put(name, kind, Convert.ToBase64String(data));
    }

    public string AddString(string name, string text)
    {
        return Put(name, "string", Escape(text));
    }

    // The text with another name for an entry (the rest stays as it was).
    public string Rename(string name, string to)
    {
        ResEntry? e = Find(name);
        if (e == null)
            return Text;

        return Text.Substring(0, e.Start) + NameText(to) + Text.Substring(e.NameEnd);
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
