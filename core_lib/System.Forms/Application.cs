/*
 *  System.Forms.dll
 *
 *  Application: the loop of the program. It starts the platform, keeps the windows, gives the events to them, calls the timers and the actions that other threads asked for
 *  (Invoke), and draws the windows that changed once for each batch of events.
 */

using System;
using System.Collections;
using System.Forms.Platform;

public static class Application
{
    private static bool __initialized;
    private static bool __quit;
    private static Dictionary<long, Window> __windows = new Dictionary<long, Window>();
    private static List<Window> __order = new List<Window>();
    private static List<Action> __invoked = new List<Action>();
    private static Dictionary<long, TimerEntry> __timers = new Dictionary<long, TimerEntry>();
    private static object __lock = new object();
    private static bool __dark;

    public static string Name = "April";

    // True: the windows get the theme of the system and follow it when it changes. By default a program has the light theme (SetDarkMode(true) makes it dark).
    public static bool FollowSystemTheme = false;

    public static bool Initialize(string name, string? backend)
    {
        if (__initialized)
            return true;

        Name = name;
        if (!Host.Initialize(name, backend))
            return false;

        __initialized = true;
        __quit = false;
        Host.LiveStep = () => { Step(0); };
        return true;
    }

    public static bool Initialize(string name) => Initialize(name, null);

    // Makes the platform ready if the program did not do it (a window does it).
    internal static void EnsureInitialized()
    {
        if (!__initialized && !Initialize(Name, null))
            throw new InvalidOperationException("the system has no display");
    }

    // Stops the platform (the windows should be closed).
    public static void Shutdown()
    {
        if (__initialized)
        {
            while (__order.Count > 0)
                __order[__order.Count - 1].Close();

            __timers.Clear();
            Host.Shutdown();
            __initialized = false;
        }
    }

    public static Theme CreateTheme(float scale)
    {
        if (FollowSystemTheme)
            return Theme.ForSystem(scale);

        return Theme.Create(__dark, scale);
    }

    // The theme when the application does not follow the system.
    public static void SetDarkMode(bool dark)
    {
        FollowSystemTheme = false;
        __dark = dark;
    }

    internal static void Register(Window w)
    {
        __windows[w.Handle] = w;
        __order.Add(w);
    }

    internal static void Unregister(Window w)
    {
        __windows.Remove(w.Handle);
        __order.Remove(w);

        if (__order.Count == 0)
            __quit = true;
    }

    public static int WindowCount => __order.Count;

    ////////// ////////// ////////// ////////// //////////
    // The modal windows

    private static List<Window> __modals = new List<Window>();
    private static bool __exit;

    // The window that has the input now when a modal window is open (null: all the windows have it).
    public static Window? ModalWindow => __modals.Count > 0 ? __modals[__modals.Count - 1] : null;

    // Shows the window and runs the loop until it is closed (the loop of Run is not the one that goes on: this one is inside the call of the handler that showed the dialog).
    internal static void RunModal(Window w)
    {
        EnsureInitialized();
        // the windows let go of the mouse: the click that opens a dialog is not over for them (see Window.ReleaseMouse)
        for (int i = 0; i < __order.Count; i++)
            __order[i].ReleaseMouse();

        __modals.Add(w);
        w.CenterOnOwner();
        w.Show();
        w.NativeWindow.Focus();

        while (!w.IsClosed && !__exit)
        {
            try
            {
                Step(-1);
            }
            catch (Exception e)
            {
                if (!__handlesErrors)
                {
                    __modals.Remove(w);
                    throw;
                }

                Action<Exception> handler = __errorHandler;
                handler(e);
            }
        }

        if (!w.IsClosed)
            w.Close();

        __modals.Remove(w);
        if (!__exit && __order.Count > 0)
            __quit = false;
    }

    ////////// ////////// ////////// ////////// //////////
    // The loop

    // Shows the window and runs until the last window is closed or Exit is called.
    public static void Run(Window main)
    {
        main.Show();
        Run();
    }

    public static void Run()
    {
        __quit = false;
        __exit = false;

        while (!__quit && __order.Count > 0)
        {
            if (!__handlesErrors)
            {
                Step(-1);
                continue;
            }

            // An error of a handler is given to ErrorHandler and the loop goes on (the program does not end by it).
            try
            {
                Step(-1);
            }
            catch (Exception e)
            {
                Action<Exception> handler = __errorHandler;
                handler(e);
            }
        }
    }

    private static bool __handlesErrors;
    private static Action<Exception> __errorHandler = (e) => { };

    // What is told about an exception that a handler of an event throws (the loop goes on); without it the exception ends the program.
    public static Action<Exception> ErrorHandler
    {
        get => __errorHandler;
        set { __errorHandler = value; __handlesErrors = true; }
    }

    public static void Exit()
    {
        __quit = true;
        __exit = true;
        Host.Wake();
    }

    // Handles the waiting events (waits up to timeoutMs for the first one, -1: for ever, 0: not at all) and draws the windows. Returns false for the timeout.
    public static bool Step(int timeoutMs)
    {
        EnsureInitialized();

        FlushAll();

        bool any = false;
        PlatformEvent e;
        int wait = timeoutMs;
        if (HasInvoked())
            wait = 0;

        if (Host.NextEvent(wait, out e))
        {
            any = true;
            Dispatch(e);

            int n = 0;
            while (n < 500 && Host.NextEvent(0, out e))
            {
                Dispatch(e);
                n++;
            }
        }

        RunInvoked();
        FlushAll();
        return any;
    }

    // Runs until nothing happens for idleMs (for tests and for programs that do their own loop).
    public static void RunUntilIdle(int idleMs)
    {
        while (Step(idleMs))
        {
        }
    }

    private static void FlushAll()
    {
        for (int i = 0; i < __order.Count; i++)
        {
            Window w = __order[i];
            if (w.NeedsFlush)
                w.Flush();
        }
    }

    private static void Dispatch(PlatformEvent e)
    {
        if (e.Kind == EventKind.Timer)
        {
            if (__timers.ContainsKey(e.Id))
            {
                TimerEntry t = __timers[e.Id];
                if (!t.Repeat)
                    __timers.Remove(e.Id);

                t.Action();
            }

            return;
        }

        if (e.Kind == EventKind.Wake)
            return;

        if (e.Kind == EventKind.Tray)
        {
            NotifyIcon.Raise(e.Id, e.A);
            return;
        }

        // While a modal window is open the other windows get no input (they are still drawn and sized).
        Window? modal = ModalWindow;
        if (modal != null && e.Window != modal.Handle)
        {
            switch (e.Kind)
            {
                case EventKind.MouseDown:
                    modal.NativeWindow.Focus();
                    return;
                case EventKind.Close:
                case EventKind.KeyDown:
                case EventKind.KeyUp:
                case EventKind.Text:
                case EventKind.MouseMove:
                case EventKind.MouseUp:
                case EventKind.MouseWheel:
                case EventKind.Menu:
                    return;
            }
        }

        if (__windows.ContainsKey(e.Window))
            __windows[e.Window].ProcessEvent(e);
    }

    ////////// ////////// ////////// ////////// //////////
    // Threads and timers

    // Runs the action in the loop after what changed has been drawn (a menu that was closed is gone from the screen when the action opens a dialog).
    public static void InvokeAfterPaint(Action action)
    {
        Invoke(() => { FlushAll(); action(); });
    }

    // Runs the action on the thread of the loop (from any thread).
    public static void Invoke(Action action)
    {
        lock (__lock)
        {
            __invoked.Add(action);
        }

        Host.Wake();
    }

    private static bool HasInvoked()
    {
        lock (__lock)
        {
            return __invoked.Count > 0;
        }
    }

    private static void RunInvoked()
    {
        List<Action> actions;
        lock (__lock)
        {
            actions = __invoked;
            __invoked = new List<Action>();
        }

        for (int i = 0; i < actions.Count; i++)
            actions[i]();
    }

    // Calls the action every ms (repeat) or once; returns an id for StopTimer.
    public static long StartTimer(int ms, bool repeat, Action action)
    {
        EnsureInitialized();

        long id = Host.StartTimer(ms, repeat);
        __timers[id] = new TimerEntry(action, repeat);
        return id;
    }

    public static void StopTimer(long id)
    {
        if (__timers.ContainsKey(id))
        {
            __timers.Remove(id);
            Host.CancelTimer(id);
        }
    }
}

internal class TimerEntry
{
    public Action Action;
    public bool Repeat;

    public TimerEntry(Action action, bool repeat)
    {
        Action = action;
        Repeat = repeat;
    }
}

// A timer that calls Tick every Interval milliseconds while it is enabled.
public class Timer : Component
{
    public override IconKind DefaultIcon => IconKind.CmpTimer;

    private int __interval = 100;
    private bool __enabled;
    private long __id;

    public event Action Tick;

    [Property("The time between two Tick events, in milliseconds.", Category = "Behavior")]
    public int Interval
    {
        get => __interval;
        set
        {
            __interval = value;
            if (__enabled)
            {
                Stop();
                Start();
            }
        }
    }

    [Property("Whether the timer raises Tick.", Category = "Behavior", Default = false)]
    public bool Enabled
    {
        get => __enabled;
        set
        {
            if (value)
                Start();
            else
                Stop();
        }
    }

    protected override void OnDispose()
    {
        Stop();
    }

    public void Start()
    {
        if (!__enabled)
        {
            __enabled = true;
            __id = Application.StartTimer(__interval, true, Fire);
        }
    }

    public void Stop()
    {
        if (__enabled)
        {
            __enabled = false;
            Application.StopTimer(__id);
        }
    }

    private void Fire()
    {
        if (Tick != null)
            Tick();
    }
}
