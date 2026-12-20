/* EXPECT
build 3 files 6 symbols
find Shape 2 Class a.cs Struct b.cs
find Run 1 Method [Runner]
search sh 3 first Shape
update 1 Fresh
removed 0
*/

import System;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Workspace;
import April.Ide.Core;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Languages;
using April.DevTools.Workspace;
using April.Ide.Core;

// The index of the declarations of a workspace.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_symbols_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/sub");
        File.WriteAllText(dir + "/a.cs", "class Shape\n{\n    int Sides;\n}\n");
        File.WriteAllText(dir + "/sub/b.cs", "struct Shape { }\nclass Runner { public void Run() { } }\n");
        File.WriteAllText(dir + "/sub/c.c", "int shaded;\n");
        File.WriteAllText(dir + "/notes.txt", "class Hidden {}");

        SymbolIndex idx = new SymbolIndex();
        idx.Build(WorkspaceModel.Open(dir).Tree);
        Console.WriteLine("build " + idx.FileCount + " files " + idx.SymbolCount + " symbols");

        List<Symbol> shape = idx.Find("Shape");
        Console.WriteLine("find Shape " + shape.Count + " " + shape[0].Kind + " " + Path.GetFileName(shape[0].Path) + " " + shape[1].Kind + " " + Path.GetFileName(shape[1].Path));

        List<Symbol> run = idx.Find("Run");
        Console.WriteLine("find Run " + run.Count + " " + run[0].Kind + " [" + run[0].Container + "]");

        List<Symbol> sh = idx.Search("sh", 10);
        Console.WriteLine("search sh " + sh.Count + " first " + sh[0].Name);

        idx.UpdateFile(dir + "/a.cs", "class Fresh { }");
        List<Symbol> f = idx.Find("Fresh");
        Console.WriteLine("update " + f.Count + " " + f[0].Name);

        idx.Remove(dir + "/a.cs");
        Console.WriteLine("removed " + idx.Find("Fresh").Count);

        Directory.Delete(dir, true);
    }
}
