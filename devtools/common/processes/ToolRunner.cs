/*
 *  April.DevTools.Processes.dll
 *
 *  ToolRunner: runs a program, hands its lines (the output and the errors) to a callback while it runs, and tells the exit code.
 *  AprilTool: the commands of the april compiler that the IDE uses (build, run).
 */

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Threading;

public class ToolResult
{
    public int ExitCode;
    public bool Started;                                    // false when the program could not be started (then Error says why)
    public string Error = "";
    public List<string> Lines = new List<string>();
    public List<Diagnostic> Diagnostics = new List<Diagnostic>();
    public SemanticMap? Semantic;                           // what the names mean (when it was asked for: AprilTool.Query)

    public bool Succeeded => Started && ExitCode == 0;

    public int ErrorCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Diagnostics.Count; i++)
                if (Diagnostics[i].Severity == Severity.Error)
                    n++;

            return n;
        }
    }
}

public static class ToolRunner
{
    private static object __lock = new object();
    private static List<Process> __running = new List<Process>();

    // The programs that are running now are ended (with what they started): the IDE does it when its window closes, as they would keep it alive.
    public static void KillAll()
    {
        List<Process> list;
        lock (__lock)
        {
            list = new List<Process>();
            for (int i = 0; i < __running.Count; i++)
                list.Add(__running[i]);
        }

        for (int i = 0; i < list.Count; i++)
        {
            try
            {
                if (!list[i].HasExited)
                    list[i].Kill(true);
            }
            catch (Exception)
            {
            }
        }
    }

    // Runs the program and waits for it. onLine is called for every line while it runs (can be null); the standard error is read after the standard output.
    public static ToolResult Run(string fileName, string arguments, string workingDirectory, Action<string> onLine)
    {
        return Run(fileName, arguments, workingDirectory, "", false, onLine);
    }

    // overlay: a file for APRIL_OVERLAY (the texts that the editors hold); json: the output is the diagnostics as json.
    public static ToolResult Run(string fileName, string arguments, string workingDirectory, string overlay, bool json, Action<string> onLine)
    {
        return Run(fileName, arguments, workingDirectory, overlay, "", json, onLine);
    }

    // symbols: a file for APRIL_SYMBOLS (the compiler writes what the names mean there).
    public static ToolResult Run(string fileName, string arguments, string workingDirectory, string overlay, string symbols, bool json, Action<string> onLine)
    {
        return Run(fileName, arguments, workingDirectory, overlay, symbols, "", json, onLine);
    }

    // symbolFiles: the paths (separated by ;) that the symbols are told for (APRIL_SYMBOL_FILES); "" is all the files.
    public static ToolResult Run(string fileName, string arguments, string workingDirectory, string overlay, string symbols, string symbolFiles, bool json, Action<string> onLine)
    {
        ToolResult result = new ToolResult();
        DateTime began = DateTime.Now;
        IdeLog.Write("run: " + fileName + " " + arguments + " | wd [" + workingDirectory + "] overlay [" + overlay + "] symbols [" + symbols + "] files [" + symbolFiles + "]");
        ProcessStartInfo info = new ProcessStartInfo(fileName, arguments);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        if (workingDirectory.Length > 0)
            info.WorkingDirectory = workingDirectory;

        Process process = new Process();
        process.StartInfo = info;
        try
        {
            // The environment is the one of this program when the child starts: the overlay is set just for that moment.
            if (overlay.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_OVERLAY", overlay);

            if (symbols.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_SYMBOLS", symbols);

            if (symbolFiles.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_SYMBOL_FILES", symbolFiles);

            bool started = process.Start();

            if (overlay.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_OVERLAY", null);

            if (symbols.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_SYMBOLS", null);

            if (symbolFiles.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_SYMBOL_FILES", null);

            if (!started)
            {
                result.Error = "cannot start " + fileName;
                IdeLog.Write("run: " + result.Error);
                return result;
            }
        }
        catch (Exception e)
        {
            result.Error = "cannot start " + fileName + ": " + e.Message;
            IdeLog.Write("run: " + result.Error);
            return result;
        }

        result.Started = true;
        lock (__lock)
        {
            __running.Add(process);
        }

        // Both pipes are read at once: a child that fills one of them while this reads the other would wait for ever (and the IDE with it).
        ToolResult errors = new ToolResult();
        Thread errorThread = new Thread(() => { Read(process.StandardError, errors, null); });
        errorThread.IsBackground = true;
        errorThread.Start();
        Read(process.StandardOutput, result, onLine);
        errorThread.Join();
        for (int i = 0; i < errors.Lines.Count; i++)
        {
            result.Lines.Add(errors.Lines[i]);
            if (onLine != null)
                onLine(errors.Lines[i]);
        }
        process.WaitForExit();
        lock (__lock)
        {
            __running.Remove(process);
        }

        result.ExitCode = process.ExitCode;
        process.Dispose();

        IdeLog.Write("run: exit " + result.ExitCode + ", " + result.Lines.Count + " lines, " + (int)(DateTime.Now - began).TotalMilliseconds + " ms");
        string all = string.Join("\n", result.Lines.ToArray());
        result.Diagnostics = json ? DiagnosticParser.ParseJson(all) : DiagnosticParser.Parse(all);
        return result;
    }

    private static void Read(StreamReader reader, ToolResult result, Action<string> onLine)
    {
        while (true)
        {
            string? line = reader.ReadLine();
            if (line == null)
                break;

            result.Lines.Add(line);
            if (onLine != null)
                onLine(line);
        }
    }
}

public static class AprilTool
{
    private static string? __path;
    private static bool __logged;

    // The project of a solution that run and debug start (--execute); "" is the one that the compiler picks.
    public static string StartupAssembly = "";

    private static string ExecuteOption() => StartupAssembly.Length > 0 ? " --execute " + Quote(StartupAssembly) : "";

    // The april executable: Path when it was set, else the environment variable APRIL_EXE, else "april" (from the PATH).
    public static string Path
    {
        get
        {
            if (__path != null)
                return __path;

            string? env = Environment.GetEnvironmentVariable("APRIL_EXE");
            if (!string.IsNullOrEmpty(env))
            {
                if (!__logged)
                {
                    __logged = true;
                    IdeLog.Write("april: from APRIL_EXE " + env);
                }

                return env;
            }

            // The april next to the IDE (bin/devtools/april-ide.exe: bin/april.exe), else the one of the PATH.
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 0 && args[0].Length > 0)
            {
                string dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(args[0]));
                string[] names = new string[] { "april.exe", "april" };
                string[] dirs = new string[] { dir + "/..", dir };
                for (int d = 0; d < dirs.Length; d++)
                    for (int n = 0; n < names.Length; n++)
                    {
                        string candidate = dirs[d] + "/" + names[n];
                        if (File.Exists(candidate))
                        {
                            if (!__logged)
                            {
                                __logged = true;
                                IdeLog.Write("april: found " + System.IO.Path.GetFullPath(candidate));
                            }

                            return System.IO.Path.GetFullPath(candidate);
                        }
                    }
            }

            if (!__logged)
            {
                __logged = true;
                IdeLog.Write("april: not found next to the IDE (" + (args.Length > 0 ? args[0] : "no args") + "), the PATH is used");
            }

            return "april";
        }
        set { __path = value; }
    }

    private static string Quote(string path) => "\"" + path + "\"";

    // The libraries of april that a program can import (System.Forms, ...): the apl files of the folder lib next to april, except System that every program has and the
    // libraries of the science (a file that needs them is in a project that references them).
    public static string[] LibraryFiles()
    {
        string exe = Path;
        if (exe.IndexOf('/') < 0 && exe.IndexOf('\\') < 0)
            return new string[0];

        string lib = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(exe)) + "/lib";
        if (!Directory.Exists(lib))
            return new string[0];

        string[] files = Directory.GetFiles(lib);
        Array.Sort(files);
        List<string> list = new List<string>();
        for (int i = 0; i < files.Length; i++)
        {
            string name = System.IO.Path.GetFileName(files[i]);
            if (name.EndsWith(".apl") && name != "System.apl" && !name.StartsWith("System.ScientificComputing"))
                list.Add(files[i]);
        }

        return list.ToArray();
    }

    // The same for a command line: they are given on it, as a program that imports them needs them to be compiled.
    public static string Libraries()
    {
        string[] files = LibraryFiles();
        string r = "";
        for (int i = 0; i < files.Length; i++)
            r += " " + Quote(files[i]);

        return r;
    }

    // april build <source> -o <output>
    public static string BuildArguments(string source, string output, bool native)
    {
        return "build " + Quote(source) + (native ? " --native" : "") + " -o " + Quote(output) + " --color never";
    }

    // april check <source> --diagnostics=json
    public static string CheckArguments(string source)
    {
        return "check --diagnostics=json --color never " + Quote(source);
    }

    // Compiles the source (a file, a project or a solution) and tells the errors; nothing is written. overlay: see ToolRunner.Run.
    public static ToolResult Check(string source, string overlay)
    {
        return ToolRunner.Run(Path, CheckArguments(source) + Libraries(), "", overlay, true, null);
    }

    // The same, and what the names mean is written to the file symbols (SemanticMap.Load reads it).
    public static ToolResult Query(string source, string overlay, string symbols)
    {
        return Query(source, overlay, symbols, "");
    }

    // symbolFiles: only the names of these files (separated by ;) are told.
    public static ToolResult Query(string source, string overlay, string symbols, string symbolFiles)
    {
        return ToolRunner.Run(Path, CheckArguments(source) + Libraries(), "", overlay, symbols, symbolFiles, true, null);
    }

    // april run <source> -- [args]
    public static string RunArguments(string source, string arguments)
    {
        return "run --color never " + Quote(source) + ExecuteOption() + (arguments.Length > 0 ? " -- " + arguments : "");
    }

    public static ToolResult Build(string source, string output, bool native, Action<string> onLine)
    {
        return ToolRunner.Run(Path, BuildArguments(source, output, native) + Libraries(), "", onLine);
    }

    // april cache clean --asm <names>: removes the builds in the cache of april that have one of these assemblies (the names of projects).
    public static ToolResult CleanCache(string[] assemblies, Action<string> onLine)
    {
        string names = string.Join(",", assemblies);
        return ToolRunner.Run(Path, "cache clean --asm " + Quote(names), "", onLine);
    }

    // The arguments of april to run a source in the interpreter with the debugger that listens on a port (DebugSession).
    public static string DebugArguments(string source, int port, string arguments)
    {
        return "run --color never " + Quote(source) + " --interpret --debug-port " + port + ExecuteOption() + Libraries() + (arguments.Length > 0 ? " -- " + arguments : "");
    }

    public static ToolResult Run(string source, string arguments, Action<string> onLine)
    {
        return ToolRunner.Run(Path, RunArguments(source, "") + Libraries() + (arguments.Length > 0 ? " -- " + arguments : ""), "", onLine);
    }
}
