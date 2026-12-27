/*
 *  April.DevTools.Workspace.dll
 *
 *  ProjectTemplate: what the wizard of a new project offers: a name, a description, the tags, the kind of the program, what it imports, and the sources that it makes (one set per main
 *  language: the first main language that the user chose tells which). The templates of the IDE are in BuiltinTemplates; the user can add folders that have a template.xml:
 *
 *    <template><id>my</id><name>My App</name><description>...</description><type>console</type><icon>console</icon>
 *      <tags><tag>Console</tag></tags><imports><import>System.Forms</import></imports>
 *      <files><file><language>csharp</language><source>Program.cs</source><target>Program.cs</target></file></files></template>
 *
 *  The text of the sources and the targets has $name$ (the name of the project) and $identifier$ (the name as an identifier).
 */

using System;
using System.Collections;
using April.DevTools.Languages;
using System.IO;
using System.Text.Xml;

public class TemplateFile
{
    public string Language = "";        // "csharp", "vb"; "" for every language
    public string Target = "";          // the path in the project folder
    public string Content = "";
}

public class ProjectTemplate
{
    public string Id = "";
    public string Name = "";
    public string Description = "";
    public string Type = "console";     // console, forms, library
    public string Kind = "";            // the name of the type of the project (ProjectKinds): the languages that can finish it make its first source; "" is the id
    public string Icon = "";            // console, forms, library, empty: tells the icon
    public List<string> Tags = new List<string>();
    public List<string> Imports = new List<string>();
    public List<TemplateFile> Files = new List<TemplateFile>();

    // Whether the text is in the name, the description or a tag (case is not told); everything matches an empty text.
    public bool Matches(string text)
    {
        string t = text.Trim().ToLower();
        if (t.Length == 0)
            return true;

        if (Name.ToLower().Contains(t) || Description.ToLower().Contains(t))
            return true;

        for (int i = 0; i < Tags.Count; i++)
            if (Tags[i].ToLower().Contains(t))
                return true;

        return false;
    }

    // Whether the template has its own sources for the language (it does not need the language to finish the project).
    public bool HasFilesFor(string language)
    {
        for (int i = 0; i < Files.Count; i++)
            if (Files[i].Language == language)
                return true;

        return false;
    }

    // Whether the wizard offers the language (a key of ProjectLanguage) for the template: the language finishes the type of the project, or the template has sources of its own for it.
    public static bool Offers(ProjectTemplate template, ProjectLanguage language)
    {
        if (!language.Main)
            return true;

        if (template.HasFilesFor(language.Key))
            return true;

        string kind = template.Kind.Length > 0 ? template.Kind : template.Id;
        for (int i = 0; i < Languages.All.Count; i++)
        {
            LanguageSupport l = Languages.All[i];
            if (l.ProjectKey == language.Key && l.GetProjectKinds().Contains(kind))
                return true;
        }

        return false;
    }

    public ProjectTemplate Add(string language, string target, string content)
    {
        TemplateFile f = new TemplateFile();
        f.Language = language;
        f.Target = target;
        f.Content = content;
        Files.Add(f);
        return this;
    }

    // The template of a folder (template.xml and the sources next to it).
    public static ProjectTemplate Load(string xmlPath)
    {
        XmlDocument doc = new XmlDocument();
        doc.Load(xmlPath);
        XmlElement? root = doc.DocumentElement;
        if (root == null || root.Name != "template")
            throw new InvalidOperationException("not a template file: " + xmlPath);

        string dir = Path.GetDirectoryName(Path.GetFullPath(xmlPath)) ?? ".";
        ProjectTemplate t = new ProjectTemplate();
        t.Id = ProjectFileXml.Text(root, "id");
        t.Name = ProjectFileXml.Text(root, "name");
        t.Description = ProjectFileXml.Text(root, "description");
        string type = ProjectFileXml.Text(root, "type");
        if (type.Length > 0)
            t.Type = type;

        t.Kind = ProjectFileXml.Text(root, "kind");
        t.Icon = ProjectFileXml.Text(root, "icon");
        t.Tags = ProjectFileXml.List(root, "tags", "tag", "");
        t.Imports = ProjectFileXml.List(root, "imports", "import", "");

        if (t.Id.Length == 0)
            t.Id = Path.GetFileName(dir);

        if (t.Name.Length == 0)
            t.Name = t.Id;

        if (t.Kind.Length == 0)
            t.Kind = t.Id;

        for (XmlNode? n = root.FirstChild; n != null; n = n.NextSibling)
        {
            if (n.NodeType != XmlNodeType.Element || n.Name != "files")
                continue;

            for (XmlNode? c = n.FirstChild; c != null; c = c.NextSibling)
            {
                if (c.NodeType != XmlNodeType.Element || c.Name != "file")
                    continue;

                XmlElement e = (XmlElement)c;
                string source = ProjectFileXml.Text(e, "source");
                if (source.Length == 0)
                    continue;

                string target = ProjectFileXml.Text(e, "target");
                t.Add(ProjectFileXml.Text(e, "language"), target.Length > 0 ? target : source, File.ReadAllText(dir + "/" + source));
            }
        }

        return t;
    }

    // The templates of the folders below `root` (root/<name>/template.xml); a folder that cannot be read is left out.
    public static List<ProjectTemplate> LoadFolder(string root)
    {
        List<ProjectTemplate> r = new List<ProjectTemplate>();
        if (!Directory.Exists(root))
            return r;

        string[] dirs = Directory.GetDirectories(root);
        Array.Sort(dirs);
        for (int i = 0; i < dirs.Length; i++)
        {
            string xml = dirs[i] + "/template.xml";
            if (!File.Exists(xml))
                continue;

            try
            {
                r.Add(Load(xml));
            }
            catch (Exception)
            {
            }
        }

        return r;
    }
}

// A language that a project can use (<languages> of the project file). The main ones (C#, Visual Basic) are the ones of the source files; the others add words and forms to them.
// (The language science is not here: it cannot be merged with the main languages of a project; the library System.ScientificComputing is a reference of the wizard.)
public class ProjectLanguage
{
    public string Key;                  // what the project file says
    public string Title;
    public string Description;
    public bool Main;
    public string Extension;            // of the sources of a main language
    public string Import = "";          // the assembly that the language needs (none of the languages here needs one)

    public ProjectLanguage(string key, string title, string description, bool main, string extension)
    {
        Key = key;
        Title = title;
        Description = description;
        Main = main;
        Extension = extension;
    }

    public static List<ProjectLanguage> All()
    {
        List<ProjectLanguage> r = new List<ProjectLanguage>();
        // The main languages are the ones that say they can make a project (LanguageSupport.ProjectKey): C#, Visual Basic and the ones that a library adds.
        for (int i = 0; i < Languages.All.Count; i++)
        {
            LanguageSupport l = Languages.All[i];
            if (l.ProjectKey.Length == 0)
                continue;

            string extension = l.Extensions.Length > 0 ? l.Extensions[0].TrimStart('.') : "";
            r.Add(new ProjectLanguage(l.ProjectKey, l.ProjectTitle, l.ProjectDescription, true, extension));
        }

        r.Add(new ProjectLanguage("linq", "Linq", "Queries over collections", false, ""));
        r.Add(new ProjectLanguage("loom", "Loom", "Parallel pipelines, groups and reductions", false, ""));
        r.Add(new ProjectLanguage("patterns", "Patterns", "is, switch, positional, list and property patterns", false, ""));
        r.Add(new ProjectLanguage("literals", "Literals", "Tagged raw strings: json and xml with holes", false, ""));
        r.Add(new ProjectLanguage("records", "Records", "Records: value equality, with, deconstruction", false, ""));
        r.Add(new ProjectLanguage("ranges", "Ranges", "Index from the end (^1) and ranges (1..3)", false, ""));
        r.Add(new ProjectLanguage("collections", "Collections", "Collection literals and expressions", false, ""));
        r.Add(new ProjectLanguage("async", "Async", "await expressions and async lambdas", false, ""));
        r.Add(new ProjectLanguage("extensions", "Extensions", "Extension methods and extension blocks", false, ""));
        r.Add(new ProjectLanguage("dynamic", "Dynamic", "The type dynamic and late-bound operations", false, ""));
        return r;
    }

    public static ProjectLanguage? Find(string key)
    {
        List<ProjectLanguage> all = All();
        for (int i = 0; i < all.Count; i++)
            if (all[i].Key == key)
                return all[i];

        return null;
    }
}
