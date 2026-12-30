/*
 *  System.Forms.dll
 *
 *  Host: the system under the library: the loop of the events, timers, the clipboard, the information of the system, the screens. It is a facade of
 *  include/os_window.h. Everything is called on the thread that called Initialize.
 */

using System;
using System.Drawing;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Platform;

public static class Host
{
    private static bool __initialized;

    // Starts the library. backend: null the one of the system, "null" the one without a screen (for the tests). Returns false if there is no display.
    public static bool Initialize(string applicationName, string? backend)
    {
        if (__initialized)
            return true;

        NativeForms.Check();

        if (NativeForms.FormsInit(applicationName, backend ?? "") == 0)
            return false;

        __initialized = true;
        __liveCode = Marshal.GetFunctionPointerForDelegate(RunLive);
        NativeForms.FormsSetLiveCallback(__liveCode);
        return true;
    }

    // What is done while the system has the thread in a loop of its own (a window that is dragged to a new size): the events that wait are handled and the windows are drawn,
    // so the window follows the mouse. The Application sets it.
    public static Action LiveStep;
    private static void * __liveCode;

    // For the tests: the native side runs the live step like the loop of the system for a size does.
    public static Void TestRunLive() => NativeForms.FormsTestRunLive();

    private static Void RunLive()
    {
        if (!LiveStep.IsNull)
            LiveStep();
    }

    public static bool Initialize(string applicationName) => Initialize(applicationName, null);

    public static bool IsInitialized => __initialized;

    public static void Shutdown()
    {
        if (__initialized)
        {
            NativeForms.FormsShutdown();
            __initialized = false;
        }
    }

    private static void Require()
    {
        if (!__initialized)
            throw new InvalidOperationException("Host.Initialize was not called");
    }

    // Waits up to timeoutMs for an event (0: does not wait, -1: for ever). Returns false for the timeout.
    public static bool NextEvent(int timeoutMs, out PlatformEvent e)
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
    public static string GetCompositionText()
    {
        Require();

        void * buffer = NativeMemory.Alloc(2048);
        int length = NativeForms.FormsCompositionText(buffer, 1024);
        string text = Marshal.PtrToStringUni(buffer, Math.Min(length, 1024));

        NativeMemory.Free(buffer);
        return text;
    }

    // Makes NextEvent return (an event Wake). Can be called from any thread.
    public static void Wake()
    {
        Require();
        NativeForms.FormsWake();
    }

    // Puts an event into the queue as if the system had made it (the tests, the programs that make their own input). Any thread.
    public static void PostEvent(PlatformEvent e)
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
    public static long StartTimer(int ms, bool repeat)
    {
        Require();
        return NativeForms.FormsTimerStart(ms, repeat ? 1 : 0);
    }

    public static void CancelTimer(long timer)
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
    public static string? GetClipboardText()
    {
        Require();

        int length = NativeForms.FormsClipboardGetText(Ptr.Null, 0);
        if (length <= 0)
            return null;

        void * buffer = NativeMemory.Alloc((long)length * 2);
        NativeForms.FormsClipboardGetText(buffer, length);

        string text = Marshal.PtrToStringUni(buffer, length);

        NativeMemory.Free(buffer);
        return text;
    }

    public static void SetClipboardText(string text)
    {
        Require();

        void * buffer = Marshal.StringToHGlobalUni(text);
        NativeForms.FormsClipboardSetText(buffer, text.Length);
        Marshal.FreeHGlobal(buffer);
    }

    ////////// ////////// ////////// ////////// //////////
    // The notification area

    // Makes or changes an icon of the notification area (icon: the number the program chose).
    public static void TraySet(long icon, Bitmap picture, string tip, bool visible)
    {
        Require();
        NativeForms.FormsTraySet(icon, picture.Pixels, picture.Width, picture.Height, tip, visible ? 1 : 0);
    }

    // A menu of the system at the mouse; the command id of the item that was chosen (0: none). The text is the one of NativeWindow.SetMenu.
    public static int PopupMenu(string spec)
    {
        Require();
        return NativeForms.FormsMenuPopup(spec, spec.Length);
    }

    public static void TrayRemove(long icon)
    {
        Require();
        NativeForms.FormsTrayRemove(icon);
    }

    ////////// ////////// ////////// ////////// //////////
    // Dialogs of the system (modal: they return when the user ends them)

    // A message box; buttons and icon are the numbers of forms_message_buttons_t and forms_message_icon_t; returns forms_dialog_result_t.
    public static int ShowMessage(long owner, string title, string text, int buttons, int icon)
    {
        Require();
        return NativeForms.FormsDialogMessage(owner, title, text, buttons, icon);
    }

    // A dialog of files (mode: forms_file_mode_t); returns the paths separated by '\n', null if the user cancelled.
    public static string? ShowFileDialog(long owner, int mode, string title, string filter, string initialDir, string initialName)
    {
        Require();

        int capacity = 32768;
        void * buffer = NativeMemory.Alloc((long)capacity * 2);
        int length = NativeForms.FormsDialogFile(owner, mode, title, filter, initialDir, initialName, buffer, capacity);
        string? result = length > 0 ? Marshal.PtrToStringUni(buffer, Math.Min(length, capacity)) : null;

        NativeMemory.Free(buffer);
        return result;
    }

    // The backend without a screen answers the dialogs with these (the tests): the result of a message box, and the paths that a dialog of files gives (null: cancelled).
    public static void SetTestDialogAnswer(int messageResult, string? files)
    {
        Require();
        string f = files == null ? "" : files;
        NativeForms.FormsTestSetDialogAnswer(messageResult, f, f.Length);
    }

    // What the last dialog of the backend without a screen was (fields separated by tabs, the first is "message" or "file").
    public static string LastDialog
    {
        get
        {
            Require();
            void * buffer = NativeMemory.Alloc(8192);
            int length = NativeForms.FormsTestLastDialog(buffer, 4096);
            string text = Marshal.PtrToStringUni(buffer, Math.Min(length, 4096));
            NativeMemory.Free(buffer);
            return text;
        }
    }
}
