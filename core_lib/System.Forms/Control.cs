/*
 *  System.Forms.dll
 *
 *  Control: the base of everything that is on a window. A control has bounds in its parent, children, a dock, text, colors, a font and the handlers of the input.
 *  It draws itself (OnPaint) with the Theme of its window. All sizes are device pixels.
 */

import System;
import System.Drawing;

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class ControlCollection
{
    private Control __owner;
    private List<Control> __items = new List<Control>();

    internal ControlCollection(Control owner) { __owner = owner; }

    public Int32 Count => __items.Count;
    public Control this[Int32 index] => __items[index];

    public Void Add(Control child)
    {
        if (child.Parent != null)
            child.Parent.Controls.Remove(child);

        __items.Add(child);
        child.SetParent(__owner);
        __owner.OnChildrenChanged();
    }

    public Void Remove(Control child)
    {
        if (__items.Remove(child))
        {
            child.SetParent(null);
            __owner.OnChildrenChanged();
        }
    }

    public Void Clear()
    {
        while (__items.Count > 0)
            Remove(__items[__items.Count - 1]);
    }

    public Int32 IndexOf(Control child) => __items.IndexOf(child);
}

public class Control
{
    private Control? __parent;
    private ControlCollection __children;
    private Rectangle __bounds;
    private Boolean __visible = true, __enabled = true;
    private Boolean __focusable, __tabStop = true;
    private String __text = "";
    private Font? __font;
    private Boolean __hasBack, __hasFore;
    private Color __back, __fore;
    private Dock __dock = Dock.None;
    private Thickness __margin, __padding;
    private CursorKind __cursor = CursorKind.Arrow;

    private static Theme? __defaultTheme;

    public Object? Tag;
    public String Name = "";

    public event Action TextChanged;
    public event Action GotFocus;
    public event Action LostFocus;
    public event Action Click;
    public event Action Resized;

    public Control()
    {
        __children = new ControlCollection(this);
    }

    ////////// ////////// ////////// ////////// //////////
    // The tree

    public Control? Parent => __parent;
    public ControlCollection Controls => __children;

    internal Void SetParent(Control? parent)
    {
        Window? before = Window;
        __parent = parent;
        Window? after = Window;

        if (before != null && before != after)
            before.ControlRemoved(this);

        if (after != null)
        {
            after.RequestLayout();
            Invalidate();
        }
    }

    public virtual Void OnChildrenChanged()
    {
        RequestLayout();
        Invalidate();
    }

    // The window that has the control (null while it is not on one).
    public Window? Window
    {
        get
        {
            Control? c = this;
            while (c != null)
            {
                if (c is Window)
                    return (Window)c;

                c = c.__parent;
            }

            return null;
        }
    }

    public Theme Theme
    {
        get
        {
            Window? w = Window;
            if (w != null)
                return w.Theme;

            if (__defaultTheme == null)
                __defaultTheme = Theme.Create(false, 1.0f);

            return __defaultTheme;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Geometry

    public Rectangle Bounds
    {
        get => __bounds;
        set { SetBounds(value.X, value.Y, value.Width, value.Height); }
    }

    public Int32 X => __bounds.X;
    public Int32 Y => __bounds.Y;
    public Int32 Width => __bounds.Width;
    public Int32 Height => __bounds.Height;
    public Size Size => new Size(__bounds.Width, __bounds.Height);
    public Rectangle ClientRectangle => new Rectangle(0, 0, __bounds.Width, __bounds.Height);

    public Void SetBounds(Int32 x, Int32 y, Int32 width, Int32 height)
    {
        width = Math.Max(0, width);
        height = Math.Max(0, height);

        if (__bounds.X == x && __bounds.Y == y && __bounds.Width == width && __bounds.Height == height)
            return;

        Boolean resized = __bounds.Width != width || __bounds.Height != height;

        Invalidate();
        __bounds = new Rectangle(x, y, width, height);
        Invalidate();

        if (resized)
        {
            OnResize();
            RequestLayout();
        }
    }

    public Void SetSize(Int32 width, Int32 height) { SetBounds(__bounds.X, __bounds.Y, width, height); }
    public Void SetLocation(Int32 x, Int32 y) { SetBounds(x, y, __bounds.Width, __bounds.Height); }

    public virtual Void OnResize()
    {
        if (Resized != null)
            Resized();
    }

    // The place of the control in the window.
    public Rectangle AbsoluteBounds
    {
        get
        {
            Int32 x = __bounds.X, y = __bounds.Y;
            Control? p = __parent;
            while (p != null)
            {
                x += p.__bounds.X;
                y += p.__bounds.Y;
                p = p.__parent;
            }

            return new Rectangle(x, y, __bounds.Width, __bounds.Height);
        }
    }

    public Point PointToWindow(Int32 x, Int32 y)
    {
        Rectangle a = AbsoluteBounds;
        return new Point(a.X + x, a.Y + y);
    }

    public Dock Dock
    {
        get => __dock;
        set { if (__dock != value) { __dock = value; RequestLayout(); } }
    }

    public Thickness Margin
    {
        get => __margin;
        set { __margin = value; RequestLayout(); }
    }

    public Thickness Padding
    {
        get => __padding;
        set { __padding = value; RequestLayout(); }
    }

    // The size that the control wants (the layout asks for it). A control with its own content computes it; the others want the size they have.
    public virtual Size GetPreferredSize() => Size;

    // The area that the children can use.
    public Rectangle ContentRectangle =>
        new Rectangle(__padding.Left, __padding.Top, Math.Max(0, __bounds.Width - __padding.Horizontal), Math.Max(0, __bounds.Height - __padding.Vertical));

    // Puts the children that have a Dock in their places (in the order that they were added in; the ones that Fill take what is left).
    public virtual Void LayoutChildren()
    {
        Rectangle rest = ContentRectangle;

        // The controls that fill take what the others leave: they come last.
        for (Int32 pass = 0; pass < 2; pass++)
        for (Int32 i = 0; i < __children.Count; i++)
        {
            Control c = __children[i];
            if (!c.__visible || c.__dock == Dock.None)
                continue;

            if ((c.__dock == Dock.Fill) != (pass == 1))
                continue;

            Size pref = c.GetPreferredSize();
            Thickness m = c.__margin;
            Rectangle slot;

            switch (c.__dock)
            {
                case Dock.Top:
                {
                    Int32 h = Math.Min(pref.Height + m.Vertical, rest.Height);
                    slot = new Rectangle(rest.X, rest.Y, rest.Width, h);
                    rest = new Rectangle(rest.X, rest.Y + h, rest.Width, rest.Height - h);
                    break;
                }
                case Dock.Bottom:
                {
                    Int32 h = Math.Min(pref.Height + m.Vertical, rest.Height);
                    slot = new Rectangle(rest.X, rest.Y + rest.Height - h, rest.Width, h);
                    rest = new Rectangle(rest.X, rest.Y, rest.Width, rest.Height - h);
                    break;
                }
                case Dock.Left:
                {
                    Int32 w = Math.Min(pref.Width + m.Horizontal, rest.Width);
                    slot = new Rectangle(rest.X, rest.Y, w, rest.Height);
                    rest = new Rectangle(rest.X + w, rest.Y, rest.Width - w, rest.Height);
                    break;
                }
                case Dock.Right:
                {
                    Int32 w = Math.Min(pref.Width + m.Horizontal, rest.Width);
                    slot = new Rectangle(rest.X + rest.Width - w, rest.Y, w, rest.Height);
                    rest = new Rectangle(rest.X, rest.Y, rest.Width - w, rest.Height);
                    break;
                }
                default:
                    slot = rest;
                    rest = new Rectangle(rest.X, rest.Y, 0, 0);
                    break;
            }

            c.SetBounds(slot.X + m.Left, slot.Y + m.Top, slot.Width - m.Horizontal, slot.Height - m.Vertical);
        }
    }

    internal Void LayoutTree()
    {
        LayoutChildren();

        for (Int32 i = 0; i < __children.Count; i++)
            __children[i].LayoutTree();
    }

    public virtual Void RequestLayout()
    {
        Window? w = Window;
        if (w != null)
            w.RequestLayout();
    }

    ////////// ////////// ////////// ////////// //////////
    // State and look

    public Boolean Visible
    {
        get => __visible;
        set
        {
            if (__visible != value)
            {
                Invalidate();
                __visible = value;
                RequestLayout();
                Invalidate();

                if (!value)
                {
                    Window? w = Window;
                    if (w != null)
                        w.ControlRemoved(this);
                }
            }
        }
    }

    public Boolean Enabled
    {
        get => __enabled;
        set { if (__enabled != value) { __enabled = value; Invalidate(); } }
    }

    // true if the control and all its parents are visible.
    public Boolean IsShown
    {
        get
        {
            Control? c = this;
            while (c != null)
            {
                if (!c.__visible)
                    return false;

                c = c.__parent;
            }

            return true;
        }
    }

    public virtual String Text
    {
        get => __text;
        set
        {
            if (__text != value)
            {
                __text = value;
                OnTextChanged();
            }
        }
    }

    public virtual Void OnTextChanged()
    {
        Invalidate();
        RequestLayout();

        if (TextChanged != null)
            TextChanged();
    }

    public Font Font
    {
        get => __font != null ? __font : Theme.Font;
        set { __font = value; Invalidate(); RequestLayout(); }
    }

    public Color BackColor
    {
        get => __hasBack ? __back : Theme.Window;
        set { __back = value; __hasBack = true; Invalidate(); }
    }

    public Color ForeColor
    {
        get => __hasFore ? __fore : Theme.Text;
        set { __fore = value; __hasFore = true; Invalidate(); }
    }

    public Boolean HasBackColor => __hasBack;

    public Void ResetBackColor() { __hasBack = false; Invalidate(); }
    public Void ResetForeColor() { __hasFore = false; Invalidate(); }

    public CursorKind Cursor
    {
        get => __cursor;
        set { __cursor = value; }
    }

    ////////// ////////// ////////// ////////// //////////
    // Painting

    public Void Invalidate()
    {
        Window? w = Window;
        if (w != null && IsShown)
            w.InvalidateRect(AbsoluteBounds);
    }

    // Draws the control; the origin of the graphics is the upper left corner of the control and the clip is its area.
    public virtual Void OnPaint(Graphics g)
    {
        if (__hasBack)
            g.FillRectangle(__back, 0, 0, __bounds.Width, __bounds.Height);
    }

    internal Void PaintTree(Graphics g)
    {
        if (!__visible || __bounds.Width <= 0 || __bounds.Height <= 0)
            return;

        if (!__bounds.IntersectsWith(g.Clip))
            return;

        g.Save();
        g.Translate(__bounds.X, __bounds.Y);
        g.IntersectClip(new Rectangle(0, 0, __bounds.Width, __bounds.Height));

        OnPaint(g);

        for (Int32 i = 0; i < __children.Count; i++)
            __children[i].PaintTree(g);

        OnPaintOverlay(g);
        g.Restore();
    }

    // Drawn over the children.
    public virtual Void OnPaintOverlay(Graphics g) { }

    ////////// ////////// ////////// ////////// //////////
    // Input

    // The control that is at the point (in the coordinates of this control): the last child that has it, or this one; null if the point is out.
    public Control? HitTest(Int32 x, Int32 y)
    {
        if (!__visible || x < 0 || y < 0 || x >= __bounds.Width || y >= __bounds.Height)
            return null;

        for (Int32 i = __children.Count - 1; i >= 0; i--)
        {
            Control c = __children[i];
            Control? hit = c.HitTest(x - c.__bounds.X, y - c.__bounds.Y);
            if (hit != null)
                return hit;
        }

        return this;
    }

    public virtual Void OnMouseDown(MouseEvent e) { }
    public virtual Void OnMouseUp(MouseEvent e) { }
    public virtual Void OnMouseMove(MouseEvent e) { }
    public virtual Void OnMouseWheel(MouseEvent e) { }
    public virtual Void OnMouseEnter() { }
    public virtual Void OnMouseLeave() { }
    public virtual Void OnKeyDown(KeyEvent e) { }
    public virtual Void OnKeyUp(KeyEvent e) { }

    // A typed character (a code point as text).
    public virtual Void OnTextInput(String text) { }

    // The text of an input method that is not yet typed (empty: none); cursor is the place in it.
    public virtual Void OnComposition(String text, Int32 cursor) { }

    public virtual Void OnGotFocus()
    {
        Invalidate();
        if (GotFocus != null)
            GotFocus();
    }

    public virtual Void OnLostFocus()
    {
        Invalidate();
        if (LostFocus != null)
            LostFocus();
    }

    public virtual Void OnClick()
    {
        if (Click != null)
            Click();
    }

    // A control that takes the focus (by the mouse and by Tab).
    public Boolean Focusable
    {
        get => __focusable;
        set { __focusable = value; }
    }

    public Boolean TabStop
    {
        get => __tabStop;
        set { __tabStop = value; }
    }

    public Boolean CanFocus => __focusable && __enabled && IsShown;

    // Does the control use the Tab key itself (an editor that types it)?
    public virtual Boolean AcceptsTab => false;

    // Does the control use the Enter key itself?
    public virtual Boolean AcceptsEnter => false;

    public Void Focus()
    {
        Window? w = Window;
        if (w != null)
            w.SetFocus(this);
    }

    public Boolean Focused
    {
        get
        {
            Window? w = Window;
            return w != null && w.FocusedControl == this;
        }
    }
}
