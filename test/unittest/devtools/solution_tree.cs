/* EXPECT
match True True False True False True
expand 4 a.cs b.cs sub/c.cs sub/deep/d.cs
tree S 2 P1 P2
p1 files 2 dirs 1 first sub last b.cs
p2 count 1 x.vb
missing project 0
root S Solution 'S' (2 of 2 projects) Solution
folders 2 Grp SolutionFolder P1 Project
grp 1 P2 Project deps 2 Dependencies
deps P1 ProjectReference True System.Forms AplReference
folders roundtrip 1 Grp 1
startup True False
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

        // Solution folders group the projects; Dependencies tells what a project imports.
        Write(root + "/p2/P2.project", "<project><name>P2</name><imports><import>P1</import><import>System.Forms</import></imports><files><file><path>*.vb</path></file></files></project>");
        Write(root + "/F.solution", "<solution><name>S</name><projects><project><path>p1/P1.project</path></project><project><path>p2/P2.project</path></project></projects>"
            + "<folders><folder><name>Grp</name><projects><project><path>p2/P2.project</path></project></projects></folder></folders></solution>");
        FileNode f = SolutionTree.Build(root + "/F.solution");
        Console.WriteLine("root " + f.Name + " " + f.Text + " " + f.Kind);
        Console.WriteLine("folders " + f.Children.Count + " " + f.Children[0].Name + " " + f.Children[0].Kind + " " + f.Children[1].Name + " " + f.Children[1].Kind);
        FileNode grp = f.Children[0];
        FileNode p2 = grp.Children[0];
        Console.WriteLine("grp " + grp.Children.Count + " " + p2.Name + " " + p2.Kind + " deps " + p2.Children[0].Children.Count + " " + p2.Children[0].Name);
        FileNode refs = p2.Children[0];
        Console.WriteLine("deps " + refs.Children[0].Name + " " + refs.Children[0].Kind + " " + (refs.Children[0].Target == root + "/p1/P1.project") + " " + refs.Children[1].Name + " " + refs.Children[1].Kind);

        SolutionInfo info = SolutionInfo.Load(root + "/F.solution");
        info.Save(root + "/G.solution");
        SolutionInfo again = SolutionInfo.Load(root + "/G.solution");
        Console.WriteLine("folders roundtrip " + again.Folders.Count + " " + again.Folders[0].Name + " " + again.Folders[0].Projects.Count);

        SolutionTree.MarkStartup(f, root + "/p1/P1.project");
        Console.WriteLine("startup " + f.Children[1].IsStartup + " " + p2.IsStartup);

        Directory.Delete(root, true);
    }
}
