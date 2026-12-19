/*
 *  System.Forms.dll
 *
 *  NativeWindow: a window of the system. It has no controls: it gets events (Host.NextEvent, with its Handle in the Window of the event) and shows the pixels of a
 *  Bitmap. System.Forms.Window is made on it.
 */

import System;
import System.Drawing;

using System;
using System.Drawing;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Platform;

public class NativeWindow : IDisposable
{
    private Int64 __handle;

    // Makes a window (hidden) with a client area of width x height device pixels.
    public NativeWindow(String title, Int32 width, Int32 height, WindowFlags flags, NativeWindow? parent)
    {
        __handle = NativeForms.forms_window_create(title, width, height, (Int32)flags, parent == null ? 0 : parent.Handle);
        if (__handle == 0)
            throw new InvalidOperationException("the window can not be created");
    }

    public NativeWindow(String title, Int32 width, Int32 height) : this(title, width, height, WindowFlags.Resizable, null) { }

    ~NativeWindow() { Dispose(); }

    public Int64 Handle
    {
        get
        {
            if (__handle == 0)
                throw new ObjectDisposedException("NativeWindow");

            return __handle;
        }
    }

    public Boolean IsDisposed => __handle == 0;

    public Void Dispose()
    {
        if (__handle != 0)
        {
            Int64 h = __handle;
            __handle = 0;
            NativeForms.forms_window_destroy(h);
        }
    }

    public String Title
    {
        set { NativeForms.forms_window_set_title(Handle, value); }
    }

    public WindowState State
    {
        get => (WindowState)NativeForms.forms_window_get_state(Handle);
        set { NativeForms.forms_window_set_state(Handle, (Int32)value); }
    }

    public Void Show() { State = WindowState.Normal; }
    public Void Hide() { State = WindowState.Hidden; }

    // The client area on the screen (device pixels).
    public Rectangle Bounds
    {
        get
        {
            Ptr p = NativeMemory.Alloc(16);
            NativeForms.forms_window_get_bounds(Handle, p);
            Rectangle r = new Rectangle(Marshal.ReadInt32(p, 0), Marshal.ReadInt32(p, 4), Marshal.ReadInt32(p, 8), Marshal.ReadInt32(p, 12));
            NativeMemory.Free(p);
            return r;
        }
    }

    public Size ClientSize => Bounds.Size;

    public Void SetPosition(Int32 x, Int32 y) { NativeForms.forms_window_set_position(Handle, x, y); }
    public Void SetClientSize(Int32 width, Int32 height) { NativeForms.forms_window_set_size(Handle, width, height); }
    public Void SetMinClientSize(Int32 width, Int32 height) { NativeForms.forms_window_set_min_size(Handle, width, height); }

    // 1.0, 1.25, 1.5 ...: device pixels for a pixel of 96 dpi.
    public Single Scale => NativeForms.forms_window_scale(Handle);

    public CursorKind Cursor
    {
        set { NativeForms.forms_window_set_cursor(Handle, (Int32)value); }
    }

    public Void Focus() { NativeForms.forms_window_focus(Handle); }
    public Boolean HasFocus => NativeForms.forms_window_has_focus(Handle) != 0;
    public Void CaptureMouse(Boolean capture) { NativeForms.forms_window_capture_mouse(Handle, capture ? 1 : 0); }

    // The place of the caret (where the window of an input method goes).
    public Void SetImeRect(Rectangle caret) { NativeForms.forms_window_set_ime_rect(Handle, caret.X, caret.Y, caret.Width, caret.Height); }

    // Asks for a Paint event of the whole client area.
    public Void Invalidate() { NativeForms.forms_window_invalidate(Handle); }

    // Shows the area of the bitmap at the same place of the client area.
    public Void Present(Bitmap buffer, Rectangle area)
    {
        NativeForms.forms_window_present(Handle, buffer.Pixels, buffer.Width, buffer.Height, buffer.PixelStride, area.X, area.Y, area.Width, area.Height);
    }

    public Void Present(Bitmap buffer) => Present(buffer, new Rectangle(0, 0, buffer.Width, buffer.Height));
}
