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

// What the documents (`/// <summary>`) say of a member, in the language that the compiler was asked for.
public class MemberDoc
{
    public string Summary = "";
    public string Returns = "";
    public string Value = "";
    public string Remarks = "";
    public string Example = "";
    public List<string[]> Params = new List<string[]>();            // {name, text}
    public List<string[]> TypeParams = new List<string[]>();        // {name, text}
    public List<string[]> Exceptions = new List<string[]>();        // {type, text}
}

public class MemberItem
{
    public string Name = "";
    public string Kind = "";
    public string Type = "";
    public string Signature = "";
    public bool IsStatic;
    public List<string[]> Parameters = new List<string[]>();    // of a method: {name, type, mode}
    public MemberDoc? Doc;
}

public class MemberList
{
    public string Path = "";
    public int Line;
    public int Column;
    public string Type = "";
    public bool Scope;                  // not after a point: what the code can name where it is (the members of the type that it is in)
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

// A type that the code of a file can name (the compiler tells them for the files that are completed).
public class TypeEntry
{
    public string Name = "";
    public string Namespace = "";
    public char Kind = 'c';             // c class, s struct, i interface, e enum
    public int Generics;                // the count of the generic params
    public MemberDoc? Doc;
}

public class FileTypes
{
    public string Path = "";
    public List<TypeEntry> Items = new List<TypeEntry>();
    public List<string> Used = new List<string>();      // the namespaces that the file uses (the others are written with their using)
}

public class FileKeywords
{
    public string Path = "";
    public List<int[]> Items = new List<int[]>();
    public List<int[]> Pending = new List<int[]>();     // the words that are keywords of a language that the file does not say yet (it needs it): {line, column, length}
}

// A way to fix a mistake at a place: the code that the compiler says the file needs (`using language lq;`), put before the line InsertLine.
public class QuickFix
{
    public int Line;                    // the place of the mistake, from 1
    public int Column;
    public int Length;
    public int InsertLine;              // the line before which the text is written
    public List<string> Titles = new List<string>();
    public List<string> Texts = new List<string>();
}

public class FileFixes
{
    public string Path = "";
    public List<QuickFix> Items = new List<QuickFix>();
}

public class ExpectedSet
{
    public string Lang = "";            // the language that has the place
    public string Path = "";
    public int Line;
    public int Column;
    public List<ExpectedItem> Items = new List<ExpectedItem>();
}

// A language that the compiler has (the factory): its names.
public class LanguageEntry
{
    public string Name = "";
    public string[] Aliases = new string[0];
    public string[] Full = new string[0];       // the full names (the namespace and the class, with and without System.)
}

// A name that a code can write for a language, and what it is.
public class LanguageName
{
    public const int Name = 0;
    public const int Alias = 1;
    public const int Full = 2;
    public const int Package = 3;
    public const int Given = 4;                 // a name that the file gives: using language xx = Full.Name;

    public string Text = "";
    public int Kind;
}

// The languages that a file can name: all of the ones that the compiler has (the libraries that the project uses have put theirs), the packages, and what the file
// changes (the names it gives, the ones that it hides for that).
public class FileLanguages
{
    public string Path = "";
    public List<LanguageEntry> Items = new List<LanguageEntry>();
    public List<string> Packages = new List<string>();
    public List<string[]> Given = new List<string[]>();     // {name, the language}
    public List<string> Hidden = new List<string>();

    // The names of `using language x`: the languages with their names and full names, and the packages.
    public List<LanguageName> UsingNames()
    {
        List<LanguageName> names = new List<LanguageName>();
        for (int i = 0; i < Items.Count; i++)
            AddNames(names, Items[i], null);

        for (int i = 0; i < Packages.Count; i++)
            names.Add(new LanguageName { Text = Packages[i], Kind = LanguageName.Package });

        return Sorted(names);
    }

    // The names that a block can use (<%x ... %>, ``x): the languages that can be a block, without the names that the file hides, with the names that it gives. The
    // directives of the text (when it is given) are the ones that count: the file may have changed since the compiler was asked.
    public List<LanguageName> BlockNames(string? text)
    {
        List<string> given = new List<string>();
        HashSet<string> hidden = new HashSet<string>();
        if (text == null)
        {
            for (int i = 0; i < Given.Count; i++)
                given.Add(Given[i][0]);

            for (int i = 0; i < Hidden.Count; i++)
                hidden.Add(Hidden[i]);
        }
        else
        {
            List<string[]> said = GivenIn(text);
            for (int i = 0; i < said.Count; i++)
            {
                LanguageEntry? target = Find(said[i][1]);
                if (target == null)
                    continue;

                given.Add(said[i][0]);
                hidden.Add(target.Name);
                for (int k = 0; k < target.Aliases.Length; k++)
                    hidden.Add(target.Aliases[k]);
            }
        }

        List<LanguageName> names = new List<LanguageName>();
        for (int i = 0; i < Items.Count; i++)
            AddNames(names, Items[i], hidden);

        for (int i = 0; i < given.Count; i++)
            names.Add(new LanguageName { Text = given[i], Kind = LanguageName.Given });

        return Sorted(names);
    }

    private static void AddNames(List<LanguageName> names, LanguageEntry item, HashSet<string>? hidden)
    {
        if (item.Name.Length > 0 && (hidden == null || !hidden.Contains(item.Name)))
            names.Add(new LanguageName { Text = item.Name, Kind = LanguageName.Name });

        for (int k = 0; k < item.Aliases.Length; k++)
            if (hidden == null || !hidden.Contains(item.Aliases[k]))
                names.Add(new LanguageName { Text = item.Aliases[k], Kind = LanguageName.Alias });

        for (int k = 0; k < item.Full.Length; k++)
            names.Add(new LanguageName { Text = item.Full[k], Kind = LanguageName.Full });
    }

    private static List<LanguageName> Sorted(List<LanguageName> names)
    {
        HashSet<string> seen = new HashSet<string>();
        List<LanguageName> result = new List<LanguageName>();
        for (int i = 0; i < names.Count; i++)
            if (seen.Add(names[i].Text))
                result.Add(names[i]);

        result.Sort((a, b) => string.Compare(a.Text, b.Text, StringComparison.OrdinalIgnoreCase));
        return result;
    }

    // The language that a name (a name, an alias, a full name) stands for.
    public LanguageEntry? Find(string name)
    {
        for (int i = 0; i < Items.Count; i++)
        {
            LanguageEntry item = Items[i];
            if (string.Compare(item.Name, name, StringComparison.OrdinalIgnoreCase) == 0)
                return item;

            for (int k = 0; k < item.Aliases.Length; k++)
                if (string.Compare(item.Aliases[k], name, StringComparison.OrdinalIgnoreCase) == 0)
                    return item;

            for (int k = 0; k < item.Full.Length; k++)
                if (item.Full[k] == name)
                    return item;
        }

        return null;
    }

    // The names that the head of a text gives to the languages: `using language xx = Full.Name;` -> {xx, Full.Name}.
    public static List<string[]> GivenIn(string text)
    {
        List<string[]> result = new List<string[]>();
        string[] lines = text.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("//") || line.StartsWith("#"))
                continue;

            if (!line.StartsWith("using ") && !line.StartsWith("import ") && !line.StartsWith("from "))
                break;

            if (!line.StartsWith("using language "))
                continue;

            string rest = line.Substring("using language ".Length);
            int semicolon = rest.IndexOf(';');
            if (semicolon >= 0)
                rest = rest.Substring(0, semicolon);

            int equals = rest.IndexOf('=');
            if (equals < 0)
                continue;

            string name = rest.Substring(0, equals).Trim();
            string target = rest.Substring(equals + 1).Trim();
            int paren = target.IndexOf('(');
            if (paren >= 0)
                target = target.Substring(0, paren).Trim();

            if (name.Length > 0 && target.Length > 0)
                result.Add(new string[] { name, target });
        }

        return result;
    }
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
    public List<FileLanguages> Languages = new List<FileLanguages>();
    public List<FileKeywords> Keywords = new List<FileKeywords>();   // the words that the grammars took as keywords, by file
    public List<FileTypes> Types = new List<FileTypes>();           // the types that the code of a file can name, by file
    public List<FileFixes> Fixes = new List<FileFixes>();           // what can be done about the mistakes of the compiler, by file
    public List<string[]> Namespaces = new List<string[]>();       // {path, name, name ...}: the namespaces that a file can name (`using x`)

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

            if (Str(o, "kind") == "members" || Str(o, "kind") == "scope")
            {
                MemberList list = new MemberList();
                list.Scope = Str(o, "kind") == "scope";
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
                        item.Doc = ReadDoc(m["doc"] as JsonObject);
                        JsonArray? parameters = m["parameters"] as JsonArray;
                        for (int p = 0; parameters != null && p < parameters.Count; p++)
                        {
                            JsonArray? row = parameters[p] as JsonArray;
                            if (row != null && row.Count >= 3)
                                item.Parameters.Add(new string[] { row[0]!.ToString(), row[1]!.ToString(), row[2]!.ToString() });
                        }
                        list.Items.Add(item);
                    }
                }

                map.Lists.Add(list);
                continue;
            }

            if (Str(o, "kind") == "keywords")
            {
                FileKeywords fk = new FileKeywords();
                fk.Path = Str(o, "file");
                JsonArray? rows = o["items"] as JsonArray;
                for (int k = 0; rows != null && k < rows.Count; k++)
                {
                    JsonArray? row = rows[k] as JsonArray;
                    if (row == null || row.Count < 3)
                        continue;

                    int ln = 0, col = 0, len = 0;
                    if (int.TryParse(row[0]!.ToString(), out ln) && int.TryParse(row[1]!.ToString(), out col) && int.TryParse(row[2]!.ToString(), out len))
                        fk.Items.Add(new int[] { ln, col, len });
                }

                JsonArray? pendingRows = o["pending"] as JsonArray;
                for (int k = 0; pendingRows != null && k < pendingRows.Count; k++)
                {
                    JsonArray? row = pendingRows[k] as JsonArray;
                    if (row == null || row.Count < 3)
                        continue;

                    int ln = 0, col = 0, len = 0;
                    if (int.TryParse(row[0]!.ToString(), out ln) && int.TryParse(row[1]!.ToString(), out col) && int.TryParse(row[2]!.ToString(), out len))
                        fk.Pending.Add(new int[] { ln, col, len });
                }

                map.Keywords.Add(fk);
                continue;
            }

            if (Str(o, "kind") == "types")
            {
                FileTypes ft = new FileTypes();
                ft.Path = Str(o, "file");
                JsonArray? rows = o["items"] as JsonArray;
                for (int k = 0; rows != null && k < rows.Count; k++)
                {
                    JsonArray? row = rows[k] as JsonArray;
                    if (row == null || row.Count < 4)
                        continue;

                    TypeEntry entry = new TypeEntry();
                    entry.Name = row[0]!.ToString();
                    entry.Namespace = row[1]!.ToString();
                    string kind = row[2]!.ToString();
                    entry.Kind = kind.Length > 0 ? kind[0] : 'c';
                    int generics = 0;
                    int.TryParse(row[3]!.ToString(), out generics);
                    entry.Generics = generics;
                    entry.Doc = row.Count > 4 ? ReadDoc(row[4] as JsonObject) : null;
                    ft.Items.Add(entry);
                }

                ft.Used.AddRange(Strings(o, "used"));
                map.Types.Add(ft);
                continue;
            }

            if (Str(o, "kind") == "fixes")
            {
                FileFixes ff = new FileFixes();
                ff.Path = Str(o, "file");
                JsonArray? fixes = o["items"] as JsonArray;
                for (int k = 0; fixes != null && k < fixes.Count; k++)
                {
                    JsonObject? f = fixes[k] as JsonObject;
                    if (f == null)
                        continue;

                    QuickFix fix = new QuickFix();
                    fix.Line = Int(f, "line");
                    fix.Column = Int(f, "column");
                    fix.Length = Int(f, "length");
                    fix.InsertLine = Int(f, "insertLine");
                    JsonArray? options = f["options"] as JsonArray;
                    for (int m = 0; options != null && m < options.Count; m++)
                    {
                        JsonObject? option = options[m] as JsonObject;
                        if (option == null)
                            continue;

                        fix.Titles.Add(Str(option, "title"));
                        fix.Texts.Add(Str(option, "text"));
                    }

                    if (fix.Titles.Count > 0)
                        ff.Items.Add(fix);
                }

                map.Fixes.Add(ff);
                continue;
            }

            if (Str(o, "kind") == "namespaces")
            {
                string[] items = Strings(o, "items");
                string[] row = new string[items.Length + 1];
                row[0] = Str(o, "file");
                for (int k = 0; k < items.Length; k++)
                    row[k + 1] = items[k];

                map.Namespaces.Add(row);
                continue;
            }

            if (Str(o, "kind") == "languages")
            {
                FileLanguages languages = new FileLanguages();
                languages.Path = Str(o, "file");

                JsonArray? entries = o["items"] as JsonArray;
                if (entries != null)
                {
                    for (int k = 0; k < entries.Count; k++)
                    {
                        JsonObject? m = entries[k] as JsonObject;
                        if (m == null)
                            continue;

                        LanguageEntry entry = new LanguageEntry();
                        entry.Name = Str(m, "name");
                        entry.Aliases = Strings(m, "aliases");
                        entry.Full = Strings(m, "full");
                        languages.Items.Add(entry);
                    }
                }

                languages.Packages.AddRange(Strings(o, "packages"));
                languages.Hidden.AddRange(Strings(o, "hidden"));

                JsonArray? given = o["given"] as JsonArray;
                if (given != null)
                {
                    for (int k = 0; k < given.Count; k++)
                    {
                        JsonObject? m = given[k] as JsonObject;
                        if (m != null)
                            languages.Given.Add(new string[] { Str(m, "name"), Str(m, "language") });
                    }
                }

                map.Languages.Add(languages);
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

    private static MemberDoc? ReadDoc(JsonObject? d)
    {
        if (d == null)
            return null;

        MemberDoc doc = new MemberDoc();
        doc.Summary = Str(d, "summary");
        doc.Returns = Str(d, "returns");
        doc.Value = Str(d, "value");
        doc.Remarks = Str(d, "remarks");
        doc.Example = Str(d, "example");
        ReadPairs(d["params"] as JsonArray, doc.Params);
        ReadPairs(d["typeparams"] as JsonArray, doc.TypeParams);
        ReadPairs(d["exceptions"] as JsonArray, doc.Exceptions);
        return doc;
    }

    private static void ReadPairs(JsonArray? rows, List<string[]> into)
    {
        for (int i = 0; rows != null && i < rows.Count; i++)
        {
            JsonArray? row = rows[i] as JsonArray;
            if (row != null && row.Count >= 2)
                into.Add(new string[] { row[0]!.ToString(), row[1]!.ToString() });
        }
    }

    private static string[] Strings(JsonObject o, string name)
    {
        JsonArray? array = o[name] as JsonArray;
        if (array == null)
            return new string[0];

        string[] result = new string[array.Count];
        for (int i = 0; i < result.Length; i++)
            result[i] = array[i] == null ? "" : array[i]!.ToString();

        return result;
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

    private Dictionary<int, List<SemanticUse>>? __byLine;
    private int __indexed = -1;

    // The names of types that are used in a line (from 1) of the file: the editor paints them as types. The lines are indexed once for the uses that are known.
    public List<SemanticUse>? TypeUsesOfLine(string path, int line)
    {
        if (__byLine == null || __indexed != Uses.Count)
        {
            Dictionary<int, List<SemanticUse>> index = new Dictionary<int, List<SemanticUse>>();
            for (int i = 0; i < Uses.Count; i++)
            {
                if (Uses[i].Kind != "type")
                    continue;

                List<SemanticUse>? list;
                if (!index.TryGetValue(Uses[i].Line, out list))
                {
                    list = new List<SemanticUse>();
                    index[Uses[i].Line] = list;
                }

                list.Add(Uses[i]);
            }

            __byLine = index;
            __indexed = Uses.Count;
        }

        List<SemanticUse>? found;
        if (!__byLine.TryGetValue(line, out found))
            return null;

        List<SemanticUse> result = new List<SemanticUse>();
        for (int i = 0; i < found.Count; i++)
            if (Same(found[i].Path, path))
                result.Add(found[i]);

        return result.Count == 0 ? null : result;
    }

    // The words of the file that the grammars took as keywords (null: the compiler has not told them): {line, column, length}, from 1.
    public FileKeywords? KeywordsOf(string path)
    {
        for (int i = 0; i < Keywords.Count; i++)
            if (Same(Keywords[i].Path, path))
                return Keywords[i];

        return null;
    }

    // The types that the code of a file can name (null: the compiler has not told them).
    public FileTypes? TypesOf(string path)
    {
        for (int i = 0; i < Types.Count; i++)
            if (Same(Types[i].Path, path))
                return Types[i];

        return null;
    }

    // What can be done about the mistakes of a file (null: nothing).
    public FileFixes? FixesOf(string path)
    {
        for (int i = 0; i < Fixes.Count; i++)
            if (Same(Fixes[i].Path, path))
                return Fixes[i];

        return null;
    }

    // The namespaces of a file that the last check could not tell (the code was broken before its usings: `using |`) are the ones that were known before.
    public void KeepNamespacesFrom(SemanticMap? before)
    {
        if (before == null || before == this)
            return;

        for (int i = 0; i < before.Namespaces.Count; i++)
        {
            bool has = false;
            for (int k = 0; k < Namespaces.Count && !has; k++)
                has = Same(Namespaces[k][0], before.Namespaces[i][0]);

            if (!has)
                Namespaces.Add(before.Namespaces[i]);
        }
    }

    // The namespaces that the file can name (null: the compiler has not told them).
    public List<LanguageName>? NamespacesOf(string path)
    {
        for (int i = 0; i < Namespaces.Count; i++)
        {
            if (!Same(Namespaces[i][0], path))
                continue;

            List<LanguageName> names = new List<LanguageName>();
            for (int k = 1; k < Namespaces[i].Length; k++)
                names.Add(new LanguageName { Text = Namespaces[i][k], Kind = LanguageName.Full });

            return names;
        }

        return null;
    }

    // The languages that the file can name.
    public FileLanguages? LanguagesOf(string path)
    {
        for (int i = 0; i < Languages.Count; i++)
        {
            if (Same(Languages[i].Path, path))
                return Languages[i];
        }

        return null;
    }

    // The members that follow the point that has the marker at the place.
    public MemberList? MembersAt(string path, int line)
    {
        for (int i = 0; i < Lists.Count; i++)
        {
            if (Lists[i].Line == line && !Lists[i].Scope && Same(Lists[i].Path, path))
                return Lists[i];
        }

        return null;
    }

    // What the code can name at the place that has the marker as a name (the members of the type that the code is in, the private ones too).
    public MemberList? ScopeAt(string path, int line)
    {
        for (int i = 0; i < Lists.Count; i++)
        {
            if (Lists[i].Line == line && Lists[i].Scope && Same(Lists[i].Path, path))
                return Lists[i];
        }

        return null;
    }
}
