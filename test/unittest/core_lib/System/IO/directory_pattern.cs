/* EXPECT
cs 2 B.CS a.cs
q 1 ab.txt
all 3
dirs 1 sub
none 0
*/

using System;
using System.IO;

// Directory.GetFiles and GetDirectories with a pattern.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        string dir = Path.GetFullPath("april_dir_pattern_test");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/sub");
        File.WriteAllText(dir + "/a.cs", "");
        File.WriteAllText(dir + "/B.CS", "");
        File.WriteAllText(dir + "/ab.txt", "");

        string[] cs = Directory.GetFiles(dir, "*.cs");
        Array.Sort(cs);
        Console.WriteLine("cs " + cs.Length + " " + Path.GetFileName(cs[0]) + " " + Path.GetFileName(cs[1]));
        string[] q = Directory.GetFiles(dir, "a?.txt");
        Console.WriteLine("q " + q.Length + " " + Path.GetFileName(q[0]));
        Console.WriteLine("all " + Directory.GetFiles(dir, "*").Length);
        string[] dirs = Directory.GetDirectories(dir, "s*");
        Console.WriteLine("dirs " + dirs.Length + " " + Path.GetFileName(dirs[0]));
        Console.WriteLine("none " + Directory.GetFiles(dir, "*.zzz").Length);

        Directory.Delete(dir, true);
    }
}
