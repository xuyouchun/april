/*
 *  April.DevTools.Workspace.dll
 *
 *  ProjectInfo / SolutionInfo: the .project and .solution files of April (XML).
 *
 *    <project><name>X</name><languages><language>c</language></languages><files><file><path>*.cs</path></file></files></project>
 *    <solution><name>X</name><projects><project><path>a/a.project</path></project></projects></solution>
 *
 *  A solution can group its projects in folders (only for the views; the build takes <projects>, which lists all of them):
 *    <folders><folder><name>Common</name><folders>...</folders><projects><project><path>a/a.project</path></project></projects></folder></folders>
 *
 *  A project tells what it uses in <imports>: the name of another project of the solution (a project reference), else of an assembly (an apl reference).
 */

using System;
using System.Collections;
using System.IO;
using System.Text.Xml;

public class ProjectInfo
{
    public string Name = "";
    public string Path = "";                                    // the file ("" when it is not saved)
    public List<string> Languages = new List<string>();
    public List<string> Files = new List<string>();             // the patterns of the files: "*.cs", "Text/*.cs"
    public List<string> Imports = new List<string>();           // the names of the projects and assemblies that it uses
    public List<string> Folders = new List<string>();           // the folders that the project names (empty ones are shown in the tree too): "Text", "Text/Sub"
    public string Type = "";                                    // "library", "exe" ...; "" when it is not told

    public string Directory => Path.Length == 0 ? "" : (System.IO.Path.GetDirectoryName(Path) ?? "");

    public static ProjectInfo Load(string path)
    {
        XmlDocument doc = new XmlDocument();
        doc.Load(path);

        ProjectInfo p = new ProjectInfo();
        p.Path = PathUtil.Normalize(System.IO.Path.GetFullPath(path));

        XmlElement? root = doc.DocumentElement;
        if (root == null || root.Name != "project")
            throw new InvalidOperationException("not a project file: " + path);

        p.Name = ProjectFileXml.Text(root, "name");
        p.Languages = ProjectFileXml.List(root, "languages", "language", "");
        p.Files = ProjectFileXml.List(root, "files", "file", "path");
        p.Imports = ProjectFileXml.List(root, "imports", "import", "");
        p.Folders = ProjectFileXml.List(root, "folders", "folder", "path");
        p.Type = ProjectFileXml.Text(root, "type");
        return p;
    }

    public void Save()
    {
        Save(Path);
    }

    public void Save(string path)
    {
        XmlDocument doc = new XmlDocument();
        doc.AppendChild(doc.CreateXmlDeclaration("1.0", "utf-8", null));
        XmlElement root = doc.CreateElement("project");
        doc.AppendChild(root);

        ProjectFileXml.Add(doc, root, "name", Name);
        if (Type.Length > 0)
            ProjectFileXml.Add(doc, root, "type", Type);

        if (Imports.Count > 0)
            ProjectFileXml.AddList(doc, root, "imports", "import", "", Imports);

        ProjectFileXml.AddList(doc, root, "languages", "language", "", Languages);
        ProjectFileXml.AddList(doc, root, "files", "file", "path", Files);
        if (Folders.Count > 0)
            ProjectFileXml.AddList(doc, root, "folders", "folder", "path", Folders);

        File.WriteAllText(path, ProjectFileXml.Format(doc));
        Path = PathUtil.Normalize(System.IO.Path.GetFullPath(path));
    }
}

// A folder of a solution: a group of projects (and of folders) in the views.
public class SolutionFolder
{
    public string Name = "";
    public List<SolutionFolder> Folders = new List<SolutionFolder>();
    public List<string> Projects = new List<string>();          // the paths of the projects as they are written in the solution
}

public class SolutionInfo
{
    public string Name = "";
    public string Path = "";
    public List<string> Projects = new List<string>();          // the paths of the project files as they are written (relative to the solution)
    public List<SolutionFolder> Folders = new List<SolutionFolder>();   // the groups of the views; the projects that are in none are at the top

    public string Directory => Path.Length == 0 ? "" : (System.IO.Path.GetDirectoryName(Path) ?? "");

    // The full path of the project i.
    public string ProjectPath(int i) => PathUtil.Resolve(Directory, Projects[i]);

    public static SolutionInfo Load(string path)
    {
        XmlDocument doc = new XmlDocument();
        doc.Load(path);

        SolutionInfo s = new SolutionInfo();
        s.Path = PathUtil.Normalize(System.IO.Path.GetFullPath(path));

        XmlElement? root = doc.DocumentElement;
        if (root == null || root.Name != "solution")
            throw new InvalidOperationException("not a solution file: " + path);

        s.Name = ProjectFileXml.Text(root, "name");
        s.Projects = ProjectFileXml.List(root, "projects", "project", "path");
        s.Folders = ProjectFileXml.ReadFolders(root);
        return s;
    }

    public void Save()
    {
        Save(Path);
    }

    public void Save(string path)
    {
        XmlDocument doc = new XmlDocument();
        doc.AppendChild(doc.CreateXmlDeclaration("1.0", "utf-8", null));
        XmlElement root = doc.CreateElement("solution");
        doc.AppendChild(root);

        ProjectFileXml.Add(doc, root, "name", Name);
        ProjectFileXml.AddList(doc, root, "projects", "project", "path", Projects);
        if (Folders.Count > 0)
            ProjectFileXml.AddFolders(doc, root, Folders);

        File.WriteAllText(path, ProjectFileXml.Format(doc));
        Path = PathUtil.Normalize(System.IO.Path.GetFullPath(path));
    }

    // Whether the project (as it is written in Projects) is in a folder.
    public bool IsInFolder(string project) => InFolders(Folders, project);

    private static bool InFolders(List<SolutionFolder> folders, string project)
    {
        for (int i = 0; i < folders.Count; i++)
            if (folders[i].Projects.Contains(project) || InFolders(folders[i].Folders, project))
                return true;

        return false;
    }
}

// The small things of reading and writing the XML of the two.
internal static class ProjectFileXml
{
    public static string Text(XmlElement parent, string name)
    {
        for (XmlNode? n = parent.FirstChild; n != null; n = n.NextSibling)
            if (n.NodeType == XmlNodeType.Element && n.Name == name)
                return n.InnerText.Trim();

        return "";
    }

    // <list><item>text</item> ...</list>; or <item><path>text</path></item> when sub is not "".
    public static List<string> List(XmlElement parent, string list, string item, string sub)
    {
        List<string> r = new List<string>();
        for (XmlNode? n = parent.FirstChild; n != null; n = n.NextSibling)
        {
            if (n.NodeType != XmlNodeType.Element || n.Name != list)
                continue;

            for (XmlNode? c = n.FirstChild; c != null; c = c.NextSibling)
            {
                if (c.NodeType != XmlNodeType.Element || c.Name != item)
                    continue;

                string text = sub.Length == 0 ? c.InnerText.Trim() : Text((XmlElement)c, sub);
                if (text.Length > 0)
                    r.Add(text);
            }
        }

        return r;
    }

    // <folders><folder><name>..</name><folders>..</folders><projects>..</projects></folder></folders>
    public static List<SolutionFolder> ReadFolders(XmlElement parent)
    {
        List<SolutionFolder> r = new List<SolutionFolder>();
        for (XmlNode? n = parent.FirstChild; n != null; n = n.NextSibling)
        {
            if (n.NodeType != XmlNodeType.Element || n.Name != "folders")
                continue;

            for (XmlNode? c = n.FirstChild; c != null; c = c.NextSibling)
            {
                if (c.NodeType != XmlNodeType.Element || c.Name != "folder")
                    continue;

                XmlElement e = (XmlElement)c;
                SolutionFolder f = new SolutionFolder();
                f.Name = Text(e, "name");
                f.Folders = ReadFolders(e);
                f.Projects = List(e, "projects", "project", "path");
                r.Add(f);
            }
        }

        return r;
    }

    public static void AddFolders(XmlDocument doc, XmlElement parent, List<SolutionFolder> folders)
    {
        XmlElement l = doc.CreateElement("folders");
        for (int i = 0; i < folders.Count; i++)
        {
            XmlElement e = doc.CreateElement("folder");
            Add(doc, e, "name", folders[i].Name);
            if (folders[i].Folders.Count > 0)
                AddFolders(doc, e, folders[i].Folders);

            AddList(doc, e, "projects", "project", "path", folders[i].Projects);
            l.AppendChild(e);
        }

        parent.AppendChild(l);
    }

    public static void Add(XmlDocument doc, XmlElement parent, string name, string text)
    {
        XmlElement e = doc.CreateElement(name);
        e.AppendChild(doc.CreateTextNode(text));
        parent.AppendChild(e);
    }

    public static void AddList(XmlDocument doc, XmlElement parent, string list, string item, string sub, List<string> values)
    {
        XmlElement l = doc.CreateElement(list);
        for (int i = 0; i < values.Count; i++)
        {
            XmlElement e = doc.CreateElement(item);
            if (sub.Length == 0)
                e.AppendChild(doc.CreateTextNode(values[i]));
            else
                Add(doc, e, sub, values[i]);

            l.AppendChild(e);
        }

        parent.AppendChild(l);
    }

    public static string Format(XmlDocument doc)
    {
        return doc.OuterXml;
    }
}
