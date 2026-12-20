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
            if (!process.Start())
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

        result.Diagnostics = DiagnosticParser.Parse(string.Join("\n", result.Lines.ToArray()));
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
            return string.IsNullOrEmpty(env) ? "april" : env;
        }
        set { __path = value; }
    }

    private static string Quote(string path) => "\"" + path + "\"";

    // april build <source> -o <output>
    public static string BuildArguments(string source, string output, bool native)
    {
        return "build " + Quote(source) + (native ? " --native" : "") + " -o " + Quote(output) + " --color never";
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
