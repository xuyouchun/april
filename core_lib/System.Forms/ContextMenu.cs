/*
 *  System.Forms.dll
 *
 *  ContextMenu: the menu that a right click opens over a control (Control.ContextMenu). It is drawn inside the window like the other popups, with the items of a MenuItem
 *  (text, shortcut, check, separators, disabled items); it is one level (the items that have items are not opened). Up, Down, Home, End, Enter and Escape work while it
 *  is open.
 */

using System;
using System.Drawing;
using System.Forms.Platform;

public class ContextMenu
{
    private MenuItem __root = new MenuItem("");
    private MenuPopup? __popup;

    // The menu is going to be shown: the owner makes the items as they should be (enabled, checked).
    public event Action Opening;

    public MenuItem Items => __root;

    public MenuItem Add(MenuItem item) => __root.Add(item);
    public MenuItem Add(string text) => __root.Add(text);
    public MenuItem Add(string text, Action click) => __root.Add(text, click);
    public MenuItem AddSeparator() => __root.AddSeparator();

    public bool IsOpen => __popup != null && __popup.IsOpen;

    // Shows the menu at the point (x, y) of the control.
    public void Show(Control owner, int x, int y)
    {
        Window? window = owner.Window;
        if (window == null || __root.Count == 0)
            return;

        Close();

        if (Opening != null)
            Opening();

        Rectangle b = owner.AbsoluteBounds;
        MenuPopup p = new MenuPopup(__root);
        p.Closed += PopupClosed;
        __popup = p;

        Size size = p.MeasureMenu();
        p.Show(window, b.X + x, b.Y + y, size.Width, size.Height);
    }

    public void Close()
    {
        if (__popup != null)
        {
            MenuPopup p = __popup;
            __popup = null;
            p.Close();
        }
    }

    private void PopupClosed()
    {
        __popup = null;
    }
}

internal class MenuPopup : Popup
{
    private MenuItem __root;
    private int __hover = -1;

    public MenuPopup(MenuItem root)
    {
        __root = root;
        Cursor = CursorKind.Arrow;
    }

    private int ItemHeight(MenuItem item) => item.IsSeparator ? Theme.Px(7) : Font.Height + 2 * Theme.Px(4);

    public Size MeasureMenu()
    {
        Font f = Font;
        int pad = Theme.Px(12);
        int text = 0, key = 0, h = 2 * Theme.BorderWidth;

        for (int i = 0; i < __root.Count; i++)
        {
            MenuItem item = __root[i];
            h += ItemHeight(item);
            if (item.IsSeparator)
                continue;

            text = Math.Max(text, f.MeasureWidth(item.Text.Replace("&", "")));
            if (item.ShortcutKey != Key.None)
                key = Math.Max(key, f.MeasureWidth(item.ShortcutText));
        }

        int check = Theme.Px(22);
        int w = check + text + (key > 0 ? pad * 2 + key : 0) + pad + 2 * Theme.BorderWidth;
        return new Size(Math.Max(w, Theme.Px(120)), h);
    }

    private int ItemAt(int y)
    {
        int top = Theme.BorderWidth;
        for (int i = 0; i < __root.Count; i++)
        {
            int h = ItemHeight(__root[i]);
            if (y >= top && y < top + h)
                return i;

            top += h;
        }

        return -1;
    }

    private bool CanChoose(int index)
    {
        if (index < 0 || index >= __root.Count)
            return false;

        MenuItem item = __root[index];
        return !item.IsSeparator && item.Enabled;
    }

    private void Move(int step)
    {
        int n = __root.Count;
        if (n == 0)
            return;

        int i = __hover;
        for (int k = 0; k < n; k++)
        {
            i = i < 0 ? (step > 0 ? 0 : n - 1) : (i + step + n) % n;
            if (CanChoose(i))
            {
                __hover = i;
                Invalidate();
                return;
            }
        }
    }

    private void Activate(int index)
    {
        if (!CanChoose(index))
            return;

        MenuItem item = __root[index];
        Close();
        item.PerformClick();
    }

    public override void OnMouseMove(MouseEvent e)
    {
        int i = ItemAt(e.Y);
        if (!CanChoose(i))
            i = -1;

        if (i != __hover)
        {
            __hover = i;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hover >= 0)
        {
            __hover = -1;
            Invalidate();
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (e.X >= 0 && e.X < Width && e.Y >= 0 && e.Y < Height)
            Activate(ItemAt(e.Y));
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Key == Key.Down)
            Move(1);
        else if (e.Key == Key.Up)
            Move(-1);
        else if (e.Key == Key.Home)
        {
            __hover = -1;
            Move(1);
        }
        else if (e.Key == Key.End)
        {
            __hover = -1;
            Move(-1);
        }
        else if (e.Key == Key.Enter && CanChoose(__hover))
            Activate(__hover);
        else
            return;

        e.Handled = true;
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Font f = Font;
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(t.Border, t.BorderWidth), 0, 0, Width, Height);

        int top = t.BorderWidth;
        int pad = t.Px(12), check = t.Px(22);

        for (int i = 0; i < __root.Count; i++)
        {
            MenuItem item = __root[i];
            int h = ItemHeight(item);

            if (item.IsSeparator)
            {
                g.FillRectangle(t.Border, t.Px(6), top + h / 2, Width - 2 * t.Px(6), Math.Max(1, t.BorderWidth));
            }
            else
            {
                if (i == __hover)
                    g.FillRectangle(t.Selection, t.BorderWidth, top, Width - 2 * t.BorderWidth, h);

                Color c = item.Enabled ? t.Text : t.TextDisabled;
                int ty = top + (h - f.Height) / 2;

                if (item.HasIcon && !item.Checked)
                {
                    int size = Math.Min(Icons.RowSize(t), h - 2);
                    if (item.Enabled)
                        Icons.Draw(g, item.Icon, t.Px(4), top + (h - size) / 2, size, c);
                    else
                        Icons.DrawMono(g, item.Icon, t.Px(4), top + (h - size) / 2, size, c);
                }

                if (item.Checked)
                {
                    int s = Math.Max(4, f.Height / 3);
                    int cx = t.Px(6), cy = top + h / 2;
                    Pen pen = new Pen(c, Math.Max(1, t.Px(1)));
                    g.DrawLine(pen, cx, cy, cx + s / 2, cy + s / 2, true);
                    g.DrawLine(pen, cx + s / 2, cy + s / 2, cx + s + 2, cy - s / 2, true);
                }

                g.DrawString(item.Text.Replace("&", ""), f, c, check, ty);

                if (item.ShortcutKey != Key.None)
                {
                    string k = item.ShortcutText;
                    g.DrawString(k, f, item.Enabled ? t.TextDisabled : c, Width - pad - f.MeasureWidth(k), ty);
                }
            }

            top += h;
        }
    }
}
