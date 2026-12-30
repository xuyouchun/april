/*
 *  System.Forms.dll
 *
 *  ToolStrip: a row of icon buttons (and separators) that is docked at the top of a window (or of a ToolStripContainer: the edges that it can be dragged to are the ones of the container). A button has an icon (Icons), a tip (shown by the tool tip of the window) and an action;
 *  a disabled button is drawn in the color of disabled text. The buttons are not focused: the keys stay where they are.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;
using System.Forms.ToolItems;

// What an item of a tool strip is: a button (the default), a text, a button with a menu (one part with the action and an arrow, or all of it opening the menu), a line, or a
// control that is in the strip (a combo box, a text box, a bar of progress). The kind is told by the class of the item (the classes are in System.Forms.ToolItems).
public enum ToolItemKind { Button, Label, SplitButton, DropDownButton, Separator, ComboBox, TextBox, ProgressBar }

// The base of the items of a tool strip. An item is measured, drawn and clicked by itself: the strip asks it (Measure, Paint, Release), so a class that derives from it makes an item
// of another look or behavior. The one that has the behavior of a button is ToolButton (System.Forms.ToolItems).
public abstract class ToolItem : Component
{
    internal ToolStrip? Owner;
    private IconKind __icon;
    private string __tip;
    private bool __enabled = true;

    public event Action Click;

    protected ToolItem()
    {
        __icon = IconKind.Tool;
        __tip = "";
    }

    protected ToolItem(IconKind icon, string tip)
    {
        __icon = icon;
        __tip = tip;
    }

    // What the item is (told by its class).
    public abstract ToolItemKind Kind { get; }

    // The strip that has the item (null when it has none yet).
    public ToolStrip? Strip => Owner;

    [Property("The icon of the item (the one of its ImageList is shown instead when it has an ImageIndex or ImageKey).", Category = "Appearance")]
    public IconKind Icon
    {
        get => __icon;
        set { __icon = value; Changed(); }
    }

    [Property("The text that a tool tip shows over the item.", Category = "Appearance")]
    public string Tip
    {
        get => __tip;
        set { __tip = value; }
    }

    [Property("Whether the item can be clicked.", Category = "Behavior", Default = true)]
    public bool Enabled
    {
        get => __enabled;
        set { if (__enabled != value) { __enabled = value; Changed(); } }
    }

    // A line between the groups of items (it has no action).
    public virtual bool IsSeparator => false;

    // Whether the item is a control that is in the strip (HostControl).
    public virtual bool IsHosted => false;

    // Whether the item has the small arrow of a menu.
    public virtual bool HasArrow => false;

    // Whether the mouse does something on the item.
    public virtual bool Interactive => true;

    // The control that the strip has for the items that are controls (a combo box, a text box, a bar of progress); null for the others.
    public virtual Control? HostControl => null;

    private string __text = "";
    private bool __checked;

    // A text after the icon (none by default; an item with a text and no icon is made with ShowIcon = false).
    [Property("The text after the icon.", Category = "Appearance")]
    public string Text
    {
        get => __text;
        set { __text = value; Relayout(); }
    }

    private bool __showIcon = true;
    private int __image = -1;
    private string __imageKey = "";

    // The picture in the ImageList of the bar (by position, or by the key when it is not empty): it is shown instead of Icon.
    [Property("The position of the picture in the ImageList of the strip (-1: none).", Category = "Appearance", Default = -1)]
    public int ImageIndex
    {
        get => __image;
        set { __image = value; Relayout(); }
    }

    [Property("The key of the picture in the ImageList of the strip (it wins over ImageIndex).", Category = "Appearance")]
    public string ImageKey
    {
        get => __imageKey;
        set { __imageKey = value == null ? "" : value; Relayout(); }
    }

    [Property("Whether the icon is shown before the text.", Category = "Appearance", Default = true)]
    public bool ShowIcon
    {
        get => __showIcon;
        set { __showIcon = value; Relayout(); }
    }

    private Bitmap? __picture;

    // A picture of its own (a resource of the form or of the project, `image: @logo`): it is shown in place of Icon.
    [Property("The picture of the item (a resource, @name); it is shown in place of the icon.", Category = "Appearance")]
    public Bitmap? Image
    {
        get => __picture;
        set { __picture = value; Relayout(); }
    }

    private bool __showText;

    // The text is shown after the icon (a button shows its icon only, as in Visual Studio); an item without an icon, and a label, show it always.
    [Property("Whether the text is shown after the icon (an item that has no icon shows it always).", Category = "Appearance", Default = false)]
    public bool ShowText
    {
        get => __showText;
        set { __showText = value; Relayout(); }
    }

    // The text that is drawn in the strip.
    public virtual string ShownText => !__showIcon || __showText ? __text : "";

    // The item is on (drawn with a frame): one of a group of views.
    [Property("Whether the item is on (drawn with a frame).", Category = "Behavior", Default = false)]
    public bool Checked
    {
        get => __checked;
        set { if (__checked != value) { __checked = value; Changed(); } }
    }

    // The strip draws the item again.
    protected void Changed()
    {
        if (Owner != null)
            Owner.Invalidate();
    }

    // The strip puts its items in place again (their widths may be other).
    protected void Relayout()
    {
        if (Owner != null)
            Owner.RequestLayout();

        Changed();
    }

    public void PerformClick()
    {
        if (__enabled && !IsSeparator && Click != null)
            Click();
    }

    ////////// ////////// ////////// ////////// //////////
    // What the strip asks of the item (the defaults are the ones of a button)

    // The length of the item along the strip.
    public virtual int Measure(ToolStrip strip)
    {
        int arrow = HasArrow ? strip.ArrowWidth : 0;
        string shown = ShownText;
        if (shown.Length == 0)
            return strip.ButtonSize + arrow;

        int w = strip.Font.MeasureWidth(shown) + 2 * strip.Theme.Px(8);
        return (ShowIcon ? w + strip.IconSize + strip.Theme.Px(4) : w) + arrow;
    }

    // Draws the item in its rectangle r (of the strip).
    public virtual void Paint(ToolStrip strip, Graphics g, Rectangle r, bool hover, bool pressed)
    {
        PaintButton(strip, g, r, hover, pressed);
    }

    // A click that is let go at the item: onArrow is whether it is over the arrow of the menu, arrowPressed whether it was pressed there. The action is done by a click that is
    // on the rest of the item.
    public virtual void Release(ToolStrip strip, Rectangle r, bool onArrow, bool arrowPressed)
    {
        if (!onArrow && !arrowPressed)
            PerformClick();
    }

    // The look of a button: the fill under the pointer or when it is on, the icon (or the picture), the text, and the arrow of the menu when it has one.
    protected void PaintButton(ToolStrip strip, Graphics g, Rectangle r, bool hover, bool pressed)
    {
        Theme t = strip.Theme;
        Font font = strip.Font;
        int size = strip.IconSize;
        if (Enabled && hover)
            g.FillRoundedRectangle(pressed ? t.ButtonPressed : t.ButtonHover, r.X, r.Y, r.Width, r.Height, t.Radius);

        if (Checked)
        {
            g.FillRoundedRectangle(t.ButtonHover, r.X, r.Y, r.Width, r.Height, t.Radius);
            g.DrawRoundedRectangle(new Pen(t.Accent, Math.Max(1, t.BorderWidth)), r.X, r.Y, r.Width - 1, r.Height - 1, t.Radius);
        }

        Color fore = Enabled ? t.Text : t.TextDisabled;
        int arrowWidth = HasArrow ? strip.ArrowWidth : 0;
        string shown = ShownText;
        int x = shown.Length == 0 ? r.X + (r.Width - arrowWidth - size) / 2 : r.X + t.Px(8);

        // An item that is not available has one color: the icons that have colors (Run, Stop) would look available.
        if (ShowIcon)
        {
            ImageList? images = strip.ImageList;
            Bitmap? picture = Image != null ? Image : (images != null ? images.Find(ImageIndex, ImageKey) : null);
            if (picture != null)
                g.DrawImage(picture, new Rectangle(x, r.Y + (r.Height - size) / 2, size, size), true);
            else if (Enabled)
                Icons.Draw(g, Icon, x, r.Y + (r.Height - size) / 2, size, t.Text);
            else
                Icons.DrawMono(g, Icon, x, r.Y + (r.Height - size) / 2, size, t.TextDisabled);

            x += size + t.Px(4);
        }

        if (shown.Length > 0)
            g.DrawString(shown, font, fore, x, r.Y + (r.Height - font.Height) / 2);

        // The small arrow of the menu.
        if (arrowWidth > 0)
        {
            int a = Math.Max(3, t.Px(4));
            int cx = r.X + r.Width - arrowWidth / 2 - 1, cy = r.Y + r.Height / 2;
            Pen pen = new Pen(fore, Math.Max(1, t.Px(1)));
            g.DrawLine(pen, cx - a, cy - a / 2, cx, cy + a / 2, true);
            g.DrawLine(pen, cx, cy + a / 2, cx + a, cy - a / 2, true);
        }
    }
}

public class ToolStrip : Control
{
    public override IconKind DefaultIcon => IconKind.CtlToolStrip;

    private List<ToolItem> __items = new List<ToolItem>();
    private int __hover = -1, __pressed = -1;
    private bool __pressedArrow;
    private bool __gripHover, __dragging;
    private int __dragStartX, __dragStartY;
    private bool __dragMoved;

    // A grip at the start of the bar that moves it: it is dragged to the top, the bottom, the left or the right edge of the window, where the bar is docked (the buttons are one under the other at the sides).
    public bool Draggable;

    // The bar was dragged to another edge.
    public event Action DockChanged;

    public bool Vertical => Dock == System.Forms.Dock.Left || Dock == System.Forms.Dock.Right;

    public ToolStrip()
    {
        Focusable = false;
        Cursor = CursorKind.Arrow;
    }

    public int Count => __items.Count;
    public ToolItem this[int index] => __items[index];

    public ToolItem Add(ToolItem item)
    {
        item.Owner = this;
        __items.Add(item);
        SyncHost(item);
        RequestLayout();
        Invalidate();
        return item;
    }

    public ToolItem Add(IconKind icon, string tip, Action click) => Add(new ToolButton(icon, tip, click));

    public ToolItem AddSeparator() => Add(new ToolSeparator());

    // The control of an item that is one (a combo box, a text box, a bar of progress) is a child of the strip.
    internal void SyncHost(ToolItem item)
    {
        Control? host = item.HostControl;
        if (host != null && host.Parent != this)
            Controls.Add(host);
    }

    // The controls of the items are put where the items are.
    public override void LayoutChildren()
    {
        Theme t = Theme;
        for (int i = 0; i < __items.Count; i++)
        {
            Control? host = __items[i].HostControl;
            if (host == null)
                continue;

            Rectangle r = ItemBounds(i);
            int h = Math.Min(r.Height, ButtonSize - t.Px(2));
            host.SetBounds(r.X, r.Y + (r.Height - h) / 2, r.Width, h);
        }

        base.LayoutChildren();
    }

    private ImageList? __images;

    // The pictures of the items (ToolItem.ImageIndex / ImageKey); an item without one of them has its Icon.
    public ImageList? ImageList
    {
        get => __images;
        set { __images = value; RequestLayout(); Invalidate(); }
    }

    // The measures that the items use (they scale with the theme).
    public int IconSize => Icons.RowSize(Theme) + Theme.Px(2);
    public int ButtonSize => IconSize + 2 * Theme.Px(5);
    public int SeparatorWidth => Theme.Px(9);
    public int ArrowWidth => Theme.Px(13);
    private int Gap => Theme.Px(2);

    // The width of the part of the item that has the arrow of its menu (0 when it has none).
    private int ArrowPart(int i) => __items[i].HasArrow ? ArrowWidth : 0;

    private int GripSize => Draggable? Theme.Px(10) : 0;

    // The thickness of the bar across its direction: the height of a bar on top or bottom, the width of one at a side.
    private int Across(bool vertical)
    {
        if (!vertical)
            return ButtonSize + 2 * Theme.Px(3);

        int w = ButtonSize;
        for (int i = 0; i < __items.Count; i++)
            if (!__items[i].IsSeparator)
                w = Math.Max(w, ItemWidth(i));

        return w + 2 * Theme.Px(3);
    }

    // The length of the bar along its direction that its items need (a container puts several bars in a row when they fit).
    public int ContentLength
    {
        get
        {
            int n = Lead + Theme.Px(6);
            for (int i = 0; i < __items.Count; i++)
            {
                int w = ItemWidth(i);
                n += (Vertical && !__items[i].IsSeparator ? ButtonSize : w) + Gap;
            }

            return n;
        }
    }

    public override Size GetPreferredSize() => Vertical? new Size(Across(true), Height) : new Size(Width, Across(false));

    // The frame that shows where the bar goes at an edge of the window.
    private void ShowPreviewAt(System.Forms.Dock edge)
    {
        Window? w = Window;
        if (w == null)
            return;

        // The area that the bar is docked in: the container that has it, else the window.
        Rectangle area = DockArea(w);
        bool side = edge == System.Forms.Dock.Left || edge == System.Forms.Dock.Right;
        int thick = Across(side);
        Rectangle r;
        switch (edge)
        {
            case System.Forms.Dock.Bottom: r = new Rectangle(area.X, area.Y + area.Height - thick, area.Width, thick); break;
            case System.Forms.Dock.Left: r = new Rectangle(area.X, area.Y, thick, area.Height); break;
            case System.Forms.Dock.Right: r = new Rectangle(area.X + area.Width - thick, area.Y, thick, area.Height); break;
            default: r = new Rectangle(area.X, area.Y, area.Width, thick); break;
        }

        w.ShowPreview(r);
    }

    // The place (in the coordinates of the window) of what the bar is docked in.
    private Rectangle DockArea(Window w)
    {
        ToolStripContainer? container = Parent as ToolStripContainer;
        return container != null ? container.AbsoluteBounds : new Rectangle(0, 0, w.Width, w.Height);
    }

    private void HidePreview()
    {
        Window? w = Window;
        if (w != null)
            w.HidePreview();
    }

    // The place of the grip.
    private Rectangle GripBounds()
    {
        if (!Draggable)
            return new Rectangle(0, 0, 0, 0);

        Theme t = Theme;
        return Vertical? new Rectangle(0, t.Px(2), Width, GripSize) : new Rectangle(t.Px(2), 0, GripSize, Height);
    }

    // The distance along the bar from its start to the first item.
    private int Lead => Theme.Px(6) + GripSize;

    private int ItemWidth(int i) => __items[i].Measure(this);

    // The rectangle of the item, in the coordinates of the control.
    public Rectangle ItemBounds(int index)
    {
        Theme t = Theme;
        int x = Lead;
        for (int i = 0; i < __items.Count; i++)
        {
            int w = ItemWidth(i);
            if (Vertical)
            {
                // One under the other: a separator is a line across, a button is as wide as the widest.
                int h = __items[i].IsSeparator? w : ButtonSize;
                if (i == index)
                    return __items[i].IsSeparator? new Rectangle(t.Px(3), x, Width - 2 * t.Px(3), h) : new Rectangle((Width - w) / 2, x, w, h);

                x += h + Gap;
                continue;
            }

            if (i == index)
                return new Rectangle(x, (Height - ButtonSize) / 2, w, ButtonSize);

            x += w + Gap;
        }

        return new Rectangle(0, 0, 0, 0);
    }

    private int ItemAt(int px, int py)
    {
        for (int i = 0; i < __items.Count; i++)
        {
            if (!__items[i].Interactive)
                continue;

            Rectangle r = ItemBounds(i);
            if (px >= r.X && py >= r.Y && px < r.X + r.Width && py < r.Y + r.Height)
                return i;
        }

        return -1;
    }

    private bool OverGrip(int px, int py)
    {
        if (!Draggable)
            return false;

        Rectangle g = GripBounds();
        return px >= g.X && py >= g.Y && px < g.X + g.Width && py < g.Y + g.Height;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__dragging)
        {
            if (Math.Abs(e.X - __dragStartX) > Theme.Px(4) || Math.Abs(e.Y - __dragStartY) > Theme.Px(4))
                __dragMoved = true;

            if (__dragMoved)
                ShowPreviewAt(EdgeAt(e.X, e.Y));

            return;
        }

        bool grip = OverGrip(e.X, e.Y);
        if (grip != __gripHover)
        {
            __gripHover = grip;
            Cursor = grip? CursorKind.SizeAll : CursorKind.Arrow;
            ToolTipText = grip && ShowTips && !DesignMode ? "Drag to move the toolbar" : null;
            Invalidate();
        }

        int i = ItemAt(e.X, e.Y);
        if (i != __hover)
        {
            __hover = i;
            ToolTipText = ShowTips && !DesignMode && i >= 0 && __items[i].Tip.Length > 0 ? __items[i].Tip : null;
            Invalidate();
        }
    }

    // Whether the items show their tips (false in a designer: the tip covers the items below).
    public bool ShowTips = true;

    public override void OnMouseLeave()
    {
        if (!__dragging && __gripHover)
        {
            __gripHover = false;
            Cursor = CursorKind.Arrow;
        }

        __hover = -1;
        __pressed = -1;
        ToolTipText = null;
        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && OverGrip(e.X, e.Y))
        {
            __dragging = true;
            __dragMoved = false;
            __dragStartX = e.X;
            __dragStartY = e.Y;
            Invalidate();
            return;
        }

        if (e.Button == MouseButton.Left)
        {
            int i = ItemAt(e.X, e.Y);
            if (i >= 0 && __items[i].Enabled)
            {
                __pressed = i;
                Rectangle r = ItemBounds(i);
                __pressedArrow = ArrowPart(i) > 0 && e.X >= r.X + r.Width - ArrowPart(i);
                Invalidate();
            }
        }
    }

    // Where the bar goes when it is dropped at the point (x, y) of the bar: the edge of the window that is the nearest.
    private System.Forms.Dock EdgeAt(int x, int y)
    {
        Rectangle b = AbsoluteBounds;
        Window? w = Window;
        if (w == null)
            return Dock;

        Rectangle area = DockArea(w);
        int ax = b.X + x - area.X, ay = b.Y + y - area.Y;
        int top = ay, bottom = area.Height - ay, left = ax, right = area.Width - ax;
        int best = Math.Min(Math.Min(top, bottom), Math.Min(left, right));
        if (best == top)
            return System.Forms.Dock.Top;

        if (best == bottom)
            return System.Forms.Dock.Bottom;

        return best == left? System.Forms.Dock.Left : System.Forms.Dock.Right;
    }

    public override void OnCaptureLost()
    {
        __dragging = false;
        HidePreview();
        Invalidate();
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (__dragging && e.Button == MouseButton.Left)
        {
            __dragging = false;
            HidePreview();
            Invalidate();
            if (__dragMoved)
            {
                System.Forms.Dock edge = EdgeAt(e.X, e.Y);
                if (edge != Dock)
                {
                    Dock = edge;
                    __gripHover = false;
                    Cursor = CursorKind.Arrow;
                    if (DockChanged != null)
                        DockChanged();
                }
            }

            return;
        }

        if (e.Button == MouseButton.Left && __pressed >= 0)
        {
            int p = __pressed;
            __pressed = -1;
            Invalidate();

            if (ItemAt(e.X, e.Y) == p)
            {
                Rectangle r = ItemBounds(p);
                bool arrow = ArrowPart(p) > 0 && e.X >= r.X + r.Width - ArrowPart(p);

                // The item does what it does (the arrow opens the menu under the button, the rest of it is the action).
                __items[p].Release(this, r, arrow, __pressedArrow);
            }
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        int bw = Math.Max(1, t.BorderWidth);
        switch (Dock)
        {
            case System.Forms.Dock.Bottom: g.FillRectangle(t.Border, 0, 0, Width, bw); break;
            case System.Forms.Dock.Left: g.FillRectangle(t.Border, Width - bw, 0, bw, Height); break;
            case System.Forms.Dock.Right: g.FillRectangle(t.Border, 0, 0, bw, Height); break;
            default: g.FillRectangle(t.Border, 0, Height - bw, Width, bw); break;
        }

        if (Draggable)
        {
            Rectangle gb = GripBounds();
            if (__gripHover || __dragging)
                g.FillRoundedRectangle(__dragging? t.ButtonPressed : t.ButtonHover, gb.X, gb.Y + (Vertical? 0 : t.Px(4)), gb.Width, Vertical? gb.Height : Height - 2 * t.Px(4), t.Radius);

            // Two columns of three dots (side by side when the bar is vertical).
            int dot = Math.Max(2, t.Px(2));
            int gap = t.Px(3);
            int cx = gb.X + gb.Width / 2, cy = gb.Y + gb.Height / 2;
            for (int a = 0; a < 2; a++)
                for (int b = 0; b < 3; b++)
                {
                    int side = a == 0? -gap / 2 - dot : gap / 2;
                    int px = Vertical? cx + (b - 1) * (dot + gap) - dot / 2 : cx + side;
                    int py = Vertical? cy + side : cy + (b - 1) * (dot + gap) - dot / 2;
                    g.FillRectangle(__gripHover || __dragging? t.Text : t.TextDisabled, px, py, dot, dot);
                }
        }

        for (int i = 0; i < __items.Count; i++)
            __items[i].Paint(this, g, ItemBounds(i), i == __hover, i == __pressed);
    }
}
