/* EXPECT
count 4
error AP0003: expected "class" | C:\work\a.cs 8:11 True
warning AP1000: unused: x | /home/me/b.cs 3:1 True
error AP9999: no place |  0:0 False
error AP0001: colored |  0:0 False
strip red plain
args build "a b.cs" --native -o "out" --color never | run --color never "a.cs" -- x y
missing False
run True True 0 1 hello 2
bad True False True True True 3
build True 0 True
flood 0 6000
*/

import System;
import April.DevTools.Processes;

using System;
using System.IO;
using April.DevTools.Processes;

// The diagnostics of the compiler, and running the april tool.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        string text = "* error AP0003: expected \"class\"\nC:\\work\\a.cs:8:11\n    int x;\n    ^\n* warning AP1000: unused: x\n/home/me/b.cs:3:1\n* error AP9999: no place\nnot a place\n\u001b[31m* error\u001b[0m AP0001: colored\n";
        System.Collections.List<Diagnostic> ds = DiagnosticParser.Parse(text);
        Console.WriteLine("count " + ds.Count);
        for (int i = 0; i < ds.Count; i++)
            Console.WriteLine(ds[i].Text + " | " + ds[i].Path + " " + ds[i].Line + ":" + ds[i].Column + " " + ds[i].HasLocation);

        Console.WriteLine("strip " + DiagnosticParser.StripColors("\u001b[1;31mred\u001b[0m plain"));
        Console.WriteLine("args " + AprilTool.BuildArguments("a b.cs", "out", true) + " | " + AprilTool.RunArguments("a.cs", "x y"));

        ToolResult none = ToolRunner.Run("no-such-program-for-april", "", "", null);
        Console.WriteLine("missing " + none.Succeeded);

        string dir = Path.GetFullPath("april_devtools_proc_test");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/good.cs", "import System;\nusing System;\nclass P { [EntryPoint] public static void Main(string[] args) { Console.WriteLine(\"hello \" + args.Length); } }\n");
        File.WriteAllText(dir + "/bad.cs", "import System;\nusing System;\nclass P { [EntryPoint] public static void Main() { int x = \"s\"; } }\n");

        int lines = 0;
        ToolResult run = AprilTool.Run(dir + "/good.cs", "one two", (string l) => { lines++; });
        Console.WriteLine("run " + run.Started + " " + run.Succeeded + " " + run.ExitCode + " " + lines + " " + string.Join("|", run.Lines.ToArray()));

        ToolResult bad = AprilTool.Build(dir + "/bad.cs", dir + "/out", false, null);
        Console.WriteLine("bad " + bad.Started + " " + bad.Succeeded + " " + (bad.ExitCode != 0) + " " + (bad.ErrorCount > 0) + " " + bad.Diagnostics[0].HasLocation + " " + bad.Diagnostics[0].Line);

        ToolResult good = AprilTool.Build(dir + "/good.cs", dir + "/out", false, null);
        Console.WriteLine("build " + good.Succeeded + " " + good.ErrorCount + " " + File.Exists(dir + "/out/good.apl"));

        // A child that fills the error pipe before it writes the output does not block the reader (both pipes are read at once)
        string cmd = "C:\\Windows\\System32\\cmd.exe";
        if (File.Exists(cmd))
        {
            ToolResult flood = ToolRunner.Run(cmd, "/c \"for /L %i in (1,1,3000) do @echo 0123456789012345678901234567890123456789012345678901234567890123456789 1>&2 & echo done\"", "", null);
            Console.WriteLine("flood " + flood.ExitCode + " " + flood.Lines.Count);
        }

        Directory.Delete(dir, true);
    }
}
