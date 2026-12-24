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

    private string __text = "";
    private bool __checked;

    // A text after the icon (none by default; an item with a text and no icon is made with IconKind.Plus and ShowIcon = false).
    public string Text
    {
        get => __text;
        set { __text = value; if (Owner != null) Owner.RequestLayout(); Changed(); }
    }

    private bool __showIcon = true;

    public bool ShowIcon
    {
        get => __showIcon;
        set { __showIcon = value; if (Owner != null) Owner.RequestLayout(); Changed(); }
    }

    // The item is on (drawn with a frame): one of a group of views.
    public bool Checked
    {
        get => __checked;
        set { if (__checked != value) { __checked = value; Changed(); } }
    }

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

    private int ItemWidth(int i)
    {
        ToolItem item = __items[i];
        if (item.Separator)
            return SeparatorWidth;

        if (item.Text.Length == 0)
            return ButtonSize;

        int w = Font.MeasureWidth(item.Text) + 2 * Theme.Px(8);
        return item.ShowIcon ? w + IconSize + Theme.Px(4) : w;
    }

    // The rectangle of the item, in the coordinates of the control.
    public Rectangle ItemBounds(int index)
    {
        Theme t = Theme;
        int x = t.Px(6);
        for (int i = 0; i < __items.Count; i++)
        {
            int w = ItemWidth(i);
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

            if (item.Checked)
            {
                g.FillRoundedRectangle(t.ButtonHover, r.X, r.Y, r.Width, r.Height, t.Radius);
                g.DrawRoundedRectangle(new Pen(t.Accent, Math.Max(1, t.BorderWidth)), r.X, r.Y, r.Width - 1, r.Height - 1, t.Radius);
            }

            Color fore = item.Enabled ? t.Text : t.TextDisabled;
            int x = item.Text.Length == 0 ? r.X + (r.Width - size) / 2 : r.X + t.Px(8);

            // An item that is not available has one color: the icons that have colors (Run, Stop) would look available.
            if (item.ShowIcon)
            {
                if (item.Enabled)
                    Icons.Draw(g, item.Icon, x, r.Y + (r.Height - size) / 2, size, t.Text);
                else
                    Icons.DrawMono(g, item.Icon, x, r.Y + (r.Height - size) / 2, size, t.TextDisabled);

                x += size + t.Px(4);
            }

            if (item.Text.Length > 0)
                g.DrawString(item.Text, Font, fore, x, r.Y + (r.Height - Font.Height) / 2);
        }
    }
}
