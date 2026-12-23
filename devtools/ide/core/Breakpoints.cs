/*
 *  April.Ide.Core.dll
 *
 *  Breakpoints: the lines (from 1) of the files where the program stops when it is debugged. The paths do not differ by case or by the kind of the slash.
 */

using System;
using System.Collections;

public class Breakpoints
{
    private Dictionary<string, List<int>> __lines = new Dictionary<string, List<int>>();

    // The path of a file whose breakpoints changed.
    public event Action<string> Changed;

    public static string Key(string path) => path.Replace("\\", "/").ToLower();

    public int Count
    {
        get
        {
            int n = 0;
            foreach (KeyValuePair<string, List<int>> p in __lines)
                n += p.Value.Count;

            return n;
        }
    }

    public bool Has(string path, int line)
    {
        List<int>? list;
        return __lines.TryGetValue(Key(path), out list) && list.Contains(line);
    }

    // The lines of a file, in order.
    public List<int> Lines(string path)
    {
        List<int> r = new List<int>();
        List<int>? list;
        if (__lines.TryGetValue(Key(path), out list))
            r.AddRange(list);

        r.Sort();
        return r;
    }

    // The files that have breakpoints (as they were given: the case of the first path).
    public List<string> Paths
    {
        get
        {
            List<string> r = new List<string>();
            foreach (KeyValuePair<string, List<int>> p in __lines)
                if (p.Value.Count > 0)
                    r.Add(__names[p.Key]);

            return r;
        }
    }

    private Dictionary<string, string> __names = new Dictionary<string, string>();

    // Puts the breakpoint at a line, or takes it away when it is there: true when it is there now.
    public bool Toggle(string path, int line)
    {
        string key = Key(path);
        List<int>? list;
        if (!__lines.TryGetValue(key, out list))
        {
            list = new List<int>();
            __lines[key] = list;
            __names[key] = path;
        }

        bool now;
        if (list.Contains(line))
        {
            list.Remove(line);
            now = false;
        }
        else
        {
            list.Add(line);
            now = true;
        }

        if (Changed != null)
            Changed(path);

        return now;
    }

    public void Clear()
    {
        List<string> paths = Paths;
        __lines.Clear();
        for (int i = 0; i < paths.Count; i++)
            if (Changed != null)
                Changed(paths[i]);
    }
}
