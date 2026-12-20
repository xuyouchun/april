/*
 *  April.DevTools.Workspace.dll
 *
 *  RecentList: the last used paths (files, projects), the newest first, no path twice, at most Capacity of them. Stored as lines of text.
 */

import System;

using System;
using System.Collections;

public class RecentList
{
    private List<string> __items = new List<string>();

    public RecentList(int capacity)
    {
        Capacity = capacity;
    }

    public int Capacity { get; private set; }

    public int Count => __items.Count;

    public string this[int index] => __items[index];

    public void Add(string path)
    {
        string p = PathUtil.Normalize(path);
        Remove(p);
        __items.Insert(0, p);
        while (__items.Count > Capacity)
            __items.RemoveAt(__items.Count - 1);
    }

    public bool Remove(string path)
    {
        string p = PathUtil.Normalize(path);
        for (int i = 0; i < __items.Count; i++)
        {
            if (string.Equals(__items[i], p, StringComparison.OrdinalIgnoreCase))
            {
                __items.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    public void Clear()
    {
        __items.Clear();
    }

    public string[] ToArray() => __items.ToArray();

    public string Serialize() => string.Join("\n", __items.ToArray());

    public static RecentList Parse(string text, int capacity)
    {
        RecentList r = new RecentList(capacity);
        string[] lines = text.Split('\n');
        // The oldest is added first, so that the newest ends first.
        for (int i = lines.Length - 1; i >= 0; i--)
        {
            string line = lines[i].Trim();
            if (line.Length > 0)
                r.Add(line);
        }

        return r;
    }
}
