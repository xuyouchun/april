/*
 *  April.Ide.Core.dll
 *
 *  FileSearch: Find in Files. It looks for a text in the files of a workspace tree (the folders that the tree leaves out are not searched), line by line. The files that
 *  are binary (have a character 0) or are bigger than MaxFileLength are skipped.
 */

import System;
import April.DevTools.Workspace;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Workspace;

public class SearchHit
{
    public string Path = "";
    public int Line;                    // from 1
    public int Column;                  // from 1
    public int Length;
    public string Text = "";            // the line (trimmed at the start)
}

public class SearchResult
{
    public List<SearchHit> Hits = new List<SearchHit>();
    public int FilesSearched;
    public bool Truncated;              // there were more hits than MaxHits
}

public static class FileSearch
{
    public static int MaxHits = 1000;
    public static int MaxFileLength = 2000000;

    public static SearchResult Find(FileNode root, string query, bool matchCase)
    {
        SearchResult result = new SearchResult();
        if (query.Length == 0)
            return result;

        Visit(root, query, matchCase, result);
        return result;
    }

    private static void Visit(FileNode node, string query, bool matchCase, SearchResult result)
    {
        for (int i = 0; i < node.Children.Count && !result.Truncated; i++)
        {
            FileNode c = node.Children[i];
            if (c.IsDirectory)
                Visit(c, query, matchCase, result);
            else
                SearchFile(c.Path, query, matchCase, result);
        }
    }

    private static void SearchFile(string path, string query, bool matchCase, SearchResult result)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception)
        {
            return;
        }

        if (text.Length > MaxFileLength || text.IndexOf('\0') >= 0)
            return;

        result.FilesSearched++;
        string needle = matchCase ? query : query.ToLower();
        string[] lines = text.Replace("\r", "").Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string hay = matchCase ? line : line.ToLower();
            int pos = 0;
            while (pos <= hay.Length - needle.Length)
            {
                int at = hay.IndexOf(needle, pos);
                if (at < 0)
                    break;

                if (result.Hits.Count >= MaxHits)
                {
                    result.Truncated = true;
                    return;
                }

                SearchHit h = new SearchHit();
                h.Path = path;
                h.Line = i + 1;
                h.Column = at + 1;
                h.Length = query.Length;
                h.Text = line.Trim();
                result.Hits.Add(h);
                pos = at + query.Length;
            }
        }
    }
}
