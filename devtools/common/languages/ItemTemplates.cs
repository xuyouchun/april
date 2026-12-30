/*
 *  April.DevTools.Languages.dll
 *
 *  Item templates: what a language offers for "Add New Item": the list of its templates, and the files that one of them makes. The IDE does not know what a language
 *  writes: the language decides the names, the extensions, the namespace and the text. A language that has no files (the small ones) offers no template.
 *  The parameters are classes, so that more can be told later without a change of the interface.
 */

using System;
using System.Collections;

// Where the item is added: what the IDE tells to the language.
public class ItemContext
{
    public string ProjectName = "";         // the name of the project (its file name without the extension)
    public string ProjectDirectory = "";    // the directory of the project
    public string ProjectType = "";         // the type of the project (exe, library, ...), "" when it is not known
    public string TargetFolder = "";        // the folder in which the item is added (the directory of the project when it is added to the project itself)

    public ItemContext(string projectName, string projectDirectory, string targetFolder)
    {
        ProjectName = projectName;
        ProjectDirectory = projectDirectory;
        TargetFolder = targetFolder;
    }

    // The folder of the item, relative to the project, with "/" ("" for the project directory itself).
    public string RelativeFolder
    {
        get
        {
            string root = ProjectDirectory.Replace('\\', '/').TrimEnd('/');
            string folder = TargetFolder.Replace('\\', '/').TrimEnd('/');
            if (folder.Length > root.Length && folder.ToLower().StartsWith(root.ToLower() + "/"))
                return folder.Substring(root.Length + 1);

            return "";
        }
    }
}

// A template that a language offers.
public class ItemTemplate
{
    public string Id = "";                  // unique in its language
    public string Name = "";                // "Class"
    public string Description = "";         // what it makes
    public string Category = "Code";        // the sub-category of the dialog: "Code", "General", ...
    public string DefaultName = "";         // the name that is proposed, with the extension: "Class1.cs"; the number of it makes it not exist (Class2.cs, ...)
    public byte[] Icon = new byte[0];       // the image of the icon (PNG); empty: the IDE draws its own

    public ItemTemplate(string id, string name, string description, string category, string defaultName)
    {
        Id = id;
        Name = name;
        Description = description;
        Category = category;
        DefaultName = defaultName;
    }
}

// What a template is asked for: its id, the name that the person wrote, and where it is added.
public class ItemRequest
{
    public string TemplateId = "";
    public string Name = "";                // as it was written: with or without the extension
    public ItemContext Context;

    public ItemRequest(string templateId, string name, ItemContext context)
    {
        TemplateId = templateId;
        Name = name;
        Context = context;
    }
}

// A class that the code beside a file declares a part of: the first of the list is the one of the namespace, the next ones are nested in it (MainForm, then Resources).
public class CompanionType
{
    public string Name = "";
    public bool IsStatic;                   // a static class (the class Resources that the language `res` makes)

    public CompanionType(string name, bool isStatic)
    {
        Name = name;
        IsStatic = isStatic;
    }
}

// A file of a language that has no code of its own (`Form1.form`, `Form1.form.res`) and the code that goes beside it: parts of the same classes, in a language that can write
// them (Form1.form.cs, Form1.form.vb). What the file tells (LanguageSupport.DescribeCompanion) and the IDE gives to the language that writes the code.
public class CompanionRequest
{
    public string Path = "";                // the file that the code goes beside: "C:/p/Form1.form"
    public string Kind = "";                // the language of that file ("form", "res")
    public List<CompanionType> Types = new List<CompanionType>();       // the classes of the file, the outer one first: MainForm, MainForm.Resources
    public string Namespace = "";           // their namespace, "" when it has none

    public CompanionRequest(string path, string kind, List<CompanionType> types, string ns)
    {
        Path = path;
        Kind = kind;
        Types = types;
        Namespace = ns;
    }

    // A file that is a part of one class.
    public CompanionRequest(string path, string kind, string className, string ns)
    {
        Path = path;
        Kind = kind;
        Types.Add(new CompanionType(className, false));
        Namespace = ns;
    }

    // The outer class.
    public string ClassName => Types.Count > 0 ? Types[0].Name : "";
}

// The code file that a language makes for a CompanionRequest: its file is the path of the file with the extension of the language added (Form1.form + .cs).
public class CompanionCode
{
    public string Text = "";

    public CompanionCode(string text)
    {
        Text = text;
    }
}

// A file that a template makes. The IDE writes it: nothing is written by the language.
public class ItemFile
{
    public string Path = "";                // relative to the target folder, with "/" ("Class1.cs", "Forms/Main.cs")
    public string Content = "";

    public ItemFile(string path, string content)
    {
        Path = path;
        Content = content;
    }
}

// The project that was just made: what the IDE tells to a language that can finish it, and where the language adds what it needs (the first source of the project).
public class ProjectFinish
{
    public string Kind = "";                // the name of the type of the project: console, forms, library, empty (ProjectKinds)
    public string Name = "";                // the name of the project
    public string Directory = "";           // the folder of the project
    public List<ItemFile> Files = new List<ItemFile>();     // the files to write in the folder of the project (paths with "/")
    public List<string> Imports = new List<string>();       // the assemblies to import besides the ones of the template
    public List<string> Patterns = new List<string>();      // the patterns of the files that the project has besides the ones of the main languages ("*.form")

    public ProjectFinish(string kind, string name, string directory)
    {
        Kind = kind;
        Name = name;
        Directory = directory;
    }

    // The name as an identifier.
    public string Identifier => ItemText.Identifier(Name);

    public void Add(string path, string content)
    {
        Files.Add(new ItemFile(path, content));
    }

    // The first window of a forms app: MainForm.form (the layout; the code of the window is in MainForm.form.cs or .vb) and its resources (MainForm.form.res).
    public string FormLayout => Fill("form MainForm : Window\n{\n    title: \"$name$\"\n    size: 800 x 600\n\n    Label hello (text: \"Hello, April!\", dock: top)\n}\n");

    public static string FormResources => "resources MainForm\n{\n}\n";

    // The text of a source: $name$ is the name of the project.
    public string Fill(string text) => text.Replace("$name$", Name).Replace("$identifier$", Identifier);
}

// The names of the types of the projects that the wizard makes (ProjectTemplate.Kind of its templates). A language says which ones it can finish.
public static class ProjectKinds
{
    public const string Console = "console";
    public const string Forms = "forms";
    public const string Library = "library";
    public const string Empty = "empty";
}

// The helpers that the languages share when they write an item.
public static class ItemText
{
    // A name that is an identifier: letters, digits and "_"; a digit at the start gets "_" before it; "Item" when nothing is left.
    public static string Identifier(string text)
    {
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsLetterOrDigit(c) || c == '_')
                b.Append(c);
            else if (b.Length > 0 && b[b.Length - 1] != '_')
                b.Append('_');
        }

        string s = b.ToString().Trim('_');
        if (s.Length == 0)
            return "Item";

        return char.IsDigit(s[0]) ? "_" + s : s;
    }

    // The name without the extension (when it has the given one): "Foo.cs" -> "Foo".
    public static string WithoutExtension(string name, string extension)
    {
        if (name.ToLower().EndsWith(extension.ToLower()))
            return name.Substring(0, name.Length - extension.Length);

        return name;
    }

    // The namespace of the folder: the project and the folders as identifiers, "A.B.C".
    public static string Namespace(ItemContext c)
    {
        string result = Identifier(c.ProjectName);
        string folder = c.RelativeFolder;
        if (folder.Length > 0)
        {
            string[] parts = folder.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                    result += "." + Identifier(parts[i]);
            }
        }

        return result;
    }
}
