/* EXPECT
top 5 A.form B.cs Control.cs Control.Events.cs P.project
A.form 3 A.form.cs A.form.res A.form.zh.res
parent A.form.zh.res=A.form Control.Events.cs= A.form=
dependents 3 A.form.cs A.form.res A.form.zh.res
nested 1 Z.form.cs
*/

import System;
import April.DevTools.Workspace;

using System;
using System.IO;
using April.DevTools.Workspace;

// Files named A.form, A.form.cs, A.form.res are one node: the longest name of a file that the name starts with (with the extension).
class Program
{
    static void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
    }

    [EntryPoint]
    public static void Main()
    {
        string root = PathUtil.Normalize(Path.GetFullPath("april_solution_nest_test"));
        if (Directory.Exists(root))
            Directory.Delete(root, true);

        string[] names = { "A.form", "A.form.cs", "A.form.res", "A.form.zh.res", "B.cs", "Control.cs", "Control.Events.cs", "sub/Z.form", "sub/Z.form.cs" };
        for (int i = 0; i < names.Length; i++)
            Write(root + "/p/" + names[i]);

        File.WriteAllText(root + "/p/P.project", "<project><name>P</name><files><file><path>*</path></file><file><path>sub/*</path></file></files></project>");
        File.WriteAllText(root + "/S.solution", "<solution><name>S</name><projects><project><path>p/P.project</path></project></projects></solution>");

        FileNode tree = SolutionTree.Build(root + "/S.solution");
        FileNode project = tree.Children[0];
        string line = "top";
        int files = 0;
        FileNode a = project;
        for (int i = 0; i < project.Children.Count; i++)
        {
            FileNode c = project.Children[i];
            if (c.IsDirectory)
                continue;

            files++;
            line += " " + c.Name;
        }

        Console.WriteLine("top " + files + line.Substring(3));

        for (int i = 0; i < project.Children.Count; i++)
            if (project.Children[i].Name == "A.form")
                a = project.Children[i];

        line = "A.form " + a.Children.Count;
        for (int i = 0; i < a.Children.Count; i++)
            line += " " + a.Children[i].Name;
        Console.WriteLine(line);

        System.Collections.List<string> all = new System.Collections.List<string>();
        all.Add("A.form");
        all.Add("A.form.zh.res");
        all.Add("Control.Events.cs");
        Console.WriteLine("parent A.form.zh.res=" + SolutionTree.ParentName("A.form.zh.res", all) + " Control.Events.cs=" + SolutionTree.ParentName("Control.Events.cs", all) + " A.form=" + SolutionTree.ParentName("A.form", all));

        System.Collections.List<string> below = SolutionTree.Dependents(root + "/p/A.form");
        line = "dependents " + below.Count;
        for (int i = 0; i < below.Count; i++)
            line += " " + below[i].Substring((root + "/p/").Length);
        Console.WriteLine(line);

        FileNode sub = project.Children[0];
        FileNode z = sub.Children[0];
        Console.WriteLine("nested " + z.Children.Count + " " + z.Children[0].Name);

        Directory.Delete(root, true);
    }
}
