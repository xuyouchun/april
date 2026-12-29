/*
 *  April.Ide.Designer.dll
 *
 *  StatusBarEditor: the parts of a status bar are edited where they are shown, as the items of a tool strip are (ToolStripEditor). While a status bar, or one of its parts (the
 *  nodes StatusSection in it), is selected, the editor lies over the bar: a click on a part selects it (its text and width are in the property grid), a double click or F2 types
 *  its text, and the plus at the right end of the bar adds a part (its width is 120: the first one fills what is left).
 *
 *  Keys: Left Right move, Ctrl with them moves the part, F2 or Enter types the text, Delete removes the part, Insert puts a part before it. The right button has the menu of these.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class StatusBarEditor : Control
{
    private FormDesignerView __view;
    private MenuInput __box = new MenuInput();
    private bool __typing;
    private List<int> __typingPath = new List<int>();
    private ContextMenu __menu = new ContextMenu();
    private FormNode? __rightNode;

    public StatusBarEditor(FormDesignerView view)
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

    // The node of the status bar that is shown: the selected one, or the one that has the selected part.
    public FormNode? ShownBar
    {
        get
        {
            FormNode? node = __view.Selected;
            if (node != null && node.TypeName == "StatusSection")
                node = node.Parent;

            return node != null && node.TypeName == "StatusBar" ? node : null;
        }
    }

    private static List<FormNode> PartsOf(FormNode bar)
    {
        List<FormNode> list = new List<FormNode>();
        for (int i = 0; i < bar.Children.Count; i++)
            if (bar.Children[i].TypeName == "StatusSection")
                list.Add(bar.Children[i]);

        return list;
    }

    private static string TextOf(FormNode node)
    {
        FormProperty? p = node.Property("text");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    // The place of a part over the form; the part of a bar that lists none is the bar itself (the node is the bar).
    private List<Rectangle> Places(out List<FormNode> nodes, out Rectangle slot)
    {
        List<Rectangle> places = new List<Rectangle>();
        nodes = new List<FormNode>();
        slot = new Rectangle(0, 0, 0, 0);
        FormNode? node = ShownBar;
        LoadedForm? loaded = __view.Loaded;
        if (node == null || loaded == null || !__view.File!.IsValid)
            return places;

        StatusBar? bar = loaded.ControlOf(node) as StatusBar;
        if (bar == null)
            return places;

        Rectangle at = bar.AbsoluteBounds, mine = AbsoluteBounds;
        int ox = at.X - mine.X, oy = at.Y - mine.Y;
        List<FormNode> parts = PartsOf(node);
        if (parts.Count == 0)
        {
            Rectangle r = bar.SectionBounds(0);
            places.Add(new Rectangle(ox + r.X, oy + r.Y, r.Width, r.Height));
            nodes.Add(node);
        }
        else
        {
            for (int i = 0; i < parts.Count && i < bar.SectionCount; i++)
            {
                Rectangle r = bar.SectionBounds(i);
                places.Add(new Rectangle(ox + r.X, oy + r.Y, r.Width, r.Height));
                nodes.Add(parts[i]);
            }
        }

        int side = Math.Min(Theme.Px(22), bar.Height - 2);
        slot = new Rectangle(ox + bar.Width - side - Theme.Px(4), oy + (bar.Height - side) / 2, side, side);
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
            __view.SetMenuText(node, text);

        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        FormNode? bar = ShownBar;
        List<FormNode> nodes;
        Rectangle slot;
        Places(out nodes, out slot);
        int hit = Pick(e.X, e.Y);
        if (hit == 0 || bar == null)
            return;

        if (hit < 0)
        {
            if (e.Button == MouseButton.Left)
                __view.AddStatusSection(bar, -1);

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
        FormNode? bar = ShownBar;
        if (node == null || bar == null)
            return;

        bool part = node.TypeName == "StatusSection";
        switch (e.Key)
        {
            case Key.F2:
            case Key.Enter:
                if (part || PartsOf(bar).Count == 0)
                    BeginEdit(node);

                e.Handled = true;
                break;

            case Key.Delete:
                if (part)
                    __view.DeleteNode(node);

                e.Handled = true;
                break;

            case Key.Insert:
                __view.AddStatusSection(bar, part ? bar.Children.IndexOf(node) : -1);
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
                    List<FormNode> parts = PartsOf(node);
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

        List<FormNode> parts = PartsOf(node.Parent);
        int at = parts.IndexOf(node) + delta;
        if (at >= 0 && at < parts.Count)
            __view.Select(parts[at]);
        else
            __view.Select(node.Parent);
    }

    private void FillMenu()
    {
        __menu.Items.Clear();
        FormNode? bar = ShownBar;
        FormNode? node = __rightNode;
        if (bar == null)
            return;

        if (node != null && node.TypeName == "StatusSection")
        {
            __menu.Add("Edit Text", () => { BeginEdit(node); });
            __menu.Add("Insert Part Before", () => { __view.AddStatusSection(bar, bar.Children.IndexOf(node)); });
            __menu.AddSeparator();
            __menu.Add("Move Left", () => { __view.SwapWithSibling(node, -1); });
            __menu.Add("Move Right", () => { __view.SwapWithSibling(node, 1); });
            __menu.AddSeparator();
            __menu.Add("Delete", () => { __view.DeleteNode(node); });
            return;
        }

        __menu.Add("Edit Text", () => { BeginEdit(bar); });
        __menu.Add("Add Part", () => { __view.AddStatusSection(bar, -1); });
    }
}
