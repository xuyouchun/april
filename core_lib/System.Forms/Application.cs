/*
 *  System.Forms.dll
 *
 *  Application: the loop of the program. It starts the platform, keeps the windows, gives the events to them, calls the timers and the actions that other threads asked for
 *  (Invoke), and draws the windows that changed once for each batch of events.
 */

import System;

using System;
using System.Collections;
using System.Forms.Platform;

public static class Application
{
    private static Boolean __initialized;
    private static Boolean __quit;
    private static Dictionary<Int64, Window> __windows = new Dictionary<Int64, Window>();
    private static List<Window> __order = new List<Window>();
    private static List<Action> __invoked = new List<Action>();
    private static Dictionary<Int64, TimerEntry> __timers = new Dictionary<Int64, TimerEntry>();
    private static Object __lock = new Object();
    private static Boolean __dark;

    public static String Name = "April";

    // The windows get the theme of the system and follow it when it changes.
    public static Boolean FollowSystemTheme = true;

    public static Boolean Initialize(String name, String? backend)
    {
        if (__initialized)
            return true;

        Name = name;
        if (!Host.Initialize(name, backend))
            return false;

        __initialized = true;
        __quit = false;
        return true;
    }

    public static Boolean Initialize(String name) => Initialize(name, null);

    // Makes the platform ready if the program did not do it (a window does it).
    internal static Void EnsureInitialized()
    {
        if (!__initialized && !Initialize(Name, null))
            throw new InvalidOperationException("the system has no display");
    }

    // Stops the platform (the windows should be closed).
    public static Void Shutdown()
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

    public static Theme CreateTheme(Single scale)
    {
        if (FollowSystemTheme)
            return Theme.ForSystem(scale);

        return Theme.Create(__dark, scale);
    }

    // The theme when the application does not follow the system.
    public static Void SetDarkMode(Boolean dark)
    {
        FollowSystemTheme = false;
        __dark = dark;
    }

    internal static Void Register(Window w)
    {
        __windows[w.Handle] = w;
        __order.Add(w);
    }

    internal static Void Unregister(Window w)
    {
        __windows.Remove(w.Handle);
        __order.Remove(w);

        if (__order.Count == 0)
            __quit = true;
    }

    public static Int32 WindowCount => __order.Count;

    ////////// ////////// ////////// ////////// //////////
    // The loop

    // Shows the window and runs until the last window is closed or Exit is called.
    public static Void Run(Window main)
    {
        main.Show();
        Run();
    }

    public static Void Run()
    {
        __quit = false;

        while (!__quit && __order.Count > 0)
            Step(-1);
    }

    public static Void Exit()
    {
        __quit = true;
        Host.Wake();
    }

    // Handles the waiting events (waits up to timeoutMs for the first one, -1: for ever, 0: not at all) and draws the windows. Returns false for the timeout.
    public static Boolean Step(Int32 timeoutMs)
    {
        EnsureInitialized();

        FlushAll();

        Boolean any = false;
        PlatformEvent e;
        Int32 wait = timeoutMs;
        if (HasInvoked())
            wait = 0;

        if (Host.NextEvent(wait, out e))
        {
            any = true;
            Dispatch(e);

            Int32 n = 0;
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
    public static Void RunUntilIdle(Int32 idleMs)
    {
        while (Step(idleMs))
        {
        }
    }

    private static Void FlushAll()
    {
        for (Int32 i = 0; i < __order.Count; i++)
        {
            Window w = __order[i];
            if (w.NeedsFlush)
                w.Flush();
        }
    }

    private static Void Dispatch(PlatformEvent e)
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

        if (__windows.ContainsKey(e.Window))
            __windows[e.Window].ProcessEvent(e);
    }

    ////////// ////////// ////////// ////////// //////////
    // Threads and timers

    // Runs the action on the thread of the loop (from any thread).
    public static Void Invoke(Action action)
    {
        lock (__lock)
        {
            __invoked.Add(action);
        }

        Host.Wake();
    }

    private static Boolean HasInvoked()
    {
        lock (__lock)
        {
            return __invoked.Count > 0;
        }
    }

    private static Void RunInvoked()
    {
        List<Action> actions;
        lock (__lock)
        {
            actions = __invoked;
            __invoked = new List<Action>();
        }

        for (Int32 i = 0; i < actions.Count; i++)
            actions[i]();
    }

    // Calls the action every ms (repeat) or once; returns an id for StopTimer.
    public static Int64 StartTimer(Int32 ms, Boolean repeat, Action action)
    {
        EnsureInitialized();

        Int64 id = Host.StartTimer(ms, repeat);
        __timers[id] = new TimerEntry(action, repeat);
        return id;
    }

    public static Void StopTimer(Int64 id)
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
    public Boolean Repeat;

    public TimerEntry(Action action, Boolean repeat)
    {
        Action = action;
        Repeat = repeat;
    }
}

// A timer that calls Tick every Interval milliseconds while it is enabled.
public class Timer
{
    private Int32 __interval = 100;
    private Boolean __enabled;
    private Int64 __id;

    public event Action Tick;

    public Int32 Interval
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

    public Boolean Enabled => __enabled;

    public Void Start()
    {
        if (!__enabled)
        {
            __enabled = true;
            __id = Application.StartTimer(__interval, true, Fire);
        }
    }

    public Void Stop()
    {
        if (__enabled)
        {
            __enabled = false;
            Application.StopTimer(__id);
        }
    }

    private Void Fire()
    {
        if (Tick != null)
            Tick();
    }
}
