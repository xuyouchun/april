/*
 *  System.Forms.dll
 *
 *  NativeForms: the functions of april_forms, the native part of the library (include/os_window.h). It is a resource of System.Forms.apl (native/<platform>/).
 *  All functions are called on the thread of Host.Initialize.
 */

using System;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Platform;

// The structs of include/os_window.h: they have the layout of C, the functions take them by out / ref / void *<T>.

// forms_event_t.
[StructLayout(LayoutKind.Sequential)]
internal struct NativeEvent
{
    public int Kind, Modifiers;
    public long Window, Id;
    public int A, B, C, D;
    public long Time;
}

// forms_platform_info_t.
[StructLayout(LayoutKind.Sequential)]
internal struct NativeInfo
{
    public int Kind, VersionMajor, VersionMinor, VersionBuild;
    public int DoubleClickMs, CaretBlinkMs, ScrollLines, Dark;
    public uint Accent;
    public int ScrollBarWidth, DragDistance;
    public int Reserved0, Reserved1, Reserved2, Reserved3, Reserved4;
}

// The six numbers of forms_screen.
[StructLayout(LayoutKind.Sequential)]
internal struct NativeScreen
{
    public int X, Y, Width, Height, ScalePercent, Primary;
}

// x, y, width, height.
[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    public int X, Y, Width, Height;
}

internal static class NativeForms
{
    private const string Lib = "april_forms";

    // The version of the interface that this code was written for (APRIL_FORMS_ABI_VERSION).
    public const int AbiVersion = 1;

    [DllImport(Lib, EntryPoint = "forms_abi_version")] private static extern int FormsAbiVersion();
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_init")] public static extern int FormsInit(string? appName, string? backend);
    [DllImport(Lib, EntryPoint = "forms_shutdown")] public static extern void FormsShutdown();

    [DllImport(Lib, EntryPoint = "forms_composition_text")] public static extern int FormsCompositionText(void * buffer, int capacity);
    [DllImport(Lib, EntryPoint = "forms_next_event")] public static extern int FormsNextEvent(int timeoutMs, out NativeEvent e);
    [DllImport(Lib, EntryPoint = "forms_wake")] public static extern void FormsWake();
    [DllImport(Lib, EntryPoint = "forms_test_run_live")] public static extern void FormsTestRunLive();
    [DllImport(Lib, EntryPoint = "forms_set_live_callback")] public static extern void FormsSetLiveCallback(void * callback);
    [DllImport(Lib, EntryPoint = "forms_window_begin_resize")] public static extern void FormsWindowBeginResize(long window);
    [DllImport(Lib, EntryPoint = "forms_test_post_event")] public static extern void FormsTestPostEvent(ref NativeEvent e);

    [DllImport(Lib, EntryPoint = "forms_timer_start")] public static extern long FormsTimerStart(int ms, int repeat);
    [DllImport(Lib, EntryPoint = "forms_timer_cancel")] public static extern void FormsTimerCancel(long timer);

    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_window_create")] public static extern long FormsWindowCreate(string title, int width, int height, int flags, long parent);
    [DllImport(Lib, EntryPoint = "forms_window_destroy")] public static extern void FormsWindowDestroy(long window);
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_window_set_title")] public static extern void FormsWindowSetTitle(long window, string title);
    [DllImport(Lib, EntryPoint = "forms_window_set_state")] public static extern void FormsWindowSetState(long window, int state);
    [DllImport(Lib, EntryPoint = "forms_window_get_state")] public static extern int FormsWindowGetState(long window);
    [DllImport(Lib, EntryPoint = "forms_window_set_position")] public static extern void FormsWindowSetPosition(long window, int x, int y);
    [DllImport(Lib, EntryPoint = "forms_window_set_size")] public static extern void FormsWindowSetSize(long window, int width, int height);
    [DllImport(Lib, EntryPoint = "forms_window_set_min_size")] public static extern void FormsWindowSetMinSize(long window, int width, int height);
    [DllImport(Lib, EntryPoint = "forms_window_get_bounds")] public static extern void FormsWindowGetBounds(long window, out NativeRect bounds);
    [DllImport(Lib, EntryPoint = "forms_window_scale")] public static extern float FormsWindowScale(long window);
    [DllImport(Lib, EntryPoint = "forms_window_set_cursor")] public static extern void FormsWindowSetCursor(long window, int cursor);
    [DllImport(Lib, EntryPoint = "forms_window_focus")] public static extern void FormsWindowFocus(long window);
    [DllImport(Lib, EntryPoint = "forms_window_has_focus")] public static extern int FormsWindowHasFocus(long window);
    [DllImport(Lib, EntryPoint = "forms_window_capture_mouse")] public static extern void FormsWindowCaptureMouse(long window, int capture);
    [DllImport(Lib, EntryPoint = "forms_window_set_ime_rect")] public static extern void FormsWindowSetImeRect(long window, int x, int y, int width, int height);
    [DllImport(Lib, EntryPoint = "forms_window_invalidate")] public static extern void FormsWindowInvalidate(long window);
    [DllImport(Lib, EntryPoint = "forms_window_present")] public static extern void FormsWindowPresent(long window, void * pixels, int bufferWidth, int bufferHeight, int stride, int x, int y,
                                                                     int width, int height);

    [DllImport(Lib, EntryPoint = "forms_clipboard_get_text")] public static extern int FormsClipboardGetText(void * buffer, int capacity);
    [DllImport(Lib, EntryPoint = "forms_clipboard_set_text")] public static extern void FormsClipboardSetText(void * text, int length);
    [DllImport(Lib, EntryPoint = "forms_platform_info")] public static extern void FormsPlatformInfo(out NativeInfo info);
    [DllImport(Lib, EntryPoint = "forms_screen")] public static extern int FormsScreen(int index, out NativeScreen screen);

    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_tray_set")] public static extern void FormsTraySet(long icon, void * pixels, int width, int height, string tip, int visible);
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_menu_popup")] public static extern int FormsMenuPopup(string spec, int length);
    [DllImport(Lib, EntryPoint = "forms_tray_remove")] public static extern void FormsTrayRemove(long icon);
    [DllImport(Lib, EntryPoint = "forms_window_set_menu_icon")] public static extern void FormsWindowSetMenuIcon(long window, int id, void * pixels, int width, int height);
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_window_set_menu")] public static extern void FormsWindowSetMenu(long window, string spec, int length);
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_dialog_message")] public static extern int FormsDialogMessage(long owner, string title, string text, int buttons, int icon);
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_dialog_file")] public static extern int FormsDialogFile(long owner, int mode, string title, string filter, string initialDir,
                                                                                                                       string initialName, void * buffer, int capacity);
    [DllImport(Lib, CharSet = CharSet.Utf16, EntryPoint = "forms_test_set_dialog_answer")] public static extern void FormsTestSetDialogAnswer(int messageResult, string files, int length);
    [DllImport(Lib, EntryPoint = "forms_test_last_dialog")] public static extern int FormsTestLastDialog(void * buffer, int capacity);

    private static bool __checked;

    // Compares the version of the native library with the one that this code is made for (at the first use).
    public static void Check()
    {
        if (__checked)
            return;

        int version = FormsAbiVersion();
        if (version != AbiVersion)
            throw new InvalidOperationException("the native part of System.Forms has the version " + version + ", the library needs " + AbiVersion);

        __checked = true;
    }
}
