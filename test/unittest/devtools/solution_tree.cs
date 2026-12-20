/* EXPECT
match True True False True False True
expand 4 a.cs b.cs sub/c.cs sub/deep/d.cs
tree S 2 P1 P2
p1 files 2 dirs 1 first sub last b.cs
p2 count 1 x.vb
missing project 0
*/

import System;
import April.DevTools.Workspace;

using System;
using System.IO;
using April.DevTools.Workspace;

// The files of a solution: the patterns of the projects are expanded into the folders of the project.
class Program
{
    static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("match " + SolutionTree.Match("a.cs", "*.cs") + " " + SolutionTree.Match("A.CS", "*.cs") + " " + SolutionTree.Match("a.cs", "*.vb") + " " + SolutionTree.Match("ab", "a?") + " " + SolutionTree.Match("abc", "a?") + " " + SolutionTree.Match("x", "*"));

        string root = PathUtil.Normalize(Path.GetFullPath("april_solution_tree_test"));
        if (Directory.Exists(root))
            Directory.Delete(root, true);

        Write(root + "/p1/a.cs", "");
        Write(root + "/p1/b.cs", "");
        Write(root + "/p1/sub/c.cs", "");
        Write(root + "/p1/sub/deep/d.cs", "");
        Write(root + "/p1/skip.txt", "");
        Write(root + "/p2/x.vb", "");

        Write(root + "/p1/P1.project", "<project><name>P1</name><files><file><path>*.cs</path></file><file><path>**/*.cs</path></file></files></project>");
        Write(root + "/p2/P2.project", "<project><name>P2</name><files><file><path>*.vb</path></file></files></project>");
        Write(root + "/S.solution", "<solution><name>S</name><projects><project><path>p1/P1.project</path></project><project><path>p2/P2.project</path></project></projects></solution>");

        ProjectInfo p1 = ProjectInfo.Load(root + "/p1/P1.project");
        System.Collections.List<string> files = SolutionTree.Expand(p1);
        string line = "expand " + files.Count;
        for (int i = 0; i < files.Count; i++)
            line += " " + files[i].Substring((root + "/p1/").Length);
        Console.WriteLine(line);

        FileNode tree = SolutionTree.Build(root + "/S.solution");
        Console.WriteLine("tree " + tree.Name + " " + tree.Children.Count + " " + tree.Children[0].Name + " " + tree.Children[1].Name);

        FileNode n1 = tree.Children[0];
        int dirs = 0, plain = 0;
        for (int i = 0; i < n1.Children.Count; i++)
            if (n1.Children[i].IsDirectory) dirs++; else plain++;
        Console.WriteLine("p1 files " + plain + " dirs " + dirs + " first " + n1.Children[0].Name + " last " + n1.Children[n1.Children.Count - 1].Name);
        Console.WriteLine("p2 count " + tree.Children[1].Children.Count + " " + tree.Children[1].Children[0].Name);

        System.Collections.List<string> one = new System.Collections.List<string>();
        one.Add(root + "/nothing.project");
        FileNode miss = SolutionTree.Build("m", root, one);
        Console.WriteLine("missing project " + miss.Children[0].Children.Count);

        Directory.Delete(root, true);
    }
}
