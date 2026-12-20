/*
 *  April.DevTools.Processes.dll
 *
 *  ToolRunner: runs a program, hands its lines (the output and the errors) to a callback while it runs, and tells the exit code.
 *  AprilTool: the commands of the april compiler that the IDE uses (build, run).
 */

import System;

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;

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
        ToolResult result = new ToolResult();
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

            bool started = process.Start();

            if (overlay.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_OVERLAY", null);

            if (symbols.Length > 0)
                Environment.SetEnvironmentVariable("APRIL_SYMBOLS", null);

            if (!started)
            {
                result.Error = "cannot start " + fileName;
                return result;
            }
        }
        catch (Exception e)
        {
            result.Error = "cannot start " + fileName + ": " + e.Message;
            return result;
        }

        result.Started = true;
        Read(process.StandardOutput, result, onLine);
        Read(process.StandardError, result, onLine);
        process.WaitForExit();
        result.ExitCode = process.ExitCode;
        process.Dispose();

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

    // The april executable: Path when it was set, else the environment variable APRIL_EXE, else "april" (from the PATH).
    public static string Path
    {
        get
        {
            if (__path != null)
                return __path;

            string? env = Environment.GetEnvironmentVariable("APRIL_EXE");
            if (!string.IsNullOrEmpty(env))
                return env;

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
                            return System.IO.Path.GetFullPath(candidate);
                    }
            }

            return "april";
        }
        set { __path = value; }
    }

    private static string Quote(string path) => "\"" + path + "\"";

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
        return ToolRunner.Run(Path, CheckArguments(source), "", overlay, true, null);
    }

    // The same, and what the names mean is written to the file symbols (SemanticMap.Load reads it).
    public static ToolResult Query(string source, string overlay, string symbols)
    {
        return ToolRunner.Run(Path, CheckArguments(source), "", overlay, symbols, true, null);
    }

    // april run <source> -- [args]
    public static string RunArguments(string source, string arguments)
    {
        return "run --color never " + Quote(source) + (arguments.Length > 0 ? " -- " + arguments : "");
    }

    public static ToolResult Build(string source, string output, bool native, Action<string> onLine)
    {
        return ToolRunner.Run(Path, BuildArguments(source, output, native), "", onLine);
    }

    public static ToolResult Run(string source, string arguments, Action<string> onLine)
    {
        return ToolRunner.Run(Path, RunArguments(source, arguments), "", onLine);
    }
}
