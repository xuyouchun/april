/*
 *  System.Forms.dll
 *
 *  TreeView: nodes that have nodes, shown as rows (an expanded node shows its nodes below it). Keys: Up, Down, Home, End, PageUp, PageDown, Right (expand, then go to the
 *  first child), Left (collapse, then go to the parent), Enter (activates). A click on the arrow expands or collapses, a double click activates.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class TreeNode
{
    private List<TreeNode> __nodes = new List<TreeNode>();
    private TreeNode? __parent;
    private TreeView? __tree;
    private bool __expanded;
    private string __text;

    public object? Tag;
    private int __icon = -1;

    // The icon before the text (none by default). A folder shows the open one when it is expanded.
    public bool HasIcon => __icon >= 0 || Picture(false) != null || Picture(true) != null;

    private int __image = -1, __openImage = -1;
    private string __imageKey = "", __openImageKey = "";

    // The picture of the ImageList of the tree (by position, or by the key when it is not empty); it is used instead of Icon.
    public int ImageIndex
    {
        get => __image;
        set { __image = value; Changed(); }
    }

    public string ImageKey
    {
        get => __imageKey;
        set { __imageKey = value == null ? "" : value; Changed(); }
    }

    // The picture while the node is expanded (the one of ImageIndex when there is none).
    public int ExpandedImageIndex
    {
        get => __openImage;
        set { __openImage = value; Changed(); }
    }

    public string ExpandedImageKey
    {
        get => __openImageKey;
        set { __openImageKey = value == null ? "" : value; Changed(); }
    }

    internal Bitmap? Picture(bool expanded)
    {
        if (__tree == null || __tree.ImageList == null)
            return null;

        if (expanded && (__openImage >= 0 || __openImageKey.Length > 0))
        {
            Bitmap? open = __tree.ImageList.Find(__openImage, __openImageKey);
            if (open != null)
                return open;
        }

        return __tree.ImageList.Find(__image, __imageKey);
    }

    public IconKind Icon
    {
        get => (IconKind)__icon;
        set { __icon = (int)value; Changed(); }
    }

    public TreeNode(string text)
    {
        __text = text;
    }

    public TreeNode(string text, object? tag) : this(text)
    {
        Tag = tag;
    }

    public string Text
    {
        get => __text;
        set { __text = value; Changed(); }
    }

    private bool __bold;

    // The text is bold (the startup project of a solution).
    public bool Bold
    {
        get => __bold;
        set { __bold = value; Changed(); }
    }

    public TreeNode? Parent => __parent;
    public int Count => __nodes.Count;
    public TreeNode this[int index] => __nodes[index];

    internal TreeView? Tree
    {
        get => __tree;
        set
        {
            __tree = value;
            for (int i = 0; i < __nodes.Count; i++)
                __nodes[i].Tree = value;
        }
    }

    public int Depth
    {
        get
        {
            int d = 0;
            TreeNode? p = __parent;
            while (p != null && p.__parent != null)
            {
                d++;
                p = p.__parent;
            }

            return d;
        }
    }

    public TreeNode Add(TreeNode node)
    {
        if (node.__parent != null)
            node.__parent.Remove(node);

        node.__parent = this;
        node.Tree = __tree;
        __nodes.Add(node);
        Changed();
        return node;
    }

    public TreeNode Add(string text) => Add(new TreeNode(text));

    public void Remove(TreeNode node)
    {
        if (__nodes.Remove(node))
        {
            node.__parent = null;
            node.Tree = null;
            Changed();
        }
    }

    public void Clear()
    {
        while (__nodes.Count > 0)
            Remove(__nodes[__nodes.Count - 1]);
    }

    public int IndexOf(TreeNode node) => __nodes.IndexOf(node);

    public bool Expanded
    {
        get => __expanded;
        set
        {
            if (__expanded != value)
            {
                __expanded = value;
                if (__tree != null)
                    __tree.NodeExpandedChanged(this);

                Changed();
            }
        }
    }

    public void Expand() { Expanded = true; }
    public void Collapse() { Expanded = false; }

    private void Changed()
    {
        if (__tree != null)
            __tree.NodesChanged();
    }
}

public class TreeView : RowsControl
{
    public override IconKind DefaultIcon => IconKind.CtlTreeView;

    private TreeNode __root = new TreeNode("");
    private ImageList? __images;
    private List<TreeNode> __rows = new List<TreeNode>();
    private bool __rowsDirty = true;
    private TreeNode? __selected;

    // The pictures of the nodes (TreeNode.ImageIndex / ImageKey); a node without one of them has its Icon.
    public ImageList? ImageList
    {
        get => __images;
        set { __images = value; RefreshRows(); }
    }

    public event Action SelectionChanged;
    public event Action<TreeNode> NodeActivated;
    public event Action<TreeNode> NodeExpanded;
    public event Action<TreeNode> NodeCollapsed;

    public TreeView()
    {
        __root.Tree = this;
        __root.Expanded = true;
    }

    // The node that has the top level nodes (it is not shown).
    public TreeNode Nodes => __root;

    internal void NodesChanged()
    {
        __rowsDirty = true;
        if (__selected != null && !IsReachable(__selected))
            __selected = null;

        RefreshRows();
    }

    internal void NodeExpandedChanged(TreeNode node)
    {
        if (node.Expanded && NodeExpanded != null)
            NodeExpanded(node);
        else if (!node.Expanded && NodeCollapsed != null)
            NodeCollapsed(node);
    }

    // Is the node in the tree and under expanded nodes?
    private bool IsReachable(TreeNode node)
    {
        TreeNode? p = node.Parent;
        while (p != null)
        {
            if (p != __root && !p.Expanded)
                return false;

            p = p.Parent;
        }

        return node.Tree == this;
    }

    private void Rebuild()
    {
        if (!__rowsDirty)
            return;

        __rows.Clear();
        AddRows(__root);
        __rowsDirty = false;
        __contentWidth = -1;
    }

    private int __contentWidth = -1;

    // The width of the widest row: the indent, the arrow, the icon and the text (kept until the rows change).
    public override int ContentWidth
    {
        get
        {
            Rebuild();
            if (__contentWidth < 0)
            {
                Theme t = Theme;
                Font f = Font;
                int w = 0;
                for (int i = 0; i < __rows.Count; i++)
                {
                    TreeNode n = __rows[i];
                    int x = t.Px(4) + n.Depth * Indent + Indent + t.Px(2) + (n.HasIcon ? Icons.RowSize(t) + t.Px(5) : 0);
                    w = Math.Max(w, x + (n.Bold ? BoldFont(f) : f).MeasureWidth(n.Text) + t.Px(8));
                }

                __contentWidth = w;
            }

            return __contentWidth;
        }
    }

    private void AddRows(TreeNode parent)
    {
        for (int i = 0; i < parent.Count; i++)
        {
            TreeNode n = parent[i];
            __rows.Add(n);
            if (n.Expanded)
                AddRows(n);
        }
    }

    public override int RowCount
    {
        get
        {
            Rebuild();
            return __rows.Count;
        }
    }

    public TreeNode? SelectedNode
    {
        get => __selected;
        set
        {
            if (value != __selected)
            {
                // The parents of the node are opened so that it is seen.
                TreeNode? p = value != null ? value.Parent : null;
                while (p != null && p != __root)
                {
                    p.Expanded = true;
                    p = p.Parent;
                }

                __selected = value;
                Rebuild();
                if (value != null)
                    EnsureVisible(__rows.IndexOf(value));

                Invalidate();
                if (SelectionChanged != null)
                    SelectionChanged();
            }
        }
    }

    private int Indent => Theme.Px(16);

    public override void DrawRow(Graphics g, int index, Rectangle r)
    {
        Rebuild();
        TreeNode n = __rows[index];
        Theme t = Theme;
        Font f = Font;
        bool selected = n == __selected;

        if (selected)
            g.FillRectangle(Focused ? t.Selection : t.SelectionInactive, r.X, r.Y, r.Width, r.Height);

        int x = r.X + t.Px(4) + n.Depth * Indent;
        Color fore = selected ? t.SelectionText : (Enabled ? ForeColor : t.TextDisabled);

        if (n.Count > 0)
        {
            Pen pen = new Pen(selected ? t.SelectionText : t.TextDisabled, Math.Max(1, t.Px(1)));
            int cx = x + Indent / 2, cy = r.Y + r.Height / 2, s = Math.Max(3, t.Px(3));
            if (n.Expanded)
            {
                g.DrawLine(pen, cx - s, cy - s / 2, cx, cy + s / 2, true);
                g.DrawLine(pen, cx, cy + s / 2, cx + s, cy - s / 2, true);
            }
            else
            {
                g.DrawLine(pen, cx - s / 2, cy - s, cx + s / 2, cy, true);
                g.DrawLine(pen, cx + s / 2, cy, cx - s / 2, cy + s, true);
            }
        }

        int textX = x + Indent + t.Px(2);
        Bitmap? picture = n.Picture(n.Expanded);
        if (picture != null)
        {
            int size = Math.Min(Icons.RowSize(t), r.Height - 2);
            g.DrawImage(picture, new Rectangle(textX, r.Y + (r.Height - size) / 2, size, size), true);
            textX += size + t.Px(5);
        }
        else if (n.HasIcon)
        {
            int size = Math.Min(Icons.RowSize(t), r.Height - 2);
            IconKind kind = n.Icon;
            if (kind == IconKind.Folder && n.Expanded)
                kind = IconKind.FolderOpen;

            Icons.Draw(g, kind, textX, r.Y + (r.Height - size) / 2, size, fore);
            textX += size + t.Px(5);
        }

        if (n.Bold)
            f = BoldFont(f);

        g.DrawString(n.Text, f, fore, textX, r.Y + (r.Height - f.Height) / 2);
    }

    private Font? __bold;
    private Font? __boldOf;

    // The bold font of the same family and size (kept).
    private Font BoldFont(Font f)
    {
        if (f.Bold)
            return f;

        if (__bold == null || __boldOf != f)
        {
            __bold = new Font(f.Family, f.Size, true, f.Italic);
            __boldOf = f;
        }

        return __bold;
    }

    // A node is activated (a double click, Enter): the event; the controls that derive can do more.
    protected virtual void ActivateNode(TreeNode node)
    {
        if (NodeActivated != null)
            NodeActivated(node);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left && e.Button != MouseButton.Right)
            return;

        int row = RowAt(e.Y);
        if (row < 0)
            return;

        Rebuild();
        TreeNode n = __rows[row];

        // The right button selects the node that its menu is about.
        if (e.Button == MouseButton.Right)
        {
            SelectedNode = n;
            return;
        }

        int arrowLeft = Theme.Px(4) + n.Depth * Indent;

        int mouseX = e.X + ScrollX;
        if (n.Count > 0 && mouseX >= arrowLeft && mouseX < arrowLeft + Indent)
        {
            n.Expanded = !n.Expanded;
            return;
        }

        SelectedNode = n;

        if (e.Clicks >= 2)
        {
            if (n.Count > 0)
                n.Expanded = !n.Expanded;

            ActivateNode(n);
        }
    }

    public override string? GetCopyText() => __selected == null ? null : __selected.Text;

    public override void OnKeyDown(KeyEvent e)
    {
        Rebuild();
        int n = __rows.Count;
        if (n == 0)
            return;

        int cur = __selected != null ? __rows.IndexOf(__selected) : -1;

        switch (e.Key)
        {
            case Key.Up: SelectedNode = __rows[Math.Max(0, cur - 1)]; break;
            case Key.Down: SelectedNode = __rows[Math.Min(n - 1, cur + 1)]; break;
            case Key.PageUp: SelectedNode = __rows[Math.Max(0, cur - PageRows)]; break;
            case Key.PageDown: SelectedNode = __rows[Math.Min(n - 1, cur + PageRows)]; break;
            case Key.Home: SelectedNode = __rows[0]; break;
            case Key.End: SelectedNode = __rows[n - 1]; break;
            case Key.Right:
                if (__selected != null && __selected.Count > 0)
                {
                    if (!__selected.Expanded)
                        __selected.Expanded = true;
                    else
                        SelectedNode = __selected[0];
                }
                break;
            case Key.Left:
                if (__selected != null)
                {
                    if (__selected.Expanded && __selected.Count > 0)
                        __selected.Expanded = false;
                    else if (__selected.Parent != null && __selected.Parent != __root)
                        SelectedNode = __selected.Parent;
                }
                break;
            case Key.Enter:
                if (__selected != null)
                    ActivateNode(__selected);
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
