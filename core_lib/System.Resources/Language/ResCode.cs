/*
 *  System.Resources.dll
 *
 *  ResLanguage: the helpers that the actions of the language `res` (Res.dialect) call. The compiler turns the dialect into the class `ResLanguage`, which is
 *  partial: this is the other part of it. They build the C# text of a file of resources, with each resource at its line of the file (an error of C# in it is
 *  told there), as the language `form` does.
 */

using System;
using System.Collections;
using System.Compiler.Languages;

namespace System.Resources;

public partial class ResLanguage
{
    // A piece of the code that belongs to a line of the file (0: none): Layout puts it there.
    static String Stmt(Int32 line, String text) => "\u0007" + line + "\u0007" + text + "\u0008";

    // The name of a resource may be written between backticks (`my-name`): the name itself is what is between the quotes.
    static String NameOf(String written)
    {
        if (written.Length < 2 || written[0] != '`')
            return written;

        String inside = written.Substring(1, written.Length - 2);
        String name = "";
        for (Int32 i = 0; i < inside.Length; i++)
        {
            if (inside[i] == '\\' && i + 1 < inside.Length)
                i++;

            name += inside[i].ToString();
        }

        return name;
    }

    // The text that follows each other as one text of C#: "ab" "cd" is "abcd".
    static String Joined(String[] parts)
    {
        String text = "";
        for (Int32 i = 0; i < parts.Length; i++)
            text += parts[i].Substring(1, parts[i].Length - 2);

        return "\"" + text + "\"";
    }

    // One resource: a static property of the class Resources. Its value is a Lazy (made when it is read the first time); Get and GetAll give the same one.
    static String Entry(Int32 line, String name, String kind, String encoding, String[] data)
    {
        // the name in the code is made in Resources (it needs all the names of the file): \u0003name\u0004 tells the name, \u0006k\u0006 the kind, \u0005 is where the code has it
        String letter = kind == "string" ? "s" : kind == "bytes" ? "b" : "i";
        String head = "\u0003" + NameOf(name) + "\u0004\u0006" + letter + "\u0006";
        String text = Joined(data);
        String type = kind == "string" ? "String" : kind == "bytes" ? "byte[]" : "Bitmap";
        String bytes = encoding == "hex" ? "ResourceData.Hex(" + text + ")" : "ResourceData.Base64(" + text + ")";
        String make = kind == "string" ? text : kind == "bytes" ? bytes : "ResourceData.Image(" + bytes + ")";

        return Stmt(line, head + "static Lazy<" + type + "> __r_\u0005 = new Lazy<" + type + ">(() => " + make + "); public static " + type + " \u0005 => __r_\u0005.Value;");
    }

    // A text as a literal of C#.
    static String Quote(String text)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append('"');
        for (Int32 i = 0; i < text.Length; i++)
        {
            Char c = text[i];
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default: sb.Append(c); break;
            }
        }

        sb.Append('"');
        return sb.ToString();
    }

    // The class: the head is at the line of `resources`, the resources after it.
    static String Resources(String name, String entries, Int32 line)
    {
        // the names of the resources in the code (equal ones are told apart), put in the places that the entries left for them
        List<String> names = new List<String>();
        List<String> kinds = new List<String>();
        Int32 at = entries.IndexOf('\u0003');
        while (at >= 0)
        {
            Int32 end = entries.IndexOf('\u0004', at);
            names.Add(entries.Substring(at + 1, end - at - 1));
            kinds.Add(entries[end + 2].ToString());
            at = entries.IndexOf('\u0003', end);
        }

        List<String> ids = ResNames.Identifiers(names);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        Int32 index = -1;
        String current = "";
        for (Int32 i = 0; i < entries.Length; i++)
        {
            Char c = entries[i];
            if (c == '\u0003')
            {
                index++;
                current = ids[index];
                i = entries.IndexOf('\u0004', i) + 3;      // the name, then the kind (\u0006k\u0006)
            }
            else if (c == '\u0005')
                sb.Append(current);
            else
                sb.Append(c);
        }

        // Get and GetAll: the items, in the order of the file (they read the Lazy of the properties)
        System.Text.StringBuilder items = new System.Text.StringBuilder();
        for (Int32 i = 0; i < names.Count; i++)
        {
            String kind = kinds[i] == "s" ? "String" : kinds[i] == "b" ? "Bytes" : "Image";
            if (i > 0)
                items.Append(", ");

            items.Append("new ResourceItem(" + Quote(names[i]) + ", " + Quote(ids[i]) + ", ResourceKind." + kind + ", () => __r_" + ids[i] + ".Value)");
        }

        String registry = " static ResourceItem[] __all = new ResourceItem[] { " + items.ToString() + " };"
            + " public static ResourceItem? Get(String name) { for (Int32 i = 0; i < __all.Length; i++) if (__all[i].Name == name) return __all[i]; return null; }"
            + " public static IEnumerable<ResourceItem> GetAll() => __all;";

        return Stmt(line, "public partial class " + name + " { public static partial class Resources { ") + sb.ToString() + Stmt(0, registry + " } }\n");
    }

    static String Layout(String ns, String pieces)
    {
        Boolean spaced = ns != null && ns.Length > 0;
        String text = "using System;using System.Collections;using System.Drawing;using System.Resources;" + (spaced ? "namespace " + ns + " { " : "");
        Int32 line = 1;
        Int32 pos = 0;

        while (pos < pieces.Length)
        {
            Int32 a = pieces.IndexOf('\u0007', pos);
            if (a < 0)
                break;

            Int32 b = pieces.IndexOf('\u0007', a + 1);
            Int32 c = pieces.IndexOf('\u0008', b + 1);
            Int32 at = Int32.Parse(pieces.Substring(a + 1, b - a - 1));
            String piece = pieces.Substring(b + 1, c - b - 1);

            while (line < at)
            {
                text += "\n";
                line++;
            }

            text += piece;
            for (Int32 i = 0; i < piece.Length; i++)
                if (piece[i] == '\n')
                    line++;

            pos = c + 1;
        }

        return text + (spaced ? "}" : "") + "\n";
    }
}
