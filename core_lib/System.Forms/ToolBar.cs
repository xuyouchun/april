/*
 *  System.Forms.dll
 *
 *  ToolBar: a row of icon buttons (and separators) that is docked at the top of a window. A button has an icon (Icons), a tip (shown by the tool tip of the window) and an action;
 *  a disabled button is drawn in the color of disabled text. The buttons are not focused: the keys stay where they are.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class ToolItem
{
    internal ToolBar? Owner;
    internal bool Separator;
    private IconKind __icon;
    private string __tip;
    private bool __enabled = true;

    public object? Tag;

    public event Action Click;

    public ToolItem(IconKind icon, string tip)
    {
        __icon = icon;
        __tip = tip;
    }

    public ToolItem(IconKind icon, string tip, Action click) : this(icon, tip)
    {
        Click += click;
    }

    public IconKind Icon
    {
        get => __icon;
        set { __icon = value; Changed(); }
    }

    public string Tip
    {
        get => __tip;
        set { __tip = value; }
    }

    public bool Enabled
    {
        get => __enabled;
        set { if (__enabled != value) { __enabled = value; Changed(); } }
    }

    public bool IsSeparator => Separator;

    private void Changed()
    {
        if (Owner != null)
            Owner.Invalidate();
    }

    public void PerformClick()
    {
        if (__enabled && !Separator && Click != null)
            Click();
    }
}

public class ToolBar : Control
{
    private List<ToolItem> __items = new List<ToolItem>();
    private int __hover = -1, __pressed = -1;

    public ToolBar()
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
        RequestLayout();
        Invalidate();
        return item;
    }

    public ToolItem Add(IconKind icon, string tip, Action click) => Add(new ToolItem(icon, tip, click));

    public ToolItem AddSeparator()
    {
        ToolItem item = new ToolItem(IconKind.Plus, "");
        item.Separator = true;
        return Add(item);
    }

    private int IconSize => Icons.RowSize(Theme) + Theme.Px(2);
    private int ButtonSize => IconSize + 2 * Theme.Px(5);
    private int Gap => Theme.Px(2);
    private int SeparatorWidth => Theme.Px(9);

    public override Size GetPreferredSize() => new Size(Width, ButtonSize + 2 * Theme.Px(3));

    // The rectangle of the item, in the coordinates of the control.
    public Rectangle ItemBounds(int index)
    {
        Theme t = Theme;
        int x = t.Px(6);
        for (int i = 0; i < __items.Count; i++)
        {
            int w = __items[i].Separator ? SeparatorWidth : ButtonSize;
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
            if (__items[i].Separator)
                continue;

            Rectangle r = ItemBounds(i);
            if (px >= r.X && py >= r.Y && px < r.X + r.Width && py < r.Y + r.Height)
                return i;
        }

        return -1;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        int i = ItemAt(e.X, e.Y);
        if (i != __hover)
        {
            __hover = i;
            ToolTipText = i >= 0 && __items[i].Tip.Length > 0 ? __items[i].Tip : null;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        __hover = -1;
        __pressed = -1;
        ToolTipText = null;
        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
        {
            int i = ItemAt(e.X, e.Y);
            if (i >= 0 && __items[i].Enabled)
            {
                __pressed = i;
                Invalidate();
            }
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && __pressed >= 0)
        {
            int p = __pressed;
            __pressed = -1;
            Invalidate();

            if (ItemAt(e.X, e.Y) == p)
                __items[p].PerformClick();
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        g.FillRectangle(t.Border, 0, Height - Math.Max(1, t.BorderWidth), Width, Math.Max(1, t.BorderWidth));

        int size = IconSize;
        for (int i = 0; i < __items.Count; i++)
        {
            ToolItem item = __items[i];
            Rectangle r = ItemBounds(i);

            if (item.Separator)
            {
                g.FillRectangle(t.Border, r.X + r.Width / 2, r.Y + t.Px(4), Math.Max(1, t.BorderWidth), r.Height - 2 * t.Px(4));
                continue;
            }

            if (item.Enabled && i == __hover)
                g.FillRoundedRectangle(i == __pressed ? t.ButtonPressed : t.ButtonHover, r.X, r.Y, r.Width, r.Height, t.Radius);

            // An item that is not available has one color: the icons that have colors (Run, Stop) would look available.
            if (item.Enabled)
                Icons.Draw(g, item.Icon, r.X + (r.Width - size) / 2, r.Y + (r.Height - size) / 2, size, t.Text);
            else
                Icons.DrawMono(g, item.Icon, r.X + (r.Width - size) / 2, r.Y + (r.Height - size) / 2, size, t.TextDisabled);
        }
    }
}
