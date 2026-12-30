/*
 *  April.Ide.Core.dll
 *
 *  EditorKinds: the ways to open a file in a tab. Every file can be opened as code (the text editor, kind "code", made by the tabs); a library adds others (the designer of
 *  forms, the editor of resources): a kind tells which files it takes, whether it is the one that a double click opens, and makes the control of the tab for a document.
 *  The tabs of a document that is open are one for each kind; they share the document, so the text is one.
 *
 *  FileMenu: what a library adds to the menu of the right button on a file (in the explorer): a function gives the items for a path.
 *
 *  EditorHost: how a library asks the IDE to open a file (in a kind, at a line); the shell sets it.
 */

using System;
using System.Collections;
using System.Forms;

public class EditorKind
{
    public string Id = "";
    public string Title = "";                       // "Design": the tab of MainForm.form is "MainForm.form [Design]"
    public IconKind Icon = IconKind.File;
    public bool IsDefault;                          // a double click opens the files that it takes in this kind
    public Func<bool, string> Accepts = (path) => false;
    public Func<Control, Document> Create = (document) => new Panel();

    public EditorKind(string id, string title)
    {
        Id = id;
        Title = title;
    }
}

public static class EditorKinds
{
    public const string Code = "code";

    public static List<EditorKind> All = new List<EditorKind>();

    public static void Add(EditorKind kind)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].Id == kind.Id)
            {
                All[i] = kind;
                return;
            }

        All.Add(kind);
    }

    public static EditorKind? Find(string id)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].Id == id)
                return All[i];

        return null;
    }

    // The kind that opens the file by a double click: the first default one that takes it, else the code.
    public static string DefaultFor(string path)
    {
        for (int i = 0; i < All.Count; i++)
            if (All[i].IsDefault && All[i].Accepts(path))
                return All[i].Id;

        return Code;
    }

    // Whether the kind can open the file (the code can open any).
    public static bool Takes(string id, string path)
    {
        if (id == Code)
            return true;

        EditorKind? kind = Find(id);
        return kind != null && kind.Accepts(path);
    }

    // The title of the kind in a tab ("" for the code).
    public static string TitleOf(string id)
    {
        EditorKind? kind = Find(id);
        return id == Code || kind == null ? "" : kind.Title;
    }
}

public class FileMenuItem
{
    public string Text = "";
    public IconKind Icon = IconKind.File;
    public Action<string> Run = (path) => { };
    public List<FileMenuItem> Children = new List<FileMenuItem>();      // when it has some, the item is a submenu (Run is not used)

    public FileMenuItem(string text, IconKind icon, Action<string> run)
    {
        Text = text;
        Icon = icon;
        Run = run;
    }
}

public static class FileMenu
{
    public static List<Func<List<FileMenuItem>, string>> Sources = new List<Func<List<FileMenuItem>, string>>();

    public static void Add(Func<List<FileMenuItem>, string> source)
    {
        Sources.Add(source);
    }

    // The items of the libraries for the file.
    public static List<FileMenuItem> ItemsFor(string path)
    {
        List<FileMenuItem> items = new List<FileMenuItem>();
        for (int i = 0; i < Sources.Count; i++)
        {
            List<FileMenuItem> some = Sources[i](path);
            for (int k = 0; k < some.Count; k++)
                items.Add(some[k]);
        }

        return items;
    }
}

public static class EditorHost
{
    // Opens the file in the kind of tab (EditorKinds.Code: the code), at the line (1 based; 0: where it is). The shell sets it.
    public static Action<string, string, int> Opener = (path, kind, line) => { };

    public static void Open(string path, string kind, int line)
    {
        Opener(path, kind, line);
    }

    // Changes the text of a file through the IDE: when the file is open its document is edited (one step of the undo), else the file is written. The function gets the text
    // that the file has and gives the new one. The shell sets it; gives false when the file cannot be read.
    public static Func<bool, string, Func<string, string>> TextEditor = (path, change) => false;

    // A library made a file (the code beside a form): the shell puts it in the project of the file that it is beside, shows it in the explorer and opens it.
    public static Action<string, string> FileCreated = (path, beside) => { };

    public static void CreateFile(string path, string beside)
    {
        FileCreated(path, beside);
    }

    public static bool EditText(string path, Func<string, string> change)
    {
        return TextEditor(path, change);
    }

    // The tab that is shown changed: the library that has a window beside the tabs (the toolbox) follows it. The shell raises it with the control of the active tab (null: none).
    public static event Action ActiveChanged;
    private static Control __active = null;

    public static Control? Active => __active;

    public static void SetActive(Control? content)
    {
        __active = content;
        if (ActiveChanged != null)
            ActiveChanged();
    }
}
