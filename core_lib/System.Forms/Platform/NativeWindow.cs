/*
 *  System.Forms.dll
 *
 *  NativeWindow: a window of the system. It has no controls: it gets events (Host.NextEvent, with its Handle in the Window of the event) and shows the pixels of a
 *  Bitmap. System.Forms.Window is made on it.
 */

using System;
using System.Drawing;
using System.Runtime;
using System.Runtime.InteropServices;

namespace Platform;

public class NativeWindow : IDisposable
{
    private long __handle;

    // Makes a window (hidden) with a client area of width x height device pixels.
    public NativeWindow(string title, int width, int height, WindowFlags flags, NativeWindow? parent)
    {
        __handle = NativeForms.FormsWindowCreate(title, width, height, (int)flags, parent == null ? 0 : parent.Handle);
        if (__handle == 0)
            throw new InvalidOperationException("the window can not be created");
    }

    public NativeWindow(string title, int width, int height) : this(title, width, height, WindowFlags.Resizable, null) { }

    ~NativeWindow() { Dispose(); }

    public long Handle
    {
        get
        {
            if (__handle == 0)
                throw new ObjectDisposedException("NativeWindow");

            return __handle;
        }
    }

    public bool IsDisposed => __handle == 0;

    public void Dispose()
    {
        if (__handle != 0)
        {
            long h = __handle;
            __handle = 0;
            NativeForms.FormsWindowDestroy(h);
        }
    }

    // Sets the menu bar (the text of forms_window_set_menu in include/os_window.h); "" removes it.
    public void SetMenu(string spec)
    {
        NativeForms.FormsWindowSetMenu(Handle, spec, spec.Length);
    }

    // Gives an item of the menu a picture (include/os_window.h: forms_window_set_menu_icon); the menu must have been set before.
    public void SetMenuIcon(int id, Bitmap icon)
    {
        NativeForms.FormsWindowSetMenuIcon(Handle, id, icon.Pixels, icon.Width, icon.Height);
    }

    public string Title
    {
        set { NativeForms.FormsWindowSetTitle(Handle, value); }
    }

    public WindowState State
    {
        get => (WindowState)NativeForms.FormsWindowGetState(Handle);
        set { NativeForms.FormsWindowSetState(Handle, (int)value); }
    }

    public void Show() { State = WindowState.Normal; }
    public void Hide() { State = WindowState.Hidden; }

    // The client area on the screen (device pixels).
    public Rectangle Bounds
    {
        get
        {
            NativeRect native;
            NativeForms.FormsWindowGetBounds(Handle, out native);
            Rectangle r = new Rectangle(native.X, native.Y, native.Width, native.Height);
            return r;
        }
    }

    public Size ClientSize => Bounds.Size;

    public void SetPosition(int x, int y) { NativeForms.FormsWindowSetPosition(Handle, x, y); }
    public void SetClientSize(int width, int height) { NativeForms.FormsWindowSetSize(Handle, width, height); }
    public void SetMinClientSize(int width, int height) { NativeForms.FormsWindowSetMinSize(Handle, width, height); }

    // The size follows the mouse from the lower right corner until the button is up (the left button is down; a grip that the program draws calls it).
    public void BeginResize() { NativeForms.FormsWindowBeginResize(Handle); }

    // 1.0, 1.25, 1.5 ...: device pixels for a pixel of 96 dpi.
    public float Scale => NativeForms.FormsWindowScale(Handle);

    public CursorKind Cursor
    {
        set { NativeForms.FormsWindowSetCursor(Handle, (int)value); }
    }

    public void Focus() { NativeForms.FormsWindowFocus(Handle); }
    public bool HasFocus => NativeForms.FormsWindowHasFocus(Handle) != 0;
    public void CaptureMouse(bool capture) { NativeForms.FormsWindowCaptureMouse(Handle, capture ? 1 : 0); }

    // The place of the caret (where the window of an input method goes).
    public void SetImeRect(Rectangle caret) { NativeForms.FormsWindowSetImeRect(Handle, caret.X, caret.Y, caret.Width, caret.Height); }

    // Asks for a Paint event of the whole client area.
    public void Invalidate() { NativeForms.FormsWindowInvalidate(Handle); }

    // Shows the area of the bitmap at the same place of the client area.
    public void Present(Bitmap buffer, Rectangle area)
    {
        NativeForms.FormsWindowPresent(Handle, buffer.Pixels, buffer.Width, buffer.Height, buffer.PixelStride, area.X, area.Y, area.Width, area.Height);
    }

    public void Present(Bitmap buffer) => Present(buffer, new Rectangle(0, 0, buffer.Width, buffer.Height));
}
