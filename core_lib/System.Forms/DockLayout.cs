/*
 *  System.Forms.dll
 *
 *  DockLayout: the model of a docking layout (no controls of its own): a tree of splits (DockSplitNode: panels side by side or one over the other, with weights)
 *  and groups (DockGroupNode: the tool windows that share a place, as tabs). One group is the document group, that holds the control of the documents (it cannot be
 *  removed). The operations (dock a panel by a group or at an edge of the layout, hide, show again where it was) keep the tree clean: no empty group, no split
 *  with one child, no split in a split of the same orientation. The layout is written to a text and read again (Serialize, Restore).
 *  DockHost shows a layout.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Text;

// Where a panel goes by a group: over the panels of the group (Center, one more tab) or beside it.
public enum DockPosition : int
{
    Center = 0,
    Left,
    Right,
    Top,
    Bottom,
}

// The edges of the layout.
public enum DockSide : int
{
    Left = 0,
    Right,
    Top,
    Bottom,
}

public abstract class DockNode
{
    internal DockSplitNode? __parent;

    public DockSplitNode? Parent => __parent;
}

// Children side by side (Orientation.Vertical: the dividers are vertical) or one over the other; the weights say how the space is shared.
public class DockSplitNode : DockNode
{
    public Orientation Orientation;
    public List<DockNode> Children = new List<DockNode>();
    public List<float> Weights = new List<float>();

    public DockSplitNode(Orientation orientation)
    {
        Orientation = orientation;
    }

    internal void Insert(int index, DockNode child, float weight)
    {
        child.__parent = this;
        Children.Insert(index, child);
        Weights.Insert(index, weight);
    }

    internal void RemoveAt(int index)
    {
        Children[index].__parent = null;
        Children.RemoveAt(index);
        Weights.RemoveAt(index);
    }

    internal void Replace(int index, DockNode child)
    {
        Children[index].__parent = null;
        Children[index] = child;
        child.__parent = this;
    }

    public int IndexOf(DockNode child) => Children.IndexOf(child);

    public void Normalize()
    {
        float sum = 0;
        for (int i = 0; i < Weights.Count; i++)
            sum += Weights[i];

        if (sum <= 0)
        {
            for (int i = 0; i < Weights.Count; i++)
                Weights[i] = 1.0f / Weights.Count;
            return;
        }

        for (int i = 0; i < Weights.Count; i++)
            Weights[i] = Weights[i] / sum;
    }
}

// The tool windows of a place: the active one is shown. The document group has the control of the documents instead.
public class DockGroupNode : DockNode
{
    public List<DockPanel> Panels = new List<DockPanel>();
    public int Active;
    public bool IsDocument;
    public Control? Document;

    public DockPanel? ActivePanel => Active >= 0 && Active < Panels.Count ? Panels[Active] : null;

    // Set when the group is the content of a floating window.
    public DockFloat? Float;
}

// A group of panels in a window of its own. Bounds: the client area on the screen (device pixels).
public class DockFloat
{
    public DockGroupNode Group = new DockGroupNode();
    public Rectangle Bounds;

    public DockFloat()
    {
        Group.Float = this;
    }
}

public class DockLayout
{
    private DockNode __root;
    private DockGroupNode __documents;
    private List<DockPanel> __hidden = new List<DockPanel>();
    private List<DockPanel> __auto = new List<DockPanel>();
    private List<DockFloat> __floats = new List<DockFloat>();

    // The layout has changed (the host shows it again).
    public event Action Changed;

    // A layout with only the document group; `document` is the control of the documents.
    public DockLayout(Control document)
    {
        __documents = new DockGroupNode();
        __documents.IsDocument = true;
        __documents.Document = document;
        __root = __documents;
    }

    public DockNode Root => __root;
    public DockGroupNode Documents => __documents;
    public List<DockPanel> Hidden => __hidden;

    // The panels that are auto-hidden: each is a tab in the strip at an edge of the host (the panel comes out when the pointer is on the tab).
    public List<DockPanel> AutoHidden => __auto;

    public bool IsAutoHidden(DockPanel panel) => __auto.IndexOf(panel) >= 0;

    // The floating windows.
    public List<DockFloat> Floats => __floats;

    public DockFloat? FloatOf(DockPanel panel)
    {
        for (int i = 0; i < __floats.Count; i++)
            if (__floats[i].Group.Panels.IndexOf(panel) >= 0)
                return __floats[i];

        return null;
    }

    public bool IsFloating(DockPanel panel) => FloatOf(panel) != null;

    // The groups of documents that are in the tree (the first is not always the one of Documents).
    public List<DockGroupNode> DocumentGroups()
    {
        List<DockGroupNode> list = new List<DockGroupNode>();
        List<DockGroupNode> all = Groups();
        for (int i = 0; i < all.Count; i++)
            if (all[i].IsDocument)
                list.Add(all[i]);

        return list;
    }

    // The auto-hidden panels of one edge, in the order of the strip.
    public List<DockPanel> AutoHiddenAt(DockSide side)
    {
        List<DockPanel> list = new List<DockPanel>();
        for (int i = 0; i < __auto.Count; i++)
            if (__auto[i].__autoSide == side)
                list.Add(__auto[i]);

        return list;
    }

    private void RaiseChanged()
    {
        if (Changed != null)
            Changed();
    }

    ////////// ////////// ////////// ////////// //////////
    // Search

    // The group that has the panel (null when it is hidden or not in the layout).
    public DockGroupNode? GroupOf(DockPanel panel)
    {
        return Find(__root, panel);
    }

    private static DockGroupNode? Find(DockNode node, DockPanel panel)
    {
        DockGroupNode? g = node as DockGroupNode;
        if (g != null)
            return g.Panels.IndexOf(panel) >= 0 ? g : null;

        DockSplitNode s = (DockSplitNode)node;
        for (int i = 0; i < s.Children.Count; i++)
        {
            DockGroupNode? r = Find(s.Children[i], panel);
            if (r != null)
                return r;
        }

        return null;
    }

    // In a group, auto-hidden or floating (it is not hidden).
    public bool IsShown(DockPanel panel) => GroupOf(panel) != null || IsAutoHidden(panel) || IsFloating(panel);

    // All the groups, in the order of the tree.
    public List<DockGroupNode> Groups()
    {
        List<DockGroupNode> list = new List<DockGroupNode>();
        Collect(__root, list);
        return list;
    }

    private static void Collect(DockNode node, List<DockGroupNode> list)
    {
        DockGroupNode? g = node as DockGroupNode;
        if (g != null)
        {
            list.Add(g);
            return;
        }

        DockSplitNode s = (DockSplitNode)node;
        for (int i = 0; i < s.Children.Count; i++)
            Collect(s.Children[i], list);
    }

    ////////// ////////// ////////// ////////// //////////
    // Changes

    // Takes the panel out of its group (a group that is left empty goes, and what that makes useless).
    private void Detach(DockPanel panel)
    {
        __hidden.Remove(panel);
        __auto.Remove(panel);

        DockFloat? fl = FloatOf(panel);
        if (fl != null)
        {
            int fat = fl.Group.Panels.IndexOf(panel);
            fl.Group.Panels.RemoveAt(fat);
            if (fl.Group.Panels.Count == 0)
                __floats.Remove(fl);
            else if (fl.Group.Active >= fl.Group.Panels.Count)
                fl.Group.Active = fl.Group.Panels.Count - 1;
            else if (fat < fl.Group.Active)
                fl.Group.Active--;

            return;
        }

        DockGroupNode? g = GroupOf(panel);
        if (g == null)
            return;

        int at = g.Panels.IndexOf(panel);
        g.Panels.RemoveAt(at);
        if (g.Active >= g.Panels.Count)
            g.Active = g.Panels.Count - 1;
        else if (at < g.Active)
            g.Active--;

        if (g.Panels.Count == 0 && !g.IsDocument)
            RemoveNode(g);
    }

    // Takes a node out of the tree and cleans up.
    private void RemoveNode(DockNode node)
    {
        DockSplitNode? parent = node.__parent;
        if (parent == null)
            return;

        int at = parent.IndexOf(node);
        parent.RemoveAt(at);
        Clean(parent);
    }

    // A split with no child goes, with one child is replaced by it, with a child of its orientation takes the children of it.
    private void Clean(DockSplitNode split)
    {
        for (int i = split.Children.Count - 1; i >= 0; i--)
        {
            DockSplitNode? inner = split.Children[i] as DockSplitNode;
            if (inner != null && inner.Orientation == split.Orientation)
            {
                float w = split.Weights[i];
                split.RemoveAt(i);
                for (int k = 0; k < inner.Children.Count; k++)
                {
                    DockNode c = inner.Children[k];
                    float cw = inner.Weights[k] * w;
                    c.__parent = null;
                    split.Insert(i + k, c, cw);
                }
            }
        }

        DockSplitNode? up = split.__parent;

        if (split.Children.Count == 0)
        {
            if (up != null)
            {
                int at = up.IndexOf(split);
                up.RemoveAt(at);
                Clean(up);
            }

            return;
        }

        if (split.Children.Count == 1)
        {
            DockNode only = split.Children[0];
            split.Children[0].__parent = null;
            split.Children.Clear();
            split.Weights.Clear();

            if (up == null)
            {
                __root = only;
                only.__parent = null;
            }
            else
            {
                int at = up.IndexOf(split);
                up.Replace(at, only);
                Clean(up);
            }

            return;
        }

        split.Normalize();

        // A split that was made a child of its orientation by the change above.
        if (up != null && up.Orientation == split.Orientation)
            Clean(up);
    }

    // The panel goes by the group `target`: Center joins the tabs; the other positions split the place of the group (the new group takes `weight` of it).
    public void Dock(DockPanel panel, DockGroupNode target, DockPosition position, float weight)
    {
        // A group that is moved onto itself has nothing to do.
        DockGroupNode? current = GroupOf(panel);
        if (current == target && (position == DockPosition.Center || current.Panels.Count == 1))
            return;

        // The group of a floating window takes tabs only.
        DockFloat? mine = FloatOf(panel);
        if (target.Float != null && (position != DockPosition.Center || (mine != null && mine.Group == target)))
            return;

        Detach(panel);

        if (position == DockPosition.Center)
        {
            if (target.IsDocument)
            {
                AddToEdge(panel, DockSide.Bottom, weight);
                return;
            }

            target.Panels.Add(panel);
            target.Active = target.Panels.Count - 1;
            RaiseChanged();
            return;
        }

        DockGroupNode g = new DockGroupNode();
        g.Panels.Add(panel);
        InsertBeside(target, g, position, weight);
        RaiseChanged();
    }

    // The group g is put beside the group target (the new one takes `weight` of the place).
    private void InsertBeside(DockGroupNode target, DockGroupNode g, DockPosition position, float weight)
    {
        Orientation o = position == DockPosition.Left || position == DockPosition.Right ? Orientation.Vertical : Orientation.Horizontal;
        bool before = position == DockPosition.Left || position == DockPosition.Top;

        DockSplitNode? parent = target.__parent;
        if (parent != null && parent.Orientation == o)
        {
            int at = parent.IndexOf(target);
            float w = parent.Weights[at];
            float mine = w * weight;
            parent.Weights[at] = w - mine;
            parent.Insert(before ? at : at + 1, g, mine);
        }
        else
        {
            DockSplitNode s = new DockSplitNode(o);
            if (parent == null)
            {
                __root = s;
            }
            else
            {
                int at = parent.IndexOf(target);
                parent.Replace(at, s);
            }

            target.__parent = null;
            if (before)
            {
                s.Insert(0, g, weight);
                s.Insert(1, target, 1.0f - weight);
            }
            else
            {
                s.Insert(0, target, 1.0f - weight);
                s.Insert(1, g, weight);
            }
        }
    }

    // A new group of documents beside a group of documents: `document` is the control of it. Returns the group.
    public DockGroupNode SplitDocument(DockGroupNode target, DockPosition position, Control document, float weight)
    {
        DockGroupNode g = new DockGroupNode();
        g.IsDocument = true;
        g.Document = document;
        InsertBeside(target, g, position, weight);
        RaiseChanged();
        return g;
    }

    // A group of documents that has no document any more goes (the first group stays).
    public void RemoveDocumentGroup(DockGroupNode g)
    {
        if (!g.IsDocument || g == __documents || g.__parent == null)
            return;

        RemoveNode(g);
        RaiseChanged();
    }

    // The panel gets a place at an edge of the whole layout.
    public void AddToEdge(DockPanel panel, DockSide side, float weight)
    {
        Detach(panel);

        DockGroupNode g = new DockGroupNode();
        g.Panels.Add(panel);

        Orientation o = side == DockSide.Left || side == DockSide.Right ? Orientation.Vertical : Orientation.Horizontal;
        bool before = side == DockSide.Left || side == DockSide.Top;

        DockSplitNode? root = __root as DockSplitNode;
        if (root != null && root.Orientation == o)
        {
            float mine = weight;
            for (int i = 0; i < root.Weights.Count; i++)
                root.Weights[i] = root.Weights[i] * (1.0f - mine);

            root.Insert(before ? 0 : root.Children.Count, g, mine);
        }
        else
        {
            DockSplitNode s = new DockSplitNode(o);
            DockNode old = __root;
            old.__parent = null;
            __root = s;
            if (before)
            {
                s.Insert(0, g, weight);
                s.Insert(1, old, 1.0f - weight);
            }
            else
            {
                s.Insert(0, old, 1.0f - weight);
                s.Insert(1, g, weight);
            }
        }

        RaiseChanged();
    }

    // The panel is not shown any more; it is remembered, to come back where it was.
    public void Hide(DockPanel panel)
    {
        // An auto-hidden or floating panel was remembered when it went away.
        if (__auto.Remove(panel) || IsFloating(panel))
        {
            Detach(panel);
            __hidden.Add(panel);
            RaiseChanged();
            return;
        }

        DockGroupNode? g = GroupOf(panel);
        if (g == null)
            return;

        panel.__lastNeighbor = null;
        for (int i = 0; i < g.Panels.Count; i++)
        {
            if (g.Panels[i] != panel)
            {
                panel.__lastNeighbor = g.Panels[i];
                break;
            }
        }

        panel.__lastSide = SideOf(g);
        panel.__lastWeight = WeightOf(g);

        Detach(panel);
        __hidden.Add(panel);
        RaiseChanged();
    }

    // Shows a hidden panel where it was: with a panel that it shared a group with, else at the edge that it was at.
    public void Show(DockPanel panel)
    {
        if (IsShown(panel))
            return;

        Place(panel);
    }

    // The panel goes to the strip at the edge that it is at: all the panels of its group (the group is what the pin hides).
    public void AutoHide(DockPanel panel)
    {
        DockGroupNode? g = GroupOf(panel);
        if (g == null || g.IsDocument)
            return;

        DockSide side = SideOf(g);
        float weight = WeightOf(g);
        List<DockPanel> panels = new List<DockPanel>();
        for (int i = 0; i < g.Panels.Count; i++)
            panels.Add(g.Panels[i]);

        int active = g.Active;

        Remember(panels, side, weight);
        for (int i = 0; i < panels.Count; i++)
            panels[i].__autoSide = side;

        // The active one is the first of the strip tabs of the group, so that it is the one that comes out first.
        for (int i = 0; i < panels.Count; i++)
        {
            DockPanel p = panels[(active + i) % panels.Count];
            Detach(p);
            __auto.Add(p);
        }

        RaiseChanged();
    }

    // The panels of a group go away together: each remembers another of them and the edge, to come back.
    private static void Remember(List<DockPanel> panels, DockSide side, float weight)
    {
        for (int i = 0; i < panels.Count; i++)
        {
            DockPanel p = panels[i];
            p.__lastNeighbor = null;
            for (int k = 0; k < panels.Count; k++)
            {
                if (panels[k] != p)
                {
                    p.__lastNeighbor = panels[k];
                    break;
                }
            }

            p.__lastSide = side;
            p.__lastWeight = weight;
        }
    }

    // The panel goes into a window of its own (bounds: the client area on the screen). wholeGroup: the other panels of its group go with it.
    public void Float(DockPanel panel, Rectangle bounds, bool wholeGroup)
    {
        DockGroupNode? g = GroupOf(panel);
        if (g != null && g.IsDocument)
            return;

        List<DockPanel> panels = new List<DockPanel>();
        if (g != null && wholeGroup)
        {
            for (int i = 0; i < g.Panels.Count; i++)
                panels.Add(g.Panels[(g.Active + i) % g.Panels.Count]);
        }
        else
        {
            DockFloat? own = FloatOf(panel);
            if (own != null && own.Group.Panels.Count == 1)
            {
                own.Bounds = bounds;
                RaiseChanged();
                return;
            }

            panels.Add(panel);
        }

        if (g != null)
        {
            Remember(panels, SideOf(g), WeightOf(g));

            // One panel of a group: it comes back to the panels that stay.
            if (!wholeGroup)
            {
                for (int i = 0; i < g.Panels.Count; i++)
                {
                    if (g.Panels[i] != panel)
                    {
                        panel.__lastNeighbor = g.Panels[i];
                        break;
                    }
                }
            }
        }

        DockFloat f = new DockFloat();
        f.Bounds = bounds;
        for (int i = 0; i < panels.Count; i++)
        {
            Detach(panels[i]);
            f.Group.Panels.Add(panels[i]);
        }

        f.Group.Active = Math.Max(0, f.Group.Panels.IndexOf(panel));
        __floats.Add(f);
        RaiseChanged();
    }

    // A floating panel goes back to a place in the layout, with the panels that went with it.
    public void Unfloat(DockPanel panel)
    {
        if (!IsFloating(panel))
            return;

        Place(panel);
        PlaceCompanions(panel);
    }

    // An auto-hidden panel goes back to a place in the layout (the place that it had).
    public void Pin(DockPanel panel)
    {
        if (!IsAutoHidden(panel))
            return;

        Place(panel);
        PlaceCompanions(panel);
    }

    // The panels that went away with it (auto-hidden or floating, they had it as the neighbor) come back to its group.
    private void PlaceCompanions(DockPanel panel)
    {
        bool more = true;
        while (more)
        {
            more = false;
            List<DockPanel> away = new List<DockPanel>();
            for (int i = 0; i < __auto.Count; i++)
                away.Add(__auto[i]);

            for (int i = 0; i < __floats.Count; i++)
                for (int k = 0; k < __floats[i].Group.Panels.Count; k++)
                    away.Add(__floats[i].Group.Panels[k]);

            for (int i = 0; i < away.Count; i++)
            {
                DockPanel q = away[i];
                DockPanel? n = q.__lastNeighbor;
                if (n != null && GroupOf(n) != null)
                {
                    Place(q);
                    more = true;
                    break;
                }
            }
        }

        DockGroupNode? g = GroupOf(panel);
        if (g != null)
            g.Active = g.Panels.IndexOf(panel);
    }

    private void Place(DockPanel panel)
    {
        DockPanel? n = panel.__lastNeighbor;
        DockGroupNode? g = n != null ? GroupOf(n) : null;
        if (g != null && !g.IsDocument)
            Dock(panel, g, DockPosition.Center, 0.5f);
        else
            AddToEdge(panel, panel.__lastSide, panel.__lastWeight > 0.05f && panel.__lastWeight < 0.6f ? panel.__lastWeight : 0.25f);
    }

    // The edge that a group is at, from the document group: the side of it in the nearest split that has both.
    private DockSide SideOf(DockGroupNode g)
    {
        DockNode node = g;
        while (node.__parent != null)
        {
            DockSplitNode p = node.__parent;
            int mine = p.IndexOf(node);
            int doc = -1;
            for (int i = 0; i < p.Children.Count; i++)
                if (Contains(p.Children[i], __documents))
                    doc = i;

            if (doc >= 0 && doc != mine)
            {
                bool before = mine < doc;
                return p.Orientation == Orientation.Vertical ? (before ? DockSide.Left : DockSide.Right) : (before ? DockSide.Top : DockSide.Bottom);
            }

            node = p;
        }

        return DockSide.Bottom;
    }

    private float WeightOf(DockGroupNode g)
    {
        DockSplitNode? p = g.__parent;
        return p == null ? 0.25f : p.Weights[p.IndexOf(g)];
    }

    private static bool Contains(DockNode node, DockNode other)
    {
        if (node == other)
            return true;

        DockSplitNode? s = node as DockSplitNode;
        if (s == null)
            return false;

        for (int i = 0; i < s.Children.Count; i++)
            if (Contains(s.Children[i], other))
                return true;

        return false;
    }

    // A panel that is in no place yet: shown by the edge, or hidden.
    public void Add(DockPanel panel, DockSide side, float weight)
    {
        if (!IsShown(panel))
            AddToEdge(panel, side, weight);
    }

    // The sizes of the children of a split were changed (by the host: a divider moved).
    public void Touch()
    {
        RaiseChanged();
    }

    ////////// ////////// ////////// ////////// //////////
    // Text

    // The layout as text: S{V|H}[w;w]{child,child}, G[active]{id,id}, D (the documents); the hidden panels: |id,id; the auto-hidden ones: |L=id,id;T=id.
    public string Serialize()
    {
        StringBuilder sb = new StringBuilder();
        Write(__root, sb);

        sb.Append('|');
        for (int i = 0; i < __hidden.Count; i++)
        {
            if (i > 0)
                sb.Append(',');

            sb.Append(__hidden[i].Id);
        }

        // The auto-hidden ones, edge by edge: |L=id,id;T=id (nothing when there is none).
        if (__auto.Count > 0)
        {
            sb.Append('|');
            bool first = true;
            for (int side = 0; side < 4; side++)
            {
                List<DockPanel> list = AutoHiddenAt((DockSide)side);
                if (list.Count == 0)
                    continue;

                if (!first)
                    sb.Append(';');

                first = false;
                sb.Append(side == 0 ? 'L' : (side == 1 ? 'R' : (side == 2 ? 'T' : 'B'))).Append('=');
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0)
                        sb.Append(',');

                    sb.Append(list[i].Id);
                }
            }
        }

        // The windows: |F=id+id@x,y,w,h,active;id@x,y,w,h,0
        if (__floats.Count > 0)
        {
            sb.Append("|F=");
            for (int i = 0; i < __floats.Count; i++)
            {
                DockFloat f = __floats[i];
                if (i > 0)
                    sb.Append(';');

                for (int k = 0; k < f.Group.Panels.Count; k++)
                {
                    if (k > 0)
                        sb.Append('+');

                    sb.Append(f.Group.Panels[k].Id);
                }

                sb.Append('@').Append(f.Bounds.X).Append(',').Append(f.Bounds.Y).Append(',').Append(f.Bounds.Width).Append(',').Append(f.Bounds.Height).Append(',').Append(f.Group.Active);
            }
        }

        return sb.ToString();
    }

    // Writes the node; false (nothing written) for a group of documents that is not the first one (what it holds is not kept in the text).
    private bool Write(DockNode node, StringBuilder sb)
    {
        DockGroupNode? g = node as DockGroupNode;
        if (g != null)
        {
            if (g.IsDocument)
            {
                if (g != __documents)
                    return false;

                sb.Append('D');
                return true;
            }

            sb.Append("G[").Append(g.Active).Append("]{");
            for (int i = 0; i < g.Panels.Count; i++)
            {
                if (i > 0)
                    sb.Append(',');

                sb.Append(g.Panels[i].Id);
            }

            sb.Append('}');
            return true;
        }

        DockSplitNode s = (DockSplitNode)node;
        List<StringBuilder> parts = new List<StringBuilder>();
        List<float> weights = new List<float>();
        for (int i = 0; i < s.Children.Count; i++)
        {
            StringBuilder part = new StringBuilder();
            if (Write(s.Children[i], part))
            {
                parts.Add(part);
                weights.Add(s.Weights[i]);
            }
        }

        if (parts.Count == 0)
            return false;

        if (parts.Count == 1)
        {
            sb.Append(parts[0].ToString());
            return true;
        }

        sb.Append('S').Append(s.Orientation == Orientation.Vertical ? 'V' : 'H').Append('[');
        for (int i = 0; i < weights.Count; i++)
        {
            if (i > 0)
                sb.Append(';');

            sb.Append((int)(weights[i] * 10000 + 0.5f));
        }

        sb.Append("]{");
        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0)
                sb.Append(',');

            sb.Append(parts[i].ToString());
        }

        sb.Append('}');
        return true;
    }

    // Takes a layout of Serialize: the ids are looked up in `panels` (those that are not known go; the ones that are not in the text stay where they are not: not shown). Returns
    // false, and leaves the layout as it was, when the text is not good.
    public bool Restore(string text, List<DockPanel> panels)
    {
        int bar = text.IndexOf('|');
        if (bar < 0)
            return false;

        string[] parts = text.Substring(bar + 1).Split('|');
        string hiddenText = parts[0], autoText = "", floatText = "";
        for (int i = 1; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("F="))
                floatText = parts[i].Substring(2);
            else
                autoText = parts[i];
        }

        List<DockPanel> seen = new List<DockPanel>();
        int pos = 0;
        DockNode? root = Read(text.Substring(0, bar), ref pos, panels, seen);
        DockSplitNode? hole = root as DockSplitNode;
        if (root == null || pos != bar || (hole != null && hole.Children.Count == 0) || !HasDocument(root))
            return false;

        List<DockPanel> hidden = new List<DockPanel>();
        string[] ids = hiddenText.Split(',');
        for (int i = 0; i < ids.Length; i++)
        {
            DockPanel? p = Lookup(ids[i], panels);
            if (p != null && seen.IndexOf(p) < 0 && hidden.IndexOf(p) < 0)
                hidden.Add(p);
        }

        List<DockPanel> auto = new List<DockPanel>();
        string[] edges = autoText.Split(';');
        for (int i = 0; i < edges.Length; i++)
        {
            if (edges[i].Length < 2 || edges[i][1] != '=')
                continue;

            char c = edges[i][0];
            DockSide side = c == 'L' ? DockSide.Left : (c == 'R' ? DockSide.Right : (c == 'T' ? DockSide.Top : DockSide.Bottom));
            if (c != 'L' && c != 'R' && c != 'T' && c != 'B')
                continue;

            string[] names = edges[i].Substring(2).Split(',');
            for (int k = 0; k < names.Length; k++)
            {
                DockPanel? p = Lookup(names[k], panels);
                if (p != null && seen.IndexOf(p) < 0 && hidden.IndexOf(p) < 0 && auto.IndexOf(p) < 0)
                {
                    p.__autoSide = side;
                    p.__lastSide = side;
                    auto.Add(p);
                }
            }
        }

        List<DockFloat> floats = new List<DockFloat>();
        string[] fs = floatText.Split(';');
        for (int i = 0; i < fs.Length; i++)
        {
            int at = fs[i].IndexOf('@');
            if (at <= 0)
                continue;

            string[] nums = fs[i].Substring(at + 1).Split(',');
            int fx = 0, fy = 0, fw = 0, fh = 0, fa = 0;
            if (nums.Length != 5 || !int.TryParse(nums[0], out fx) || !int.TryParse(nums[1], out fy) || !int.TryParse(nums[2], out fw) || !int.TryParse(nums[3], out fh) || !int.TryParse(nums[4], out fa) || fw <= 0 || fh <= 0)
                continue;

            DockFloat f = new DockFloat();
            f.Bounds = new Rectangle(fx, fy, fw, fh);
            string[] names = fs[i].Substring(0, at).Split('+');
            for (int k = 0; k < names.Length; k++)
            {
                DockPanel? p = Lookup(names[k], panels);
                if (p != null && seen.IndexOf(p) < 0 && hidden.IndexOf(p) < 0 && auto.IndexOf(p) < 0 && f.Group.Panels.IndexOf(p) < 0 && !InFloats(floats, p))
                    f.Group.Panels.Add(p);
            }

            if (f.Group.Panels.Count > 0)
            {
                f.Group.Active = fa >= 0 && fa < f.Group.Panels.Count ? fa : 0;
                floats.Add(f);
            }
        }

        // The panels that the layout had are taken out of their places, then the new tree is put in.
        DockNode oldRoot = __root;
        __root = root;
        __hidden = hidden;
        __auto = auto;
        __floats = floats;

        // The panels that are in no list are hidden (the owner shows them, if it wants).
        for (int i = 0; i < panels.Count; i++)
            if (seen.IndexOf(panels[i]) < 0 && __hidden.IndexOf(panels[i]) < 0 && __auto.IndexOf(panels[i]) < 0 && !IsFloating(panels[i]))
                __hidden.Add(panels[i]);

        RaiseChanged();
        return true;
    }

    private static bool InFloats(List<DockFloat> floats, DockPanel p)
    {
        for (int i = 0; i < floats.Count; i++)
            if (floats[i].Group.Panels.IndexOf(p) >= 0)
                return true;

        return false;
    }

    private bool HasDocument(DockNode node)
    {
        return Contains(node, __documents);
    }

    private static DockPanel? Lookup(string id, List<DockPanel> panels)
    {
        for (int i = 0; i < panels.Count; i++)
            if (panels[i].Id == id)
                return panels[i];

        return null;
    }

    private DockNode? Read(string text, ref int pos, List<DockPanel> panels, List<DockPanel> seen)
    {
        if (pos >= text.Length)
            return null;

        char c = text[pos++];

        if (c == 'D')
        {
            __documents.__parent = null;
            return __documents;
        }

        if (c == 'G')
        {
            int active = ReadNumber(text, ref pos, '[', ']');
            if (active < -1 || pos >= text.Length || text[pos] != '{')
                return null;

            pos++;
            DockGroupNode g = new DockGroupNode();
            g.Active = active;
            while (pos < text.Length && text[pos] != '}')
            {
                int start = pos;
                while (pos < text.Length && text[pos] != ',' && text[pos] != '}')
                    pos++;

                DockPanel? p = Lookup(text.Substring(start, pos - start), panels);
                if (p != null && seen.IndexOf(p) < 0)
                {
                    g.Panels.Add(p);
                    seen.Add(p);
                }

                if (pos < text.Length && text[pos] == ',')
                    pos++;
            }

            if (pos >= text.Length)
                return null;

            pos++;
            if (g.Active >= g.Panels.Count)
                g.Active = g.Panels.Count - 1;

            // A group whose panels are all unknown is a hole: the caller skips it.
            return g.Panels.Count == 0 ? new DockSplitNode(Orientation.Vertical) : g;
        }

        if (c == 'S')
        {
            if (pos >= text.Length)
                return null;

            Orientation o = text[pos++] == 'V' ? Orientation.Vertical : Orientation.Horizontal;
            if (pos >= text.Length || text[pos] != '[')
                return null;

            int close = text.IndexOf(']', pos);
            if (close < 0)
                return null;

            string[] ws = text.Substring(pos + 1, close - pos - 1).Split(';');
            pos = close + 1;
            if (pos >= text.Length || text[pos] != '{')
                return null;

            pos++;
            DockSplitNode s = new DockSplitNode(o);
            int index = 0;
            while (pos < text.Length && text[pos] != '}')
            {
                DockNode? child = Read(text, ref pos, panels, seen);
                if (child == null)
                    return null;

                // An empty split (the hole of a group) is not kept.
                DockSplitNode? cs = child as DockSplitNode;
                if (cs == null || cs.Children.Count > 0)
                {
                    int w;
                    float weight = index < ws.Length && int.TryParse(ws[index], out w) && w > 0 ? w / 10000.0f : 0.1f;
                    s.Insert(s.Children.Count, child, weight);
                }

                index++;
                if (pos < text.Length && text[pos] == ',')
                    pos++;
            }

            if (pos >= text.Length)
                return null;

            pos++;

            // What the unknown panels left: nothing, one child (it takes the place), children of the orientation of the split (they come up).
            if (s.Children.Count == 0)
                return new DockSplitNode(Orientation.Vertical);

            if (s.Children.Count == 1)
            {
                DockNode only = s.Children[0];
                s.RemoveAt(0);
                return only;
            }

            for (int i = s.Children.Count - 1; i >= 0; i--)
            {
                DockSplitNode? inner = s.Children[i] as DockSplitNode;
                if (inner != null && inner.Orientation == s.Orientation)
                {
                    float w = s.Weights[i];
                    s.RemoveAt(i);
                    for (int k = 0; k < inner.Children.Count; k++)
                    {
                        DockNode ic = inner.Children[k];
                        float iw = inner.Weights[k] * w;
                        ic.__parent = null;
                        s.Insert(i + k, ic, iw);
                    }
                }
            }

            s.Normalize();
            return s;
        }

        return null;
    }

    private static int ReadNumber(string text, ref int pos, char open, char close)
    {
        if (pos >= text.Length || text[pos] != open)
            return -2;

        int end = text.IndexOf(close, pos);
        if (end < 0)
            return -2;

        int v;
        bool ok = int.TryParse(text.Substring(pos + 1, end - pos - 1), out v);
        pos = end + 1;
        return ok ? v : -2;
    }
}
