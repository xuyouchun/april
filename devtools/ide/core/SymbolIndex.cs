/*
 *  April.Ide.Core.dll
 *
 *  SymbolIndex: the declarations of the source files of a workspace (see SymbolScanner), by name. Build reads the files of a tree; UpdateFile takes the text of a file that is
 *  open (changed and not saved). The index is lexical: a name can have many places.
 */

import System;
import April.DevTools.Languages;
import April.DevTools.Workspace;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Languages;
using April.DevTools.Workspace;

public class SymbolIndex
{
    private Dictionary<string, List<Symbol>> __files = new Dictionary<string, List<Symbol>>();

    // The files that are not read: the ones over this length.
    public static int MaxFileLength = 1000000;

    public int FileCount => __files.Count;

    public int SymbolCount
    {
        get
        {
            int n = 0;
            foreach (KeyValuePair<string, List<Symbol>> p in __files)
                n += p.Value.Count;

            return n;
        }
    }

    // Whether the index knows the language of the file (the C family).
    public static bool IsIndexed(string path)
    {
        string ext = Path.GetExtension(path).ToLower();
        return ext == ".cs" || ext == ".c" || ext == ".h" || ext == ".cpp" || ext == ".hpp" || ext == ".cc";
    }

    public void Build(FileNode root)
    {
        __files.Clear();
        Visit(root);
    }

    private void Visit(FileNode node)
    {
        for (int i = 0; i < node.Children.Count; i++)
        {
            FileNode c = node.Children[i];
            if (c.IsDirectory)
            {
                Visit(c);
                continue;
            }

            if (!IsIndexed(c.Path))
                continue;

            try
            {
                string text = File.ReadAllText(c.Path);
                if (text.Length <= MaxFileLength)
                    UpdateFile(c.Path, text);
            }
            catch (Exception)
            {
            }
        }
    }

    public void UpdateFile(string path, string text)
    {
        if (!IsIndexed(path))
            return;

        string key = PathUtil.Normalize(path);
        List<Symbol> list = SymbolScanner.Scan(Languages.ForPath(path), text);
        for (int i = 0; i < list.Count; i++)
            list[i].Path = key;

        __files[key.ToLower()] = list;
    }

    public void Remove(string path)
    {
        __files.Remove(PathUtil.Normalize(path).ToLower());
    }

    // The symbols that have the name (the types before the others), in the order of the paths.
    public List<Symbol> Find(string name)
    {
        List<Symbol> types = new List<Symbol>();
        List<Symbol> others = new List<Symbol>();
        List<string> keys = SortedKeys();

        for (int k = 0; k < keys.Count; k++)
        {
            List<Symbol> list = __files[keys[k]];
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Name == name || (list[i].Kind == SymbolKind.Namespace && list[i].Name.EndsWith("." + name)))
                {
                    if (list[i].IsType)
                        types.Add(list[i]);
                    else
                        others.Add(list[i]);
                }
            }
        }

        types.AddRange(others);
        return types;
    }

    // The symbols whose name has the text (case is not told): the ones that start with it first; at most max.
    public List<Symbol> Search(string query, int max)
    {
        string q = query.ToLower();
        List<Symbol> starts = new List<Symbol>();
        List<Symbol> has = new List<Symbol>();
        List<string> keys = SortedKeys();

        for (int k = 0; k < keys.Count; k++)
        {
            List<Symbol> list = __files[keys[k]];
            for (int i = 0; i < list.Count; i++)
            {
                string n = list[i].Name.ToLower();
                int at = n.IndexOf(q);
                if (at == 0)
                    starts.Add(list[i]);
                else if (at > 0)
                    has.Add(list[i]);
            }
        }

        starts.AddRange(has);
        if (starts.Count > max)
            starts.RemoveRange(max, starts.Count - max);

        return starts;
    }

    private List<string> SortedKeys()
    {
        List<string> keys = new List<string>();
        foreach (KeyValuePair<string, List<Symbol>> p in __files)
            keys.Add(p.Key);

        keys.Sort();
        return keys;
    }
}
