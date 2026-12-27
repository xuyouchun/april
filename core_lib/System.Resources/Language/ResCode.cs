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

    static String Pascal(String name) => name.Length == 0 ? name : name.Substring(0, 1).ToUpper() + name.Substring(1);

    // The text that follows each other as one text of C#: "ab" "cd" is "abcd".
    static String Joined(String[] parts)
    {
        String text = "";
        for (Int32 i = 0; i < parts.Length; i++)
            text += parts[i].Substring(1, parts[i].Length - 2);

        return "\"" + text + "\"";
    }

    // One resource: a static property of the class Resources (what is made of bytes is made when it is read the first time).
    static String Entry(Int32 line, String name, String kind, String encoding, String[] data)
    {
        String property = Pascal(name);
        String field = "__" + name;
        String text = Joined(data);

        if (kind == "string")
            return Stmt(line, "public static String " + property + " => " + text + ";");

        String bytes = encoding == "hex" ? "ResourceData.Hex(" + text + ")" : "ResourceData.Base64(" + text + ")";
        if (kind == "bytes")
            return Stmt(line, "static byte[]? " + field + "; public static byte[] " + property + " { get { if (" + field + " == null) " + field + " = " + bytes + "; return " + field + "; } }");

        return Stmt(line, "static Bitmap? " + field + "; public static Bitmap " + property + " { get { if (" + field + " == null) " + field + " = ResourceData.Image(" + bytes + "); return " + field + "; } }");
    }

    // The class: the head is at the line of `resources`, the resources after it.
    static String Resources(String name, String entries, Int32 line)
    {
        return Stmt(line, "public partial class " + name + " { public static partial class Resources { ") + entries + Stmt(0, " } }\n");
    }

    static String Layout(String ns, String pieces)
    {
        Boolean spaced = ns != null && ns.Length > 0;
        String text = "using System;using System.Drawing;using System.Resources;" + (spaced ? "namespace " + ns + " { " : "");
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
