/*
 *  April.Ide.Designer.dll
 *
 *  TreeNodeEditor: the nodes of a tree view are edited on the tree, as the items of a tool strip are (ToolStripEditor). While a tree view, or one of its nodes (the nodes TreeNode in
 *  it, and the ones in them), is selected, the editor lies over the rows: a click on a row selects the node (its text, check, picture and the rest are in the property grid), a
 *  double click or F2 types the text, and the plus under the last row adds a node. The nodes that the selected one is in are opened so that it is seen.
 *
 *  Keys: Up Down move over the rows, Ctrl with them moves the node among its brothers, F2 or Enter types the text, Delete removes the node (and the nodes in it), Insert puts a node
 *  after it (with Shift: in it, as its last node). The right button has the menu.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class TreeNodeEditor : Control
{
    private FormDesignerView __view;
    private MenuInput __box = new MenuInput();
    private bool __typing;
    private List<int> __typingPath = new List<int>();
    private ContextMenu __menu = new ContextMenu();
    private FormNode? __rightNode;

    public TreeNodeEditor(FormDesignerView view)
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

    // The node of the tree view that is shown: the selected one, or the one that has the selected node.
    public FormNode? ShownTree
    {
        get
        {
            FormNode? node = __view.Selected;
            while (node != null && node.TypeName == "TreeNode")
                node = node.Parent;

            return node != null && node.TypeName == "TreeView" ? node : null;
        }
    }

    private static List<FormNode> NodesOf(FormNode parent)
    {
        List<FormNode> list = new List<FormNode>();
        for (int i = 0; i < parent.Children.Count; i++)
            if (parent.Children[i].TypeName == "TreeNode")
                list.Add(parent.Children[i]);

        return list;
    }

    private static string TextOf(FormNode node)
    {
        FormProperty? p = node.Property("text");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    // The nodes in the order of the rows of the tree (the ones under a node that is not opened are not there).
    private void Collect(FormNode parent, LoadedForm loaded, TreeView tree, List<FormNode> nodes)
    {
        List<FormNode> kids = NodesOf(parent);
        for (int i = 0; i < kids.Count; i++)
        {
            TreeNode? n = loaded.ComponentOf(kids[i]) as TreeNode;
            if (n == null || tree.RowOf(n) < 0)
                continue;

            nodes.Add(kids[i]);
            Collect(kids[i], loaded, tree, nodes);
        }
    }

    // The places of the rows and of the plus, over the form.
    private List<Rectangle> Places(out List<FormNode> nodes, out Rectangle slot)
    {
        List<Rectangle> places = new List<Rectangle>();
        nodes = new List<FormNode>();
        slot = new Rectangle(0, 0, 0, 0);
        FormNode? shown = ShownTree;
        LoadedForm? loaded = __view.Loaded;
        if (shown == null || loaded == null || !__view.File!.IsValid)
            return places;

        TreeView? tree = loaded.ControlOf(shown) as TreeView;
        if (tree == null)
            return places;

        Rectangle at = tree.AbsoluteBounds, mine = AbsoluteBounds;
        int ox = at.X - mine.X, oy = at.Y - mine.Y;
        List<FormNode> all = new List<FormNode>();
        Collect(shown, loaded, tree, all);
        int bottom = 0;
        for (int i = 0; i < all.Count; i++)
        {
            TreeNode? n = loaded.ComponentOf(all[i]) as TreeNode;
            if (n == null)
                continue;

            Rectangle r = tree.NodeBounds(n);
            if (r.Y < 0 || r.Y + r.Height > tree.ViewHeight)
                continue;

            places.Add(new Rectangle(ox + r.X, oy + r.Y, r.Width, r.Height));
            nodes.Add(all[i]);
            bottom = Math.Max(bottom, r.Y + r.Height);
        }

        int side = Math.Max(Theme.Px(14), tree.RowHeight - Theme.Px(4));
        int sy = Math.Min(bottom + Theme.Px(2), tree.ViewHeight - side - Theme.Px(2));
        slot = new Rectangle(ox + Theme.Px(8), oy + Math.Max(0, sy), side, side);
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

    // What is at the point: 0 nothing, -1 the plus, n + 1 the node n.
    private int Pick(int x, int y)
    {
        List<FormNode> nodes;
        Rectangle slot;
        List<Rectangle> places = Places(out nodes, out slot);
        if (places.Count == 0)
            return 0;

        if (x >= slot.X && y >= slot.Y && x < slot.Right && y < slot.Bottom)
            return -1;

        for (int i = 0; i < nodes.Count; i++)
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
        for (int i = 0; i < nodes.Count; i++)
        {
            Rectangle r = places[i];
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

    // The text of the node is changed in its place.
    public void BeginEdit(FormNode part)
    {
        Rectangle? at = BoundsOf(part);
        List<int>? path = __view.PathTo(part);
        if (at == null || path == null)
            return;

        LoadedForm? loaded = __view.Loaded;
        FormNode? shown = ShownTree;
        TreeNode? n = loaded == null ? null : loaded.ComponentOf(part) as TreeNode;
        TreeView? tree = loaded == null || shown == null ? null : loaded.ControlOf(shown) as TreeView;
        int x = at.Value.X;
        if (n != null && tree != null)
            x = at.Value.X + tree.TextBounds(n).X;

        __typing = true;
        __typingPath = path;
        __box.Text = TextOf(part);
        __box.SetBounds(x, at.Value.Y, Math.Max(Math.Min(at.Value.Width, Theme.Px(140)), Theme.Px(100)), at.Value.Height);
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
            __view.SetNodeText(node, "text", text);

        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        FormNode? tree = ShownTree;
        List<FormNode> nodes;
        Rectangle slot;
        Places(out nodes, out slot);
        int hit = Pick(e.X, e.Y);
        if (hit == 0 || tree == null)
            return;

        if (hit < 0)
        {
            if (e.Button == MouseButton.Left)
                __view.AddTreeNode(tree, -1);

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

    // The node that is the row `delta` rows from the one (null: none there).
    private FormNode? Row(FormNode node, int delta)
    {
        List<FormNode> nodes;
        Rectangle slot;
        Places(out nodes, out slot);
        int at = nodes.IndexOf(node) + delta;
        return at >= 0 && at < nodes.Count ? nodes[at] : null;
    }

    public override void OnKeyDown(KeyEvent e)
    {
        FormNode? node = __view.Selected;
        FormNode? tree = ShownTree;
        if (node == null || tree == null)
            return;

        bool part = node.TypeName == "TreeNode";
        switch (e.Key)
        {
            case Key.F2:
            case Key.Enter:
                if (part)
                    BeginEdit(node);
                else
                    __view.AddTreeNode(tree, -1);

                e.Handled = true;
                break;

            case Key.Delete:
                if (part)
                    __view.DeleteNode(node);

                e.Handled = true;
                break;

            case Key.Insert:
                if (!part)
                    __view.AddTreeNode(tree, -1);
                else if (e.Shift)
                    __view.AddTreeNode(node, -1);
                else if (node.Parent != null)
                    __view.AddTreeNode(node.Parent, node.Parent.Children.IndexOf(node) + 1);

                e.Handled = true;
                break;

            case Key.Up:
            case Key.Down:
            {
                int delta = e.Key == Key.Up ? -1 : 1;
                if (part && e.Control)
                    __view.SwapWithSibling(node, delta);
                else if (part)
                {
                    FormNode? other = Row(node, delta);
                    if (other != null)
                        __view.Select(other);
                }
                else
                {
                    List<FormNode> kids = NodesOf(node);
                    if (kids.Count > 0)
                        __view.Select(delta > 0 ? kids[0] : kids[kids.Count - 1]);
                }

                e.Handled = true;
                break;
            }
        }
    }

    private void FillMenu()
    {
        __menu.Items.Clear();
        FormNode? tree = ShownTree;
        FormNode? node = __rightNode;
        if (tree == null)
            return;

        if (node != null && node.TypeName == "TreeNode" && node.Parent != null)
        {
            FormNode parent = node.Parent;
            __menu.Add("Edit Text", () => { BeginEdit(node); });
            __menu.Add("Add Node", () => { __view.AddTreeNode(parent, parent.Children.IndexOf(node) + 1); });
            __menu.Add("Add Child Node", () => { __view.AddTreeNode(node, -1); });
            __menu.AddSeparator();
            __menu.Add("Move Up", () => { __view.SwapWithSibling(node, -1); });
            __menu.Add("Move Down", () => { __view.SwapWithSibling(node, 1); });
            __menu.AddSeparator();
            __menu.Add("Delete", () => { __view.DeleteNode(node); });
            return;
        }

        __menu.Add("Add Node", () => { __view.AddTreeNode(tree, -1); });
    }
}
