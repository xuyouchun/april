/*
 *  April.Ide.Designer.dll
 *
 *  ToolStripEditor: the items of a tool strip are edited where they are shown, as the menus are (MenuEditor). While a tool strip, or one of its items (the nodes ToolItem in it),
 *  is selected, the editor lies over the strip: a click on an item selects it (its icon, tip and text are in the property grid), a double click or F2 types its text, and the
 *  small plus after the last item adds a new one. The text "-" makes a separator.
 *
 *  Keys: Left Right (Up Down in a strip at a side) move, Ctrl with them moves the item, F2 or Enter types the text, Delete removes the item, Insert puts a separator before it.
 *  The right button has the menu of these.
 *
 *  As in the menu editor, nothing is drawn from a state of its own: what is selected is the node of the designer, and every change is a change of the text of the form (one step
 *  of the undo).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// What is on the editor: an item of the strip, or the place to add one.
internal class StripCell
{
    public Rectangle Bounds;
    public FormNode? Node;              // of an item; null for the place to add
}

public class ToolStripEditor : Control
{
    private FormDesignerView __view;
    private MenuInput __box = new MenuInput();
    private bool __typing;
    private List<int> __typingPath = new List<int>();
    private ContextMenu __menu = new ContextMenu();
    private StripCell? __rightCell;
    private ContextMenu __kinds = new ContextMenu();        // the kinds of item, under the plus
    private FormNode? __kindsStrip;
    private int __kindsIndex = -1;

    public ToolStripEditor(FormDesignerView view)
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
        for (int i = 0; i < FormDesignerView.ToolItemKinds.Length; i++)
        {
            string kind = FormDesignerView.ToolItemKinds[i];
            MenuItem entry = __kinds.Add(kind, () => { AddKind(kind); });
            entry.Icon = KindIcon(kind);
        }
    }

    private static IconKind KindIcon(string kind)
    {
        switch (kind)
        {
            case "Label": return IconKind.CtlLabel;
            case "ComboBox": return IconKind.CtlComboBox;
            case "TextBox": return IconKind.CtlTextBox;
            case "ProgressBar": return IconKind.CtlProgressBar;
            case "Separator": return IconKind.CtlSplitContainer;
            default: return IconKind.CtlButton;
        }
    }

    // The item of the kind is put where the menu of the plus was asked for.
    private void AddKind(string kind)
    {
        if (__kindsStrip != null)
        {
            FormNode? strip = __view.NodeByPath(__kindsPath);
            if (strip != null)
                __view.AddToolItem(strip, __kindsIndex, kind);
        }
    }

    private List<int> __kindsPath = new List<int>();

    // The menu of the kinds is shown at the point (of the editor): an item of the kind goes to the end of the strip, or before the item at `index`.
    public void ShowKinds(FormNode strip, int index, int x, int y)
    {
        List<int>? path = __view.PathTo(strip);
        if (path == null)
            return;

        __kindsStrip = strip;
        __kindsPath = path;
        __kindsIndex = index;
        __kinds.Show(this, x, y);
    }


    public TextBox Box => __box;
    public bool IsTyping => __typing;
    public string TypedText
    {
        get => __box.Text;
        set { __box.Text = value; }
    }

    ////////// ////////// ////////// ////////// //////////
    // What is shown

    // The node of the strip that is shown: the selected one, or the one that has the selected item; null when the selection is not in a strip.
    public FormNode? ShownStrip
    {
        get
        {
            FormNode? node = __view.Selected;
            if (node != null && node.TypeName == "ToolItem")
                node = node.Parent;

            return node != null && node.TypeName == "ToolStrip" ? node : null;
        }
    }

    private static List<FormNode> ItemsOf(FormNode strip)
    {
        List<FormNode> list = new List<FormNode>();
        for (int i = 0; i < strip.Children.Count; i++)
            if (strip.Children[i].TypeName == "ToolItem")
                list.Add(strip.Children[i]);

        return list;
    }

    private static string TextOf(FormNode node)
    {
        FormProperty? p = node.Property("text");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    private static bool Vertical(ToolStrip strip) => strip.Dock == System.Forms.Dock.Left || strip.Dock == System.Forms.Dock.Right;

    // All the cells: the items, and the place to add one at the end.
    private List<StripCell> Cells()
    {
        List<StripCell> cells = new List<StripCell>();
        FormNode? node = ShownStrip;
        LoadedForm? loaded = __view.Loaded;
        if (node == null || loaded == null || !__view.File!.IsValid)
            return cells;

        ToolStrip? strip = loaded.ControlOf(node) as ToolStrip;
        if (strip == null)
            return cells;

        Rectangle at = strip.AbsoluteBounds, mine = AbsoluteBounds;
        int ox = at.X - mine.X, oy = at.Y - mine.Y;
        List<FormNode> items = ItemsOf(node);
        int right = 0, bottom = 0;
        for (int i = 0; i < items.Count && i < strip.Count; i++)
        {
            Rectangle r = strip.ItemBounds(i);
            StripCell c = new StripCell();
            c.Node = items[i];
            c.Bounds = new Rectangle(ox + r.X, oy + r.Y, r.Width, r.Height);
            cells.Add(c);
            right = Math.Max(right, r.X + r.Width);
            bottom = Math.Max(bottom, r.Y + r.Height);
        }

        Theme t = Theme;
        int side = t.Px(22);
        StripCell add = new StripCell();
        if (Vertical(strip))
            add.Bounds = new Rectangle(ox + (strip.Width - side) / 2, oy + Math.Max(bottom, t.Px(6)) + t.Px(2), side, side);
        else
            add.Bounds = new Rectangle(ox + Math.Max(right, t.Px(6)) + t.Px(2), oy + (strip.Height - side) / 2, side, side);

        cells.Add(add);
        return cells;
    }

    private StripCell? CellAt(List<StripCell> cells, int x, int y)
    {
        for (int i = cells.Count - 1; i >= 0; i--)
        {
            Rectangle r = cells[i].Bounds;
            if (x >= r.X && y >= r.Y && x < r.Right && y < r.Bottom)
                return cells[i];
        }

        return null;
    }

    // The place of the item over the form (null when it is not shown).
    public Rectangle? BoundsOf(FormNode item)
    {
        List<StripCell> cells = Cells();
        for (int i = 0; i < cells.Count; i++)
            if (cells[i].Node == item)
                return cells[i].Bounds;

        return null;
    }

    // The place of the plus that adds an item.
    public Rectangle? SlotBounds
    {
        get
        {
            List<StripCell> cells = Cells();
            if (cells.Count == 0)
                return null;

            return cells[cells.Count - 1].Bounds;
        }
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
        List<StripCell> cells = Cells();
        if (cells.Count == 0)
            return;

        Theme t = Theme;
        FormNode? selected = __view.Selected;
        for (int i = 0; i < cells.Count; i++)
        {
            StripCell c = cells[i];
            Rectangle r = c.Bounds;
            if (c.Node == null)
            {
                // the plus
                Pen frame = new Pen(t.TextDisabled, 1);
                g.DrawRoundedRectangle(frame, r.X, r.Y, r.Width - 1, r.Height - 1, t.Radius);
                int cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, a = Math.Max(3, t.Px(5));
                Pen plus = new Pen(t.Accent, Math.Max(1, t.Px(2)));
                g.DrawLine(plus, cx - a, cy, cx + a, cy, false);
                g.DrawLine(plus, cx, cy - a, cx, cy + a, false);
                continue;
            }

            // every item has a thin frame, so the user sees what can be selected
            g.DrawRectangle(new Pen(Color.FromArgb(70, t.Border.R, t.Border.G, t.Border.B), 1), r.X, r.Y, r.Width - 1, r.Height - 1);
            if (c.Node == selected)
            {
                g.DrawRectangle(new Pen(Color.FromArgb(0, 120, 212), 2), r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // The text that is typed

    public void SelectionChanged()
    {
        if (__typing)
            Cancel();

        Invalidate();
    }

    // The text of the item is changed in its place.
    public void BeginEdit(FormNode item)
    {
        Rectangle? at = BoundsOf(item);
        List<int>? path = __view.PathTo(item);
        if (at == null || path == null || item.TypeName != "ToolItem")
            return;

        __typing = true;
        __typingPath = path;
        Theme t = Theme;
        __box.Text = TextOf(item);
        __box.SetBounds(at.Value.X, at.Value.Y, Math.Max(at.Value.Width, t.Px(110)), at.Value.Height);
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

    ////////// ////////// ////////// ////////// //////////
    // The mouse and the keys

    public override void OnMouseDown(MouseEvent e)
    {
        List<StripCell> cells = Cells();
        StripCell? c = CellAt(cells, e.X, e.Y);
        FormNode? strip = ShownStrip;
        if (c == null || strip == null)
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

        if (c.Node == null)
        {
            ShowKinds(strip, -1, c.Bounds.X, c.Bounds.Bottom);
            return;
        }

        __view.Select(c.Node);
        if (e.Clicks >= 2)
            BeginEdit(c.Node);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        FormNode? node = __view.Selected;
        FormNode? strip = ShownStrip;
        if (node == null || strip == null)
            return;

        ToolStrip? control = __view.Loaded == null ? null : __view.Loaded.ControlOf(strip) as ToolStrip;
        bool vertical = control != null && Vertical(control);
        bool item = node.TypeName == "ToolItem";
        switch (e.Key)
        {
            case Key.F2:
            case Key.Enter:
                if (item)
                    BeginEdit(node);
                else
                    __view.AddToolItem(strip, -1, "Button");

                e.Handled = true;
                break;

            case Key.Delete:
                if (item)
                    __view.DeleteNode(node);

                e.Handled = true;
                break;

            case Key.Insert:
                __view.AddToolItem(strip, item ? strip.Children.IndexOf(node) : -1, "Separator");
                e.Handled = true;
                break;

            case Key.Left:
            case Key.Up:
            case Key.Right:
            case Key.Down:
            {
                bool along = vertical ? (e.Key == Key.Up || e.Key == Key.Down) : (e.Key == Key.Left || e.Key == Key.Right);
                int delta = e.Key == Key.Left || e.Key == Key.Up ? -1 : 1;
                if (along && item)
                {
                    if (e.Control)
                        __view.SwapWithSibling(node, delta);
                    else
                        Neighbour(node, delta);
                }
                else if (along && !item)
                {
                    List<FormNode> items = ItemsOf(node);
                    if (items.Count > 0)
                        __view.Select(delta > 0 ? items[0] : items[items.Count - 1]);
                }

                e.Handled = along;
                break;
            }
        }
    }

    // The item before or after becomes the selected one (after the last, the strip is the selected one).
    private void Neighbour(FormNode node, int delta)
    {
        if (node.Parent == null)
            return;

        List<FormNode> items = ItemsOf(node.Parent);
        int at = items.IndexOf(node) + delta;
        if (at >= 0 && at < items.Count)
            __view.Select(items[at]);
        else
            __view.Select(node.Parent);
    }

    ////////// ////////// ////////// ////////// //////////
    // The menu of the right button

    private void FillMenu()
    {
        __menu.Items.Clear();
        FormNode? strip = ShownStrip;
        StripCell? c = __rightCell;
        if (strip == null)
            return;

        FormNode? node = c == null ? null : c.Node;
        if (node != null)
        {
            __menu.Add("Edit Text", () => { BeginEdit(node); });
            __menu.Add("Insert Button Before", () => { __view.AddToolItem(strip, strip.Children.IndexOf(node), "Button"); });
            __menu.Add("Insert Separator Before", () => { __view.AddToolItem(strip, strip.Children.IndexOf(node), "Separator"); });
            __menu.AddSeparator();
            __menu.Add("Move Left", () => { __view.SwapWithSibling(node, -1); });
            __menu.Add("Move Right", () => { __view.SwapWithSibling(node, 1); });
            __menu.AddSeparator();
            __menu.Add("Delete", () => { __view.DeleteNode(node); });
            return;
        }

        for (int i = 0; i < FormDesignerView.ToolItemKinds.Length; i++)
        {
            string kind = FormDesignerView.ToolItemKinds[i];
            MenuItem entry = __menu.Add("Add " + kind, () => { __view.AddToolItem(strip, -1, kind); });
            entry.Icon = KindIcon(kind);
        }
    }
}
