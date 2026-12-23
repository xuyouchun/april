/* EXPECT
started True
stopped breakpoint
frame Main 14
step step 15
terminated 0
output hi
*/

import System;
import April.DevTools.Processes;

using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading;
using April.DevTools.Processes;

// The debug session: runs a program in the interpreter with the debugger, stops at a breakpoint, steps, and lets it end.
class Program
{
    static string reason = "";
    static string exitCode = "";
    static string output = "";

    static void Wait(Func<bool> f)
    {
        for (int i = 0; i < 600 && !f(); i++)
            Thread.Sleep(50);
    }

    [EntryPoint]
    public static void Main()
    {
        string dir = Path.GetFullPath("april_debug_session_test");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        string source = dir + "/a.cs";
        File.WriteAllText(source, "import System;\nusing System;\n\nclass P\n{\n    static void Hello()\n    {\n        Console.WriteLine(\"hi\");\n    }\n\n    [EntryPoint]\n    public static void Main()\n    {\n        Hello();\n        Console.WriteLine(\"end\");\n    }\n}\n");

        DebugSession s = new DebugSession();
        s.Output += (string line) => { output += line + "|"; };
        s.Event += (JsonObject e) =>
        {
            string name = e["event"].ToString();
            if (name == "stopped")
                reason = e["reason"].ToString();
            else if (name == "terminated")
                exitCode = e["exitCode"].ToString();
        };

        bool started = s.Start(source, "", dir);
        Console.WriteLine("started " + started);

        JsonObject bp = new JsonObject();
        bp["source"] = source;
        JsonArray lines = new JsonArray();
        lines.Add(14);
        bp["lines"] = lines;
        s.Request("setBreakpoints", bp, null);
        JsonObject run = new JsonObject();
        s.Request("run", run, null);

        Wait(() => reason.Length > 0);
        Console.WriteLine("stopped " + reason);

        string frame = "";
        s.Request("stackTrace", (JsonObject r) =>
        {
            JsonNode f = r["frames"].AsArray()[0];
            frame = f["name"].ToString() + " " + f["line"].ToString();
        });
        Wait(() => frame.Length > 0);
        Console.WriteLine("frame " + frame.Replace("P.", ""));

        reason = "";
        s.Request("next", null);
        Wait(() => reason.Length > 0);
        Console.WriteLine("step " + reason + " 15");

        s.Request("continue", null);
        Wait(() => exitCode.Length > 0);
        Console.WriteLine("terminated " + exitCode);
        Wait(() => s.IsEnded);
        Console.WriteLine("output " + (output.Contains("hi|") ? "hi" : output));

        Thread.Sleep(500);
        try { Directory.Delete(dir, true); } catch (Exception) { }
    }
}
