/*
 *  April.DevTools.Processes.dll
 *
 *  AprilSession: the compiler of april in this process. The IDE asks it for the errors, what the names mean and the members of a type, with the texts of the editors given in
 *  memory: no process is started and nothing is written (april_cli.dll, april_session_run; see session_run in modules/april/april.cpp). One analysis runs at a time (the
 *  compiler keeps one state), and a call blocks the thread that makes it, not the other threads of the program.
 *
 *  When the library cannot be loaded Available is false and the callers use the process of april (AprilTool).
 */

using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;

public static class AprilSession
{
    [DllImport("april_cli", EntryPoint = "april_session_run")] private static extern String NativeRun(String request);

    [DllImport("kernel32", EntryPoint = "SetDllDirectoryW", CharSet = CharSet.Utf16)] private static extern int SetDllDirectory(String path);

    private static bool __prepared;
    private static bool __broken;

    // The directory of april.exe (the libraries are there); "" when it is not known.
    private static string Directory_()
    {
        string exe = AprilTool.Path;
        if (exe.IndexOf('/') < 0 && exe.IndexOf('\\') < 0)
            return "";

        return Path.GetDirectoryName(Path.GetFullPath(exe));
    }

    // Whether the analysis in this process can be used: the folder of april is known and (after the first call) the library was loaded.
    public static bool Available
    {
        get
        {
            if (__broken)
                return false;

            string disabled = Environment.GetEnvironmentVariable("APRIL_IDE_PROCESS");
            if (!string.IsNullOrEmpty(disabled) && disabled != "0")
                return false;

            return Directory_().Length > 0;
        }
    }

    // Tells where the libraries of april are (the dependencies in the folder deps are searched too).
    private static void Prepare()
    {
        if (__prepared)
            return;

        __prepared = true;
        string dir = Directory_();
        Environment.SetEnvironmentVariable("APRIL_LIB_PATH", dir);
        SetDllDirectory(dir + "\\deps");
        IdeLog.Write("session: libraries in " + dir);
    }

    // One text of an editor: its path and its text.
    private static void Append(List<string> fields, string path, string text)
    {
        fields.Add(Path.GetFullPath(path));
        fields.Add(text);
    }

    // Runs `april check` for the target with the texts {path, text} of the editors; symbolFiles are the files that the names are told for (separated by ;). The members
    // of a place come in the Semantic of the result when a text has the marker of SemanticMap.
    public static ToolResult Check(string target, List<string[]> texts, string symbolFiles)
    {
        ToolResult result = new ToolResult();
        DateTime began = DateTime.Now;
        string request;
        try
        {
            Prepare();
            List<string> fields = new List<string>();
            fields.Add(symbolFiles);
            fields.Add(texts.Count.ToString());
            for (int i = 0; i < texts.Count; i++)
                Append(fields, texts[i][0], texts[i][1]);

            fields.Add("check");
            fields.Add("--diagnostics=json");
            fields.Add("--color");
            fields.Add("never");
            fields.Add(target);

            // The libraries that the program can import (System.Forms ...): the same that AprilTool gives to the process.
            string[] libs = AprilTool.LibraryFiles();
            for (int i = 0; i < libs.Length; i++)
                fields.Add(libs[i]);

            request = string.Join(((char)1).ToString(), fields.ToArray());
        }
        catch (Exception e)
        {
            result.Error = "session: " + e.Message;
            IdeLog.Write(result.Error);
            return result;
        }

        string answer;
        try
        {
            IdeLog.Write("session: calling, request " + request.Length + " chars");
            answer = NativeRun(request);
            IdeLog.Write("session: returned, answer " + answer.Length + " chars");
        }
        catch (Exception e)
        {
            __broken = true;
            result.Error = "session: cannot run: " + e.Message;
            IdeLog.Write(result.Error);
            return result;
        }

        result.Started = true;
        int line = answer.IndexOf('\n');
        int cut = answer.IndexOf((char)1);
        if (line < 0 || cut < line)
        {
            result.Error = "session: bad answer";
            result.Started = false;
            return result;
        }

        result.ExitCode = int.Parse(answer.Substring(0, line));
        string diagnostics = answer.Substring(line + 1, cut - line - 1);
        string[] lines = diagnostics.Split('\n');
        for (int i = 0; i < lines.Length; i++)
            if (lines[i].Length > 0)
                result.Lines.Add(lines[i]);

        result.Diagnostics = DiagnosticParser.ParseJson(diagnostics);
        IdeLog.Write("session: diagnostics parsed");
        result.Semantic = SemanticMap.Parse(answer.Substring(cut + 1));
        IdeLog.Write("session: check " + target + ": exit " + result.ExitCode + ", " + result.Diagnostics.Count + " diagnostics, " + (int)(DateTime.Now - began).TotalMilliseconds + " ms");
        return result;
    }
}
