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
    private static Ptr __event;             // the buffer of NextEvent

    // Starts the library. backend: null the one of the system, "null" the one without a screen (for the tests). Returns false if there is no display.
    public static Boolean Initialize(String applicationName, String? backend)
    {
        if (__initialized)
            return true;

        NativeForms.Check();

        if (NativeForms.forms_init(applicationName, backend ?? "") == 0)
            return false;

        __event = NativeMemory.Alloc(NativeForms.EventSize);
        __initialized = true;
        return true;
    }

    public static Boolean Initialize(String applicationName) => Initialize(applicationName, null);

    public static Boolean IsInitialized => __initialized;

    public static Void Shutdown()
    {
        if (__initialized)
        {
            NativeForms.forms_shutdown();
            NativeMemory.Free(__event);
            __initialized = false;
        }
    }

    private static Void Require()
    {
        if (!__initialized)
            throw new InvalidOperationException("Host.Initialize was not called");
    }

    // Waits up to timeoutMs for an event (0: does not wait, -1: for ever). Returns false for the timeout.
    public static Boolean NextEvent(Int32 timeoutMs, out PlatformEvent e)
    {
        Require();

        if (NativeForms.forms_next_event(timeoutMs, __event) == 0)
        {
            e = new PlatformEvent();
            return false;
        }

        e = Read(__event);
        return true;
    }

    private static PlatformEvent Read(Ptr p)
    {
        PlatformEvent e = new PlatformEvent();
        e.Kind = (EventKind)Marshal.ReadInt32(p, 0);
        e.Modifiers = (Modifiers)Marshal.ReadInt32(p, 4);
        e.Window = Marshal.ReadInt64(p, 8);
        e.Id = Marshal.ReadInt64(p, 16);
        e.A = Marshal.ReadInt32(p, 24);
        e.B = Marshal.ReadInt32(p, 28);
        e.C = Marshal.ReadInt32(p, 32);
        e.D = Marshal.ReadInt32(p, 36);
        e.Time = Marshal.ReadInt64(p, 40);
        return e;
    }

    // The text of the last Composition event (the text of an input method that is not yet typed).
    public static String GetCompositionText()
    {
        Require();

        Ptr buffer = NativeMemory.Alloc(2048);
        Int32 length = NativeForms.forms_composition_text(buffer, 1024);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (Int32 i = 0; i < length && i < 1024; i++)
            sb.Append((Char)Marshal.ReadInt16(buffer, i * 2));

        NativeMemory.Free(buffer);
        return sb.ToString();
    }

    // Makes NextEvent return (an event Wake). Can be called from any thread.
    public static Void Wake()
    {
        Require();
        NativeForms.forms_wake();
    }

    // Puts an event into the queue as if the system had made it (the tests, the programs that make their own input). Any thread.
    public static Void PostEvent(PlatformEvent e)
    {
        Require();

        Ptr p = NativeMemory.Alloc(NativeForms.EventSize);
        NativeMemory.Fill(p, 0, NativeForms.EventSize);
        Marshal.WriteInt32(p, 0, (Int32)e.Kind);
        Marshal.WriteInt32(p, 4, (Int32)e.Modifiers);
        Marshal.WriteInt64(p, 8, e.Window);
        Marshal.WriteInt64(p, 16, e.Id);
        Marshal.WriteInt32(p, 24, e.A);
        Marshal.WriteInt32(p, 28, e.B);
        Marshal.WriteInt32(p, 32, e.C);
        Marshal.WriteInt32(p, 36, e.D);
        Marshal.WriteInt64(p, 40, e.Time);

        NativeForms.forms_test_post_event(p);
        NativeMemory.Free(p);
    }

    // A timer: an event Timer with the returned id comes every `ms` (repeat) or once.
    public static Int64 StartTimer(Int32 ms, Boolean repeat)
    {
        Require();
        return NativeForms.forms_timer_start(ms, repeat ? 1 : 0);
    }

    public static Void CancelTimer(Int64 timer)
    {
        Require();
        NativeForms.forms_timer_cancel(timer);
    }

    public static PlatformInfo Info
    {
        get
        {
            Require();

            Ptr p = NativeMemory.Alloc(80);
            NativeMemory.Fill(p, 0, 80);
            NativeForms.forms_platform_info(p);

            PlatformInfo info = new PlatformInfo();
            info.Kind = Marshal.ReadInt32(p, 0);
            info.VersionMajor = Marshal.ReadInt32(p, 4);
            info.VersionMinor = Marshal.ReadInt32(p, 8);
            info.VersionBuild = Marshal.ReadInt32(p, 12);
            info.DoubleClickMs = Marshal.ReadInt32(p, 16);
            info.CaretBlinkMs = Marshal.ReadInt32(p, 20);
            info.ScrollLines = Marshal.ReadInt32(p, 24);
            info.Dark = Marshal.ReadInt32(p, 28) != 0;
            info.Accent = Marshal.ReadInt32(p, 32);
            info.ScrollBarWidth = Marshal.ReadInt32(p, 36);
            info.DragDistance = Marshal.ReadInt32(p, 40);

            NativeMemory.Free(p);
            return info;
        }
    }

    public static ScreenInfo[] Screens
    {
        get
        {
            Require();

            Ptr p = NativeMemory.Alloc(24);
            Int32 count = NativeForms.forms_screen(-1, p);
            ScreenInfo[] result = new ScreenInfo[count];

            for (Int32 i = 0; i < count; i++)
            {
                NativeForms.forms_screen(i, p);
                result[i].X = Marshal.ReadInt32(p, 0);
                result[i].Y = Marshal.ReadInt32(p, 4);
                result[i].Width = Marshal.ReadInt32(p, 8);
                result[i].Height = Marshal.ReadInt32(p, 12);
                result[i].ScalePercent = Marshal.ReadInt32(p, 16);
                result[i].Primary = Marshal.ReadInt32(p, 20) != 0;
            }

            NativeMemory.Free(p);
            return result;
        }
    }

    // The text of the clipboard (null if there is none); the lines end with \n.
    public static String? GetClipboardText()
    {
        Require();

        Int32 length = NativeForms.forms_clipboard_get_text(Ptr.Null, 0);
        if (length <= 0)
            return null;

        Ptr buffer = NativeMemory.Alloc((Int64)length * 2);
        NativeForms.forms_clipboard_get_text(buffer, length);

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (Int32 i = 0; i < length; i++)
            sb.Append((Char)Marshal.ReadInt16(buffer, i * 2));

        NativeMemory.Free(buffer);
        return sb.ToString();
    }

    public static Void SetClipboardText(String text)
    {
        Require();

        Ptr buffer = NativeMemory.Alloc((Int64)(text.Length + 1) * 2);
        for (Int32 i = 0; i < text.Length; i++)
            Marshal.WriteInt16(buffer, i * 2, (Int16)text[i]);

        NativeForms.forms_clipboard_set_text(buffer, text.Length);
        NativeMemory.Free(buffer);
    }
}
