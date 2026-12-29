/*
 *  April.Ide.Designer.dll
 *
 *  TabEditor: the pages of a tab control are edited on the tabs, as the items of a tool strip are (ToolStripEditor). While a tab control, or one of its pages (the nodes TabPage
 *  in it), is selected, the editor lies over the strip of the tabs: a click on a tab selects its page (and shows it), a double click or F2 types the title, and the plus after the
 *  last tab adds a page. The controls of a page are put on the page itself, as on any container.
 *
 *  Keys: Left Right move, Ctrl with them moves the page, F2 or Enter types the title, Delete removes the page, Insert puts a page before it. The right button has the menu.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class TabEditor : Control
{
    private FormDesignerView __view;
    private MenuInput __box = new MenuInput();
    private bool __typing;
    private List<int> __typingPath = new List<int>();
    private ContextMenu __menu = new ContextMenu();
    private FormNode? __rightNode;

    public TabEditor(FormDesignerView view)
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

    // The node of the tab control that is shown: the selected one, or the one that has the selected page.
    public FormNode? ShownTabs
    {
        get
        {
            FormNode? node = __view.Selected;
            if (node != null && node.TypeName == "TabPage")
                node = node.Parent;

            return node != null && node.TypeName == "TabControl" ? node : null;
        }
    }

    private static List<FormNode> PagesOf(FormNode tabs)
    {
        List<FormNode> list = new List<FormNode>();
        for (int i = 0; i < tabs.Children.Count; i++)
            if (tabs.Children[i].TypeName == "TabPage")
                list.Add(tabs.Children[i]);

        return list;
    }

    private static string TextOf(FormNode node)
    {
        FormProperty? p = node.Property("text");
        return p == null ? "" : FormKnown.Unquote(p.Value.Source);
    }

    // The places of the tabs and the plus, over the form.
    private List<Rectangle> Places(out List<FormNode> nodes, out Rectangle slot)
    {
        List<Rectangle> places = new List<Rectangle>();
        nodes = new List<FormNode>();
        slot = new Rectangle(0, 0, 0, 0);
        FormNode? node = ShownTabs;
        LoadedForm? loaded = __view.Loaded;
        if (node == null || loaded == null || !__view.File!.IsValid)
            return places;

        TabControl? tabs = loaded.ControlOf(node) as TabControl;
        if (tabs == null)
            return places;

        Rectangle at = tabs.AbsoluteBounds, mine = AbsoluteBounds;
        int ox = at.X - mine.X, oy = at.Y - mine.Y;
        List<FormNode> pages = PagesOf(node);
        int right = 0;
        for (int i = 0; i < pages.Count && i < tabs.PageCount; i++)
        {
            Rectangle r = tabs.TabBounds(i);
            places.Add(new Rectangle(ox + r.X, oy + r.Y, r.Width, r.Height));
            nodes.Add(pages[i]);
            right = r.X + r.Width;
        }

        int side = Math.Max(Theme.Px(16), tabs.StripHeight - Theme.Px(4));
        slot = new Rectangle(ox + right + Theme.Px(4), oy + (tabs.StripHeight - side) / 2, side, side);
        if (places.Count == 0)
            places.Add(new Rectangle(0, 0, 0, 0));

        return places;
    }

    public Rectangle? BoundsOf(FormNode page)
    {
        List<FormNode> nodes;
        Rectangle slot;
        List<Rectangle> places = Places(out nodes, out slot);
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i] == page)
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

    // What is at the point: 0 nothing, -1 the plus, n + 1 the tab n.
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

    public override Control? HitTest(int x, int y)
    {
        Control? hit = base.HitTest(x, y);
        if (hit != null && hit != this)
            return hit;

        if (hit == null)
            return null;

        return Pick(x, y) != 0 ? this : null;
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
        int cx = slot.X + slot.Width / 2, cy = slot.Y + slot.Height / 2, a = Math.Max(3, t.Px(4));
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

    // The title of the page is changed in its tab.
    public void BeginEdit(FormNode page)
    {
        Rectangle? at = BoundsOf(page);
        List<int>? path = __view.PathTo(page);
        if (at == null || path == null)
            return;

        __typing = true;
        __typingPath = path;
        __box.Text = TextOf(page);
        __box.SetBounds(at.Value.X, at.Value.Y, Math.Max(at.Value.Width, Theme.Px(100)), at.Value.Height);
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
        FormNode? tabs = ShownTabs;
        List<FormNode> nodes;
        Rectangle slot;
        Places(out nodes, out slot);
        int hit = Pick(e.X, e.Y);
        if (hit == 0 || tabs == null)
            return;

        if (hit < 0)
        {
            if (e.Button == MouseButton.Left)
                __view.AddTabPage(tabs, -1);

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
        FormNode? tabs = ShownTabs;
        if (node == null || tabs == null)
            return;

        bool page = node.TypeName == "TabPage";
        switch (e.Key)
        {
            case Key.F2:
            case Key.Enter:
                if (page)
                    BeginEdit(node);
                else
                    __view.AddTabPage(tabs, -1);

                e.Handled = true;
                break;

            case Key.Delete:
                if (page)
                    __view.DeleteNode(node);

                e.Handled = true;
                break;

            case Key.Insert:
                __view.AddTabPage(tabs, page ? tabs.Children.IndexOf(node) : -1);
                e.Handled = true;
                break;

            case Key.Left:
            case Key.Right:
            {
                int delta = e.Key == Key.Left ? -1 : 1;
                if (page)
                {
                    if (e.Control)
                        __view.SwapWithSibling(node, delta);
                    else
                        Neighbour(node, delta);
                }
                else
                {
                    List<FormNode> pages = PagesOf(node);
                    if (pages.Count > 0)
                        __view.Select(delta > 0 ? pages[0] : pages[pages.Count - 1]);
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

        List<FormNode> pages = PagesOf(node.Parent);
        int at = pages.IndexOf(node) + delta;
        if (at >= 0 && at < pages.Count)
            __view.Select(pages[at]);
        else
            __view.Select(node.Parent);
    }

    private void FillMenu()
    {
        __menu.Items.Clear();
        FormNode? tabs = ShownTabs;
        FormNode? node = __rightNode;
        if (tabs == null)
            return;

        if (node != null && node.TypeName == "TabPage")
        {
            __menu.Add("Edit Title", () => { BeginEdit(node); });
            __menu.Add("Insert Page Before", () => { __view.AddTabPage(tabs, tabs.Children.IndexOf(node)); });
            __menu.AddSeparator();
            __menu.Add("Move Left", () => { __view.SwapWithSibling(node, -1); });
            __menu.Add("Move Right", () => { __view.SwapWithSibling(node, 1); });
            __menu.AddSeparator();
            __menu.Add("Delete", () => { __view.DeleteNode(node); });
            return;
        }

        __menu.Add("Add Page", () => { __view.AddTabPage(tabs, -1); });
    }
}
