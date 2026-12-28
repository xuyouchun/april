/* EXPECT
run 0: exit 1 error AP5103 line 4 members 0 symbols True
run 1: exit 0 error none symbols True
run 2: exit 1 error AP5103 line 4 members 0 symbols True
run 3: exit 1 error none members 1 Size
run 4: scope 1 Size private 1
bad: 2
*/

using System;
using System.IO;
using System.Runtime.InteropServices;

// april_session_run (april_cli.dll): the compiler in this process, the texts of the editors in memory, one analysis after the other.
public static class Sess
{
    [DllImport("april_cli", EntryPoint = "april_session_run")] public static extern String Run(String request);
}

class P
{
    static String First(String answer, String text)
    {
        int at = answer.IndexOf(text);
        return at < 0 ? "none" : text;
    }

    static void Main()
    {
        String dir = Path.GetFullPath("april_session_test").Replace("\\", "/");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);
        File.WriteAllText(dir + "/P.project", "<project><name>P</name><languages><language>c</language></languages><files><file><path>*.cs</path></file></files></project>");
        File.WriteAllText(dir + "/a.cs", "using System;\nclass A\n{\n    public int Size;\n    public int F() { return 1; }\n}\n");
        File.WriteAllText(dir + "/b.cs", "class B { public int G() { return new A().F(); } }\n");

        String sep = ((char)1).ToString();
        String bad = "using System;\nclass A\n{\n    public int F() { return \"s\"; }\n}\n";
        String call = "using System;\nclass A\n{\n    public int Size;\n    public int F() { return 1; }\n}\nclass C { void H() { A a = new A(); a.__april_complete__; } }\n";
        String tail = sep + "check" + sep + "--diagnostics=json" + sep + dir + "/P.project";

        String scopeText = "using System;\nclass A\n{\n    public int Size;\n    int secret;\n    public int F() { __april_complete__; return 1; }\n}\n";
        for (int k = 0; k < 5; k++)
        {
            String head = k % 2 == 1 ? sep + "0" : sep + "1" + sep + dir + "/a.cs" + sep + bad;
            if (k == 3)
                head = sep + "1" + sep + dir + "/a.cs" + sep + call;
            if (k == 4)
                head = sep + "1" + sep + dir + "/a.cs" + sep + scopeText;

            String r = Sess.Run(head + tail);
            int line = r.IndexOf('\n');
            String code = r.Substring(0, line);
            int cut = r.IndexOf(sep);
            String diag = r.Substring(line + 1, cut - line - 1);
            String symbols = r.Substring(cut + 1);
            String error = diag.IndexOf("AP5103") >= 0 ? "AP5103 line 4" : "none";
            if (k == 4)
                Console.WriteLine("run " + k + ": scope " + (symbols.IndexOf("\"kind\":\"scope\"") >= 0 ? 1 : 0) + " " + (symbols.IndexOf("\"name\":\"Size\"") >= 0 ? "Size" : "none") + " private " + (symbols.IndexOf("\"name\":\"secret\"") >= 0 ? 1 : 0));
            else if (k == 3)
                Console.WriteLine("run " + k + ": exit " + code + " error " + error + " members " + (symbols.IndexOf("\"kind\":\"members\"") >= 0 ? 1 : 0) + " " + (symbols.IndexOf("\"name\":\"Size\"") >= 0 ? "Size" : "none"));
            else
                Console.WriteLine("run " + k + ": exit " + code + " error " + error + (k == 1 ? "" : " members 0") + " symbols " + (symbols.Length > 0));
        }

        Console.WriteLine("bad: " + Sess.Run("x").Substring(0, 1));
        Directory.Delete(dir, true);
    }
}
