/* EXPECT
normalize a/b/c C:/ /
absolute True True False
resolve C:/work/q/r.cs /a/b/c D:/y
relative ../q/r.cs s/t.cs . D:/b
project Demo c src/*.cs,*.cs True True
solution All 2 True ../other/Other.project
reload 2
april_devtools_ws_test/
  src/
    util/
      x.cs
    main.cs
  A.cs
  All.solution
  b.txt
  Demo.project
count 9
find True True True
shallow 6 src 0
reloaded 2
ignored True True False False
recent 3 C:/d.cs C:/c.cs c:/A.cs
remove True False 2
parse 2 C:/d.cs c:/A.cs
*/

import System;
import April.DevTools.Workspace;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Workspace;

// Paths, the project and solution files, the file tree, the recent list.
class Program
{
    static string Dump(FileNode n, string indent)
    {
        string s = indent + n.Name + (n.IsDirectory ? "/" : "") + "\n";
        for (int i = 0; i < n.Children.Count; i++)
            s += Dump(n.Children[i], indent + "  ");

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("normalize " + PathUtil.Normalize("a\\b\\c\\") + " " + PathUtil.Normalize("C:\\") + " " + PathUtil.Normalize("/"));
        Console.WriteLine("absolute " + PathUtil.IsAbsolute("C:\\x") + " " + PathUtil.IsAbsolute("/x") + " " + PathUtil.IsAbsolute("x/y"));
        Console.WriteLine("resolve " + PathUtil.Resolve("C:/work/p", "../q/./r.cs") + " " + PathUtil.Resolve("/a/b", "c") + " " + PathUtil.Resolve("/a", "D:\\x\\..\\y"));
        Console.WriteLine("relative " + PathUtil.Relative("C:/work/p", "C:/work/q/r.cs") + " " + PathUtil.Relative("C:/work/p", "C:/work/p/s/t.cs") + " " + PathUtil.Relative("C:/a", "C:/a") + " " + PathUtil.Relative("C:/a", "D:/b"));

        string root = PathUtil.Normalize(Path.GetFullPath("april_devtools_ws_test"));
        if (Directory.Exists(root))
            Directory.Delete(root, true);

        Directory.CreateDirectory(root);
        Directory.CreateDirectory(root + "/src");
        Directory.CreateDirectory(root + "/src/util");
        Directory.CreateDirectory(root + "/bin");
        Directory.CreateDirectory(root + "/.git");
        File.WriteAllText(root + "/b.txt", "b");
        File.WriteAllText(root + "/A.cs", "a");
        File.WriteAllText(root + "/src/main.cs", "m");
        File.WriteAllText(root + "/src/util/x.cs", "x");
        File.WriteAllText(root + "/bin/out.apl", "o");

        ProjectInfo p = new ProjectInfo();
        p.Name = "Demo";
        p.Languages.Add("c");
        p.Files.Add("src/*.cs");
        p.Files.Add("*.cs");
        p.Save(root + "/Demo.project");

        ProjectInfo q = ProjectInfo.Load(root + "/Demo.project");
        Console.WriteLine("project " + q.Name + " " + string.Join(",", q.Languages.ToArray()) + " " + string.Join(",", q.Files.ToArray()) + " " + (q.Path == root + "/Demo.project") + " " + (q.Directory == root));

        SolutionInfo s = new SolutionInfo();
        s.Name = "All";
        s.Projects.Add("Demo.project");
        s.Projects.Add("../other/Other.project");
        s.Save(root + "/All.solution");

        SolutionInfo t = SolutionInfo.Load(root + "/All.solution");
        Console.WriteLine("solution " + t.Name + " " + t.Projects.Count + " " + (t.ProjectPath(0) == root + "/Demo.project") + " " + t.Projects[1]);

        // loaded again
        ProjectInfo real = ProjectInfo.Load(root + "/Demo.project");
        Console.WriteLine("reload " + real.Files.Count);

        FileNode tree = FileTree.Scan(root, 8);
        Console.Write(Dump(tree, ""));
        Console.WriteLine("count " + tree.Count);
        Console.WriteLine("find " + (tree.Find(root + "/src/util/x.cs") != null) + " " + (tree.Find(root + "/nope") == null) + " " + (tree.Find(root + "/BIN/out.apl") == null));

        FileNode shallow = FileTree.Scan(root, 1);
        Console.WriteLine("shallow " + shallow.Count + " " + shallow.Children[0].Name + " " + shallow.Children[0].Children.Count);
        FileTree.Reload(shallow.Children[0]);
        Console.WriteLine("reloaded " + shallow.Children[0].Children.Count);

        Console.WriteLine("ignored " + FileTree.IsIgnored(".git", true) + " " + FileTree.IsIgnored("bin", true) + " " + FileTree.IsIgnored("bin", false) + " " + FileTree.IsIgnored("src", true));

        RecentList r = new RecentList(3);
        r.Add("C:\\a.cs");
        r.Add("C:/b.cs");
        r.Add("c:/A.cs");
        r.Add("C:/c.cs");
        r.Add("C:/d.cs");
        Console.WriteLine("recent " + r.Count + " " + r[0] + " " + r[1] + " " + r[2]);
        Console.WriteLine("remove " + r.Remove("c:/c.cs") + " " + r.Remove("C:/zzz") + " " + r.Count);
        RecentList u = RecentList.Parse(r.Serialize() + "\n\n", 5);
        Console.WriteLine("parse " + u.Count + " " + u[0] + " " + u[1]);

        Directory.Delete(root, true);
    }
}
