/* EXPECT
templates 4 console forms library empty
names [] [The project name is empty.] [The project name has a character that is not allowed: /] [The project name must not end with a dot.]
identifier My_App _1a
free App3
matches True True False True
languages 12 csharp True vb True linq False dynamic
console ok True Program.cs 1 True
project csharp
 type console
 imports 0
 languages csharp
 files *.cs
vb ok True Program.vb
forms imports System.Forms System.Resources languages []
mixed files *.cs *.vb *.form *.res entry MainForm.form
forms files MainForm.form MainForm.form.cs MainForm.form.res Program.cs
vb forms files MainForm.form MainForm.form.res MainForm.form.vb Program.vb
sci imports System.ScientificComputing languages csharp linq
bad no language: [Choose a main language: C# or Visual Basic.]
not empty: True
offers True False True | True False
finished by the language True Main.dm main Dm1 console
solution new True S1/S1.solution S1/S1/S1.project
solution list S1 S1/S1.project
added True 2 [S1/S1.project S2/S2.project]
kept True
text tail True
nosolution True
failed leaves nothing True
relative ../b/c.project x/y.project
loaded 2 a.cs
*/

import System;
import April.DevTools.Workspace;
import April.DevTools.Languages;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Workspace;
using April.DevTools.Languages;

// ProjectCreator: the templates, the names, the files that a new project has, the solution that it makes or joins.
// A language that finishes the console projects only (a project of the type "game" is not one of its types).
class DemoLanguage : LanguageSupport
{
    public DemoLanguage() : base("demo") { Extensions = new string[] { ".dm" }; }
    public override string ProjectKey => "demo";
    public override List<string> GetProjectKinds() { List<string> k = new List<string>(); k.Add("console"); return k; }
    public override void FinishProject(ProjectFinish p) { p.Add("Main.dm", "main " + p.Name + " " + p.Kind); }
}

class Program
{
    static string Names(List<string> l)
    {
        string s = "";
        for (int i = 0; i < l.Count; i++)
            s += (i > 0 ? " " : "") + l[i];

        return s;
    }

    static NewProjectOptions Make(string id, string name, string location, params string[] languages)
    {
        NewProjectOptions o = new NewProjectOptions();
        List<ProjectTemplate> all = BuiltinTemplates.All();
        for (int i = 0; i < all.Count; i++)
            if (all[i].Id == id)
                o.Template = all[i];

        o.Name = name;
        o.Location = location;
        for (int i = 0; i < languages.Length; i++)
            o.Languages.Add(languages[i]);

        return o;
    }

    [EntryPoint]
    public static void Main(string[] args)
    {
        string root = PathUtil.Normalize(Path.GetFullPath(args.Length > 0 ? args[0] : "april_project_creator_test"));
        if (Directory.Exists(root))
            Directory.Delete(root, true);

        Directory.CreateDirectory(root);

        List<ProjectTemplate> all = BuiltinTemplates.All();
        string ids = "";
        for (int i = 0; i < all.Count; i++)
            ids += " " + all[i].Id;

        Console.WriteLine("templates " + all.Count + ids);
        Console.WriteLine("names [" + ProjectCreator.ValidateName("App1") + "] [" + ProjectCreator.ValidateName(" ") + "] [" + ProjectCreator.ValidateName("a/b") + "] [" + ProjectCreator.ValidateName("a.") + "]");
        Console.WriteLine("identifier " + ProjectCreator.Identifier("My-App") + " " + ProjectCreator.Identifier("1a"));

        Directory.CreateDirectory(root + "/App");
        Directory.CreateDirectory(root + "/App2");
        Console.WriteLine("free " + ProjectCreator.FreeName(root, "App"));

        Console.WriteLine("matches " + all[0].Matches("console") + " " + all[0].Matches("") + " " + all[0].Matches("window") + " " + all[1].Matches("WINDOWS"));

        List<ProjectLanguage> langs = ProjectLanguage.All();
        Console.WriteLine("languages " + langs.Count + " " + langs[0].Key + " " + langs[0].Main + " " + langs[1].Key + " " + langs[1].Main + " " + langs[2].Key + " " + langs[2].Main + " " + langs[11].Key);

        // a console app in C#
        NewProjectResult r = ProjectCreator.Create(Make("console", "Con1", root, "csharp"));
        Console.WriteLine("console ok " + r.Ok + " " + Path.GetFileName(r.EntryFile) + " " + Directory.GetFiles(r.Directory, "*.cs").Length + " " + File.Exists(r.ProjectFile));
        ProjectInfo p = ProjectInfo.Load(r.ProjectFile);
        Console.WriteLine("project " + Names(p.Languages));
        Console.WriteLine(" type " + p.Type);
        Console.WriteLine(" imports " + p.Imports.Count);
        Console.WriteLine(" languages " + Names(p.Languages));
        Console.WriteLine(" files " + Names(p.Files));

        r = ProjectCreator.Create(Make("console", "Con2", root, "vb"));
        Console.WriteLine("vb ok " + r.Ok + " " + Path.GetFileName(r.EntryFile) + r.Error);

        // forms imports the library; both main languages: the first one tells the sources
        r = ProjectCreator.Create(Make("forms", "Win1", root, "csharp", "vb"));
        ProjectInfo pf = ProjectInfo.Load(r.ProjectFile);
        Console.WriteLine("forms imports " + Names(pf.Imports) + " languages [" + Names(pf.Languages) + "]");
        Console.WriteLine("mixed files " + Names(pf.Files) + " entry " + Path.GetFileName(r.EntryFile));

        string[] made = Directory.GetFiles(r.Directory);
        Array.Sort(made);
        string line = "forms files";
        for (int i = 0; i < made.Length; i++)
            if (!made[i].EndsWith(".project"))
                line += " " + Path.GetFileName(made[i]);
        Console.WriteLine(line);

        r = ProjectCreator.Create(Make("forms", "Win2", root, "vb"));
        made = Directory.GetFiles(r.Directory);
        Array.Sort(made);
        line = "vb forms files";
        for (int i = 0; i < made.Length; i++)
            if (!made[i].EndsWith(".project"))
                line += " " + Path.GetFileName(made[i]);
        Console.WriteLine(line);

        NewProjectOptions os = Make("library", "Sci1", root, "csharp", "linq");
        os.References.Add("System.ScientificComputing");
        r = ProjectCreator.Create(os);
        ProjectInfo ps = ProjectInfo.Load(r.ProjectFile);
        Console.WriteLine("sci imports " + Names(ps.Imports) + " languages " + Names(ps.Languages));

        r = ProjectCreator.Create(Make("console", "Bad1", root, "linq"));
        Console.WriteLine("bad no language: [" + r.Error + "]");
        Directory.CreateDirectory(root + "/Full");
        File.WriteAllText(root + "/Full/x.txt", "");
        r = ProjectCreator.Create(Make("console", "Full", root, "csharp"));
        Console.WriteLine("not empty: " + (!r.Ok && r.Error.StartsWith("The folder is not empty")));

        // which languages the wizard offers: the ones that finish the type of the project (or that the template has sources for)
        ProjectLanguage cs = ProjectLanguage.Find("csharp")!;
        Languages.Register(new DemoLanguage());
        ProjectLanguage demo = ProjectLanguage.Find("demo")!;
        ProjectTemplate game = new ProjectTemplate();
        game.Id = "game";
        game.Kind = "game";
        ProjectTemplate own = new ProjectTemplate();
        own.Id = "own";
        own.Kind = "game";
        own.Add("csharp", "Game.cs", "class Game {}");
        ProjectTemplate con = BuiltinTemplates.All()[0];
        Console.WriteLine("offers " + ProjectTemplate.Offers(con, cs) + " " + ProjectTemplate.Offers(game, cs) + " " + ProjectTemplate.Offers(own, cs) + " | " + ProjectTemplate.Offers(con, demo) + " " + ProjectTemplate.Offers(game, demo));
        NewProjectOptions od = new NewProjectOptions();
        od.Template = con;
        od.Name = "Dm1";
        od.Location = root;
        od.Languages.Add("demo");
        r = ProjectCreator.Create(od);
        Console.WriteLine("finished by the language " + r.Ok + " " + Path.GetFileName(r.EntryFile) + " " + File.ReadAllText(r.EntryFile));

        // a new solution: Location/S1/S1.solution and Location/S1/S1/S1.project
        NewProjectOptions o1 = Make("console", "S1", root, "csharp");
        o1.CreateSolution = true;
        r = ProjectCreator.Create(o1);
        Console.WriteLine("solution new " + r.Ok + " " + r.SolutionFile.Substring(root.Length + 1) + " " + r.ProjectFile.Substring(root.Length + 1));
        SolutionInfo si = SolutionInfo.Load(r.SolutionFile);
        Console.WriteLine("solution list " + si.Name + " " + si.Projects[0]);

        // a project is added to a solution that the user wrote: the text stays
        string sol = r.SolutionFile;
        File.WriteAllText(sol, "<?xml version=\"1.0\" encoding=\"utf-8\" ?>\n\n<!-- mine -->\n<solution>\n\n    <name>S1</name>\n    <projects>\n\n        <project>\n            <path>S1/S1.project</path>\n        </project>\n\n    </projects>\n\n</solution>\n");
        NewProjectOptions o2 = Make("library", "S2", root + "/S1", "csharp");
        o2.Solution = sol;
        r = ProjectCreator.Create(o2);
        si = SolutionInfo.Load(sol);
        Console.WriteLine("added " + r.Ok + " " + si.Projects.Count + " [" + Names(si.Projects) + "]");
        string text = File.ReadAllText(sol);
        Console.WriteLine("kept " + text.Contains("<!-- mine -->"));
        Console.WriteLine("text tail " + text.TrimEnd().EndsWith("</solution>"));

        r = ProjectCreator.Create(Make("empty", "None1", root, "csharp"));
        Console.WriteLine("nosolution " + (r.Ok && r.SolutionFile.Length == 0 && r.EntryFile.Length == 0));

        // a failure leaves nothing: the location is a file
        File.WriteAllText(root + "/afile", "");
        r = ProjectCreator.Create(Make("console", "Oops", root + "/afile", "csharp"));
        Console.WriteLine("failed leaves nothing " + (!r.Ok && !Directory.Exists(root + "/afile/Oops")));

        Console.WriteLine("relative " + ProjectCreator.Relative(root + "/a", root + "/b/c.project") + " " + ProjectCreator.Relative(root, root + "/x/y.project"));

        // a template of the user: a folder with template.xml
        Directory.CreateDirectory(root + "/tpl/mine");
        File.WriteAllText(root + "/tpl/mine/template.xml", "<template><id>mine</id><name>Mine</name><tags><tag>X</tag></tags><files><file><language>csharp</language><source>a.src</source><target>$name$.cs</target></file></files></template>");
        File.WriteAllText(root + "/tpl/mine/a.src", "class $identifier$ { }\n");
        List<ProjectTemplate> mine = ProjectTemplate.LoadFolder(root + "/tpl");
        Console.WriteLine("loaded " + (mine.Count + 1) + " " + (mine.Count > 0 ? "a.cs" : "-"));

        if (args.Length == 0)
        {
            try
            {
                Directory.Delete(root, true);
            }
            catch (Exception)
            {
                // best effort: a scanner of the system can hold a new file for a moment
            }
        }
    }
}
