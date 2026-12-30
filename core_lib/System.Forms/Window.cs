/*
 *  System.Forms.dll
 *
 *  Window: a top level window of the system with the tree of its controls. It owns the back buffer (a Bitmap of device pixels), routes the mouse, the keys and the text to
 *  the controls, keeps the focus, lays the controls out and draws the area that changed (once for all the events of a batch, see Application.Step).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Text;
using System.Forms.Platform;

public class CloseEvent
{
    public bool Cancel;
}

public class Window : Control
{
    private NativeWindow __native;
    private Bitmap __buffer;
    private Theme __theme;
    private Rectangle __dirty = Rectangle.Empty;
    private bool __layoutDirty = true, __inLayout;
    private Control? __focus, __hover, __capture;
    private int __buttonsDown;
    private int __downMask;
    private CursorKind __cursorShown = CursorKind.Arrow;
    private bool __active, __closed;
    private string __composition = "";
    private List<Popup> __popups = new List<Popup>();
    private long __tipTimer;
    private ToolTipPopup? __tip;
    private Control? __tipTarget;
    private string? __tipSeen;
    private int __mouseX, __mouseY;
    private MenuBar? __menu;
    private bool __menuDirty;
    private string __menuSent = "";
    private string __menuIconsSent = "";

    // How long the mouse stays on a control before its tool tip is shown (ms).
    public static int ToolTipDelay = 500;

    private Window? __owner;
    private DialogResult __result = System.Forms.DialogResult.None;
    private bool __modal;

    public Window? Owner => __owner;

    // How a modal window was ended (None while it is open). Giving it a value other than None closes the window that is shown with ShowDialog.
    public DialogResult DialogResult
    {
        get => __result;
        set
        {
            __result = value;
            if (value != System.Forms.DialogResult.None && __modal)
                Close();
        }
    }

    // Shows the window as a modal dialog over its owner (the other windows of the program get no mouse and keys until it is closed) and returns when it is closed: the
    // result is what the buttons with a DialogResult (or DialogResult itself) said; closing the window by its frame is Cancel.
    public DialogResult ShowDialog()
    {
        __modal = true;
        __result = System.Forms.DialogResult.None;

        Application.RunModal(this);
        __modal = false;
        return __result == System.Forms.DialogResult.None ? System.Forms.DialogResult.Cancel : __result;
    }

    // The window is put in the middle of the owner.
    public void CenterOnOwner()
    {
        if (__owner == null || __owner.IsClosed)
            return;

        Rectangle o = __owner.NativeWindow.Bounds, me = __native.Bounds;
        __native.SetPosition(o.X + (o.Width - me.Width) / 2, o.Y + (o.Height - me.Height) / 2);
    }

    public Button? AcceptButton;
    public Button? CancelButton;

    public event Action<CloseEvent> Closing;
    public event Action Closed;

    // A window of width x height device independent pixels (they are multiplied by the scale of the screen).
    public Window(string title, int width, int height) : this(title, width, height, WindowFlags.Resizable)
    {
    }

    public Window(string title, int width, int height, WindowFlags flags) : this(title, width, height, flags, null)
    {
    }

    // A window that belongs to another one (a dialog): it is over its owner and goes with it.
    public Window(string title, int width, int height, WindowFlags flags, Window? owner)
    {
        Application.EnsureInitialized();

        __owner = owner;
        __sizeGrip = (flags & WindowFlags.Resizable) != WindowFlags.None && (flags & WindowFlags.NoFrame) == WindowFlags.None;
        __native = new NativeWindow(title, width, height, flags, owner == null ? null : owner.NativeWindow);
        float scale = __native.Scale;
        __theme = Application.CreateTheme(scale);

        __native.SetClientSize(__theme.Px(width), __theme.Px(height));
        Size s = __native.ClientSize;
        __buffer = new Bitmap(Math.Max(1, s.Width), Math.Max(1, s.Height));
        SetBounds(0, 0, __buffer.Width, __buffer.Height);

        Focusable = false;
        Application.Register(this);
    }

    private bool __sizeGrip;

    // The grip at the lower right corner (slanted lines): it is drawn over the controls of a window that can be resized, and the size follows the mouse when it is dragged. On
    // by default for a window with the flag Resizable; it is not shown when the window is maximized.
    public bool SizeGrip
    {
        get => __sizeGrip;
        set
        {
            if (__sizeGrip != value)
            {
                InvalidateRect(GripBounds());
                __sizeGrip = value;
                InvalidateRect(GripBounds());
            }
        }
    }

    // The place of the grip (a square at the lower right corner); empty when there is none.
    public Rectangle GripBounds()
    {
        if (!__sizeGrip || __native.State == WindowState.Maximized)
            return Rectangle.Empty;

        int s = Theme.Px(15);
        return new Rectangle(Math.Max(0, Width - s), Math.Max(0, Height - s), Math.Min(s, Width), Math.Min(s, Height));
    }

    private bool OverGrip(int x, int y)
    {
        Rectangle r = GripBounds();
        return !r.IsEmpty && r.Contains(x, y);
    }

    private void PaintGrip(Graphics g)
    {
        Rectangle r = GripBounds();
        if (r.IsEmpty)
            return;

        Theme t = Theme;
        Pen dark = new Pen(t.TextDisabled, 1);
        Pen light = new Pen(t.Window, 1);
        int gap = Math.Max(3, t.Px(4));
        int right = r.X + r.Width - 2, bottom = r.Y + r.Height - 2;

        // three lines of the diagonal, each shorter than the one before, a light one beside each dark one (as the grips of the system)
        for (int i = 1; i <= 3; i++)
        {
            int d = i * gap;
            g.DrawLine(dark, right, bottom - d, right - d, bottom);
            g.DrawLine(light, right, bottom - d + 1, right - d + 1, bottom);
        }
    }

    // The frame of the window keeps the client area from getting smaller than MinimumSize.
    public override void OnMinimumSizeChanged()
    {
        ApplyMinimumSize();
    }

    private void ApplyMinimumSize()
    {
        Size m = MinimumSize;
        __native.SetMinClientSize(__theme.Px(m.Width), __theme.Px(m.Height));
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

    // Where the pointer was last seen, in the coordinates of the window.
    public Point MousePosition => new Point(__mouseX, __mouseY);
    public bool IsActive => __active;
    public bool IsClosed => __closed;
    public long Handle => __native.Handle;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title
    {
        set { __native.Title = value; }
    }

    // The size of the client area in device independent pixels.
    public void SetClientSize(int width, int height)
    {
        __native.SetClientSize(__theme.Px(width), __theme.Px(height));
    }

    public void SetPosition(int x, int y) { __native.SetPosition(x, y); }

    public void Show()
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

    public void Hide() { __native.Hide(); }

    // The picture follows the size of the client area (the resize event does it; this is for a size that was set while the event could not come).
    public void SyncSize()
    {
        Size s = __native.ClientSize;
        ApplySize(s.Width, s.Height);
    }

    private void ApplySize(int width, int height)
    {
        if (width > 0 && height > 0 && (width != __buffer.Width || height != __buffer.Height))
        {
            __buffer.Dispose();
            __buffer = new Bitmap(width, height);
            SetBounds(0, 0, width, height);
            RequestLayout();
            InvalidateRect(new Rectangle(0, 0, width, height));
        }
    }

    public void Close()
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

    public override void RequestLayout()
    {
        if (!__inLayout)
            __layoutDirty = true;
    }

    public void InvalidateRect(Rectangle r)
    {
        r = Rectangle.Intersect(r, new Rectangle(0, 0, Width, Height));
        if (!r.IsEmpty)
            __dirty = Rectangle.Union(__dirty, r);
    }

    internal bool NeedsFlush => __layoutDirty || __menuDirty || !__dirty.IsEmpty;

    // The menu bar of the system.
    public MenuBar? MenuBar
    {
        get => __menu;
        set
        {
            if (__menu != null)
                __menu.Attach(null);

            __menu = value;
            if (value != null)
                value.Attach(this);

            __menuDirty = true;
        }
    }

    // What the pictures of the menu are (the kinds and whether the items are available): when it is the same, they are not sent again.
    private string MenuIconKey()
    {
        if (__menu == null)
            return "";

        StringBuilder sb = new StringBuilder();
        List<MenuItem> ids = __menu.Ids;
        for (int i = 0; i < ids.Count; i++)
            if (ids[i].HasIcon)
                sb.Append(i + 1).Append(':').Append((int)ids[i].Icon).Append(ids[i].Enabled ? '+' : '-').Append(' ');

        return sb.ToString() + Theme.Text.ToArgb();
    }

    // The pictures of the items of the menu bar of the system: the icons of the theme, in one color when the item is not available.
    private void SendMenuIcons()
    {
        if (__menu == null)
            return;

        int size = Math.Max(12, Theme.Px(16));
        List<MenuItem> ids = __menu.Ids;
        for (int i = 0; i < ids.Count; i++)
        {
            MenuItem item = ids[i];
            if (!item.HasIcon)
                continue;

            Bitmap picture = item.Enabled ? Icons.Get(item.Icon, size, Theme.Text) : Icons.GetMono(item.Icon, size, Theme.TextDisabled);
            __native.SetMenuIcon(i + 1, picture);
        }
    }

    internal void MenuChanged()
    {
        __menuDirty = true;
    }

    // Lays the controls out and draws what changed, then shows it.
    public void Flush()
    {
        if (__closed)
            return;

        if (__menuDirty)
        {
            __menuDirty = false;
            string spec = __menu != null ? __menu.Build() : "";
            string icons = MenuIconKey();
            if (spec != __menuSent || icons != __menuIconsSent)
            {
                bool again = spec != __menuSent;
                __menuSent = spec;
                __menuIconsSent = icons;
                if (again)
                    __native.SetMenu(spec);

                SendMenuIcons();
            }
        }

        if (__layoutDirty)
        {
            __inLayout = true;
            LayoutTree();
            for (int i = 0; i < __popups.Count; i++)
                __popups[i].LayoutTree();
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
                PaintGrip(g);

                if (__native.State != WindowState.Hidden)
                    __native.Present(__buffer, r);
            }
        }
    }

    public override void OnPaint(Graphics g)
    {
        g.FillRectangle(BackColor, 0, 0, Width, Height);
    }

    private Rectangle __preview;
    private bool __hasPreview;

    // A frame over the controls that shows where something that is dragged goes (null: none). The owner of the drag sets it and clears it.
    public void ShowPreview(Rectangle r)
    {
        __preview = r;
        __hasPreview = true;
        Invalidate();
    }

    public bool HasPreview => __hasPreview;
    public Rectangle PreviewBounds => __preview;

    public void HidePreview()
    {
        if (__hasPreview)
        {
            __hasPreview = false;
            Invalidate();
        }
    }

    public override void OnPaintOverlay(Graphics g)
    {
        if (__hasPreview)
        {
            Theme t = Theme;
            g.FillRectangle(Color.FromArgb(70, t.Accent), __preview.X, __preview.Y, __preview.Width, __preview.Height);
            g.DrawRectangle(new Pen(t.Accent, Math.Max(2, t.Px(2))), __preview.X, __preview.Y, __preview.Width, __preview.Height);
        }

        for (int i = 0; i < __popups.Count; i++)
            __popups[i].PaintTree(g);
    }

    internal void AddPopup(Popup p)
    {
        __popups.Add(p);
        p.SetParent(this);
        __layoutDirty = true;
        p.Invalidate();
    }

    internal void RemovePopup(Popup p)
    {
        p.Invalidate();
        __popups.Remove(p);
        p.SetParent(null);
    }

    public bool HasPopup => __popups.Count > 0;

    // Closes the popups that a click outside closes.
    public void CloseAutoPopups()
    {
        for (int i = __popups.Count - 1; i >= 0; i--)
        {
            if (i < __popups.Count && __popups[i].AutoClose)
                __popups[i].Close();
        }
    }

    // The control at a point of the window: the popups are over the others.
    private Control? Hit(int x, int y)
    {
        for (int i = __popups.Count - 1; i >= 0; i--)
        {
            Popup p = __popups[i];
            Control? c = p.HitTest(x - p.X, y - p.Y);
            if (c != null)
                return c;
        }

        return HitTest(x, y);
    }

    private void ThemeChanged()
    {
        RequestLayout();
        InvalidateRect(new Rectangle(0, 0, Width, Height));
    }

    // Called when a control leaves the window or is hidden: the window forgets it as the focus, the hover and the capture.
    internal void ControlRemoved(Control c)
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
    private static bool Inside(Control c, Control x)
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

    public void SetFocus(Control? c)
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

        if (FocusChanged != null)
            FocusChanged();
    }

    // The focus went to another control (or to none).
    public event Action FocusChanged;

    private static void CollectTabStops(Control root, List<Control> list)
    {
        for (int i = 0; i < root.Controls.Count; i++)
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
    public void MoveFocus(int direction)
    {
        List<Control> stops = new List<Control>();
        CollectTabStops(this, stops);
        if (stops.Count == 0)
            return;

        int index = __focus == null ? -1 : stops.IndexOf(__focus);
        int next = index < 0 ? (direction > 0 ? 0 : stops.Count - 1) : (index + direction + stops.Count) % stops.Count;
        SetFocus(stops[next]);
    }

    ////////// ////////// ////////// ////////// //////////
    // The events of the system

    internal void ProcessEvent(PlatformEvent e)
    {
        if (__closed)
            return;

        switch (e.Kind)
        {
            case EventKind.Close:
                Close();
                break;

            case EventKind.Resize:
                ApplySize(e.A, e.B);
                break;

            case EventKind.Focus:
                __active = e.A != 0;
                if (__focus != null)
                    __focus.Invalidate();
                break;

            case EventKind.Scale:
                __theme = Application.CreateTheme(e.A / 100.0f);
                ThemeChanged();
                ApplyMinimumSize();
                break;

            case EventKind.Theme:
                if (Application.FollowSystemTheme)
                {
                    __theme = Theme.Create(e.A != 0, __theme.Scale);
                    ThemeChanged();
                }
                break;

            case EventKind.Paint:
                // The picture is there: it is only shown again. What has changed is drawn first; the uncovered part is shown in any case (after the window was minimized
                // the whole of it is uncovered, and the changes that wait cover only a part).
                if (NeedsFlush)
                    Flush();

                Rectangle r = Rectangle.Intersect(new Rectangle(e.A, e.B, e.C, e.D), new Rectangle(0, 0, __buffer.Width, __buffer.Height));
                if (!r.IsEmpty)
                    __native.Present(__buffer, r);
                break;

            case EventKind.Menu:
                if (__menu != null)
                {
                    MenuItem? item = __menu.Find(e.A);
                    if (item != null)
                        item.PerformClick();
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

    public static string CodePointToString(int codePoint)
    {
        if (codePoint < 0x10000)
            return ((char)codePoint).ToString();

        int v = codePoint - 0x10000;
        return ((char)(0xD800 + (v >> 10))).ToString() + ((char)(0xDC00 + (v & 0x3FF))).ToString();
    }

    private bool IsInPopup(Control c)
    {
        Control? p = c;
        while (p != null)
        {
            if (p is Popup)
                return true;

            p = p.Parent;
        }

        return false;
    }

    // The tool tips: the timer starts when the mouse enters a control that has a text.
    private void TipTargetChanged(Control? target)
    {
        HideTip();
        __tipSeen = target == null ? null : target.ToolTipText;

        Control? c = target;
        while (c != null && c.ToolTipText == null)
            c = c.Parent;

        // a control that is being designed shows no tip: it would cover what is edited
        if (target != null && target.DesignMode)
            c = null;

        if (c != null && __tipTimer == 0)
        {
            __tipTarget = c;
            __tipTimer = Application.StartTimer(ToolTipDelay, false, ShowTip);
        }
    }

    // The tool tip text of a control changed after the pointer rested on it (an answer that came later): the tip starts again.
    public void RestartToolTip(Control c)
    {
        if (c == __hover)
            TipTargetChanged(c);
    }

    internal void ShowTip()
    {
        __tipTimer = 0;
        Control? c = __tipTarget;
        if (c == null || c.ToolTipText == null || __closed)
            return;

        // the tip that is shown goes before the next one comes
        HideTip();
        ToolTipPopup tip = new ToolTipPopup();
        tip.Message = c.ToolTipText;
        Font f = Font;
        int w = f.MeasureWidth(tip.Message) + 2 * Theme.Px(6);
        int h = f.Height + 2 * Theme.Px(4);
        __tip = tip;
        tip.Show(this, __mouseX, __mouseY + Theme.Px(20), w, h);
    }

    private void HideTip()
    {
        if (__tipTimer != 0)
        {
            Application.StopTimer(__tipTimer);
            __tipTimer = 0;
        }

        if (__tip != null)
        {
            ToolTipPopup t = __tip;
            __tip = null;
            t.Close();
        }
    }

    // The tool tip that is shown (its text), null if there is none.
    public string? ToolTipShown => __tip != null ? __tip.Message : null;

    private MouseEvent MakeMouse(Control target, int x, int y, MouseButton button, int clicks, Modifiers mods)
    {
        Rectangle o = target.AbsoluteBounds;
        return new MouseEvent(x - o.X, y - o.Y, button, clicks, mods);
    }

    private void MouseMoved(int x, int y, Modifiers mods)
    {
        Control? target = __capture != null ? __capture : Hit(x, y);
        __mouseX = x;
        __mouseY = y;

        if (target != __hover)
        {
            Control? old = __hover;
            __hover = target;

            if (old != null)
                old.OnMouseLeave();

            if (target != null)
                target.OnMouseEnter();

            TipTargetChanged(target);
        }

        if (target != null && target.Enabled)
            target.OnMouseMove(MakeMouse(target, x, y, MouseButton.Left, 0, mods));

        // After the control saw the move: it can change its cursor by the place (the margin of the breakpoints).
        CursorKind kind = target != null ? target.Cursor : CursorKind.Arrow;
        if (__capture == null && OverGrip(x, y))
            kind = CursorKind.SizeNWSE;

        if (kind != __cursorShown)
        {
            __cursorShown = kind;
            __native.Cursor = kind;
        }

        // A control that changes its tool tip while the mouse moves over it (the text of an error under the pointer): the tip starts again.
        if (target != null && target == __hover && target.ToolTipText != __tipSeen)
            TipTargetChanged(target);
    }

    // A button goes down that was down already: the release was lost (the capture went to another window, or the window that had it went away). What was held is let go.
    // A modal window opens: what this window holds of the mouse (the control that has it down, the capture of the system) is let go. The click that opened the dialog is still
    // being handled (the dialog is opened by the Click of a button, before the button is up for the window): without this the window keeps the capture of the mouse, and the
    // system gives it all the mouse input, so the dialog gets none until the capture is lost by some other way.
    // Whether a control of the window has the mouse (it is down on it): the system gives the window all the mouse input then.
    public bool HasMouseCapture => __capture != null;

    internal void ReleaseMouse()
    {
        if (!__closed)
            ResetMouse();
    }

    private void ResetMouse()
    {
        Control? c = __capture;
        __capture = null;
        __buttonsDown = 0;
        __downMask = 0;
        __native.CaptureMouse(false);
        if (c != null)
            c.OnCaptureLost();
    }

    private void MouseDown(PlatformEvent e)
    {
        HideTip();

        int bit = 1 << (int)(MouseButton)e.C;
        if ((__downMask & bit) != 0 || (__capture != null && __buttonsDown == 0))
            ResetMouse();

        __downMask |= bit;

        // The grip: the system changes the size with the mouse from here (the controls do not see the click)
        if (__capture == null && (MouseButton)e.C == MouseButton.Left && OverGrip(e.A, e.B) && __popups.Count == 0)
        {
            __downMask &= ~bit;
            __native.BeginResize();
            return;
        }

        Control? target = __capture != null ? __capture : Hit(e.A, e.B);

        // A click outside the popups closes them, and does nothing else.
        if (__capture == null && __popups.Count > 0 && (target == null || !IsInPopup(target)))
        {
            bool any = false;
            for (int i = 0; i < __popups.Count; i++)
                any = any || __popups[i].AutoClose;

            if (any)
            {
                CloseAutoPopups();
                return;
            }
        }

        if (target == null)
            return;

        // The focus goes to the control, or to the parent that takes it.
        Control? f = target;
        while (f != null && !f.CanFocus)
            f = f.Parent;

        if (f != null)
            SetFocus(f);
        else
        {
            Control? r = target;
            while (r != null && !r.ReleasesFocus)
                r = r.Parent;

            if (r != null)
                SetFocus(null);
        }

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

    private void MouseUp(PlatformEvent e)
    {
        Control? target = __capture != null ? __capture : Hit(e.A, e.B);

        if (target != null && target.Enabled)
            target.OnMouseUp(MakeMouse(target, e.A, e.B, (MouseButton)e.C, 1, e.Modifiers));

        // (the click can have closed the window: a dialog that its OK button closed)
        if (__closed)
            return;

        __downMask &= ~(1 << (int)(MouseButton)e.C);
        if (__buttonsDown > 0)
            __buttonsDown--;

        if (__buttonsDown == 0 && __capture != null)
        {
            __capture = null;
            __native.CaptureMouse(false);
            MouseMoved(e.A, e.B, e.Modifiers);
        }

        // The right button opens the menu of the control, or of the nearest parent that has one.
        if ((MouseButton)e.C == MouseButton.Right && target != null && !IsInPopup(target))
        {
            Control? m = target;
            while (m != null && m.ContextMenu == null)
                m = m.Parent;

            if (m != null && m.ContextMenu != null)
            {
                Rectangle b = m.AbsoluteBounds;
                m.ContextMenu.Show(m, e.A - b.X, e.B - b.Y);
            }
        }
    }

    private void MouseWheel(PlatformEvent e)
    {
        Control? target = Hit(e.A, e.B);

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

    private void KeyDown(PlatformEvent e)
    {
        HideTip();
        KeyEvent k = new KeyEvent((Key)e.A, e.Modifiers, e.B != 0);

        // The menu that is open takes the keys first.
        if (__popups.Count > 0 && __popups[__popups.Count - 1] is MenuPopup)
        {
            __popups[__popups.Count - 1].OnKeyDown(k);
            if (k.Handled)
                return;
        }

        Control? c = __focus;
        while (c != null && !k.Handled)
        {
            if (c.Enabled)
                c.OnKeyDown(k);

            c = c.Parent;
        }

        if (k.Handled)
            return;

        // Ctrl+C: the control that has the focus (or the first of its parents that has something) says what is copied.
        if (k.Key == Key.C && k.Control && !k.Shift)
        {
            for (Control? source = __focus; source != null; source = source.Parent)
            {
                string? text = source.GetCopyText();
                if (text != null)
                {
                    Host.SetClipboardText(text);
                    return;
                }
            }
        }

        if (__menu != null && k.Key != Key.None && (k.Modifiers != Modifiers.None || (k.Key >= Key.F1 && k.Key <= Key.F24)) && __menu.TryShortcut(k.Key, k.Modifiers))
            return;

        if (k.Key == Key.Escape && __popups.Count > 0)
        {
            Popup top = __popups[__popups.Count - 1];
            if (top.AutoClose)
            {
                top.Close();
                return;
            }
        }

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
