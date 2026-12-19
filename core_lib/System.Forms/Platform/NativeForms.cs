/*
 *  System.Forms.dll
 *
 *  NativeForms: the functions of april_forms, the native part of the library (include/os_window.h). It is a resource of System.Forms.apl (native/<platform>/).
 *  All functions are called on the thread of Host.Initialize.
 */

import System;

using System;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Platform;

internal static class NativeForms
{
    private const String Lib = "april_forms";

    // The version of the interface that this code was written for (APRIL_FORMS_ABI_VERSION).
    public const Int32 AbiVersion = 1;

    // forms_event_t: kind, mods, window (8), id (8), a, b, c, d, time (8).
    public const Int32 EventSize = 48;

    [DllImport(Lib)] private static extern Int32 forms_abi_version();
    [DllImport(Lib, CharSet = CharSet.Utf16)] public static extern Int32 forms_init(String? appName, String? backend);
    [DllImport(Lib)] public static extern void forms_shutdown();

    [DllImport(Lib)] public static extern Int32 forms_composition_text(Ptr buffer, Int32 capacity);
    [DllImport(Lib)] public static extern Int32 forms_next_event(Int32 timeoutMs, Ptr buffer);
    [DllImport(Lib)] public static extern void forms_wake();
    [DllImport(Lib)] public static extern void forms_test_post_event(Ptr buffer);

    [DllImport(Lib)] public static extern Int64 forms_timer_start(Int32 ms, Int32 repeat);
    [DllImport(Lib)] public static extern void forms_timer_cancel(Int64 timer);

    [DllImport(Lib, CharSet = CharSet.Utf16)] public static extern Int64 forms_window_create(String title, Int32 width, Int32 height, Int32 flags, Int64 parent);
    [DllImport(Lib)] public static extern void forms_window_destroy(Int64 window);
    [DllImport(Lib, CharSet = CharSet.Utf16)] public static extern void forms_window_set_title(Int64 window, String title);
    [DllImport(Lib)] public static extern void forms_window_set_state(Int64 window, Int32 state);
    [DllImport(Lib)] public static extern Int32 forms_window_get_state(Int64 window);
    [DllImport(Lib)] public static extern void forms_window_set_position(Int64 window, Int32 x, Int32 y);
    [DllImport(Lib)] public static extern void forms_window_set_size(Int64 window, Int32 width, Int32 height);
    [DllImport(Lib)] public static extern void forms_window_set_min_size(Int64 window, Int32 width, Int32 height);
    [DllImport(Lib)] public static extern void forms_window_get_bounds(Int64 window, Ptr xywh);
    [DllImport(Lib)] public static extern Single forms_window_scale(Int64 window);
    [DllImport(Lib)] public static extern void forms_window_set_cursor(Int64 window, Int32 cursor);
    [DllImport(Lib)] public static extern void forms_window_focus(Int64 window);
    [DllImport(Lib)] public static extern Int32 forms_window_has_focus(Int64 window);
    [DllImport(Lib)] public static extern void forms_window_capture_mouse(Int64 window, Int32 capture);
    [DllImport(Lib)] public static extern void forms_window_set_ime_rect(Int64 window, Int32 x, Int32 y, Int32 width, Int32 height);
    [DllImport(Lib)] public static extern void forms_window_invalidate(Int64 window);
    [DllImport(Lib)] public static extern void forms_window_present(Int64 window, Ptr pixels, Int32 bufferWidth, Int32 bufferHeight, Int32 stride, Int32 x, Int32 y,
                                                                     Int32 width, Int32 height);

    [DllImport(Lib)] public static extern Int32 forms_clipboard_get_text(Ptr buffer, Int32 capacity);
    [DllImport(Lib)] public static extern void forms_clipboard_set_text(Ptr text, Int32 length);
    [DllImport(Lib)] public static extern void forms_platform_info(Ptr info);
    [DllImport(Lib)] public static extern Int32 forms_screen(Int32 index, Ptr out6);

    private static Boolean __checked;

    // Compares the version of the native library with the one that this code is made for (at the first use).
    public static Void Check()
    {
        if (__checked)
            return;

        Int32 version = forms_abi_version();
        if (version != AbiVersion)
            throw new InvalidOperationException("the native part of System.Forms has the version " + version + ", the library needs " + AbiVersion);

        __checked = true;
    }
}
