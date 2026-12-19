/*
 *  System.Forms.dll
 *
 *  Host: the system under the library: the loop of the events, timers, the clipboard, the information of the system, the screens. It is a facade of
 *  include/os_window.h. Everything is called on the thread that called Initialize.
 */

import System;

using System;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Platform;

public static class Host
{
    private static Boolean __initialized;

    // Starts the library. backend: null the one of the system, "null" the one without a screen (for the tests). Returns false if there is no display.
    public static Boolean Initialize(String applicationName, String? backend)
    {
        if (__initialized)
            return true;

        NativeForms.Check();

        if (NativeForms.FormsInit(applicationName, backend ?? "") == 0)
            return false;

        __initialized = true;
        return true;
    }

    public static Boolean Initialize(String applicationName) => Initialize(applicationName, null);

    public static Boolean IsInitialized => __initialized;

    public static Void Shutdown()
    {
        if (__initialized)
        {
            NativeForms.FormsShutdown();
            __initialized = false;
        }
    }

    private static Void Require()
    {
        if (!__initialized)
            throw new InvalidOperationException("Host.Initialize was not called");
    }

    // Waits up to timeoutMs for an event (0: does not wait, -1: for ever). Returns false for the timeout.
    public static Boolean NextEvent(int timeoutMs, out PlatformEvent e)
    {
        Require();

        NativeEvent native;
        if (NativeForms.FormsNextEvent(timeoutMs, out native) == 0)
        {
            e = new PlatformEvent();
            return false;
        }

        e = new PlatformEvent();
        e.Kind = (EventKind)native.Kind;
        e.Modifiers = (Modifiers)native.Modifiers;
        e.Window = native.Window;
        e.Id = native.Id;
        e.A = native.A;
        e.B = native.B;
        e.C = native.C;
        e.D = native.D;
        e.Time = native.Time;
        return true;
    }

    // The text of the last Composition event (the text of an input method that is not yet typed).
    public static String GetCompositionText()
    {
        Require();

        void * buffer = NativeMemory.Alloc(2048);
        int length = NativeForms.FormsCompositionText(buffer, 1024);
        String text = Marshal.PtrToStringUni(buffer, Math.Min(length, 1024));

        NativeMemory.Free(buffer);
        return text;
    }

    // Makes NextEvent return (an event Wake). Can be called from any thread.
    public static Void Wake()
    {
        Require();
        NativeForms.FormsWake();
    }

    // Puts an event into the queue as if the system had made it (the tests, the programs that make their own input). Any thread.
    public static Void PostEvent(PlatformEvent e)
    {
        Require();

        NativeEvent native = default;
        native.Kind = (int)e.Kind;
        native.Modifiers = (int)e.Modifiers;
        native.Window = e.Window;
        native.Id = e.Id;
        native.A = e.A;
        native.B = e.B;
        native.C = e.C;
        native.D = e.D;
        native.Time = e.Time;

        NativeForms.FormsTestPostEvent(ref native);
    }

    // A timer: an event Timer with the returned id comes every `ms` (repeat) or once.
    public static long StartTimer(int ms, Boolean repeat)
    {
        Require();
        return NativeForms.FormsTimerStart(ms, repeat ? 1 : 0);
    }

    public static Void CancelTimer(long timer)
    {
        Require();
        NativeForms.FormsTimerCancel(timer);
    }

    public static PlatformInfo Info
    {
        get
        {
            Require();

            NativeInfo native;
            NativeForms.FormsPlatformInfo(out native);

            PlatformInfo info = new PlatformInfo();
            info.Kind = native.Kind;
            info.VersionMajor = native.VersionMajor;
            info.VersionMinor = native.VersionMinor;
            info.VersionBuild = native.VersionBuild;
            info.DoubleClickMs = native.DoubleClickMs;
            info.CaretBlinkMs = native.CaretBlinkMs;
            info.ScrollLines = native.ScrollLines;
            info.Dark = native.Dark != 0;
            info.Accent = (int)native.Accent;
            info.ScrollBarWidth = native.ScrollBarWidth;
            info.DragDistance = native.DragDistance;
            return info;
        }
    }

    public static ScreenInfo[] Screens
    {
        get
        {
            Require();

            NativeScreen native;
            int count = NativeForms.FormsScreen(-1, out native);
            ScreenInfo[] result = new ScreenInfo[count];

            for (int i = 0; i < count; i++)
            {
                NativeForms.FormsScreen(i, out native);
                result[i].X = native.X;
                result[i].Y = native.Y;
                result[i].Width = native.Width;
                result[i].Height = native.Height;
                result[i].ScalePercent = native.ScalePercent;
                result[i].Primary = native.Primary != 0;
            }

            return result;
        }
    }

    // The text of the clipboard (null if there is none); the lines end with \n.
    public static String? GetClipboardText()
    {
        Require();

        int length = NativeForms.FormsClipboardGetText(Ptr.Null, 0);
        if (length <= 0)
            return null;

        void * buffer = NativeMemory.Alloc((long)length * 2);
        NativeForms.FormsClipboardGetText(buffer, length);

        String text = Marshal.PtrToStringUni(buffer, length);

        NativeMemory.Free(buffer);
        return text;
    }

    public static Void SetClipboardText(String text)
    {
        Require();

        void * buffer = Marshal.StringToHGlobalUni(text);
        NativeForms.FormsClipboardSetText(buffer, text.Length);
        Marshal.FreeHGlobal(buffer);
    }
}
