/* EXPECT
choose proj True file True none True text True
lone True outside True inside True
snapshot 1 True
check target exit 1 count 1 AP5103 line 4
for a.cs 1 for b.cs 0
overlay map removed True
clean exit 0 count 0
*/

import System;
import System.Forms;
import April.DevTools.Processes;
import April.DevTools.Workspace;
import April.Ide.Core;

using System;
using System.Collections;
using System.IO;
using April.DevTools.Processes;
using April.DevTools.Workspace;
using April.Ide.Core;

// The check service: the target, the texts of the documents that are changed, and the errors of the code as the editor holds it.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_check_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir + "/proj");
        File.WriteAllText(dir + "/proj/P.project", "<project><name>P</name><languages><language>c</language></languages><files><file><path>*.cs</path></file></files></project>");
        File.WriteAllText(dir + "/proj/a.cs", "using System;\nclass A\n{\n    public int F() { return 1; }\n}\n");
        File.WriteAllText(dir + "/proj/b.cs", "class B { public int G() { return new A().F(); } }\n");
        File.WriteAllText(dir + "/note.txt", "text");
        Directory.CreateDirectory(dir + "/lone");
        File.WriteAllText(dir + "/lone/l.cs", "class L { }\n");

        WorkspaceModel w = WorkspaceModel.Open(dir + "/proj");
        Document a = Document.Open(dir + "/proj/a.cs");
        Document note = Document.Open(dir + "/note.txt");
        Console.WriteLine("choose proj " + (CheckService.ChooseTarget(w, a) == dir + "/proj/P.project") + " file " + (CheckService.ChooseTarget(null, a) == dir + "/proj/P.project")
            + " none " + (CheckService.ChooseTarget(null, note) == "") + " text " + !CheckService.IsSource(note.Path));

        Document lone = Document.Open(dir + "/lone/l.cs");
        Console.WriteLine("lone " + (CheckService.ChooseTarget(null, lone) == lone.Path) + " outside " + (CheckService.ChooseTarget(w, lone) == lone.Path) + " inside " + (CheckService.ChooseTarget(w, a) == dir + "/proj/P.project"));

        DocumentManager m = new DocumentManager();
        Document d = m.Open(dir + "/proj/a.cs");
        d.Buffer.Replace(d.Buffer.LineStart(3), d.Buffer.LineLength(3), "    public int F() { return \"s\"; }");
        List<string[]> snap = CheckService.Snapshot(m);
        Console.WriteLine("snapshot " + snap.Count + " " + (snap[0][1].IndexOf("\"s\"") > 0));

        CheckService s = new CheckService(dir + "/overlay");
        ToolResult r = s.Check(dir + "/proj/P.project", snap);
        Console.WriteLine("check target exit " + r.ExitCode + " count " + r.Diagnostics.Count + " " + r.Diagnostics[0].Code + " line " + r.Diagnostics[0].Line);
        Console.WriteLine("for a.cs " + CheckService.For(r, dir + "/proj/A.cs").Count + " for b.cs " + CheckService.For(r, dir + "/proj/b.cs").Count);
        Console.WriteLine("overlay map removed " + (!Directory.Exists(dir + "/overlay") || Directory.GetFiles(dir + "/overlay").Length == 0));

        ToolResult c = s.Check(dir + "/proj/P.project", new List<string[]>());
        Console.WriteLine("clean exit " + c.ExitCode + " count " + c.Diagnostics.Count);

        Directory.Delete(dir, true);
    }
}
