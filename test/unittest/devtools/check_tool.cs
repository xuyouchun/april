/* EXPECT
parsed 2 error AP3200 y 2:54 len 1 warning AP1 3:1 len 0
real exit 1 count 1 AP5103 1:21 len 11
overlay exit 1 count 1 AP5103 1:21 len 11 file True
plain exit 0 count 0
*/

import System;
import April.DevTools.Processes;

using System;
using System.IO;
using April.DevTools.Processes;

// april check with json diagnostics: the parser, a run, and a run with the texts of an editor (the overlay).
class Program
{
    static string Q(string s) => s.Replace("'", "\"");

    [EntryPoint]
    public static void Main()
    {
        string json = "";
        json += Q("{'level':'error','code':'AP3200','message':'variable y is not defined','file':'C:/a.cs','line':2,'column':54}") + "\n";
        json += Q("{'level':'info','code':'','message':'class A { }','file':'C:/a.cs','line':2,'column':54}") + "\n";
        json += Q("{'level':'info','code':'','message':'    ~','file':'C:/a.cs','line':2,'column':54}") + "\n";
        json += Q("{'level':'warning','code':'AP1','message':'w','file':'C:/a.cs','line':3,'column':1}") + "\n";
        System.Collections.List<Diagnostic> list = DiagnosticParser.ParseJson(json);
        Console.WriteLine("parsed " + list.Count + " " + (list[0].Severity == Severity.Error ? "error" : "warning") + " " + list[0].Code + " y " + list[0].Line + ":" + list[0].Column + " len " + list[0].Length
            + " " + (list[1].Severity == Severity.Error ? "error" : "warning") + " " + list[1].Code + " " + list[1].Line + ":" + list[1].Column + " len " + list[1].Length);

        string dir = Path.GetFullPath("april_check_tool_test");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        string bad = dir + "/bad.cs";
        File.WriteAllText(bad, "class A { int F() { return \"s\"; } }\n");

        ToolResult r = AprilTool.Check(bad, "");
        Console.WriteLine("real exit " + r.ExitCode + " count " + r.Diagnostics.Count + " " + r.Diagnostics[0].Code + " " + r.Diagnostics[0].Line + ":" + r.Diagnostics[0].Column + " len " + r.Diagnostics[0].Length);

        // the file on disk is right, the editor holds the wrong text
        string good = dir + "/good.cs";
        string shadow = dir + "/shadow.txt";
        string map = dir + "/overlay.map";
        File.WriteAllText(good, "class A { int F() { return 1; } }\n");
        File.WriteAllText(shadow, "class A { int F() { return \"s\"; } }\n");
        File.WriteAllText(map, Path.GetFullPath(good) + "\t" + Path.GetFullPath(shadow) + "\n");

        ToolResult o = AprilTool.Check(good, Path.GetFullPath(map));
        Console.WriteLine("overlay exit " + o.ExitCode + " count " + o.Diagnostics.Count + " " + o.Diagnostics[0].Code + " " + o.Diagnostics[0].Line + ":" + o.Diagnostics[0].Column + " len " + o.Diagnostics[0].Length
            + " file " + o.Diagnostics[0].Path.ToLower().EndsWith("good.cs"));

        ToolResult p = AprilTool.Check(good, "");
        Console.WriteLine("plain exit " + p.ExitCode + " count " + p.Diagnostics.Count);

        Directory.Delete(dir, true);
    }
}
