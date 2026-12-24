/*
 *  April.Ide.Core.dll
 *
 *  Breakpoints: the lines (from 1) of the files where the program stops when it is debugged. The paths do not differ by case or by the kind of the slash.
 */

using System;
using System.Collections;

// What the debugger says of a breakpoint: where it is really (the line can move to the next one that has code) and the statement that it stops at.
public class BreakpointStatus
{
    public int Requested;               // the line that was asked (from 1)
    public int Line;                    // the line that has it now (from 1); 0: the program has no code there
    public int Column, EndLine, EndColumn;      // the statement, from 1; EndColumn is after the last character
    public bool Verified => Line > 0;
}

public class Breakpoints
{
    private Dictionary<string, List<BreakpointStatus>> __status = new Dictionary<string, List<BreakpointStatus>>();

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

    // What the debugger told of the breakpoints of a file (after setBreakpoints, or when the code was loaded).
    public void SetStatus(string path, List<BreakpointStatus> list)
    {
        __status[Key(path)] = list;
        if (StatusChanged != null)
            StatusChanged(path);
    }

    // The debugger told where the breakpoints are bound (not an edit of them: the debugger is not asked again).
    public event Action<string> StatusChanged;

    // The status of the breakpoint that was set at a line, or null when the debugger did not tell (no program runs).
    public BreakpointStatus? StatusOf(string path, int requested)
    {
        List<BreakpointStatus>? list;
        if (__status.TryGetValue(Key(path), out list))
            for (int i = 0; i < list.Count; i++)
                if (list[i].Requested == requested)
                    return list[i];

        return null;
    }

    // The program ended: nothing is known of the code any more.
    public void ClearStatus()
    {
        List<string> paths = new List<string>();
        foreach (KeyValuePair<string, List<BreakpointStatus>> p in __status)
            paths.Add(p.Key);

        __status.Clear();
        for (int i = 0; i < paths.Count; i++)
            if (StatusChanged != null && __names.ContainsKey(paths[i]))
                StatusChanged(__names[paths[i]]);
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
