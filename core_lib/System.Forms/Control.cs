/*
 *  System.Forms.dll
 *
 *  Control: the base of everything that is on a window. A control has bounds in its parent, children, a dock, text, colors, a font and the handlers of the input.
 *  It draws itself (OnPaint) with the Theme of its window. All sizes are device pixels.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class ControlCollection
{
    private Control __owner;
    private List<Control> __items = new List<Control>();

    internal ControlCollection(Control owner) { __owner = owner; }

    public int Count => __items.Count;
    public Control this[int index] => __items[index];

    public void Add(Control child)
    {
        if (child.Parent != null)
            child.Parent.Controls.Remove(child);

        __items.Add(child);
        child.SetParent(__owner);
        __owner.OnChildrenChanged();
    }

    public void Remove(Control child)
    {
        if (__items.Remove(child))
        {
            child.SetParent(null);
            __owner.OnChildrenChanged();
        }
    }

    public void Clear()
    {
        while (__items.Count > 0)
            Remove(__items[__items.Count - 1]);
    }

    public int IndexOf(Control child) => __items.IndexOf(child);
}

public class Control : Component
{
    private Control? __parent;
    private ControlCollection __children;
    private Rectangle __bounds;
    private bool __visible = true, __enabled = true;
    private bool __focusable, __tabStop = true;
    private string __text = "";
    private Font? __font;
    private bool __hasBack, __hasFore;
    private Color __back, __fore;
    private Dock __dock = Dock.None;
    private Thickness __margin, __padding;
    private System.Forms.Anchor __anchor = System.Forms.Anchor.Left | System.Forms.Anchor.Top;
    private bool __anchorKnown, __byLayout;
    private Rectangle __anchorBounds;           // the bounds of the control, and the size of the area of its parent, when the anchor started to work
    private Size __anchorArea;
    private int __gridRow, __gridColumn, __gridRowSpan = 1, __gridColumnSpan = 1;
    private CursorKind __cursor = CursorKind.Arrow;

    private static Theme? __defaultTheme;


    // The picture of the control (a toolbox, a list of controls): a control that comes with a picture of its own sets it, or overrides GetIcon; the others tell the kind of the
    // drawn icon that they have (DefaultIcon).
    public Bitmap? IconImage;

    public override IconKind DefaultIcon => IconKind.CtlGeneric;

    public override Bitmap GetIcon(int size, Color color)
    {
        Bitmap? own = IconImage;
        if (own != null)
            return own;

        return Icons.Get(DefaultIcon, size, color);
    }

    // A click on this control (or on what is in it) that no focusable control takes clears the focus: the box of a value that was being typed is left (a grid of properties).
    public bool ReleasesFocus { get; set; }

    // The text that a tool tip shows when the mouse stays on the control (null: none).
    [Property("The tip that is shown when the mouse stays on the control.", Category = "Behavior")]
    public string? ToolTipText { get; set; }

    // The components that belong to the control (a form owns its dialogs and timers): the form file puts them here.
    public List<Component> Components
    {
        get
        {
            if (__components == null)
                __components = new List<Component>();

            return __components;
        }
    }

    private List<Component>? __components;

    // The menu that a right click on the control opens.
    [Property("The menu that the right button opens on the control.", Category = "Behavior")]
    public ContextMenu? ContextMenu { get; set; }

    private Size __minimumSize;

    // The smallest size (device independent pixels) that the control may have: a window cannot be made smaller by its frame; 0 x 0 is no limit.
    [Property("The smallest size of the control (a window cannot be resized smaller).", Category = "Layout")]
    public Size MinimumSize
    {
        get => __minimumSize;
        set
        {
            __minimumSize = new Size(Math.Max(0, value.Width), Math.Max(0, value.Height));
            OnMinimumSizeChanged();
        }
    }

    public virtual void OnMinimumSizeChanged() { }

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

    internal void SetParent(Control? parent)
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

    public virtual void OnChildrenChanged()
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

    // A theme that the control and the controls in it use instead of the one of the window (a designer shows a form in the theme that the form will have when it runs).
    public Theme? ThemeOverride;

    private bool __designMode;

    // The control is being designed, not used: the designer sets it on the root of the form, and it holds for the controls below. A control can show what is not seen at run
    // time (an empty picture box has a dashed frame), and answer to the mouse in a way that the designer lets through (WantsDesignMouse).
    public bool DesignMode
    {
        get
        {
            Control? c = this;
            while (c != null)
            {
                if (c.__designMode)
                    return true;

                c = c.Parent;
            }

            return false;
        }
        set { __designMode = value; Invalidate(); }
    }

    // In design mode, whether the control wants the mouse at the point (the coordinates of the control) and not the designer (the bar of a split container).
    public virtual bool WantsDesignMouse(int x, int y) => false;

    // Whether the control has nothing to be seen, so that the designer draws a dashed frame where it is.
    public virtual bool NeedsDesignFrame => false;

    // The dashed frame of a control that is not seen.
    public void DrawDesignFrame(Graphics g)
    {
        Pen pen = new Pen(Color.FromArgb(170, Theme.TextDisabled), 1);
        int dash = 4, gap = 3, w = Width - 1, h = Height - 1;
        for (int x = 0; x < w; x += dash + gap)
        {
            int x2 = Math.Min(w, x + dash);
            g.DrawLine(pen, x, 0, x2, 0);
            g.DrawLine(pen, x, h, x2, h);
        }

        for (int y = 0; y < h; y += dash + gap)
        {
            int y2 = Math.Min(h, y + dash);
            g.DrawLine(pen, 0, y, 0, y2);
            g.DrawLine(pen, w, y, w, y2);
        }
    }

    private Theme? FindThemeOverride()
    {
        Control? c = this;
        while (c != null)
        {
            Theme? t = c.ThemeOverride;
            if (t != null)
                return t;

            c = c.Parent;
        }

        return null;
    }

    public Theme Theme
    {
        get
        {
            Theme? over = FindThemeOverride();
            if (over != null)
                return over;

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

    [Property("The place and the size of the control in its container: x, y, width and height.", Category = "Layout")]
    public Rectangle Bounds
    {
        get => __bounds;
        set { SetBounds(value.X, value.Y, value.Width, value.Height); }
    }

    // The form file sets these with the bounds: they have no setter, but they are edited in the property editor (ReadOnly = No).
    [Property("The distance from the left edge of the container to the left edge of the control.", Category = "Layout", ReadOnly = ReadOnlyMode.No)]
    public int X => __bounds.X;

    [Property("The distance from the top edge of the container to the top edge of the control.", Category = "Layout", ReadOnly = ReadOnlyMode.No)]
    public int Y => __bounds.Y;

    [Property("The width of the control, in pixels.", Category = "Layout", ReadOnly = ReadOnlyMode.No)]
    public int Width => __bounds.Width;

    [Property("The height of the control, in pixels.", Category = "Layout", ReadOnly = ReadOnlyMode.No)]
    public int Height => __bounds.Height;

    [Property("The width and the height of the control: width x height.", Category = "Layout", ReadOnly = ReadOnlyMode.No)]
    public Size Size => new Size(__bounds.Width, __bounds.Height);
    public Rectangle ClientRectangle => new Rectangle(0, 0, __bounds.Width, __bounds.Height);

    // The height that the control keeps whatever is asked (0: it can have any); a combo box has the one of its text.
    public virtual int FixedHeight => 0;

    public void SetBounds(int x, int y, int width, int height)
    {
        if (FixedHeight > 0)
            height = FixedHeight;

        // The place that the program gives is the one that the anchor keeps (not the one that the anchor itself gives).
        if (!__byLayout)
            __anchorKnown = false;

        width = Math.Max(0, width);
        height = Math.Max(0, height);

        if (__bounds.X == x && __bounds.Y == y && __bounds.Width == width && __bounds.Height == height)
            return;

        bool resized = __bounds.Width != width || __bounds.Height != height;

        Invalidate();
        __bounds = new Rectangle(x, y, width, height);
        Invalidate();

        if (resized)
        {
            OnResize();
            RequestLayout();
        }
    }

    public void SetSize(int width, int height) { SetBounds(__bounds.X, __bounds.Y, width, height); }
    public void SetLocation(int x, int y) { SetBounds(x, y, __bounds.Width, __bounds.Height); }

    public virtual void OnResize()
    {
        if (Resized != null)
            Resized();
    }

    // The place of the control in the window.
    public Rectangle AbsoluteBounds
    {
        get
        {
            int x = __bounds.X, y = __bounds.Y;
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

    public Point PointToWindow(int x, int y)
    {
        Rectangle a = AbsoluteBounds;
        return new Point(a.X + x, a.Y + y);
    }

    // The point on the screen (device pixels); the same as PointToWindow when the control has no window.
    public Point PointToScreen(int x, int y)
    {
        Point p = PointToWindow(x, y);
        Window? w = Window;
        if (w == null)
            return p;

        Rectangle b = w.NativeWindow.Bounds;
        return new Point(b.X + p.X, b.Y + p.Y);
    }

    [Property("Which edge of the container the control is attached to; fill takes all the room that is left.", Category = "Layout", Default = "None")]
    public Dock Dock
    {
        get => __dock;
        set { if (__dock != value) { __dock = value; RequestLayout(); } }
    }

    // The edges of the parent that the control keeps its distance to (when it has no Dock): Left | Top, the default, keeps the control where it is.
    [Property("The edges of the container that the control keeps its distance to when the container is resized.", Category = "Layout")]
    public System.Forms.Anchor Anchor
    {
        get => __anchor;
        set { if (__anchor != value) { __anchor = value; __anchorKnown = false; RequestLayout(); } }
    }

    // The place of the control in a Grid (the parent): the row and the column of its first cell, and how many it takes.
    [Property("The row of the cell of a grid that has the control.", Category = "Layout")]
    public int GridRow
    {
        get => __gridRow;
        set { __gridRow = Math.Max(0, value); RequestLayout(); }
    }

    [Property("The column of the cell of a grid that has the control.", Category = "Layout")]
    public int GridColumn
    {
        get => __gridColumn;
        set { __gridColumn = Math.Max(0, value); RequestLayout(); }
    }

    [Property("The number of rows that the control takes in a grid.", Category = "Layout")]
    public int GridRowSpan
    {
        get => __gridRowSpan;
        set { __gridRowSpan = Math.Max(1, value); RequestLayout(); }
    }

    [Property("The number of columns that the control takes in a grid.", Category = "Layout")]
    public int GridColumnSpan
    {
        get => __gridColumnSpan;
        set { __gridColumnSpan = Math.Max(1, value); RequestLayout(); }
    }

    [Property("The space that the control keeps around it, in pixels.", Category = "Layout")]
    public Thickness Margin
    {
        get => __margin;
        set { __margin = value; RequestLayout(); }
    }

    [Property("The space between the edge of the control and what is inside it, in pixels.", Category = "Layout")]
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
    public virtual void LayoutChildren()
    {
        Rectangle rest = ContentRectangle;

        // The controls that fill take what the others leave: they come last.
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < __children.Count; i++)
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
                    int h = Math.Min(pref.Height + m.Vertical, rest.Height);
                    slot = new Rectangle(rest.X, rest.Y, rest.Width, h);
                    rest = new Rectangle(rest.X, rest.Y + h, rest.Width, rest.Height - h);
                    break;
                }
                case Dock.Bottom:
                {
                    int h = Math.Min(pref.Height + m.Vertical, rest.Height);
                    slot = new Rectangle(rest.X, rest.Y + rest.Height - h, rest.Width, h);
                    rest = new Rectangle(rest.X, rest.Y, rest.Width, rest.Height - h);
                    break;
                }
                case Dock.Left:
                {
                    int w = Math.Min(pref.Width + m.Horizontal, rest.Width);
                    slot = new Rectangle(rest.X, rest.Y, w, rest.Height);
                    rest = new Rectangle(rest.X + w, rest.Y, rest.Width - w, rest.Height);
                    break;
                }
                case Dock.Right:
                {
                    int w = Math.Min(pref.Width + m.Horizontal, rest.Width);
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

        LayoutAnchored();
    }

    // The children without a Dock that have an Anchor: they keep their distances to the edges of the area, from the size that it had when they got their place.
    private void LayoutAnchored()
    {
        Rectangle area = ContentRectangle;

        for (int i = 0; i < __children.Count; i++)
        {
            Control c = __children[i];
            if (!c.__visible || c.__dock != Dock.None || c.__anchor == (System.Forms.Anchor.Left | System.Forms.Anchor.Top))
                continue;

            if (!c.__anchorKnown)
            {
                c.__anchorBounds = c.__bounds;
                c.__anchorArea = new Size(area.Width, area.Height);
                c.__anchorKnown = true;
            }

            Rectangle b = c.__anchorBounds;
            int dw = area.Width - c.__anchorArea.Width, dh = area.Height - c.__anchorArea.Height;
            bool l = (c.__anchor & System.Forms.Anchor.Left) != System.Forms.Anchor.None, r = (c.__anchor & System.Forms.Anchor.Right) != System.Forms.Anchor.None;
            bool t = (c.__anchor & System.Forms.Anchor.Top) != System.Forms.Anchor.None, bt = (c.__anchor & System.Forms.Anchor.Bottom) != System.Forms.Anchor.None;

            int x = b.X, w = b.Width, y = b.Y, h = b.Height;
            if (l && r) w += dw;
            else if (r) x += dw;
            else if (!l) x += dw / 2;

            if (t && bt) h += dh;
            else if (bt) y += dh;
            else if (!t) y += dh / 2;

            c.__byLayout = true;
            c.SetBounds(x, y, w, h);
            c.__byLayout = false;
        }
    }

    internal void LayoutTree()
    {
        LayoutChildren();

        for (int i = 0; i < __children.Count; i++)
            __children[i].LayoutTree();
    }

    public virtual void RequestLayout()
    {
        Window? w = Window;
        if (w != null)
            w.RequestLayout();
    }

    ////////// ////////// ////////// ////////// //////////
    // State and look

    [Property("Whether the control is shown.", Category = "Behavior", Default = true)]
    public bool Visible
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

    [Property("Whether the control answers to the mouse and the keyboard.", Category = "Behavior", Default = true)]
    public bool Enabled
    {
        get => __enabled;
        set { if (__enabled != value) { __enabled = value; Invalidate(); } }
    }

    // true if the control and all its parents are visible.
    public bool IsShown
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

    [Property("The text associated with the control.", Category = "Appearance")]
    public virtual string Text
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

    public virtual void OnTextChanged()
    {
        Invalidate();
        RequestLayout();

        if (TextChanged != null)
            TextChanged();
    }

    [Property("The font of the text of the control.", Category = "Appearance")]
    public Font Font
    {
        get => __font != null ? __font : Theme.Font;
        set { __font = value; Invalidate(); RequestLayout(); }
    }

    [Property("The color of the background of the control.", Category = "Appearance")]
    public Color BackColor
    {
        get => __hasBack ? __back : Theme.Window;
        set { __back = value; __hasBack = true; Invalidate(); }
    }

    [Property("The color of the text of the control.", Category = "Appearance")]
    public Color ForeColor
    {
        get => __hasFore ? __fore : Theme.Text;
        set { __fore = value; __hasFore = true; Invalidate(); }
    }

    public bool HasBackColor => __hasBack;

    public void ResetBackColor() { __hasBack = false; Invalidate(); }
    public void ResetForeColor() { __hasFore = false; Invalidate(); }

    [Property("The shape of the mouse pointer over the control.", Category = "Appearance")]
    public CursorKind Cursor
    {
        get => __cursor;
        set { __cursor = value; }
    }

    ////////// ////////// ////////// ////////// //////////
    // Painting

    public void Invalidate()
    {
        Window? w = Window;
        if (w != null && IsShown)
            w.InvalidateRect(AbsoluteBounds);
    }

    // Draws the control; the origin of the graphics is the upper left corner of the control and the clip is its area.
    public virtual void OnPaint(Graphics g)
    {
        if (__hasBack)
            g.FillRectangle(__back, 0, 0, __bounds.Width, __bounds.Height);
    }

    internal void PaintTree(Graphics g)
    {
        if (!__visible || __bounds.Width <= 0 || __bounds.Height <= 0)
            return;

        if (!__bounds.IntersectsWith(g.Clip))
            return;

        g.Save();
        g.Translate(__bounds.X, __bounds.Y);
        g.IntersectClip(new Rectangle(0, 0, __bounds.Width, __bounds.Height));

        OnPaint(g);

        for (int i = 0; i < __children.Count; i++)
            __children[i].PaintTree(g);

        if (NeedsDesignFrame && DesignMode)
            DrawDesignFrame(g);

        OnPaintOverlay(g);
        g.Restore();
    }

    // Drawn over the children.
    public virtual void OnPaintOverlay(Graphics g) { }

    ////////// ////////// ////////// ////////// //////////
    // Input

    // The control that is at the point (in the coordinates of this control): the last child that has it, or this one; null if the point is out.
    public virtual Control? HitTest(int x, int y)
    {
        if (!__visible || x < 0 || y < 0 || x >= __bounds.Width || y >= __bounds.Height)
            return null;

        for (int i = __children.Count - 1; i >= 0; i--)
        {
            Control c = __children[i];
            Control? hit = c.HitTest(x - c.__bounds.X, y - c.__bounds.Y);
            if (hit != null)
                return hit;
        }

        return this;
    }

    public virtual void OnMouseDown(MouseEvent e) { }
    public virtual void OnMouseUp(MouseEvent e) { }

    // The mouse was captured by the control and the release of the button did not come (another window took the capture): what the control began with the press is over.
    public virtual void OnCaptureLost() { }
    public virtual void OnMouseMove(MouseEvent e) { }
    public virtual void OnMouseWheel(MouseEvent e) { }
    public virtual void OnMouseEnter() { }
    public virtual void OnMouseLeave() { }
    public virtual void OnKeyDown(KeyEvent e) { }
    public virtual void OnKeyUp(KeyEvent e) { }

    // The text that Ctrl+C copies when this control (or a child of it) has the focus and does not handle the key itself (the selected row of a list, ...); null: nothing to copy.
    public virtual string? GetCopyText() => null;

    // A typed character (a code point as text).
    public virtual void OnTextInput(string text) { }

    // The text of an input method that is not yet typed (empty: none); cursor is the place in it.
    public virtual void OnComposition(string text, int cursor) { }

    public virtual void OnGotFocus()
    {
        Invalidate();
        if (GotFocus != null)
            GotFocus();
    }

    public virtual void OnLostFocus()
    {
        Invalidate();
        if (LostFocus != null)
            LostFocus();
    }

    public virtual void OnClick()
    {
        if (Click != null)
            Click();
    }

    // A control that takes the focus (by the mouse and by Tab).
    public bool Focusable
    {
        get => __focusable;
        set { __focusable = value; }
    }

    [Property("Whether the Tab key goes to the control.", Category = "Behavior")]
    public bool TabStop
    {
        get => __tabStop;
        set { __tabStop = value; }
    }

    public bool CanFocus => __focusable && __enabled && IsShown;

    // Does the control use the Tab key itself (an editor that types it)?
    [Property("Whether the Tab key is typed in the control (it does not go to the next control).", Category = "Behavior")]
    public virtual bool AcceptsTab => false;

    // Does the control use the Enter key itself?
    [Property("Whether the Enter key is typed in the control (it does not choose the default button).", Category = "Behavior")]
    public virtual bool AcceptsEnter => false;

    public void Focus()
    {
        Window? w = Window;
        if (w != null)
            w.SetFocus(this);
    }

    public bool Focused
    {
        get
        {
            Window? w = Window;
            return w != null && w.FocusedControl == this;
        }
    }
}
