/*
 *  April.Ide.Designer.dll
 *
 *  MenuEditor: the menus of a form are edited where they are shown, as in Visual Studio. The menu bar (the node MenuBar of the form) is the strip under the title bar of the form;
 *  an item that is selected shows its items in a list under it (beside it for the items of a list), and each list ends with a place that says "Type here": a click on it and the
 *  text that is typed makes a new item. A context menu (the node ContextMenu) is shown the same way as a list over the form while it, or one of its items, is selected.
 *
 *  Keys: Up Down Left Right move, F2 or Enter changes the text of the item, Delete removes it, Insert puts a line between items, Ctrl+Up and Ctrl+Down move the item. The right button
 *  has the menu of these. The text "-" makes a line.
 *
 *  The editor draws no state of its own: what is selected is the node of the designer, what is shown comes from the nodes; every change is a change of the text of the form (one
 *  step of the undo) and the form is read again.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// What is on the editor: an item, the place to type a new one, or the strip.
internal class MenuCell
{
    public Rectangle Bounds;
    public int Kind;                    // 0 an item, 1 the place to type a new item, 2 a line between items, 3 the strip (its ground)
    public FormNode? Node;              // of an item
    public FormNode Parent;             // the node that has the items of the list (the menu bar, the context menu, or an item)
    public bool Top;                    // in the strip
    public bool Arrow;                  // an item that has items
}

internal class MenuInput : TextBox
{
    public event Action Cancelled;
    public event Action<int> Moved;             // Up (-1) or Down (1): the text ends and the cursor goes to the item before or after
    public event Action<int> Left;              // Left (-1) or Right (1) when the text is empty

    public override void OnKeyDown(KeyEvent e)
    {
        if ((e.Key == Key.Up || e.Key == Key.Down) && !e.Control)
        {
            e.Handled = true;
            if (Moved != null)
                Moved(e.Key == Key.Up ? -1 : 1);

            return;
        }

        if ((e.Key == Key.Left || e.Key == Key.Right) && Text.Length == 0)
        {
            e.Handled = true;
            if (Left != null)
                Left(e.Key == Key.Left ? -1 : 1);

            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (Cancelled != null)
                Cancelled();

            return;
        }

        base.OnKeyDown(e);
    }
}

public class MenuEditor : Control
{
    private FormDesignerView __view;
    private MenuInput __box = new MenuInput();
    private int __mode;                             // 0: not typing, 1: the text of an item, 2: a new item
    private List<int> __typingPath = new List<int>();   // the node that has the text, or the one that has the new item
    private ContextMenu __menu = new ContextMenu();
    private MenuCell? __rightCell;

    public MenuEditor(FormDesignerView view)
    {
        __view = view;
        Focusable = true;
        __box.Flat = false;
        __box.Visible = false;
        Controls.Add(__box);
        __box.EnterPressed += () => { Commit(); TakeFocus(); };
        __box.LostFocus += Commit;
        __box.Cancelled += Cancel;
        __box.Moved += BoxMoved;
        __box.Left += BoxSide;
        ContextMenu = __menu;
        __menu.Opening += FillMenu;
    }

    public TextBox Box => __box;
    public bool IsTyping => __mode != 0;
    public string TypedText
    {
        get => __box.Text;
        set { __box.Text = value; }
    }

    ////////// ////////// ////////// ////////// //////////
    // What is shown

    private static bool IsMenuType(string type) => type == "MenuBar" || type == "ContextMenu" || type == "MenuItem";

    private static List<FormNode> ItemsOf(FormNode parent)
    {
        List<FormNode> list = new List<FormNode>();
        for (int i = 0; i < parent.Children.Count; i++)
            if (parent.Children[i].TypeName == "MenuItem")
                list.Add(parent.Children[i]);

        return list;
    }

    // The menu bar or the context menu that has the node (it is the node itself, or above it); null when the node is not in a menu.
    private static FormNode? RootOf(FormNode? node)
    {
        FormNode? n = node;
        while (n != null && n.TypeName == "MenuItem")
            n = n.Parent;

        if (n != null && FormKnown.IsToolItem(n.TypeName))
            return FormKnown.HasDropDown(n) ? n : null;

        return n != null && (n.TypeName == "MenuBar" || n.TypeName == "ContextMenu") ? n : null;
    }

    // A button of a tool strip that has a menu under it (a split button or a drop-down button) is a menu root as well (FormKnown.HasDropDown).

    // The menu that is shown: the one that is selected (or has the selected item); else the menu bar of the form.
    private FormNode? ShownRoot(out bool active)
    {
        active = false;
        FormNode? selected = __view.Selected;
        FormNode? root = RootOf(selected);
        if (root != null)
        {
            active = true;
            return root;
        }

        FormFile? file = __view.File;
        if (file != null && file.Forms.Count > 0)
        {
            FormNode form = file.Forms[0];
            for (int i = 0; i < form.Children.Count; i++)
                if (form.Children[i].TypeName == "MenuBar")
                    return form.Children[i];
        }

        return null;
    }

    private string TextOf(FormNode node)
    {
        FormProperty? p = node.Property("text");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    private string ShortcutOf(FormNode node)
    {
        FormProperty? p = node.Property("shortcut");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    private bool IsSeparator(FormNode node) => TextOf(node) == "-";

    private bool IsChecked(FormNode node)
    {
        FormProperty? p = node.Property("checked");
        return p != null && p.Value.Source == "true";
    }

    private string Shown(string text) => text.Replace("&", "");

    // All the cells, the last ones are over the others.
    private List<MenuCell> Cells()
    {
        List<MenuCell> cells = new List<MenuCell>();
        bool active;
        FormNode? root = ShownRoot(out active);
        LoadedForm? loaded = __view.Loaded;
        if (root == null || loaded == null || !__view.File!.IsValid)
            return cells;

        Theme t = Theme;
        Font f = Font;
        Rectangle client = loaded.Root.Bounds;
        int rowH = t.Px(24), sepH = t.Px(8), pad = t.Px(10);

        // the nodes from the item of the first list to the one that is selected
        List<FormNode> chain = new List<FormNode>();
        FormNode? n = active ? __view.Selected : null;
        while (n != null && n.TypeName == "MenuItem")
        {
            chain.Insert(0, n);
            n = n.Parent;
        }

        int listX, listY;
        FormNode? anchor = null;
        if (root.TypeName == "MenuBar")
        {
            int stripY = client.Y - rowH;
            MenuCell ground = new MenuCell();
            ground.Kind = 3;
            ground.Bounds = new Rectangle(client.X, stripY, client.Width, rowH);
            ground.Parent = root;
            ground.Top = true;
            cells.Add(ground);

            int x = client.X + t.Px(4);
            List<FormNode> top = ItemsOf(root);
            for (int i = 0; i < top.Count; i++)
            {
                MenuCell c = new MenuCell();
                c.Kind = 0;
                c.Node = top[i];
                c.Parent = root;
                c.Top = true;
                c.Arrow = false;
                string text = Shown(TextOf(top[i]));
                int w = f.MeasureWidth(text) + 2 * pad;
                c.Bounds = new Rectangle(x, stripY, w, rowH);
                cells.Add(c);
                x += w;
            }

            MenuCell slot = new MenuCell();
            slot.Kind = 1;
            slot.Parent = root;
            slot.Top = true;
            slot.Bounds = new Rectangle(x, stripY, f.MeasureWidth("Type here") + 2 * pad, rowH);
            cells.Add(slot);

            if (chain.Count == 0)
                return cells;

            // the list of the first item is under it
            for (int i = 0; i < cells.Count; i++)
                if (cells[i].Node == chain[0])
                    anchor = chain[0];

            MenuCell? first = null;
            for (int i = 0; i < cells.Count; i++)
                if (cells[i].Node == chain[0])
                    first = cells[i];

            if (first == null)
                return cells;

            listX = first.Bounds.X;
            listY = first.Bounds.Bottom;
        }
        else
        {
            if (!active)
                return cells;

            if (FormKnown.IsToolItem(root.TypeName))
            {
                // the list is under the button of the strip (beside it when the strip is vertical)
                Rectangle? at = __view.Strips.BoundsOf(root);
                if (at == null)
                    return cells;

                FormNode? strip = root.Parent;
                bool vertical = false;
                if (strip != null)
                {
                    ToolStrip? shown = loaded.ControlOf(strip) as ToolStrip;
                    vertical = shown != null && (shown.Dock == System.Forms.Dock.Left || shown.Dock == System.Forms.Dock.Right);
                }

                listX = vertical ? at.Value.Right : at.Value.X;
                listY = vertical ? at.Value.Y : at.Value.Bottom;
            }
            else
            {
                listX = client.X + t.Px(12);
                listY = client.Y + t.Px(12);
            }
        }

        // the lists: the one of the root (a context menu) or of the first item, then the one of every item of the chain
        FormNode owner = root.TypeName == "MenuBar" ? chain[0] : root;
        int level = root.TypeName == "MenuBar" ? 0 : -1;
        while (true)
        {
            List<FormNode> items = ItemsOf(owner);
            int width = t.Px(140);
            for (int i = 0; i < items.Count; i++)
            {
                int w = f.MeasureWidth(Shown(TextOf(items[i]))) + f.MeasureWidth(ShortcutOf(items[i])) + t.Px(90);
                if (w > width)
                    width = w;
            }

            int y = listY;
            MenuCell? next = null;
            FormNode? follow = level + 1 < chain.Count ? chain[level + 1] : null;
            for (int i = 0; i < items.Count; i++)
            {
                MenuCell c = new MenuCell();
                c.Node = items[i];
                c.Parent = owner;
                bool line = IsSeparator(items[i]);
                c.Kind = line ? 2 : 0;
                c.Arrow = items[i].Children.Count > 0;
                int h = line ? sepH : rowH;
                c.Bounds = new Rectangle(listX, y, width, h);
                cells.Add(c);
                if (items[i] == follow)
                    next = c;

                y += h;
            }

            MenuCell slot = new MenuCell();
            slot.Kind = 1;
            slot.Parent = owner;
            slot.Bounds = new Rectangle(listX, y, width, rowH);
            cells.Add(slot);

            if (follow == null || next == null)
                break;

            owner = follow;
            level++;
            listX = next.Bounds.Right - t.Px(2);
            listY = next.Bounds.Y;
        }

        return cells;
    }

    private MenuCell? CellAt(List<MenuCell> cells, int x, int y)
    {
        for (int i = cells.Count - 1; i >= 0; i--)
        {
            Rectangle r = cells[i].Bounds;
            if (x >= r.X && y >= r.Y && x < r.Right && y < r.Bottom)
                return cells[i];
        }

        return null;
    }

    // The cell of a node (the item); null when it is not shown.
    public Rectangle? BoundsOf(FormNode node)
    {
        List<MenuCell> cells = Cells();
        for (int i = 0; i < cells.Count; i++)
            if (cells[i].Node == node)
                return cells[i].Bounds;

        return null;
    }

    // The place to type a new item of the list of the node.
    public Rectangle? SlotOf(FormNode owner)
    {
        List<MenuCell> cells = Cells();
        for (int i = 0; i < cells.Count; i++)
            if (cells[i].Kind == 1 && cells[i].Parent == owner)
                return cells[i].Bounds;

        return null;
    }

    public override Control? HitTest(int x, int y)
    {
        Control? hit = base.HitTest(x, y);
        if (hit != null && hit != this)
            return hit;

        if (hit == null)
            return null;

        return CellAt(Cells(), x, y) != null ? this : null;
    }

    ////////// ////////// ////////// ////////// //////////
    // Drawing

    public override void OnPaint(Graphics g)
    {
        List<MenuCell> cells = Cells();
        if (cells.Count == 0)
            return;

        Theme t = Theme;
        Font f = Font;
        FormNode? selected = __view.Selected;
        Pen border = new Pen(t.Border, 1);

        // the grounds first: the strip, and every list
        for (int i = 0; i < cells.Count; i++)
        {
            MenuCell c = cells[i];
            if (c.Kind == 3)
            {
                g.FillRectangle(t.ButtonFace, c.Bounds.X, c.Bounds.Y, c.Bounds.Width, c.Bounds.Height);
                g.DrawLine(border, c.Bounds.X, c.Bounds.Bottom - 1, c.Bounds.Right, c.Bounds.Bottom - 1, false);
            }
        }

        // a list has a frame: from its first cell to its last
        int start = 0;
        while (start < cells.Count)
        {
            MenuCell first = cells[start];
            if (first.Top || first.Kind == 3)
            {
                start++;
                continue;
            }

            int end = start;
            while (end + 1 < cells.Count && !cells[end + 1].Top && cells[end + 1].Parent == first.Parent && cells[end + 1].Bounds.X == first.Bounds.X)
                end++;

            Rectangle last = cells[end].Bounds;
            g.FillRectangle(t.Field, first.Bounds.X, first.Bounds.Y, first.Bounds.Width, last.Bottom - first.Bounds.Y);
            g.DrawRectangle(border, first.Bounds.X, first.Bounds.Y, first.Bounds.Width - 1, last.Bottom - first.Bounds.Y - 1);
            start = end + 1;
        }

        for (int i = 0; i < cells.Count; i++)
        {
            MenuCell c = cells[i];
            if (c.Kind == 3)
                continue;

            Rectangle r = c.Bounds;
            int pad = c.Top ? t.Px(10) : t.Px(26);
            if (c.Kind == 2)
            {
                bool on = c.Node == selected;
                if (on)
                    g.FillRectangle(t.Selection, r.X + 1, r.Y, r.Width - 2, r.Height);

                g.DrawLine(new Pen(t.TextDisabled, 1), r.X + pad, r.Y + r.Height / 2, r.Right - t.Px(10), r.Y + r.Height / 2, false);
                continue;
            }

            if (c.Kind == 1)
            {
                // while the text is typed in it the box is there
                if (!(__mode == 2 && Typing(c.Parent)))
                    g.DrawString("Type here", f, t.TextDisabled, r.X + pad, r.Y + (r.Height - f.Height) / 2);

                continue;
            }

            bool isSelected = c.Node == selected;
            if (isSelected)
                g.FillRectangle(t.Selection, r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2);

            Color color = isSelected ? t.SelectionText : t.Text;
            string text = Shown(TextOf(c.Node!));
            if (__mode == 1 && Typing(c.Node!))
                continue;

            g.DrawString(text, f, color, r.X + pad, r.Y + (r.Height - f.Height) / 2);
            if (c.Top)
                continue;

            string shortcut = ShortcutOf(c.Node!);
            if (shortcut.Length > 0)
                g.DrawString(shortcut, f, isSelected ? t.SelectionText : t.TextDisabled, r.Right - t.Px(26) - f.MeasureWidth(shortcut), r.Y + (r.Height - f.Height) / 2);

            // a check mark before the text of a checked item is a small tick at the left edge
            if (IsChecked(c.Node!))
            {
                Pen tick = new Pen(color, 1);
                int cx = r.X + t.Px(4), cy = r.Y + r.Height / 2, a = Math.Max(2, t.Px(3));
                g.DrawLine(tick, cx, cy, cx + a, cy + a, true);
                g.DrawLine(tick, cx + a, cy + a, cx + a * 2 + 1, cy - a, true);
            }

            if (c.Arrow)
            {
                Pen arrow = new Pen(color, 1);
                int ax = r.Right - t.Px(12), ay = r.Y + r.Height / 2, s = Math.Max(3, t.Px(3));
                g.DrawLine(arrow, ax, ay - s, ax + s, ay, true);
                g.DrawLine(arrow, ax + s, ay, ax, ay + s, true);
            }
        }

        // the node that has the menu is told by an outline around the selected item when the editor has the focus
        if (Focused && selected != null)
        {
            Rectangle? at = BoundsOf(selected);
            if (at != null)
                g.DrawRectangle(new Pen(Color.FromArgb(0, 120, 212), 1), at.Value.X, at.Value.Y, at.Value.Width - 1, at.Value.Height - 1);
        }
    }

    private bool Typing(FormNode node)
    {
        List<int>? path = __view.PathTo(node);
        return path != null && Same(path, __typingPath);
    }

    private static bool Same(List<int> a, List<int> b)
    {
        if (a.Count != b.Count)
            return false;

        for (int i = 0; i < a.Count; i++)
            if (a[i] != b[i])
                return false;

        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // The text that is typed

    public void SelectionChanged()
    {
        if (__mode != 0)
            Cancel();

        Invalidate();
    }

    // The text of the item is changed in its place.
    public void BeginEdit(FormNode item)
    {
        Rectangle? at = BoundsOf(item);
        List<int>? path = __view.PathTo(item);
        if (at == null || path == null)
            return;

        StartBox(1, path, at.Value, TextOf(item));
    }

    // A new item is typed in the place of the list of the node.
    public void BeginNew(FormNode owner)
    {
        Rectangle? at = SlotOf(owner);
        List<int>? path = __view.PathTo(owner);
        if (at == null || path == null)
            return;

        StartBox(2, path, at.Value, "");
    }

    private void StartBox(int mode, List<int> path, Rectangle at, string text)
    {
        __mode = mode;
        __typingPath = path;
        Theme t = Theme;
        __box.Text = text;
        __box.SetBounds(at.X + 1, at.Y + 1, Math.Max(at.Width - 2, t.Px(110)), at.Height - 2);
        __box.Visible = true;
        Window? w = Window;
        if (w != null)
            w.SetFocus(__box);

        __box.SelectAll();
        Invalidate();
    }

    private void EndBox()
    {
        __mode = 0;
        __box.Visible = false;
        Window? w = Window;
        if (w != null && w.FocusedControl == __box)
            w.SetFocus(this);
    }

    public void Cancel()
    {
        if (__mode == 0)
            return;

        EndBox();
        Invalidate();
    }

    // Enter or a click elsewhere: the text is what the item says, or a new item is made of it; the editing ends (it does not go on to the next place).
    public void Commit()
    {
        if (__mode == 0)
            return;

        int mode = __mode;
        List<int> path = __typingPath;
        string text = __box.Text.Trim();
        EndBox();

        FormNode? node = __view.NodeByPath(path);
        if (node == null || text.Length == 0)
        {
            Invalidate();
            return;
        }

        if (mode == 1)
        {
            if (text != TextOf(node))
                __view.SetMenuText(node, text);

            return;
        }

        // a new item at the end of the list; it is selected
        __view.AddMenuItem(node, -1, text);
        FormNode? owner = __view.NodeByPath(path);
        if (owner == null)
            return;

        List<FormNode> items = ItemsOf(owner);
        if (items.Count > 0)
            __view.Select(items[items.Count - 1]);
    }

    ////////// ////////// ////////// ////////// //////////
    // The mouse and the keys

    public override void OnMouseDown(MouseEvent e)
    {
        List<MenuCell> cells = Cells();
        MenuCell? c = CellAt(cells, e.X, e.Y);
        if (c == null)
            return;

        if (e.Button == MouseButton.Right)
        {
            __rightCell = c;
            if (c.Node != null)
                __view.Select(c.Node);

            return;
        }

        if (e.Button != MouseButton.Left)
            return;

        if (c.Kind == 3)
        {
            __view.Select(c.Parent);
            return;
        }

        if (c.Kind == 1)
        {
            // the list has to be there (its item is selected) when it is typed in
            __view.Select(c.Parent);

            BeginNew(c.Parent);
            return;
        }

        FormNode node = c.Node!;
        if (e.Clicks >= 2 && c.Kind == 0)
        {
            __view.Select(node);
            BeginEdit(node);
            return;
        }

        __view.Select(node);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        FormNode? node = __view.Selected;
        if (node == null || (node.TypeName != "MenuItem" && node.TypeName != "MenuBar" && node.TypeName != "ContextMenu" && !(FormKnown.IsToolItem(node.TypeName) && FormKnown.HasDropDown(node))))
            return;

        switch (e.Key)
        {
            case Key.F2:
            case Key.Enter:
                if (node.TypeName == "MenuItem" && !IsSeparator(node))
                    BeginEdit(node);
                else if (node.TypeName != "MenuItem")
                    BeginNew(node);

                e.Handled = true;
                break;

            case Key.Escape:
                // back to the item that has the list; from an item of the strip the menu is closed (the menu bar is selected)
                if (node.TypeName == "MenuItem" && node.Parent != null)
                    __view.Select(node.Parent);

                e.Handled = true;
                break;

            case Key.Delete:
                if (node.TypeName == "MenuItem")
                    __view.DeleteNode(node);

                e.Handled = true;
                break;

            case Key.Insert:
                InsertLine(node);
                e.Handled = true;
                break;

            case Key.Up:
            case Key.Down:
                if (node.TypeName == "MenuItem")
                {
                    if (e.Control)
                        __view.SwapWithSibling(node, e.Key == Key.Up ? -1 : 1);
                    else
                        Step(node, e.Key == Key.Up ? -1 : 1);
                }
                else if (e.Key == Key.Down && ItemsOf(node).Count > 0)
                    __view.Select(ItemsOf(node)[0]);
                else if (e.Key == Key.Down)
                    BeginNew(node);

                e.Handled = true;
                break;

            case Key.Left:
                if (node.Parent != null && node.Parent.TypeName == "MenuItem")
                    __view.Select(node.Parent);
                else if (node.TypeName == "MenuItem")
                    Neighbour(node, -1);

                e.Handled = true;
                break;

            case Key.Right:
                if (node.TypeName == "MenuItem" && node.Parent != null && node.Parent.TypeName == "MenuBar")
                    Neighbour(node, 1);
                else if (ItemsOf(node).Count > 0)
                    __view.Select(ItemsOf(node)[0]);
                else if (node.TypeName == "MenuItem")
                    BeginNew(node);

                e.Handled = true;
                break;
        }
    }

    // Up or Down on an item: the item before or after in its list; after the last one the place of a new item (it is typed at once); the first item of the list
    // of the menu bar goes up to the item of the bar; an item of the bar goes down into its list.
    private void Step(FormNode node, int delta)
    {
        FormNode? parent = node.Parent;
        if (parent == null)
            return;

        if (parent.TypeName == "MenuBar")
        {
            if (delta > 0)
            {
                if (ItemsOf(node).Count > 0)
                    __view.Select(ItemsOf(node)[0]);
                else
                    BeginNew(node);
            }

            return;
        }

        List<FormNode> items = ItemsOf(parent);
        int at = items.IndexOf(node) + delta;
        if (at >= 0 && at < items.Count)
            __view.Select(items[at]);
        else if (at >= items.Count)
            BeginNew(parent);
        else if (parent.TypeName == "MenuItem" && parent.Parent != null && parent.Parent.TypeName == "MenuBar")
            __view.Select(parent);
    }

    // Up or Down in the text of the item or of the new one: the text ends (it is kept), and the cursor goes to the item before or after.
    private void BoxMoved(int delta)
    {
        if (__mode == 0)
            return;

        List<int> path = new List<int>();
        for (int i = 0; i < __typingPath.Count; i++)
            path.Add(__typingPath[i]);

        int mode = __mode;
        bool typed = __box.Text.Trim().Length > 0;
        Commit();
        TakeFocus();
        FormNode? node = __view.NodeByPath(path);
        if (node == null)
            return;

        if (mode == 1)
        {
            Step(node, delta);
            return;
        }

        // the place of a new item: the one that was made is the last item of the list
        List<FormNode> items = ItemsOf(node);
        if (delta > 0)
        {
            if (typed)
                BeginNew(node);
        }
        else if (items.Count > 0)
        {
            if (!typed)
                __view.Select(items[items.Count - 1]);
        }
        else if (node.TypeName == "MenuItem" || FormKnown.IsToolItem(node.TypeName))
            __view.Select(node);
    }

    // The keys go to the editor again (the form is read again when a text is changed, and the focus may have gone).
    private void TakeFocus()
    {
        Window? w = Window;
        if (w != null && w.FocusedControl != this)
            w.SetFocus(this);
    }

    // Left or Right in an empty text: Left closes the list (the item that has it is selected); Right does nothing.
    private void BoxSide(int delta)
    {
        if (__mode == 0 || delta > 0)
            return;

        List<int> path = new List<int>();
        for (int i = 0; i < __typingPath.Count; i++)
            path.Add(__typingPath[i]);

        int mode = __mode;
        Cancel();
        TakeFocus();
        FormNode? node = __view.NodeByPath(path);
        if (node == null)
            return;

        if (mode == 1)
            __view.Select(node);
        else if (node.TypeName == "MenuItem")
            __view.Select(node);
    }

    // The item before or after in its list becomes the selected one.
    private void Neighbour(FormNode node, int delta)
    {
        if (node.Parent == null)
            return;

        List<FormNode> items = ItemsOf(node.Parent);
        int at = items.IndexOf(node) + delta;
        if (at >= 0 && at < items.Count)
            __view.Select(items[at]);
        else if (at >= items.Count && node.Parent.TypeName != "MenuBar")
            BeginNew(node.Parent);
    }

    // A line between the items is put before the item.
    private void InsertLine(FormNode node)
    {
        if (node.TypeName != "MenuItem" || node.Parent == null)
            return;

        FormNode parent = node.Parent;
        List<int>? path = __view.PathTo(parent);
        int index = parent.Children.IndexOf(node);
        __view.AddMenuItem(parent, index, "-");
        FormNode? now = path == null ? null : __view.NodeByPath(path);
        if (now != null && index < now.Children.Count)
            __view.Select(now.Children[index]);
    }

    ////////// ////////// ////////// ////////// //////////
    // The menu of the right button

    private void FillMenu()
    {
        __menu.Items.Clear();
        MenuCell? c = __rightCell;
        FormNode? node = c == null ? null : c.Node;
        if (node == null)
            return;

        __menu.Add("Edit Text", () => { BeginEdit(node); });
        __menu.Add("Rename", () => { __view.Select(node); __view.Rename(); });
        __menu.Add("Add Item After", () => { BeginNew(node.Parent!); });
        __menu.Add("Insert Line", () => { InsertLine(node); });
        __menu.AddSeparator();
        __menu.Add("Move Up", () => { __view.SwapWithSibling(node, -1); });
        __menu.Add("Move Down", () => { __view.SwapWithSibling(node, 1); });
        __menu.AddSeparator();
        __menu.Add("Delete", () => { __view.DeleteNode(node); });
    }
}
