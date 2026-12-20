/*
 *  April.DevTools.Controls.dll
 *
 *  TextSearch: finding and replacing text (case, whole words), without a control; the FindBar uses it.
 */

import System;

using System;
using System.Collections;

public static class TextSearch
{
    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    // Is the text at index the query? (the whole word: no letter or digit just before or after it)
    private static bool MatchAt(string text, string query, int index, bool matchCase, bool wholeWord)
    {
        if (index < 0 || index + query.Length > text.Length)
            return false;

        for (int i = 0; i < query.Length; i++)
        {
            char a = text[index + i];
            char b = query[i];
            if (a != b && (matchCase || char.ToLower(a) != char.ToLower(b)))
                return false;
        }

        if (wholeWord)
        {
            if (index > 0 && IsWordChar(text[index - 1]) && IsWordChar(query[0]))
                return false;

            int end = index + query.Length;
            if (end < text.Length && IsWordChar(text[end]) && IsWordChar(query[query.Length - 1]))
                return false;
        }

        return true;
    }

    // The first match at or after start; -1 when there is none.
    public static int Find(string text, string query, int start, bool matchCase, bool wholeWord)
    {
        if (query.Length == 0)
            return -1;

        for (int i = Math.Max(0, start); i + query.Length <= text.Length; i++)
            if (MatchAt(text, query, i, matchCase, wholeWord))
                return i;

        return -1;
    }

    // The last match that starts before `before`; -1 when there is none.
    public static int FindLast(string text, string query, int before, bool matchCase, bool wholeWord)
    {
        if (query.Length == 0)
            return -1;

        for (int i = Math.Min(before - 1, text.Length - query.Length); i >= 0; i--)
            if (MatchAt(text, query, i, matchCase, wholeWord))
                return i;

        return -1;
    }

    public static int Count(string text, string query, bool matchCase, bool wholeWord)
    {
        int n = 0;
        int i = Find(text, query, 0, matchCase, wholeWord);
        while (i >= 0)
        {
            n++;
            i = Find(text, query, i + query.Length, matchCase, wholeWord);
        }

        return n;
    }

    // The number of the matches before index (the position of a match among all).
    public static int CountBefore(string text, string query, int index, bool matchCase, bool wholeWord)
    {
        int n = 0;
        int i = Find(text, query, 0, matchCase, wholeWord);
        while (i >= 0 && i < index)
        {
            n++;
            i = Find(text, query, i + query.Length, matchCase, wholeWord);
        }

        return n;
    }

    public static string ReplaceAll(string text, string query, string replacement, bool matchCase, bool wholeWord, out int count)
    {
        count = 0;
        if (query.Length == 0)
            return text;

        string r = "";
        int last = 0;
        int i = Find(text, query, 0, matchCase, wholeWord);
        while (i >= 0)
        {
            r += text.Substring(last, i - last) + replacement;
            count++;
            last = i + query.Length;
            i = Find(text, query, last, matchCase, wholeWord);
        }

        return r + text.Substring(last);
    }
}
