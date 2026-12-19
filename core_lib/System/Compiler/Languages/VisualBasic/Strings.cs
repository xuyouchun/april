/*
 *  System.dll
 *
 *  The functions of vb that work on strings (Len, Mid, UCase ...): the members of a file of vb can use them without the name of the class
 *  (the compiler gives `using static` of these classes to a .vb file).
 */

namespace Compiler.Languages.VisualBasic;

public static class Strings
{
    // text Like pattern: ? is a character, * is any characters (none too), # is a digit, [abc] [a-c] is one of the characters of the list, [!abc] is not one.
    public static Boolean Like(String? text, String? pattern)
    {
        if (text == null || pattern == null)
            return text == pattern;

        return __Like(text, 0, pattern, 0);
    }

    private static Boolean __Like(String text, Int32 t, String pattern, Int32 p)
    {
        while (p < pattern.Length)
        {
            Char c = pattern[p];
            if (c == '*')
            {
                while (p < pattern.Length && pattern[p] == '*')
                    p++;

                if (p == pattern.Length)
                    return true;

                for (Int32 k = t; k <= text.Length; k++)
                {
                    if (__Like(text, k, pattern, p))
                        return true;
                }

                return false;
            }

            if (t >= text.Length)
                return false;

            Char x = text[t];
            if (c == '?')
            {
            }
            else if (c == '#')
            {
                if (x < '0' || x > '9')
                    return false;
            }
            else if (c == '[')
            {
                Int32 end = pattern.IndexOf(']', p + 1);
                if (end < 0)
                {
                    if (x != c)
                        return false;
                }
                else
                {
                    Int32 q = p + 1;
                    Boolean negate = q < end && pattern[q] == '!';
                    if (negate)
                        q++;

                    Boolean found = false;
                    while (q < end)
                    {
                        if (q + 2 < end && pattern[q + 1] == '-')
                        {
                            if (x >= pattern[q] && x <= pattern[q + 2])
                                found = true;

                            q += 3;
                        }
                        else
                        {
                            if (x == pattern[q])
                                found = true;

                            q++;
                        }
                    }

                    if (found == negate)
                        return false;

                    p = end;
                }
            }
            else if (x != c)
                return false;

            t++;
            p++;
        }

        return t == text.Length;
    }

    public static Int32 Len(String? text) => text == null? 0 : text.Length;

    // Mid("abcdef", 2, 3) is "bcd" (the first character is 1).
    public static String Mid(String? text, Int32 start)
    {
        if (text == null || start < 1)
            throw new ArgumentException("start");

        return start > text.Length? "" : text.Substring(start - 1);
    }

    public static String Mid(String? text, Int32 start, Int32 length)
    {
        if (text == null || start < 1 || length < 0)
            throw new ArgumentException("start");

        if (start > text.Length)
            return "";

        Int32 available = text.Length - (start - 1);
        return text.Substring(start - 1, length > available? available : length);
    }

    public static String Left(String? text, Int32 length)
    {
        if (length < 0)
            throw new ArgumentException("length");

        if (text == null)
            return "";

        return length >= text.Length? text : text.Substring(0, length);
    }

    public static String Right(String? text, Int32 length)
    {
        if (length < 0)
            throw new ArgumentException("length");

        if (text == null)
            return "";

        return length >= text.Length? text : text.Substring(text.Length - length);
    }

    public static String UCase(String? text) => text == null? "" : text.ToUpper();

    public static String LCase(String? text) => text == null? "" : text.ToLower();

    public static String Trim(String? text) => text == null? "" : text.Trim();

    public static String LTrim(String? text) => text == null? "" : text.TrimStart();

    public static String RTrim(String? text) => text == null? "" : text.TrimEnd();

    // InStr("abcabc", "c") is 3 (0 when it is not there).
    public static Int32 InStr(String? text, String? find) => InStr(1, text, find);

    public static Int32 InStr(Int32 start, String? text, String? find)
    {
        if (start < 1)
            throw new ArgumentException("start");

        if (text == null || text.Length == 0 || start > text.Length)
            return 0;

        if (find == null || find.Length == 0)
            return start;

        Int32 index = text.IndexOf(find, start - 1);
        return index < 0? 0 : index + 1;
    }

    public static String Replace(String? text, String find, String? replacement)
    {
        if (text == null)
            return "";

        return text.Replace(find, replacement == null? "" : replacement);
    }

    public static String Space(Int32 count) => StrDup(count, ' ');

    public static String StrDup(Int32 count, Char c) => new Text.StringBuilder(count).Append(c, count).ToString();

    public static String StrReverse(String? text)
    {
        if (text == null)
            return "";

        Char[] chars = new Char[text.Length];
        for (Int32 k = 0; k < text.Length; k++)
            chars[k] = text[text.Length - 1 - k];

        return String.FromChars(chars);
    }

    public static Int32 Asc(String text)
    {
        if (text == null || text.Length == 0)
            throw new ArgumentException("text");

        return (Int32)text[0];
    }

    public static Char Chr(Int32 code) => (Char)code;
}
