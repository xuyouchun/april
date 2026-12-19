/*
 *  System.Forms.dll
 *
 *  Window: a top level window of the system with the tree of its controls. It owns the back buffer (a Bitmap of device pixels), routes the mouse, the keys and the text to
 *  the controls, keeps the focus, lays the controls out and draws the area that changed (once for all the events of a batch, see Application.Step).
 */

import System;
import System.Drawing;

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class CloseEvent
{
    public Boolean Cancel;
}

public class Window : Control
{
    private NativeWindow __native;
    private Bitmap __buffer;
    private Theme __theme;
    private Rectangle __dirty = Rectangle.Empty;
    private Boolean __layoutDirty = true, __inLayout;
    private Control? __focus, __hover, __capture;
    private Int32 __buttonsDown;
    private CursorKind __cursorShown = CursorKind.Arrow;
    private Boolean __active, __closed;
    private String __composition = "";

    public Button? AcceptButton;
    public Button? CancelButton;

    public event Action<CloseEvent> Closing;
    public event Action Closed;

    // A window of width x height device independent pixels (they are multiplied by the scale of the screen).
    public Window(String title, Int32 width, Int32 height) : this(title, width, height, WindowFlags.Resizable)
    {
    }

    public Window(String title, Int32 width, Int32 height, WindowFlags flags)
    {
        Application.EnsureInitialized();

        __native = new NativeWindow(title, width, height, flags, null);
        Single scale = __native.Scale;
        __theme = Application.CreateTheme(scale);

        __native.SetClientSize(__theme.Px(width), __theme.Px(height));
        Size s = __native.ClientSize;
        __buffer = new Bitmap(Math.Max(1, s.Width), Math.Max(1, s.Height));
        SetBounds(0, 0, __buffer.Width, __buffer.Height);

        Focusable = false;
        Application.Register(this);
    }

    public new Theme Theme
    {
        get => __theme;
        set { __theme = value; ThemeChanged(); }
    }

    // The picture of the window (what the screen shows once it is drawn).
    public Bitmap BackBuffer => __buffer;

    public NativeWindow NativeWindow => __native;
    public Control? FocusedControl => __focus;
    public Boolean IsActive => __active;
    public Boolean IsClosed => __closed;
    public Int64 Handle => __native.Handle;

    public String Title
    {
        set { __native.Title = value; }
    }

    // The size of the client area in device independent pixels.
    public Void SetClientSize(Int32 width, Int32 height)
    {
        __native.SetClientSize(__theme.Px(width), __theme.Px(height));
    }

    public Void SetPosition(Int32 x, Int32 y) { __native.SetPosition(x, y); }

    public Void Show()
    {
        __native.Show();
        __native.Focus();
        RequestLayout();
        InvalidateRect(new Rectangle(0, 0, Width, Height));

        if (__focus == null)
        {
            List<Control> stops = new List<Control>();
            CollectTabStops(this, stops);
            if (stops.Count > 0)
                SetFocus(stops[0]);
        }
    }

    public Void Hide() { __native.Hide(); }

    public Void Close()
    {
        if (__closed)
            return;

        CloseEvent e = new CloseEvent();
        if (Closing != null)
            Closing(e);

        if (e.Cancel)
            return;

        __closed = true;
        Application.Unregister(this);
        __native.Dispose();

        if (Closed != null)
            Closed();
    }

    ////////// ////////// ////////// ////////// //////////
    // Layout and painting

    public override Void RequestLayout()
    {
        if (!__inLayout)
            __layoutDirty = true;
    }

    public Void InvalidateRect(Rectangle r)
    {
        r = Rectangle.Intersect(r, new Rectangle(0, 0, Width, Height));
        if (!r.IsEmpty)
            __dirty = Rectangle.Union(__dirty, r);
    }

    internal Boolean NeedsFlush => __layoutDirty || !__dirty.IsEmpty;

    // Lays the controls out and draws what changed, then shows it.
    public Void Flush()
    {
        if (__closed)
            return;

        if (__layoutDirty)
        {
            __inLayout = true;
            LayoutTree();
            __inLayout = false;
            __layoutDirty = false;
            __dirty = new Rectangle(0, 0, Width, Height);
        }

        if (!__dirty.IsEmpty)
        {
            Rectangle r = Rectangle.Intersect(__dirty, new Rectangle(0, 0, __buffer.Width, __buffer.Height));
            __dirty = Rectangle.Empty;

            if (!r.IsEmpty)
            {
                Graphics g = new Graphics(__buffer);
                g.IntersectClip(r);
                PaintTree(g);

                if (__native.State != WindowState.Hidden)
                    __native.Present(__buffer, r);
            }
        }
    }

    public override Void OnPaint(Graphics g)
    {
        g.FillRectangle(BackColor, 0, 0, Width, Height);
    }

    private Void ThemeChanged()
    {
        RequestLayout();
        InvalidateRect(new Rectangle(0, 0, Width, Height));
    }

    // Called when a control leaves the window or is hidden: the window forgets it as the focus, the hover and the capture.
    internal Void ControlRemoved(Control c)
    {
        if (__focus != null && Inside(c, __focus))
        {
            Control old = __focus;
            __focus = null;
            old.OnLostFocus();
        }

        if (__hover != null && Inside(c, __hover))
            __hover = null;

        if (__capture != null && Inside(c, __capture))
        {
            __capture = null;
            __buttonsDown = 0;
            __native.CaptureMouse(false);
        }
    }

    // Is x the control c or a control inside it?
    private static Boolean Inside(Control c, Control x)
    {
        Control? p = x;
        while (p != null)
        {
            if (p == c)
                return true;

            p = p.Parent;
        }

        return false;
    }

    ////////// ////////// ////////// ////////// //////////
    // Focus

    public Void SetFocus(Control? c)
    {
        if (c == __focus)
            return;

        Control? old = __focus;
        __focus = c;

        if (__composition.Length > 0)
        {
            __composition = "";
            if (old != null)
                old.OnComposition("", 0);
        }

        if (old != null)
            old.OnLostFocus();

        if (c != null)
            c.OnGotFocus();
    }

    private static Void CollectTabStops(Control root, List<Control> list)
    {
        for (Int32 i = 0; i < root.Controls.Count; i++)
        {
            Control c = root.Controls[i];
            if (!c.Visible)
                continue;

            if (c.CanFocus && c.TabStop)
                list.Add(c);

            CollectTabStops(c, list);
        }
    }

    // Tab: the next control (direction 1) or the previous one (-1) that takes the focus.
    public Void MoveFocus(Int32 direction)
    {
        List<Control> stops = new List<Control>();
        CollectTabStops(this, stops);
        if (stops.Count == 0)
            return;

        Int32 index = __focus == null ? -1 : stops.IndexOf(__focus);
        Int32 next = index < 0 ? (direction > 0 ? 0 : stops.Count - 1) : (index + direction + stops.Count) % stops.Count;
        SetFocus(stops[next]);
    }

    ////////// ////////// ////////// ////////// //////////
    // The events of the system

    internal Void ProcessEvent(PlatformEvent e)
    {
        if (__closed)
            return;

        switch (e.Kind)
        {
            case EventKind.Close:
                Close();
                break;

            case EventKind.Resize:
                if (e.A > 0 && e.B > 0 && (e.A != __buffer.Width || e.B != __buffer.Height))
                {
                    __buffer.Dispose();
                    __buffer = new Bitmap(e.A, e.B);
                    SetBounds(0, 0, e.A, e.B);
                    RequestLayout();
                    InvalidateRect(new Rectangle(0, 0, e.A, e.B));
                }
                break;

            case EventKind.Focus:
                __active = e.A != 0;
                if (__focus != null)
                    __focus.Invalidate();
                break;

            case EventKind.Scale:
                __theme = Application.CreateTheme(e.A / 100.0f);
                ThemeChanged();
                break;

            case EventKind.Theme:
                if (Application.FollowSystemTheme)
                {
                    __theme = Theme.Create(e.A != 0, __theme.Scale);
                    ThemeChanged();
                }
                break;

            case EventKind.Paint:
                // The picture is there: it is only shown again.
                if (!NeedsFlush)
                {
                    Rectangle r = Rectangle.Intersect(new Rectangle(e.A, e.B, e.C, e.D), new Rectangle(0, 0, __buffer.Width, __buffer.Height));
                    if (!r.IsEmpty)
                        __native.Present(__buffer, r);
                }
                break;

            case EventKind.MouseMove:
                MouseMoved(e.A, e.B, e.Modifiers);
                break;

            case EventKind.MouseDown:
                MouseDown(e);
                break;

            case EventKind.MouseUp:
                MouseUp(e);
                break;

            case EventKind.MouseWheel:
                MouseWheel(e);
                break;

            case EventKind.MouseLeave:
                if (__capture == null && __hover != null)
                {
                    Control h = __hover;
                    __hover = null;
                    h.OnMouseLeave();
                }
                break;

            case EventKind.KeyDown:
                KeyDown(e);
                break;

            case EventKind.KeyUp:
                if (__focus != null)
                    __focus.OnKeyUp(new KeyEvent((Key)e.A, e.Modifiers, false));
                break;

            case EventKind.Text:
                if (__focus != null && __focus.Enabled)
                    __focus.OnTextInput(CodePointToString(e.A));
                break;

            case EventKind.Composition:
                __composition = e.B > 0 ? Host.GetCompositionText() : "";
                if (__focus != null)
                    __focus.OnComposition(__composition, e.A);
                break;
        }
    }

    public static String CodePointToString(Int32 codePoint)
    {
        if (codePoint < 0x10000)
            return ((Char)codePoint).ToString();

        Int32 v = codePoint - 0x10000;
        return ((Char)(0xD800 + (v >> 10))).ToString() + ((Char)(0xDC00 + (v & 0x3FF))).ToString();
    }

    private MouseEvent MakeMouse(Control target, Int32 x, Int32 y, MouseButton button, Int32 clicks, Modifiers mods)
    {
        Rectangle o = target.AbsoluteBounds;
        return new MouseEvent(x - o.X, y - o.Y, button, clicks, mods);
    }

    private Void MouseMoved(Int32 x, Int32 y, Modifiers mods)
    {
        Control? target = __capture != null ? __capture : HitTest(x, y);

        if (target != __hover)
        {
            Control? old = __hover;
            __hover = target;

            if (old != null)
                old.OnMouseLeave();

            if (target != null)
                target.OnMouseEnter();
        }

        CursorKind kind = target != null ? target.Cursor : CursorKind.Arrow;
        if (kind != __cursorShown)
        {
            __cursorShown = kind;
            __native.Cursor = kind;
        }

        if (target != null && target.Enabled)
            target.OnMouseMove(MakeMouse(target, x, y, MouseButton.Left, 0, mods));
    }

    private Void MouseDown(PlatformEvent e)
    {
        Control? target = __capture != null ? __capture : HitTest(e.A, e.B);
        if (target == null)
            return;

        // The focus goes to the control, or to the parent that takes it.
        Control? f = target;
        while (f != null && !f.CanFocus)
            f = f.Parent;

        if (f != null)
            SetFocus(f);

        if (!target.Enabled)
            return;

        if (__capture == null)
        {
            __capture = target;
            __native.CaptureMouse(true);
        }

        __buttonsDown++;
        target.OnMouseDown(MakeMouse(target, e.A, e.B, (MouseButton)e.C, e.D, e.Modifiers));
    }

    private Void MouseUp(PlatformEvent e)
    {
        Control? target = __capture != null ? __capture : HitTest(e.A, e.B);

        if (target != null && target.Enabled)
            target.OnMouseUp(MakeMouse(target, e.A, e.B, (MouseButton)e.C, 1, e.Modifiers));

        if (__buttonsDown > 0)
            __buttonsDown--;

        if (__buttonsDown == 0 && __capture != null)
        {
            __capture = null;
            __native.CaptureMouse(false);
            MouseMoved(e.A, e.B, e.Modifiers);
        }
    }

    private Void MouseWheel(PlatformEvent e)
    {
        Control? target = HitTest(e.A, e.B);

        while (target != null)
        {
            if (target.Enabled)
            {
                MouseEvent m = MakeMouse(target, e.A, e.B, MouseButton.Middle, 0, e.Modifiers);
                m.DeltaX = e.C;
                m.DeltaY = e.D;
                target.OnMouseWheel(m);

                if (m.Handled)
                    return;
            }

            target = target.Parent;
        }
    }

    private Void KeyDown(PlatformEvent e)
    {
        KeyEvent k = new KeyEvent((Key)e.A, e.Modifiers, e.B != 0);

        Control? c = __focus;
        while (c != null && !k.Handled)
        {
            if (c.Enabled)
                c.OnKeyDown(k);

            c = c.Parent;
        }

        if (k.Handled)
            return;

        if (k.Key == Key.Tab && !k.Control)
        {
            MoveFocus(k.Shift ? -1 : 1);
        }
        else if (k.Key == Key.Enter && AcceptButton != null && AcceptButton.Enabled && (__focus == null || !__focus.AcceptsEnter))
        {
            AcceptButton.OnClick();
        }
        else if (k.Key == Key.Escape && CancelButton != null && CancelButton.Enabled)
        {
            CancelButton.OnClick();
        }
    }
}
