/* EXPECT
names None The name is empty. The name is not valid. The name has a character that is not allowed: / The name has a character that is not allowed: ?
new file None True C:/x
new again 'a.cs' exists already. 
new bad The name is empty.
folder None True
rename file None True False b.cs
rename same None
rename taken 'c.txt' exists already.
rename folder None True False
rename missing True
delete file None False
delete folder None False
delete missing True
*/

import System;
import System.Forms;
import April.DevTools.Workspace;
import April.Ide.Core;

using System;
using System.IO;
using April.DevTools.Workspace;
using April.Ide.Core;

// The file operations of the explorer on a folder of the disk.
class Program
{
    static string Show(string? s) => s == null ? "None" : s;

    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_fileops_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);

        Console.WriteLine("names " + Show(FileOps.CheckName("a.cs")) + " " + FileOps.CheckName("  ") + " " + FileOps.CheckName("..") + " " + FileOps.CheckName("a/b") + " " + FileOps.CheckName("a?"));

        string path;
        string? r = FileOps.CreateFile(dir, "a.cs", out path);
        Console.WriteLine("new file " + Show(r) + " " + File.Exists(dir + "/a.cs") + " " + (path == dir + "/a.cs" ? "C:/x" : path));
        r = FileOps.CreateFile(dir, "a.cs", out path);
        Console.WriteLine("new again " + Show(r) + " ");
        r = FileOps.CreateFile(dir, "", out path);
        Console.WriteLine("new bad " + Show(r));

        r = FileOps.CreateFolder(dir, "sub", out path);
        Console.WriteLine("folder " + Show(r) + " " + Directory.Exists(dir + "/sub"));

        string moved;
        r = FileOps.Rename(dir + "/a.cs", "b.cs", out moved);
        Console.WriteLine("rename file " + Show(r) + " " + File.Exists(dir + "/b.cs") + " " + File.Exists(dir + "/a.cs") + " " + Path.GetFileName(moved));
        r = FileOps.Rename(dir + "/b.cs", "b.cs", out moved);
        Console.WriteLine("rename same " + Show(r));
        File.WriteAllText(dir + "/c.txt", "c");
        r = FileOps.Rename(dir + "/b.cs", "c.txt", out moved);
        Console.WriteLine("rename taken " + Show(r));
        r = FileOps.Rename(dir + "/sub", "sub2", out moved);
        Console.WriteLine("rename folder " + Show(r) + " " + Directory.Exists(dir + "/sub2") + " " + Directory.Exists(dir + "/sub"));
        r = FileOps.Rename(dir + "/nothing", "x", out moved);
        Console.WriteLine("rename missing " + (r != null));

        r = FileOps.Delete(dir + "/c.txt");
        Console.WriteLine("delete file " + Show(r) + " " + File.Exists(dir + "/c.txt"));
        File.WriteAllText(dir + "/sub2/in.txt", "x");
        r = FileOps.Delete(dir + "/sub2");
        Console.WriteLine("delete folder " + Show(r) + " " + Directory.Exists(dir + "/sub2"));
        r = FileOps.Delete(dir + "/nothing");
        Console.WriteLine("delete missing " + (r != null));

        Directory.Delete(dir, true);
    }
}
