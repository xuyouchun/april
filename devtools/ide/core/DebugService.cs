/*
 *  April.Ide.Core.dll
 *
 *  DebugService: the debugging of the IDE without a window: it starts the program with the debugger (DebugSession), sends the breakpoints, and keeps what the
 *  program shows when it stops (the frames, the variables of the frame that is chosen). The things that come from the threads of the session are given to `post`
 *  (the shell: Application.Invoke) so that the events are raised where the window is.
 */

using System;
using System.Collections;
using System.Text.Json.Nodes;
using April.DevTools.Processes;

public enum DebugState : int
{
    Idle = 0,               // there is no program
    Running,                // it runs
    Paused,                 // it is stopped: the frames and the variables are known
}

public class DebugFrame
{
    public int Id;
    public string Name = "";
    public string Source = "";
    public int Line;                    // from 1; 0: the frame has no place
    public int Column, EndLine, EndColumn;      // the statement (or the part of it that runs next), from 1
}

public class DebugVariable
{
    public string Name = "";
    public string Type = "";
    public string Value = "";
    public int Reference;               // the children of it (DebugService.Expand); 0: it has none
}

public class DebugService
{
    private Breakpoints __breakpoints;
    private Action<Action> __post;
    private DebugSession? __session;
    private int __generation;
    private bool __breakOnThrown;

    public DebugState State { get; private set; }
    public string StopReason = "";
    public string StopText = "";
    public int ExitCode;
    public string Error = "";
    public List<DebugFrame> Frames = new List<DebugFrame>();
    public int SelectedFrame = -1;
    public List<DebugVariable> Locals = new List<DebugVariable>();
    public List<DebugVariable> Arguments = new List<DebugVariable>();

    // How long the last step took (ms), by the time between the command and the stop; -1 when the stop is not the end of a step.
    public int StepMilliseconds = -1;
    private long __stepBegan;

    // The state, the frames or the variables changed.
    public event Action Changed;

    // A line of the program.
    public event Action<string> Output;

    public DebugService(Breakpoints breakpoints, Action<Action> post)
    {
        __breakpoints = breakpoints;
        __post = post;
        if (__post == null)
            __post = (Action a) => { a(); };

        __breakpoints.Changed += OnBreakpointsChanged;
    }

    public Breakpoints Breakpoints => __breakpoints;

    public bool IsActive => State != DebugState.Idle;

    public DebugFrame? Frame => SelectedFrame >= 0 && SelectedFrame < Frames.Count ? Frames[SelectedFrame] : null;

    // Starts the program (it blocks until the debugger is ready: the program is compiled first; the shell calls it on a thread). false when it did not start.
    public bool Start(string source, string arguments, string workingDirectory, bool stopOnEntry)
    {
        if (State != DebugState.Idle)
            return false;

        int generation = ++__generation;
        DebugSession session = new DebugSession();
        session.Output += (string line) => { __post(() => { if (Output != null) Output(line); }); };
        session.Event += (JsonObject e) => { __post(() => { OnEvent(generation, e); }); };
        session.Ended += () => { __post(() => { OnEnded(generation); }); };

        __post(() => { __session = session; SetState(DebugState.Running); });

        if (!session.Start(source, arguments, workingDirectory))
        {
            string error = session.Error;
            __post(() => { Error = error; __session = null; SetState(DebugState.Idle); });
            return false;
        }

        List<string> paths = __breakpoints.Paths;
        for (int i = 0; i < paths.Count; i++)
            SendBreakpoints(session, paths[i]);

        if (__breakOnThrown)
        {
            JsonObject thrown = new JsonObject();
            thrown["thrown"] = true;
            session.Request("setExceptionBreakpoints", thrown, null);
        }

        JsonObject run = new JsonObject();
        run["stopOnEntry"] = stopOnEntry;
        session.Request("run", run, null);
        return true;
    }

    // The statuses that the debugger tells ({ source, breakpoints: [{ requested, line, column, endLine, endColumn }] }).
    private void ApplyBreakpoints(JsonObject o)
    {
        JsonNode? list = o["breakpoints"];
        if (list == null)
            return;

        List<BreakpointStatus> result = new List<BreakpointStatus>();
        foreach (JsonNode? n in list.AsArray())
        {
            if (n == null)
                continue;

            BreakpointStatus s = new BreakpointStatus();
            s.Requested = Int(n["requested"]);
            s.Line = Int(n["line"]);
            s.Column = Int(n["column"]);
            s.EndLine = Int(n["endLine"]);
            s.EndColumn = Int(n["endColumn"]);
            result.Add(s);
        }

        // The path as the breakpoints know it.
        string source = Str(o["source"]);
        List<string> paths = __breakpoints.Paths;
        for (int i = 0; i < paths.Count; i++)
            if (Breakpoints.Key(paths[i]) == Breakpoints.Key(source))
            {
                __breakpoints.SetStatus(paths[i], result);
                return;
            }
    }

    private void SendBreakpoints(DebugSession session, string path)
    {
        JsonObject o = new JsonObject();
        o["source"] = path;
        JsonArray lines = new JsonArray();
        List<int> list = __breakpoints.Lines(path);
        for (int i = 0; i < list.Count; i++)
            lines.Add(list[i]);

        o["lines"] = lines;
        session.Request("setBreakpoints", o, (JsonObject r) =>
        {
            r["source"] = path;
            __post(() => { ApplyBreakpoints(r); });
        });
    }

    private void OnBreakpointsChanged(string path)
    {
        DebugSession? s = __session;
        if (s != null && State != DebugState.Idle)
            SendBreakpoints(s, path);
    }

    private void SetState(DebugState state)
    {
        State = state;
        if (state != DebugState.Paused)
        {
            Frames = new List<DebugFrame>();
            SelectedFrame = -1;
            Locals = new List<DebugVariable>();
            Arguments = new List<DebugVariable>();
        }

        if (Changed != null)
            Changed();
    }

    private static string Str(JsonNode? n) => n == null ? "" : n.ToString();

    private static int Int(JsonNode? n)
    {
        int v;
        return n != null && int.TryParse(n.ToString(), out v) ? v : 0;
    }

    private void OnEvent(int generation, JsonObject e)
    {
        if (generation != __generation)
            return;

        string name = Str(e["event"]);
        if (name == "breakpoints")
        {
            ApplyBreakpoints(e);
        }
        else if (name == "stopped")
        {
            StepMilliseconds = __stepBegan > 0 ? (int)((DateTime.Now.Ticks - __stepBegan) / 10000) : -1;
            __stepBegan = 0;
            StopReason = Str(e["reason"]);
            StopText = Str(e["text"]);
            LoadStack();
        }
        else if (name == "terminated")
        {
            ExitCode = Int(e["exitCode"]);
        }
    }

    private void OnEnded(int generation)
    {
        if (generation != __generation)
            return;

        __session = null;
        SetState(DebugState.Idle);
        __breakpoints.ClearStatus();
    }

    private void LoadStack()
    {
        DebugSession? s = __session;
        if (s == null)
            return;

        s.Request("stackTrace", (JsonObject r) =>
        {
            __post(() =>
            {
                List<DebugFrame> frames = new List<DebugFrame>();
                JsonNode? list = r["frames"];
                if (list != null)
                    foreach (JsonNode? n in list.AsArray())
                    {
                        if (n == null)
                            continue;

                        DebugFrame f = new DebugFrame();
                        f.Id = Int(n["id"]);
                        f.Name = Str(n["name"]);
                        f.Source = Str(n["source"]);
                        f.Line = Int(n["line"]);
                        f.Column = Int(n["column"]);
                        f.EndLine = Int(n["endLine"]);
                        f.EndColumn = Int(n["endColumn"]);
                        frames.Add(f);
                    }

                Frames = frames;
                SelectedFrame = frames.Count > 0 ? 0 : -1;
                State = DebugState.Paused;
                LoadVariables();
            });
        });
    }

    // Chooses a frame of the call stack: its variables are read.
    public void SelectFrame(int index)
    {
        if (State != DebugState.Paused || index < 0 || index >= Frames.Count)
            return;

        SelectedFrame = index;
        LoadVariables();
    }

    private void LoadVariables()
    {
        DebugSession? s = __session;
        if (s == null || SelectedFrame < 0)
        {
            if (Changed != null)
                Changed();

            return;
        }

        int frame = SelectedFrame;
        JsonObject o = new JsonObject();
        o["frame"] = frame;
        s.Request("scopes", o, (JsonObject r) =>
        {
            int locals = 0, arguments = 0;
            JsonNode? scopes = r["scopes"];
            if (scopes != null)
                foreach (JsonNode? n in scopes.AsArray())
                {
                    if (n == null)
                        continue;

                    if (Str(n["name"]) == "Locals")
                        locals = Int(n["reference"]);
                    else if (Str(n["name"]) == "Arguments")
                        arguments = Int(n["reference"]);
                }

            Expand(locals, (List<DebugVariable> a) =>
            {
                Expand(arguments, (List<DebugVariable> b) =>
                {
                    if (frame != SelectedFrame || State != DebugState.Paused)
                        return;

                    Locals = a;
                    Arguments = b;
                    if (Changed != null)
                        Changed();
                });
            });
        });
    }

    // The children of a reference (the variables of a scope, the fields of an object, the items of an array): the callback is called where the window is.
    public void Expand(int reference, Action<List<DebugVariable>> done)
    {
        DebugSession? s = __session;
        if (s == null || reference == 0 || State != DebugState.Paused)
        {
            __post(() => { done(new List<DebugVariable>()); });
            return;
        }

        JsonObject o = new JsonObject();
        o["reference"] = reference;
        s.Request("variables", o, (JsonObject r) =>
        {
            List<DebugVariable> list = new List<DebugVariable>();
            JsonNode? items = r["variables"];
            if (items != null)
                foreach (JsonNode? n in items.AsArray())
                    if (n != null)
                        list.Add(ToVariable(n));

            __post(() => { done(list); });
        });
    }

    private static DebugVariable ToVariable(JsonNode n)
    {
        DebugVariable v = new DebugVariable();
        v.Name = Str(n["name"]);
        v.Type = Str(n["type"]);
        v.Value = Str(n["value"]);
        v.Reference = Int(n["reference"]);
        return v;
    }

    // The value of an expression (a variable, a path a.b[2]) in the frame that is chosen: null and an error text when it cannot be read.
    public void Evaluate(string expression, Action<DebugVariable?, string> done)
    {
        DebugSession? s = __session;
        if (s == null || State != DebugState.Paused)
        {
            __post(() => { done(null, "the program is not stopped"); });
            return;
        }

        JsonObject o = new JsonObject();
        o["expression"] = expression;
        o["frame"] = SelectedFrame < 0 ? 0 : SelectedFrame;
        s.Request("evaluate", o, (JsonObject r) =>
        {
            JsonNode? result = r["result"];
            if (result == null)
            {
                string error = Str(r["error"]);
                __post(() => { done(null, error); });
            }
            else
            {
                DebugVariable v = ToVariable(result);
                __post(() => { done(v, ""); });
            }
        });
    }

    ////////// ////////// ////////// ////////// //////////
    // Going on

    private void Go(string command)
    {
        DebugSession? s = __session;
        if (s == null || State != DebugState.Paused)
            return;

        SetState(DebugState.Running);
        __stepBegan = command == "continue" ? 0 : DateTime.Now.Ticks;
        s.Request(command, null, null);
    }

    public void Continue() { Go("continue"); }
    public void StepOver() { Go("next"); }
    public void StepIn() { Go("stepIn"); }
    public void StepOut() { Go("stepOut"); }

    // Ends the program.
    public void Stop()
    {
        DebugSession? s = __session;
        if (s != null)
            s.Stop();
    }

    // Stops at the exceptions that are thrown (first chance), or does not.
    public void BreakOnThrown(bool on)
    {
        __breakOnThrown = on;
        DebugSession? s = __session;
        if (s != null)
        {
            JsonObject o = new JsonObject();
            o["thrown"] = on;
            s.Request("setExceptionBreakpoints", o, null);
        }
    }
}
