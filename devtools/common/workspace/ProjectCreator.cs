/*
 *  April.DevTools.Workspace.dll
 *
 *  ProjectCreator: makes a new project from a template: the folder, the project file (name, type, imports, languages, the patterns of the files), the sources, and the solution
 *  (a new one, or the project is added to an existing one). Nothing is left behind when it fails.
 */

using System;
using System.Collections;
using April.DevTools.Languages;
using System.IO;

public class NewProjectOptions
{
    public ProjectTemplate Template;
    public string Name = "";
    public string Location = "";                                // the folder that the new folder goes in
    public List<string> Languages = new List<string>();         // the keys of ProjectLanguage; the first main one tells the sources
    public List<string> References = new List<string>();        // assemblies to import besides the ones of the template
    public string Solution = "";                                // a solution file to add the project to; "" for none
    public string SolutionFolder = "";                          // the folder of the view of the solution ("A/B") that the project is put in; "" for the top
    public bool CreateSolution;                                 // makes a solution (when Solution is "")
}

public class NewProjectResult
{
    public bool Ok;
    public string Error = "";
    public string Directory = "";                               // the folder of the project
    public string ProjectFile = "";
    public string SolutionFile = "";                            // "" when there is none
    public string EntryFile = "";                               // the first source that was made ("" when none)
}

public static class ProjectCreator
{
    // "" when the name can be the name of a project, else what is wrong.
    public static string ValidateName(string name)
    {
        if (name.Trim().Length == 0)
            return "The project name is empty.";

        if (name != name.Trim())
            return "The project name must not start or end with a space.";

        if (name.EndsWith("."))
            return "The project name must not end with a dot.";

        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '-' || c == ' '))
                return "The project name has a character that is not allowed: " + c;
        }

        return "";
    }

    // The name as an identifier (for the code of the template): letters and digits, the others are _; a digit at the start gets a _ before.
    public static string Identifier(string name)
    {
        string r = "";
        for (int i = 0; i < name.Length; i++)
            r += char.IsLetterOrDigit(name[i]) ? name[i].ToString() : "_";

        if (r.Length == 0 || char.IsDigit(r[0]))
            r = "_" + r;

        return r;
    }

    // The folder of the project: Location/Name, and when a new solution is made, Location/Name/Name.
    public static string ProjectDirectory(NewProjectOptions o)
    {
        string root = PathUtil.Normalize(o.Location) + "/" + o.Name;
        return o.Solution.Length == 0 && o.CreateSolution ? root + "/" + o.Name : root;
    }

    // The first name (Name, Name2, Name3 ...) that has no folder in the location.
    public static string FreeName(string location, string baseName)
    {
        string loc = PathUtil.Normalize(location);
        string name = baseName;
        for (int i = 2; Directory.Exists(loc + "/" + name) || File.Exists(loc + "/" + name + ".solution"); i++)
            name = baseName + i;

        return name;
    }

    public static string Fill(string text, string name)
    {
        return text.Replace("$name$", name).Replace("$identifier$", Identifier(name));
    }

    private static string Quote(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    // The text of the project file.
    public static string ProjectText(NewProjectOptions o, List<string> imports, List<string> languages, List<string> written)
    {
        return ProjectText(o, imports, languages, written, new List<string>());
    }

    // patterns: more files of the project ("*.form"), after the ones of the main languages.
    public static string ProjectText(NewProjectOptions o, List<string> imports, List<string> languages, List<string> written, List<string> patterns)
    {
        string t = "<?xml version=\"1.0\" encoding=\"utf-8\" ?>\n\n<project>\n\n";
        t += "    <name>" + Quote(o.Name) + "</name>\n\n";
        t += "    <type>" + o.Template.Type + "</type>\n\n";

        if (imports.Count > 0)
        {
            t += "    <imports>\n";
            for (int i = 0; i < imports.Count; i++)
                t += "        <import>" + Quote(imports[i]) + "</import>\n";

            t += "    </imports>\n\n";
        }

        if (written.Count > 0)
        {
            t += "    <languages>\n";
            for (int i = 0; i < written.Count; i++)
                t += "        <language>" + written[i] + "</language>\n";

            t += "    </languages>\n\n";
        }

        t += "    <files>\n\n";
        for (int i = 0; i < languages.Count; i++)
        {
            ProjectLanguage? l = ProjectLanguage.Find(languages[i]);
            if (l != null && l.Main)
                t += "        <file>\n            <path>*." + l.Extension + "</path>\n        </file>\n\n";
        }

        for (int i = 0; i < patterns.Count; i++)
            t += "        <file>\n            <path>" + Quote(patterns[i]) + "</path>\n        </file>\n\n";

        t += "    </files>\n\n</project>\n";
        return t;
    }

    // Adds the project to the text of a solution file (before </projects>, so that what the user wrote stays as it is); null when the text has no such place.
    public static string? AddProjectToSolution(string text, string relativePath)
    {
        int at = text.LastIndexOf("</projects>");
        if (at < 0)
            return null;

        // The indentation of the line of </projects> and of its projects.
        int lineStart = text.LastIndexOf('\n', at) + 1;
        string indent = text.Substring(lineStart, at - lineStart);
        string eol = text.Contains("\r\n") ? "\r\n" : "\n";
        bool onOwnLine = indent.Trim().Length == 0;
        if (!onOwnLine)
            return null;

        string item = indent + "    <project>" + eol + indent + "        <path>" + Quote(relativePath) + "</path>" + eol + indent + "    </project>" + eol + eol;
        return text.Substring(0, lineStart) + item + text.Substring(lineStart);
    }

    // The relative path (with /) of `path` from the folder `baseDir`.
    public static string Relative(string baseDir, string path)
    {
        string[] a = PathUtil.Normalize(baseDir).Split('/');
        string[] b = PathUtil.Normalize(path).Split('/');
        int k = 0;
        while (k < a.Length && k < b.Length && string.Equals(a[k], b[k], StringComparison.OrdinalIgnoreCase))
            k++;

        string r = "";
        for (int i = k; i < a.Length; i++)
            r += "../";

        for (int i = k; i < b.Length; i++)
            r += b[i] + (i < b.Length - 1 ? "/" : "");

        return r;
    }

    public static NewProjectResult Create(NewProjectOptions o)
    {
        NewProjectResult result = new NewProjectResult();
        string error = ValidateName(o.Name);
        if (error.Length == 0 && o.Location.Trim().Length == 0)
            error = "The location is empty.";

        // The main languages first (the order tells the one of the sources); at least one is needed.
        List<string> languages = new List<string>();
        string primary = "";
        for (int i = 0; i < o.Languages.Count; i++)
        {
            ProjectLanguage? l = ProjectLanguage.Find(o.Languages[i]);
            if (l == null || languages.Contains(l.Key))
                continue;

            languages.Add(l.Key);
            if (l.Main && primary.Length == 0)
                primary = l.Key;
        }

        if (error.Length == 0 && primary.Length == 0)
            error = "Choose a main language: C# or Visual Basic.";

        string dir = ProjectDirectory(o);
        if (error.Length == 0 && Directory.Exists(dir) && (Directory.GetFiles(dir).Length > 0 || Directory.GetDirectories(dir).Length > 0))
            error = "The folder is not empty: " + dir;

        string root = PathUtil.Normalize(o.Location) + "/" + o.Name;
        string solutionFile = "";
        if (error.Length == 0 && o.Solution.Length == 0 && o.CreateSolution)
        {
            solutionFile = root + "/" + o.Name + ".solution";
            if (File.Exists(solutionFile))
                error = "The solution exists: " + solutionFile;
        }

        if (error.Length > 0)
        {
            result.Error = error;
            return result;
        }

        // What is made is told, to remove it when something goes wrong.
        string? madeFolder = null;
        string? changedSolution = null, solutionBefore = null;
        try
        {
            string top = o.Solution.Length == 0 && o.CreateSolution ? root : dir;
            if (!Directory.Exists(top))
                madeFolder = top;

            Directory.CreateDirectory(dir);

            List<string> imports = new List<string>();
            for (int i = 0; i < o.Template.Imports.Count; i++)
                imports.Add(o.Template.Imports[i]);

            for (int i = 0; i < o.References.Count; i++)
                if (!imports.Contains(o.References[i]))
                    imports.Add(o.References[i]);

            for (int i = 0; i < languages.Count; i++)
            {
                ProjectLanguage? l = ProjectLanguage.Find(languages[i]);
                if (l != null && l.Import.Length > 0 && !imports.Contains(l.Import))
                    imports.Add(l.Import);
            }

            // The last step: the main language of the project finishes it for the type of the project (the first source), unless the template has its own sources for the language.
            ProjectFinish finish = new ProjectFinish(o.Template.Kind.Length > 0 ? o.Template.Kind : o.Template.Id, o.Name, dir);
            if (!o.Template.HasFilesFor(primary))
            {
                for (int i = 0; i < Languages.All.Count; i++)
                {
                    LanguageSupport language = Languages.All[i];
                    if (language.ProjectKey == primary && language.GetProjectKinds().Contains(finish.Kind))
                    {
                        language.FinishProject(finish);
                        break;
                    }
                }
            }

            for (int i = 0; i < finish.Imports.Count; i++)
                if (!imports.Contains(finish.Imports[i]))
                    imports.Add(finish.Imports[i]);

            string projectFile = dir + "/" + o.Name + ".project";
            // The compiler takes the main languages from the extensions of the files, and cannot merge them when both are listed: they are written when there is one.
            List<string> written = new List<string>();
            int mains = 0;
            for (int i = 0; i < languages.Count; i++)
                if (ProjectLanguage.Find(languages[i])!.Main)
                    mains++;

            for (int i = 0; i < languages.Count; i++)
                if (mains == 1 || !ProjectLanguage.Find(languages[i])!.Main)
                    written.Add(languages[i]);

            File.WriteAllText(projectFile, ProjectText(o, imports, languages, written, finish.Patterns));

            for (int i = 0; i < o.Template.Files.Count; i++)
            {
                TemplateFile f = o.Template.Files[i];
                if (f.Language.Length > 0 && f.Language != primary)
                    continue;

                string target = dir + "/" + Fill(f.Target, o.Name);
                string? targetDir = Path.GetDirectoryName(target);
                if (targetDir != null)
                    Directory.CreateDirectory(targetDir);

                SourceText.WriteNew(target, Fill(f.Content, o.Name));
                if (result.EntryFile.Length == 0)
                    result.EntryFile = target;
            }

            for (int i = 0; i < finish.Files.Count; i++)
            {
                string target = dir + "/" + finish.Files[i].Path;
                string? targetDir = Path.GetDirectoryName(target);
                if (targetDir != null)
                    Directory.CreateDirectory(targetDir);

                SourceText.WriteNew(target, finish.Files[i].Content);
                if (result.EntryFile.Length == 0)
                    result.EntryFile = target;
            }

            if (o.Solution.Length > 0)
            {
                string sol = PathUtil.Normalize(o.Solution);
                solutionBefore = File.ReadAllText(sol);
                string rel = Relative(Path.GetDirectoryName(sol) ?? ".", projectFile);
                string? text = ProjectEditor.AddProject(solutionBefore, rel, o.SolutionFolder);
                if (text == null)
                {
                    // A solution without the usual shape: written again by the model.
                    SolutionInfo info = SolutionInfo.Load(sol);
                    info.Projects.Add(rel);
                    info.Save(sol);
                }
                else
                    File.WriteAllText(sol, text);

                changedSolution = sol;
                solutionFile = sol;
            }
            else if (solutionFile.Length > 0)
            {
                string rel = Relative(root, projectFile);
                File.WriteAllText(solutionFile, "<?xml version=\"1.0\" encoding=\"utf-8\" ?>\n\n<solution>\n\n    <name>" + Quote(o.Name) + "</name>\n    <projects>\n\n        <project>\n            <path>"
                    + Quote(rel) + "</path>\n        </project>\n\n    </projects>\n\n</solution>\n");
            }

            result.Ok = true;
            result.Directory = dir;
            result.ProjectFile = projectFile;
            result.SolutionFile = solutionFile;
            return result;
        }
        catch (Exception e)
        {
            try
            {
                if (changedSolution != null && solutionBefore != null)
                    File.WriteAllText(changedSolution, solutionBefore);

                if (madeFolder != null && Directory.Exists(madeFolder))
                    Directory.Delete(madeFolder, true);
            }
            catch (Exception)
            {
            }

            result.Ok = false;
            result.Error = e.Message;
            result.EntryFile = "";
            return result;
        }
    }
}
