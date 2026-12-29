/*
 *  April.DevTools.Processes.dll
 *
 *  DebugSession: runs a program with the debugger of the interpreter (april run --interpret --debug-port N) and talks to it: the requests and the events are lines of
 *  json (docs/debugging.md). The lines of the program come to Output, the events (stopped, terminated) to Event. They come on threads that are not the one of the
 *  window: the shell brings them there.
 */

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;

public class DebugSession
{
    private Process? __process;
    private TcpClient? __client;
    private StreamWriter? __writer;
    private int __nextId = 1;
    private Dictionary<int, Action<JsonObject>> __pending = new Dictionary<int, Action<JsonObject>>();
    private object __lock = new object();
    private bool __ended;

    public string Error = "";

    // A line that the program wrote (the output and the errors).
    public event Action<string> Output;

    // An event of the debugger: { event: "stopped", reason, text } or { event: "terminated", exitCode }.
    public event Action<JsonObject> Event;

    // The debugger and the program are gone.
    public event Action Ended;

    public bool IsEnded => __ended;

    // A port of the local machine that nobody listens on now.
    public static int FreePort()
    {
        TcpListener l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = l.LocalEndpoint.Port;
        l.Stop();
        return port;
    }

    // Starts the program and connects; false when it cannot (Error says why). `arguments` are the ones that the program gets.
    public bool Start(string source, string arguments, string workingDirectory)
    {
        int port = FreePort();
        string args = AprilTool.DebugArguments(source, port, arguments);
        IdeLog.Write("debug: " + AprilTool.Path + " " + args);

        ProcessStartInfo info = new ProcessStartInfo(AprilTool.Path, args);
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
                Error = "cannot start " + AprilTool.Path;
                return false;
            }
        }
        catch (Exception e)
        {
            Error = "cannot start " + AprilTool.Path + ": " + e.Message;
            return false;
        }

        __process = process;
        Thread o = new Thread(() => { ReadLines(process.StandardOutput); });
        o.IsBackground = true;
        o.Start();
        Thread er = new Thread(() => { ReadLines(process.StandardError); });
        er.IsBackground = true;
        er.Start();

        // The program compiles first: the port is open when it has.
        TcpClient? client = null;
        for (int i = 0; i < 600 && client == null; i++)
        {
            try
            {
                client = new TcpClient("127.0.0.1", port);
            }
            catch (Exception)
            {
                client = null;
                if (process.HasExited)
                    break;

                Thread.Sleep(100);
            }
        }

        if (client == null)
        {
            Error = process.HasExited ? "the program ended before the debugger was ready" : "cannot connect to the debugger";
            Stop();
            return false;
        }

        __client = client;
        NetworkStream stream = client.GetStream();
        __writer = new StreamWriter(stream);
        __writer.AutoFlush = true;

        StreamReader reader = new StreamReader(stream);
        Thread t = new Thread(() => { ReadMessages(reader); });
        t.IsBackground = true;
        t.Start();
        return true;
    }

    private void ReadLines(StreamReader reader)
    {
        while (true)
        {
            string? line = null;
            try
            {
                line = reader.ReadLine();
            }
            catch (Exception)
            {
            }

            if (line == null)
                break;

            if (Output != null)
                Output(line);
        }
    }

    private void ReadMessages(StreamReader reader)
    {
        while (true)
        {
            string? line = null;
            try
            {
                line = reader.ReadLine();
            }
            catch (Exception)
            {
            }

            if (line == null)
                break;

            JsonObject? message = null;
            try
            {
                message = JsonNode.Parse(line) as JsonObject;
            }
            catch (Exception)
            {
            }

            if (message == null)
                continue;

            JsonNode? id = message["id"];
            if (id != null)
            {
                Action<JsonObject> callback = null;
                int key = int.Parse(id.ToString());
                lock (__lock)
                {
                    if (__pending.TryGetValue(key, out callback))
                        __pending.Remove(key);
                }

                if (callback != null)
                    callback(message);
            }
            else if (Event != null)
                Event(message);
        }

        // The program ends when the connection does.
        __ended = true;
        if (Ended != null)
            Ended();
    }

    // Sends a request; onReply (can be null) gets the answer: { ok: true, ... } or { ok: false, error }.
    public void Request(string command, JsonObject? arguments, Action<JsonObject> onReply)
    {
        StreamWriter? w = __writer;
        if (w == null || __ended)
            return;

        JsonObject message = arguments == null ? new JsonObject() : arguments;
        int id;
        lock (__lock)
        {
            id = __nextId++;
            if (onReply != null)
                __pending[id] = onReply;
        }

        message["cmd"] = command;
        message["id"] = id;
        try
        {
            lock (__lock)
            {
                w.WriteLine(message.ToJsonString());
            }
        }
        catch (Exception)
        {
        }
    }

    public void Request(string command, Action<JsonObject> onReply)
    {
        Request(command, null, onReply);
    }

    // Ends the program (and what it started).
    public void Stop()
    {
        try
        {
            if (__client != null)
                __client.Close();
        }
        catch (Exception)
        {
        }

        try
        {
            if (__process != null && !__process.HasExited)
                __process.Kill(true);
        }
        catch (Exception)
        {
        }
    }

    public int ExitCode => __process != null && __process.HasExited ? __process.ExitCode : -1;
}
