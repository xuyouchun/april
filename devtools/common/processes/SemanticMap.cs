/*
 *  April.DevTools.Processes.dll
 *
 *  SemanticMap: what the compiler says about the names of the code (april check with APRIL_SYMBOLS): the kind and the type of each name that is used, where it is
 *  declared, and the members that can follow a point where the editor put the name __april_complete__. The file is an object a line.
 */

using System;
using System.Collections;
using System.IO;
using System.Text.Json.Nodes;

public class SemanticUse
{
    public string Path = "";
    public int Line;                    // from 1
    public int Column;                  // from 1
    public int Length;
    public string Kind = "";            // local, param, field, property, event, method, type
    public string Name = "";
    public string Type = "";
    public string Signature = "";
    public string DefPath = "";
    public int DefLine;
    public int DefColumn;
    public int DefLength;

    public bool HasDefinition => DefPath.Length > 0 && DefLine > 0;

    // The text that a tip shows: "(field) Int32 Size", "(method) Box.Twice(System.Int32): Int32".
    public string Text
    {
        get
        {
            if (Kind == "method")
                return "(method) " + Signature + (Type.Length > 0 ? " : " + Type : "");
            if (Kind == "type")
                return "(type) " + Signature;
            return "(" + Kind + ") " + Type + " " + Name;
        }
    }
}

public class MemberItem
{
    public string Name = "";
    public string Kind = "";
    public string Type = "";
    public string Signature = "";
    public bool IsStatic;
}

public class MemberList
{
    public string Path = "";
    public int Line;
    public int Column;
    public string Type = "";
    public List<MemberItem> Items = new List<MemberItem>();
}

// What the grammar of a language takes at a place (the compiler, when the name __april_complete__ is where the code is completed): the tokens (keywords and signs) and the
// names of the rules (kinds of things: type, expression ...). A language of April can have changed them (Language.AdjustCompletion).
public class ExpectedItem
{
    public string Text = "";
    public bool IsRule;                 // the name of a rule, else a token
    public bool IsClass;                // a kind of words (name, cvalue): it is not written as it is
    public string As = "";              // the kinds of things that the mark [complete: ...] of the rule says (type, name, member, none), separated by commas
}

public class ExpectedSet
{
    public string Lang = "";            // the language that has the place
    public string Path = "";
    public int Line;
    public int Column;
    public List<ExpectedItem> Items = new List<ExpectedItem>();
}

public class SemanticMap
{
    public const string Marker = "__april_complete__";

    // A sign that no grammar takes: where a name is taken (the start of a statement) the grammar does not complain about Marker, and tells nothing; this one it does not
    // take anywhere, and what it takes in its place is what can be written there.
    public const string PlainMarker = "`";

    public List<SemanticUse> Uses = new List<SemanticUse>();
    public List<MemberList> Lists = new List<MemberList>();
    public List<ExpectedSet> Expected = new List<ExpectedSet>();

    // Reads the file that the compiler wrote; an empty map when there is no file.
    public static SemanticMap Load(string path)
    {
        if (!File.Exists(path))
        {
            IdeLog.Write("symbols: no file " + path);
            return new SemanticMap();
        }

        DateTime began = DateTime.Now;
        string text = File.ReadAllText(path);
        IdeLog.Write("symbols: read " + text.Length + " chars from " + path);
        SemanticMap map = Parse(text);
        IdeLog.Write("symbols: " + map.Uses.Count + " uses, " + map.Lists.Count + " member lists, " + (int)(DateTime.Now - began).TotalMilliseconds + " ms");
        return map;
    }

    public static SemanticMap Parse(string text)
    {
        SemanticMap map = new SemanticMap();
        string[] lines = text.Replace("\r", "").Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line[0] != '{')
                continue;

            JsonObject? o = null;
            try
            {
                o = JsonNode.Parse(line) as JsonObject;
            }
            catch (Exception)
            {
            }

            if (o == null)
                continue;

            if (Str(o, "kind") == "members")
            {
                MemberList list = new MemberList();
                list.Path = Str(o, "file");
                list.Line = Int(o, "line");
                list.Column = Int(o, "column");
                list.Type = Str(o, "type");

                JsonArray? items = o["items"] as JsonArray;
                if (items != null)
                {
                    for (int k = 0; k < items.Count; k++)
                    {
                        JsonObject? m = items[k] as JsonObject;
                        if (m == null)
                            continue;

                        MemberItem item = new MemberItem();
                        item.Name = Str(m, "name");
                        item.Kind = Str(m, "kind");
                        item.Type = Str(m, "type");
                        item.Signature = Str(m, "signature");
                        item.IsStatic = Str(m, "static") == "true";
                        list.Items.Add(item);
                    }
                }

                map.Lists.Add(list);
                continue;
            }

            if (Str(o, "kind") == "expected")
            {
                ExpectedSet set = new ExpectedSet();
                set.Lang = Str(o, "lang");
                set.Path = Str(o, "file");
                set.Line = Int(o, "line");
                set.Column = Int(o, "column");

                JsonArray? items = o["items"] as JsonArray;
                if (items != null)
                {
                    for (int k = 0; k < items.Count; k++)
                    {
                        JsonObject? m = items[k] as JsonObject;
                        if (m == null)
                            continue;

                        ExpectedItem item = new ExpectedItem();
                        item.Text = Str(m, "text");
                        item.IsRule = Str(m, "kind") == "rule";
                    item.IsClass = Str(m, "kind") == "class";
                        item.As = Str(m, "as");
                        set.Items.Add(item);
                    }
                }

                map.Expected.Add(set);
                continue;
            }

            SemanticUse u = new SemanticUse();
            u.Path = Str(o, "file");
            u.Line = Int(o, "line");
            u.Column = Int(o, "column");
            u.Length = Int(o, "length");
            u.Kind = Str(o, "kind");
            u.Name = Str(o, "name");
            u.Type = Str(o, "type");
            u.Signature = Str(o, "signature");
            u.DefPath = Str(o, "defFile");
            u.DefLine = Int(o, "defLine");
            u.DefColumn = Int(o, "defColumn");
            u.DefLength = Int(o, "defLength");
            map.Uses.Add(u);
        }

        return map;
    }

    private static string Str(JsonObject o, string name)
    {
        JsonNode? n = o[name];
        return n == null ? "" : n.ToString();
    }

    private static int Int(JsonObject o, string name)
    {
        int v;
        return int.TryParse(Str(o, name), out v) ? v : 0;
    }

    // The path with "/", the "." and ".." folded, in lower case: the compiler tells the paths of a project as they were written (a/../b).
    public static string Canonical(string path)
    {
        string[] parts = path.Replace('\\', '/').Split('/');
        List<string> kept = new List<string>();
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            if (part == ".")
                continue;

            if (part == ".." && kept.Count > 0 && kept[kept.Count - 1] != "..")
                kept.RemoveAt(kept.Count - 1);
            else
                kept.Add(part);
        }

        return string.Join("/", kept.ToArray()).ToLower();
    }

    private static bool Same(string a, string b)
    {
        return Canonical(a) == Canonical(b);
    }

    // What the languages that have the place at the line take there (one set for each language).
    public List<ExpectedSet> ExpectedAt(string path, int line)
    {
        List<ExpectedSet> list = new List<ExpectedSet>();
        for (int i = 0; i < Expected.Count; i++)
        {
            if (Expected[i].Line == line && Same(Expected[i].Path, path))
                list.Add(Expected[i]);
        }

        return list;
    }

    // The name at the place (line and column from 1; the column may be anywhere in the name).
    public SemanticUse? UseAt(string path, int line, int column)
    {
        for (int i = 0; i < Uses.Count; i++)
        {
            SemanticUse u = Uses[i];
            if (u.Line == line && column >= u.Column && column <= u.Column + u.Length && Same(u.Path, path))
                return u;
        }

        return null;
    }

    // The members that follow the point that has the marker at the place.
    public MemberList? MembersAt(string path, int line)
    {
        for (int i = 0; i < Lists.Count; i++)
        {
            if (Lists[i].Line == line && Same(Lists[i].Path, path))
                return Lists[i];
        }

        return null;
    }
}
