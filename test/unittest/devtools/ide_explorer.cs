/* EXPECT
view True nodes 1 Solution 'S' (2 of 2 projects) True
top 2 Grp App Lib
icons Solution Folder ProjectCs ProjectVb Dependencies ProjectReference FileApl
deps Dependencies 2 Lib System.Forms
startup True False
filter 2 True True
filter cleared 2 True
ref node Lib
collapsed True False
selected True dir True
deps selected path True dir True
fs view False app
back True Solution 'S' (2 of 2 projects)
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Explorer;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using April.DevTools.Controls;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Explorer;

// The explorer in the solution view: the solution node, the solution folders, the projects with their icons, Dependencies, the search box, the buttons.
class Program
{
    static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    static TreeNode? Find(TreeNode parent, string text)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            if (parent[i].Text == text)
                return parent[i];

            TreeNode? f = Find(parent[i], text);
            if (f != null)
                return f;
        }

        return null;
    }

    [EntryPoint]
    public static void Main()
    {
        Application.Initialize("ide", "null");
        Window w = new Window("Explorer", 400, 300);

        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_explorer_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Write(dir + "/app/a.cs", "");
        Write(dir + "/lib/l.vb", "");
        Write(dir + "/app/App.project", "<project><name>App</name><type>exe</type><imports><import>Lib</import><import>System.Forms</import></imports><languages><language>c</language></languages><files><file><path>*.cs</path></file></files></project>");
        Write(dir + "/lib/Lib.project", "<project><name>Lib</name><languages><language>vb</language></languages><files><file><path>*.vb</path></file></files></project>");
        Write(dir + "/S.solution", "<solution><name>S</name><projects><project><path>app/App.project</path></project><project><path>lib/Lib.project</path></project></projects><folders><folder><name>Grp</name><projects><project><path>lib/Lib.project</path></project></projects></folder></folders></solution>");

        ExplorerPanel explorer = new ExplorerPanel();
        explorer.Dock = System.Forms.Dock.Fill;
        w.Controls.Add(explorer);
        explorer.Load(WorkspaceModel.Open(dir));
        Application.Step(0);

        FileTreeView tree = explorer.Tree;
        TreeNode top = tree.Nodes[0];
        Console.WriteLine("view " + explorer.ShowsSolution + " nodes " + tree.Nodes.Count + " " + top.Text + " " + top.Expanded);
        TreeNode grp = top[0], app = top[1];
        Console.WriteLine("top " + top.Count + " " + grp.Text + " " + app.Text + " " + grp[0].Text);

        TreeNode appDeps = app[0];
        TreeNode libRef = appDeps[0], aplRef = appDeps[1];
        Console.WriteLine("icons " + top.Icon + " " + grp.Icon + " " + app.Icon + " " + grp[0].Icon + " " + appDeps.Icon + " " + libRef.Icon + " " + aplRef.Icon);
        Console.WriteLine("deps " + appDeps.Text + " " + appDeps.Count + " " + libRef.Text + " " + aplRef.Text);

        // the project with <type>exe</type> is the startup project (bold)
        Console.WriteLine("startup " + app.Bold + " " + grp[0].Bold);

        // the search box
        tree.Filter = "lib";
        Console.WriteLine("filter " + tree.Nodes[0].Count + " " + (Find(tree.Nodes, "a.cs") == null) + " " + (Find(tree.Nodes, "Lib") != null));
        tree.Filter = "";
        Console.WriteLine("filter cleared " + tree.Nodes[0].Count + " " + (Find(tree.Nodes, "a.cs") != null));

        // a project reference goes to the project
        Application.Step(0);
        TreeNode r = Find(tree.Nodes, "Lib")!;
        Console.WriteLine("ref node " + r.Text);
        tree.CollapseAll();
        Console.WriteLine("collapsed " + tree.Nodes[0].Expanded + " " + tree.Nodes[0][1].Expanded);

        // a file is activated, a reference of a project is not a file
        string opened = "-";
        explorer.FileOpenRequested += (string p) => { opened = p; };
        tree.Select(dir + "/app/a.cs");
        Console.WriteLine("selected " + (tree.SelectedPath == dir + "/app/a.cs") + " dir " + (tree.SelectedDirectory == dir + "/app"));
        tree.Select(dir + "/app/App.project#deps");
        Console.WriteLine("deps selected path " + (tree.SelectedPath == null) + " dir " + (tree.SelectedDirectory == dir + "/app"));

        // the views
        explorer.SolutionView = false;
        Console.WriteLine("fs view " + explorer.ShowsSolution + " " + (tree.Nodes[0].Text));
        explorer.SolutionView = true;
        Console.WriteLine("back " + explorer.ShowsSolution + " " + tree.Nodes[0].Text);

        Directory.Delete(dir, true);
    }
}
