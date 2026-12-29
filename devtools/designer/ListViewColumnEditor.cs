/*
 *  April.Ide.Designer.dll
 *
 *  ListViewColumnEditor: the columns of a list view are edited on its header, as the items of a tool strip are (ToolStripEditor). While a list view, or one of its columns (the nodes
 *  ListViewColumn in it), is selected, the editor lies over the header: a click on a column selects it (its width, data property, kind and the rest are in the property grid), a
 *  double click or F2 types the title, and the plus after the last column adds one.
 *
 *  Keys: Left Right move, Ctrl with them moves the column, F2 or Enter types the title, Delete removes the column, Insert puts a column before it. The right button has the menu.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class ListViewColumnEditor : Control
{
    private FormDesignerView __view;
    private MenuInput __box = new MenuInput();
    private bool __typing;
    private List<int> __typingPath = new List<int>();
    private ContextMenu __menu = new ContextMenu();
    private FormNode? __rightNode;

    public ListViewColumnEditor(FormDesignerView view)
    {
        __view = view;
        Focusable = true;
        __box.Flat = false;
        __box.Visible = false;
        Controls.Add(__box);
        __box.EnterPressed += Commit;
        __box.LostFocus += Commit;
        __box.Cancelled += Cancel;
        ContextMenu = __menu;
        __menu.Opening += FillMenu;
    }

    public TextBox Box => __box;
    public bool IsTyping => __typing;
    public string TypedText
    {
        get => __box.Text;
        set { __box.Text = value; }
    }

    // The node of the list view that is shown: the selected one, or the one that has the selected column.
    public FormNode? ShownList
    {
        get
        {
            FormNode? node = __view.Selected;
            if (node != null && node.TypeName == "ListViewColumn")
                node = node.Parent;

            return node != null && node.TypeName == "ListView" ? node : null;
        }
    }

    private static List<FormNode> ColumnsOf(FormNode bar)
    {
        List<FormNode> list = new List<FormNode>();
        for (int i = 0; i < bar.Children.Count; i++)
            if (bar.Children[i].TypeName == "ListViewColumn")
                list.Add(bar.Children[i]);

        return list;
    }

    private static string TextOf(FormNode node)
    {
        FormProperty? p = node.Property("title");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    // The places of the headers of the columns and of the plus, over the form.
    private List<Rectangle> Places(out List<FormNode> nodes, out Rectangle slot)
    {
        List<Rectangle> places = new List<Rectangle>();
        nodes = new List<FormNode>();
        slot = new Rectangle(0, 0, 0, 0);
        FormNode? node = ShownList;
        LoadedForm? loaded = __view.Loaded;
        if (node == null || loaded == null || !__view.File!.IsValid)
            return places;

        ListView? bar = loaded.ControlOf(node) as ListView;
        if (bar == null || bar.View != ListViewMode.Details)
            return places;

        Rectangle at = bar.AbsoluteBounds, mine = AbsoluteBounds;
        int ox = at.X - mine.X, oy = at.Y - mine.Y;
        List<FormNode> parts = ColumnsOf(node);
        int right = 0;
        for (int i = 0; i < parts.Count && i < bar.Columns.Count; i++)
        {
            Rectangle r = bar.ColumnBounds(i);
            places.Add(new Rectangle(ox + r.X, oy + r.Y, r.Width, r.Height));
            nodes.Add(parts[i]);
            right = r.X + r.Width;
        }

        int side = Math.Max(Theme.Px(16), bar.HeaderHeight - Theme.Px(4));
        int sx = Math.Min(right + Theme.Px(4), bar.Width - side - Theme.Px(2));
        slot = new Rectangle(ox + Math.Max(0, sx), oy + (bar.HeaderHeight - side) / 2, side, side);
        if (places.Count == 0)
            places.Add(new Rectangle(0, 0, 0, 0));

        return places;
    }

    public Rectangle? BoundsOf(FormNode part)
    {
        List<FormNode> nodes;
        Rectangle slot;
        List<Rectangle> places = Places(out nodes, out slot);
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i] == part)
                return places[i];

        return null;
    }

    public Rectangle? SlotBounds
    {
        get
        {
            List<FormNode> nodes;
            Rectangle slot;
            List<Rectangle> places = Places(out nodes, out slot);
            if (places.Count == 0)
                return null;

            return slot;
        }
    }

    public override Control? HitTest(int x, int y)
    {
        Control? hit = base.HitTest(x, y);
        if (hit != null && hit != this)
            return hit;

        if (hit == null)
            return null;

        return Pick(x, y) != 0 ? this : null;
    }

    // What is at the point: 0 nothing, -1 the plus, n + 1 the part n.
    private int Pick(int x, int y)
    {
        List<FormNode> nodes;
        Rectangle slot;
        List<Rectangle> places = Places(out nodes, out slot);
        if (places.Count == 0)
            return 0;

        if (x >= slot.X && y >= slot.Y && x < slot.Right && y < slot.Bottom)
            return -1;

        for (int i = 0; i < places.Count; i++)
        {
            Rectangle r = places[i];
            if (x >= r.X && y >= r.Y && x < r.Right && y < r.Bottom)
                return i + 1;
        }

        return 0;
    }

    public override void OnPaint(Graphics g)
    {
        List<FormNode> nodes;
        Rectangle slot;
        List<Rectangle> places = Places(out nodes, out slot);
        if (places.Count == 0)
            return;

        Theme t = Theme;
        FormNode? selected = __view.Selected;
        for (int i = 0; i < places.Count; i++)
        {
            Rectangle r = places[i];
            g.DrawRectangle(new Pen(Color.FromArgb(70, t.Border.R, t.Border.G, t.Border.B), 1), r.X, r.Y, r.Width - 1, r.Height - 1);
            if (nodes[i] == selected)
                g.DrawRectangle(new Pen(Color.FromArgb(0, 120, 212), 2), r.X, r.Y, r.Width - 1, r.Height - 1);
        }

        g.DrawRoundedRectangle(new Pen(t.TextDisabled, 1), slot.X, slot.Y, slot.Width - 1, slot.Height - 1, t.Radius);
        int cx = slot.X + slot.Width / 2, cy = slot.Y + slot.Height / 2, a = Math.Max(3, t.Px(5));
        Pen plus = new Pen(t.Accent, Math.Max(1, t.Px(2)));
        g.DrawLine(plus, cx - a, cy, cx + a, cy, false);
        g.DrawLine(plus, cx, cy - a, cx, cy + a, false);
    }

    public void SelectionChanged()
    {
        if (__typing)
            Cancel();

        Invalidate();
    }

    // The text of the part is changed in its place.
    public void BeginEdit(FormNode part)
    {
        Rectangle? at = BoundsOf(part);
        List<int>? path = __view.PathTo(part);
        if (at == null || path == null)
            return;

        __typing = true;
        __typingPath = path;
        __box.Text = TextOf(part);
        __box.SetBounds(at.Value.X, at.Value.Y, Math.Max(at.Value.Width, Theme.Px(110)), at.Value.Height);
        __box.Visible = true;
        Window? w = Window;
        if (w != null)
            w.SetFocus(__box);

        __box.SelectAll();
        Invalidate();
    }

    private void EndBox()
    {
        __typing = false;
        __box.Visible = false;
        Window? w = Window;
        if (w != null && w.FocusedControl == __box)
            w.SetFocus(this);
    }

    public void Cancel()
    {
        if (!__typing)
            return;

        EndBox();
        Invalidate();
    }

    public void Commit()
    {
        if (!__typing)
            return;

        List<int> path = __typingPath;
        string text = __box.Text;
        EndBox();
        FormNode? node = __view.NodeByPath(path);
        if (node != null && text != TextOf(node))
            __view.SetNodeText(node, "title", text);

        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        FormNode? bar = ShownList;
        List<FormNode> nodes;
        Rectangle slot;
        Places(out nodes, out slot);
        int hit = Pick(e.X, e.Y);
        if (hit == 0 || bar == null)
            return;

        if (hit < 0)
        {
            if (e.Button == MouseButton.Left)
                __view.AddListViewColumn(bar, -1);

            return;
        }

        FormNode node = nodes[hit - 1];
        if (e.Button == MouseButton.Right)
        {
            __rightNode = node;
            __view.Select(node);
            return;
        }

        if (e.Button != MouseButton.Left)
            return;

        __view.Select(node);
        if (e.Clicks >= 2)
            BeginEdit(node);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        FormNode? node = __view.Selected;
        FormNode? bar = ShownList;
        if (node == null || bar == null)
            return;

        bool part = node.TypeName == "ListViewColumn";
        switch (e.Key)
        {
            case Key.F2:
            case Key.Enter:
                if (part)
                    BeginEdit(node);
                else
                    __view.AddListViewColumn(bar, -1);

                e.Handled = true;
                break;

            case Key.Delete:
                if (part)
                    __view.DeleteNode(node);

                e.Handled = true;
                break;

            case Key.Insert:
                __view.AddListViewColumn(bar, part ? bar.Children.IndexOf(node) : -1);
                e.Handled = true;
                break;

            case Key.Left:
            case Key.Right:
            {
                int delta = e.Key == Key.Left ? -1 : 1;
                if (part)
                {
                    if (e.Control)
                        __view.SwapWithSibling(node, delta);
                    else
                        Neighbour(node, delta);
                }
                else
                {
                    List<FormNode> parts = ColumnsOf(node);
                    if (parts.Count > 0)
                        __view.Select(delta > 0 ? parts[0] : parts[parts.Count - 1]);
                }

                e.Handled = true;
                break;
            }
        }
    }

    private void Neighbour(FormNode node, int delta)
    {
        if (node.Parent == null)
            return;

        List<FormNode> parts = ColumnsOf(node.Parent);
        int at = parts.IndexOf(node) + delta;
        if (at >= 0 && at < parts.Count)
            __view.Select(parts[at]);
        else
            __view.Select(node.Parent);
    }

    private void FillMenu()
    {
        __menu.Items.Clear();
        FormNode? bar = ShownList;
        FormNode? node = __rightNode;
        if (bar == null)
            return;

        if (node != null && node.TypeName == "ListViewColumn")
        {
            __menu.Add("Edit Title", () => { BeginEdit(node); });
            __menu.Add("Insert Column Before", () => { __view.AddListViewColumn(bar, bar.Children.IndexOf(node)); });
            __menu.AddSeparator();
            __menu.Add("Move Left", () => { __view.SwapWithSibling(node, -1); });
            __menu.Add("Move Right", () => { __view.SwapWithSibling(node, 1); });
            __menu.AddSeparator();
            __menu.Add("Delete", () => { __view.DeleteNode(node); });
            return;
        }

        __menu.Add("Add Column", () => { __view.AddListViewColumn(bar, -1); });
    }
}
