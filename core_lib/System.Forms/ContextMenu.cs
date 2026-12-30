/*
 *  System.Forms.dll
 *
 *  ContextMenu: the menu that a right click opens over a control (Control.ContextMenu). It is drawn inside the window like the other popups, with the items of a MenuItem
 *  (text, icon, shortcut, check, separators, disabled items). An item that has items opens them in a menu beside it (under the mouse, or with Right or Enter); Left and Escape
 *  close that one. Up, Down, Home, End, Enter and Escape work while the menu is open.
 */

using System;
using System.Collections;
using System.Text;
using System.Drawing;
using System.Forms.Platform;

public class ContextMenu : Component
{
    private MenuItem __root = new MenuItem("");
    private MenuPopup? __popup;

    // The menu is going to be shown: the owner makes the items as they should be (enabled, checked).
    public event Action Opening;

    public override IconKind DefaultIcon => IconKind.CmpMenu;

    // The item that raised ItemClick last (the items that Add(text) made, by the text: "-" is a separator).
    public string ClickedText = "";

    // An item that was made from a text (a form file gives them as `items: ["Cut" "-" "Paste"]`) is clicked; ClickedText says which.
    public event Action ItemClick;

    [Property("The entries of the menu.", Category = "Behavior")]
    public MenuItem Items => __root;

    public MenuItem Add(MenuItem item) => __root.Add(item);
    public MenuItem Add(string text)
    {
        if (text == "-")
            return AddSeparator();

        MenuItem item = __root.Add(text);
        item.Click += () =>
        {
            ClickedText = text;
            if (ItemClick != null)
                ItemClick();
        };
        return item;
    }
    public MenuItem Add(string text, Action click) => __root.Add(text, click);
    public MenuItem AddSeparator() => __root.AddSeparator();

    public bool IsOpen => __popup != null && __popup.IsOpen;

    // Shows the menu of the system at the mouse (for an icon of the notification area, that has no window) and runs the item that is chosen.
    public void ShowAtCursor()
    {
        if (Opening != null)
            Opening();

        if (__root.Count == 0)
            return;

        List<MenuItem> ids = new List<MenuItem>();
        StringBuilder sb = new StringBuilder();
        SpecOf(__root, 0, ids, sb);
        int id = Host.PopupMenu(sb.ToString());
        if (id >= 1 && id <= ids.Count)
            ids[id - 1].PerformClick();
    }

    private static void SpecOf(MenuItem parent, int depth, List<MenuItem> ids, StringBuilder sb)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            MenuItem item = parent[i];
            ids.Add(item);
            int flags = (item.Enabled ? 0 : 1) | (item.Checked ? 2 : 0) | (item.IsSeparator ? 4 : 0);
            string text = item.Text.Replace("\n", " ").Replace("\t", " ");
            if (item.ShortcutKey != Key.None && depth > 0)
                text += "\t" + item.ShortcutText;

            sb.Append(depth).Append('\t').Append(ids.Count).Append('\t').Append(flags).Append('\t').Append(text).Append('\n');
            SpecOf(item, depth + 1, ids, sb);
        }
    }

    // Shows the menu at the point (x, y) of the control.
    public void Show(Control owner, int x, int y)
    {
        Window? window = owner.Window;
        if (window == null)
            return;

        Close();

        if (Opening != null)
            Opening();

        if (__root.Count == 0)
            return;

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
    private MenuPopup? __parent, __child;
    private int __childIndex = -1;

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

        bool hasSub = false;
        for (int i = 0; i < __root.Count; i++)
            if (__root[i].Count > 0)
                hasSub = true;

        int check = Theme.Px(22);
        int w = check + text + (key > 0 ? pad * 2 + key : 0) + (hasSub ? Theme.Px(18) : 0) + pad + 2 * Theme.BorderWidth;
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

    private int ItemTop(int index)
    {
        int top = Theme.BorderWidth;
        for (int i = 0; i < index; i++)
            top += ItemHeight(__root[i]);

        return top;
    }

    // Opens the items of the item beside the menu (on the left when there is no room on the right).
    private void OpenChild(int index)
    {
        if (__child != null && __childIndex == index)
            return;

        CloseChild();
        MenuItem item = __root[index];
        Window? w = Window;
        if (w == null || item.Count == 0 || !item.Enabled)
            return;

        MenuPopup c = new MenuPopup(item);
        c.__parent = this;
        c.Closed += () => { if (__child == c) { __child = null; __childIndex = -1; } };
        __child = c;
        __childIndex = index;

        Size size = c.MeasureMenu();
        Rectangle a = AbsoluteBounds;
        int x = a.X + a.Width - Theme.Px(2);
        if (x + size.Width > w.Width && a.X - size.Width + Theme.Px(2) >= 0)
            x = a.X - size.Width + Theme.Px(2);

        c.Show(w, x, a.Y + ItemTop(index) - Theme.BorderWidth, size.Width, size.Height);
    }

    private void CloseChild()
    {
        if (__child != null)
        {
            MenuPopup c = __child;
            __child = null;
            __childIndex = -1;
            c.CloseTree();
        }
    }

    // Closes this menu and the ones that it opened.
    private void CloseTree()
    {
        CloseChild();
        Close();
    }

    // Closes all the menus of the chain (the click on an item ends them).
    private void CloseAll()
    {
        MenuPopup root = this;
        while (root.__parent != null)
            root = root.__parent;

        root.CloseTree();
    }

    private void Activate(int index)
    {
        if (!CanChoose(index))
            return;

        MenuItem item = __root[index];
        if (item.Count > 0)
        {
            __hover = index;
            OpenChild(index);
            Invalidate();
            return;
        }

        // the menu is closed (and drawn as gone) first, then the action is done: a dialog that it opens does not stand over the picture of the menu
        CloseAll();
        Application.InvokeAfterPaint(item.PerformClick);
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

        // The items of another item are not open any more; the ones of this item open at once.
        if (i != __childIndex)
            CloseChild();

        if (i >= 0 && __root[i].Count > 0)
            OpenChild(i);
    }

    public override void OnMouseLeave()
    {
        // The pointer went into the menu that this one opened: the item that has it stays marked.
        if (__child != null)
            return;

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
        else if (e.Key == Key.Right && CanChoose(__hover) && __root[__hover].Count > 0)
        {
            OpenChild(__hover);
            if (__child != null)
                __child.OnKeyDown(new KeyEvent(Key.Down, Modifiers.None, false));
        }
        else if (e.Key == Key.Left && __parent != null)
            Close();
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

                if (item.Count > 0)
                {
                    // The arrow of the items that open another menu.
                    Pen pen = new Pen(c, Math.Max(1, t.Px(1)));
                    int ax = Width - t.Px(14), ay = top + h / 2, s = Math.Max(3, t.Px(3));
                    g.DrawLine(pen, ax, ay - s, ax + s, ay, true);
                    g.DrawLine(pen, ax + s, ay, ax, ay + s, true);
                }
                else if (item.ShortcutKey != Key.None)
                {
                    string k = item.ShortcutText;
                    g.DrawString(k, f, item.Enabled ? t.TextDisabled : c, Width - pad - f.MeasureWidth(k), ty);
                }
            }

            top += h;
        }
    }
}
