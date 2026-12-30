/*
 *  System.Resources.dll
 *
 *  ResNames: the name that the code has for a resource. The name of a resource (in the file) is kept as it is written; the name in the code (`Resources.logo`) is made
 *  from it:
 *    - a character that a name of C# cannot have becomes `_`;
 *    - a name that begins with a digit gets `_` before it;
 *    - a name that is a keyword, or `Resources`, `Get`, `GetAll` (the class that holds them and its methods), gets `_` after it;
 *    - when two resources have the same name in the code, the second gets `_1`, the third `_2`, and so on.
 *  The first letter stays as it is.
 */

using System;
using System.Collections;


public static class ResNames
{
    private static String[] __keywords = new String[]
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal", "default", "delegate", "do",
        "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int",
        "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected",
        "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
        "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
        "from", "await", "async", "var", "dynamic", "Resources", "Get", "GetAll"
    };

    public static Boolean IsKeyword(String name)
    {
        for (Int32 i = 0; i < __keywords.Length; i++)
            if (__keywords[i] == name)
                return true;

        return false;
    }

    private static Boolean IsPart(Char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || (c > 127 && Char.IsLetterOrDigit(c));

    // The name in the code of a resource (without looking at the other resources).
    public static String Identifier(String name)
    {
        String text = "";
        for (Int32 i = 0; i < name.Length; i++)
            text += IsPart(name[i]) ? name[i].ToString() : "_";

        if (text.Length == 0)
            return "_";

        if (text[0] >= '0' && text[0] <= '9')
            text = "_" + text;

        if (IsKeyword(text))
            text += "_";

        return text;
    }

    // The names in the code of the resources of a file, in order: the ones that came out equal are told apart by `_1`, `_2`...
    public static List<String> Identifiers(List<String> names)
    {
        List<String> result = new List<String>();
        List<String> used = new List<String>();
        for (Int32 i = 0; i < names.Count; i++)
        {
            String id = Identifier(names[i]);
            if (used.IndexOf(id) >= 0)
            {
                Int32 n = 1;
                while (used.IndexOf(id + "_" + n) >= 0)
                    n++;

                id = id + "_" + n;
            }

            used.Add(id);
            result.Add(id);
        }

        return result;
    }
}
