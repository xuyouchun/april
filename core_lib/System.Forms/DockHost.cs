/*
 *  System.Forms.dll
 *
 *  DockHost: shows a DockLayout: the splits with their dividers (the mouse moves them), the groups of tool windows (a caption with the title and an x, tabs at the bottom
 *  when there are several) and the document group. A caption or a tab can be dragged: the groups show a compass and the edges of the host show their arrows, the place
 *  that the drop would take is drawn, and the panel goes there when the mouse is released (Center: one more tab; the sides: a new group beside; an arrow at an edge: a
 *  new group at the edge of the whole layout). Show, Hide, Activate and Toggle are what the commands of a menu call. LayoutChanged tells when to save the layout.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class DockHost : Control
{
    private DockLayout __layout;
    private List<DockPanel> __panels = new List<DockPanel>();
    private Control? __view;
    private List<DockGroupView> __groupViews = new List<DockGroupView>();
    private DockGroupNode? __activeGroup;
    private bool __subscribed;

    // The auto-hidden panels: the strips at the edges, the panel that is out (the flyout), the timers of the hover and of the watch.
    private DockFlyout? __flyout;
    private DockPanel? __flyPanel;
    private DockPanel? __hoverPanel;
    private DockPanel? __pendingPanel;
    private long __hoverTimer, __watchTimer, __flyTimer, __animTimer;
    private float __flyT = 1.0f;          // how far the flyout is out: 0 (in the strip) .. 1
    private int __flyDir = 1;             // 1: coming out, -1: going back
    private bool __flyLeaving;

    // The preview of the drop moves from the place of the last one to the new one; a small window with the title follows the pointer.
    private Rectangle __animFrom, __animGoal;
    private float __animT = 1.0f;
    private bool __animHas;
    private DockGhostWindow? __ghost;
    private DockOutline? __outline;
    private DockGroupNode? __dragSource;      // the group that the document tab comes from, when it has no other tab (it shows no compass)
    private int __floatW, __floatH;

    // How long the moves take (ms): the flyouts of the strips, the preview of the drop. 0: no animation.
    public static int AnimationMs = 150;
    private ContextMenu __stripMenu;
    private Dictionary<string, Bitmap> __vertical = new Dictionary<string, Bitmap>();

    // The floating windows (the same index in both lists), and the state of the host and of its window.
    private List<DockFloat> __floatKeys = new List<DockFloat>();
    private List<DockFloatWindow> __floatWins = new List<DockFloatWindow>();
    private bool __windowHooked;

    // The drag of a caption or a tab; or of a tab of a group of documents (a tag of the owner: it is given back when the tab is dropped).
    private List<DockPanel>? __dragPanels;
    private object? __dragDocument;
    private bool __dragOutside;
    private int __dragScreenX, __dragScreenY;
    private int __dragX, __dragY;
    private DockTarget __target = new DockTarget();

    // The layout has changed (a panel moved, was hidden or shown, a divider was moved): the owner saves it.
    public event Action LayoutChanged;

    // A tab of a group of documents was dropped on a group of documents (the tag that BeginDocumentDrag got, the group, the position): the owner moves the document.
    public event Action<object, DockGroupNode, DockPosition> DocumentDropped;

    public DockHost(Control document)
    {
        __layout = new DockLayout(document);
        __layout.Changed += OnModelChanged;

        __stripMenu = new ContextMenu();
        __stripMenu.Opening += OnStripMenuOpening;
        __stripMenu.Add("Dock", () => { if (__menuPanel != null) Pin(__menuPanel); });
        __stripMenu.Add("Hide", () => { if (__menuPanel != null) Hide(__menuPanel); });
        ContextMenu = __stripMenu;

        Rebuild();
    }

    private DockPanel? __menuPanel;

    public DockLayout Layout => __layout;
    public List<DockPanel> Panels => __panels;

    public DockPanel? Find(string id)
    {
        for (int i = 0; i < __panels.Count; i++)
            if (__panels[i].Id == id)
                return __panels[i];

        return null;
    }

    // A panel that the host knows (the layout can show it). It is hidden until Show or Layout.AddToEdge puts it in a place.
    public void Register(DockPanel panel)
    {
        if (__panels.IndexOf(panel) < 0)
        {
            __panels.Add(panel);
            if (!__layout.IsShown(panel) && __layout.Hidden.IndexOf(panel) < 0)
                __layout.Hidden.Add(panel);
        }
    }

    private void OnModelChanged()
    {
        Rebuild();
        NotifyChanged();
    }

    internal void NotifyChanged()
    {
        if (LayoutChanged != null)
            LayoutChanged();
    }

    ////////// ////////// ////////// ////////// //////////
    // Commands

    public bool IsShown(DockPanel panel) => __layout.IsShown(panel);

    public void Hide(DockPanel panel)
    {
        __layout.Hide(panel);
    }

    public void Show(DockPanel panel)
    {
        if (!__layout.IsShown(panel))
            __layout.Show(panel);
    }

    public void Toggle(DockPanel panel)
    {
        if (__layout.IsShown(panel))
            Hide(panel);
        else
            Show(panel);
    }

    // The panel goes to the strip at its edge (with the panels of its group).
    public void AutoHide(DockPanel panel)
    {
        __layout.AutoHide(panel);
    }

    // The panel of a strip goes back into the layout.
    public void Pin(DockPanel panel)
    {
        __layout.Pin(panel);
    }

    public bool IsAutoHidden(DockPanel panel) => __layout.IsAutoHidden(panel);

    // The auto-hidden panel that is out now.
    public DockPanel? FlyoutPanel => __flyLeaving ? null : __flyPanel;

    // Shows the panel (if it is hidden) and makes it the tab of its group; an auto-hidden panel comes out of its strip.
    public void Activate(DockPanel panel)
    {
        if (__layout.IsAutoHidden(panel))
        {
            ShowFlyout(panel, true);
            return;
        }

        Show(panel);

        DockFloat? fl = __layout.FloatOf(panel);
        if (fl != null)
        {
            fl.Group.Active = fl.Group.Panels.IndexOf(panel);
            DockFloatWindow? fw = WindowOf(fl);
            if (fw != null)
            {
                fw.Fill();
                fw.NativeWindow.Focus();
            }

            return;
        }

        DockGroupNode? g = __layout.GroupOf(panel);
        if (g != null)
        {
            g.Active = g.Panels.IndexOf(panel);
            for (int i = 0; i < __groupViews.Count; i++)
                if (__groupViews[i].Node == g)
                    __groupViews[i].Sync();
        }
    }

    // Takes a layout of DockLayout.Serialize; false (nothing changed) when it is not good.
    public bool Restore(string text)
    {
        return __layout.Restore(text, __panels);
    }

    // The layout as text (the places of the windows are taken from the windows first).
    public string Serialize()
    {
        for (int i = 0; i < __floatWins.Count; i++)
        {
            DockFloatWindow w = __floatWins[i];
            if (!w.IsClosed)
                __floatKeys[i].Bounds = w.NativeWindow.Bounds;
        }

        return __layout.Serialize();
    }

    // The panel goes into a window of its own, near where it is now. whole: the panels of its group go with it.
    public void Float(DockPanel panel, bool whole)
    {
        Rectangle a = panel.AbsoluteBounds;
        Point o = panel.PointToScreen(0, 0);
        int w = Math.Min(Theme.Px(520), Math.Max(Theme.Px(260), a.Width)), h = Math.Min(Theme.Px(420), Math.Max(Theme.Px(200), a.Height + Theme.Px(40)));
        __layout.Float(panel, new Rectangle(o.X + Theme.Px(30), o.Y + Theme.Px(30), w, h), whole);
    }

    // The floating panel goes back into the layout.
    public void Unfloat(DockPanel panel)
    {
        __layout.Unfloat(panel);
    }

    public bool IsFloating(DockPanel panel) => __layout.IsFloating(panel);

    private DockFloatWindow? WindowOf(DockFloat f)
    {
        int i = __floatKeys.IndexOf(f);
        return i < 0 ? null : __floatWins[i];
    }

    // The windows of the model: new ones are made, the ones that are not wanted any more go (a little later: the event that changed the layout may be one of theirs).
    private void SyncFloats()
    {
        if (Window == null)
            return;

        List<DockFloat> model = __layout.Floats;
        for (int i = __floatKeys.Count - 1; i >= 0; i--)
        {
            if (model.IndexOf(__floatKeys[i]) < 0)
            {
                DockFloatWindow old = __floatWins[i];
                __floatKeys.RemoveAt(i);
                __floatWins.RemoveAt(i);
                old.Retire();
            }
        }

        for (int i = 0; i < model.Count; i++)
        {
            int at = __floatKeys.IndexOf(model[i]);
            if (at < 0)
            {
                DockFloatWindow w = new DockFloatWindow(this, model[i]);
                __floatKeys.Add(model[i]);
                __floatWins.Add(w);
                w.Fill();
                w.Show();
                w.Settle();
            }
            else
            {
                __floatWins[at].Fill();
            }
        }
    }

    // The user closed the window: its panels are hidden.
    internal void FloatClosed(DockFloat f)
    {
        int i = __floatKeys.IndexOf(f);
        if (i >= 0)
        {
            __floatKeys.RemoveAt(i);
            __floatWins.RemoveAt(i);
        }

        List<DockPanel> panels = new List<DockPanel>();
        for (int k = 0; k < f.Group.Panels.Count; k++)
            panels.Add(f.Group.Panels[k]);

        for (int k = 0; k < panels.Count; k++)
            __layout.Hide(panels[k]);
    }

    private void CloseFloatWindows()
    {
        for (int i = 0; i < __floatWins.Count; i++)
        {
            __floatWins[i].Retire();
        }

        __floatKeys.Clear();
        __floatWins.Clear();
    }

    // The group that has the focus (the caption of it is drawn with the accent).
    public bool IsActive(DockGroupNode node) => node == __activeGroup;

    ////////// ////////// ////////// ////////// //////////
    // The views

    private void Rebuild()
    {
        CloseFlyout(false);

        if (__view != null)
        {
            // The panels and the document are taken out of the views that go.
            for (int i = 0; i < __groupViews.Count; i++)
                __groupViews[i].Controls.Clear();
        }

        Controls.Clear();
        __groupViews.Clear();

        __view = Make(__layout.Root);
        Controls.Add(__view);

        // The view of the active group went with the old ones.
        UpdateActive();
        RequestLayout();
        Invalidate();

        SyncFloats();
    }

    private Control Make(DockNode node)
    {
        DockGroupNode? g = node as DockGroupNode;
        if (g != null)
        {
            DockGroupView v = new DockGroupView(this, g);
            __groupViews.Add(v);
            return v;
        }

        DockSplitNode s = (DockSplitNode)node;
        DockSplitView sv = new DockSplitView(this, s);
        for (int i = 0; i < s.Children.Count; i++)
            sv.Controls.Add(Make(s.Children[i]));

        return sv;
    }

    public override void LayoutChildren()
    {
        if (!__subscribed && Window != null)
        {
            __subscribed = true;
            Window.FocusChanged += UpdateActive;
            Window.Closed += CloseFloatWindows;
            SyncFloats();
        }

        Rectangle a = ViewArea();
        if (__view != null)
            __view.SetBounds(a.X, a.Y, a.Width, a.Height);

        PlaceFlyout();
    }

    // The group that has the focus: the one whose view has the focused control.
    private void UpdateActive()
    {
        Window? w = Window;
        Control? f = w == null ? null : w.FocusedControl;
        Control? f0 = f;
        DockGroupNode? found = null;

        while (f != null && found == null)
        {
            DockGroupView? v = f as DockGroupView;
            if (v != null)
                found = v.Node;

            f = f.Parent;
        }

        // The focus went out of the flyout (to the editor, say): the panel goes back to its strip.
        if (__flyout != null && f0 != null && !IsInside(f0, __flyout))
            CloseFlyout(true);

        if (found != null && found != __activeGroup)
        {
            __activeGroup = found;
            for (int i = 0; i < __groupViews.Count; i++)
                __groupViews[i].Invalidate();
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Dragging

    public bool IsDragging => __dragPanels != null || __dragDocument != null;

    // (x, y): the point on the screen (device pixels).
    internal void BeginDrag(List<DockPanel> panels, int x, int y)
    {
        __dragPanels = panels;
        __dragSource = null;
        DockPanel p = panels[0];
        FloatSize(p);
        StartGhost(p.Title + (panels.Count > 1 ? " ..." : ""), p.HasIcon ? (int)p.Icon : -1);
        MoveDrag(x, y);
    }

    // A tab of a group of documents is dragged: only the groups of documents take it (all five places).
    public void BeginDocumentDrag(object tag, int x, int y) => BeginDocumentDrag(tag, "", x, y);

    // title: what the small window that follows the pointer shows.
    public void BeginDocumentDrag(object tag, string title, int x, int y) => BeginDocumentDrag(tag, title, null, x, y);

    // source: the group of documents that the tab comes from, when it has no other tab (the compass is not shown on it).
    public void BeginDocumentDrag(object tag, string title, DockGroupNode? source, int x, int y)
    {
        __dragDocument = tag;
        __dragSource = source;
        StartGhost(title, -1);
        MoveDrag(x, y);
    }

    private void StartGhost(string title, int icon)
    {
        StopGhost();
        if (AnimationMs > 0 && Window != null)
        {
            __ghost = new DockGhostWindow(this, title, icon);
            if (__dragPanels != null)
                __outline = new DockOutline(this, __floatW, __floatH);
        }
    }

    // The size of the window that the dragged panel would get.
    private void FloatSize(DockPanel first)
    {
        Rectangle a = first.AbsoluteBounds;
        __floatW = Math.Min(Theme.Px(520), Math.Max(Theme.Px(260), a.Width));
        __floatH = Math.Min(Theme.Px(420), Math.Max(Theme.Px(200), a.Height + Theme.Px(40)));
    }

    // Is the group the one that the dragged panels come from (all of them are dragged): a compass on it has no use.
    private bool IsSourceGroup(DockGroupNode n)
    {
        if (__dragSource != null)
            return n == __dragSource;

        if (__dragPanels == null || n.IsDocument || n.Panels.Count != __dragPanels.Count)
            return false;

        for (int i = 0; i < __dragPanels.Count; i++)
            if (n.Panels.IndexOf(__dragPanels[i]) < 0)
                return false;

        return true;
    }

    // A drop where there is no place makes a window (not when the panels are the only ones in a window already).
    private bool WillFloat()
    {
        if (__dragPanels == null || __target.Kind != DockTargetKind.None)
            return false;

        DockFloat? own = __layout.FloatOf(__dragPanels[0]);
        return !(own != null && own.Group.Panels.Count == __dragPanels.Count);
    }

    private void StopGhost()
    {
        if (__ghost != null)
        {
            DockGhostWindow g = __ghost;
            __ghost = null;
            g.Close();
        }

        if (__outline != null)
        {
            __outline.Close();
            __outline = null;
        }

        if (__animTimer != 0)
        {
            Application.StopTimer(__animTimer);
            __animTimer = 0;
        }

        __animHas = false;
    }

    private void AnimStep()
    {
        __animT += 15.0f / Math.Max(1, AnimationMs);
        if (__animT >= 1.0f)
        {
            __animT = 1.0f;
            if (__animTimer != 0)
            {
                Application.StopTimer(__animTimer);
                __animTimer = 0;
            }
        }

        Invalidate();
    }

    // The rectangle of the preview now: on its way from the last one to the goal.
    private Rectangle PreviewNow()
    {
        float e = 1.0f - (1.0f - __animT) * (1.0f - __animT);
        Rectangle f = __animFrom, g = __animGoal;
        return new Rectangle(f.X + (int)((g.X - f.X) * e), f.Y + (int)((g.Y - f.Y) * e), f.Width + (int)((g.Width - f.Width) * e), f.Height + (int)((g.Height - f.Height) * e));
    }

    private void UpdatePreview()
    {
        if (__target.Kind == DockTargetKind.None)
        {
            __animHas = false;
            return;
        }

        Rectangle goal = __target.Preview;
        if (__animHas && __animGoal.X == goal.X && __animGoal.Y == goal.Y && __animGoal.Width == goal.Width && __animGoal.Height == goal.Height)
            return;

        Rectangle start = __animHas ? PreviewNow() : new Rectangle(goal.X + goal.Width / 4, goal.Y + goal.Height / 4, goal.Width / 2, goal.Height / 2);
        __animFrom = AnimationMs > 0 ? start : goal;
        __animGoal = goal;
        __animHas = true;
        __animT = AnimationMs > 0 ? 0.0f : 1.0f;

        if (AnimationMs > 0 && __animTimer == 0)
            __animTimer = Application.StartTimer(15, true, AnimStep);
    }

    public void MoveDrag(int x, int y)
    {
        __dragScreenX = x;
        __dragScreenY = y;

        Window? w = Window;
        Rectangle nb = w == null ? new Rectangle(0, 0, Width, Height) : w.NativeWindow.Bounds;
        Rectangle ab = AbsoluteBounds;
        __dragX = x - nb.X - ab.X;
        __dragY = y - nb.Y - ab.Y;
        __dragOutside = !nb.Contains(x, y);
        __target = __dragOutside ? new DockTarget() : FindTarget(__dragX, __dragY);
        UpdatePreview();

        bool floating = WillFloat();
        if (__ghost != null)
            __ghost.Follow(x + Theme.Px(14), y + Theme.Px(14), floating);

        if (__outline != null)
            __outline.Follow(x - Theme.Px(40), y - Theme.Px(12), floating);

        Invalidate();
    }

    public void EndDrag(bool commit)
    {
        List<DockPanel>? panels = __dragPanels;
        object? doc = __dragDocument;
        DockTarget t = __target;
        __dragPanels = null;
        __dragDocument = null;
        __dragSource = null;
        __target = new DockTarget();
        StopGhost();
        Invalidate();

        if (!commit)
            return;

        if (doc != null)
        {
            if (t.Kind == DockTargetKind.Group && DocumentDropped != null)
                DocumentDropped(doc, t.Group!, t.Position);

            return;
        }

        if (panels == null)
            return;

        // Dropped on a compass: the place; anywhere else: a window of its own there.
        if (t.Kind != DockTargetKind.None)
            Drop(panels, t);
        else
            FloatAt(panels, __dragScreenX, __dragScreenY);
    }

    private void FloatAt(List<DockPanel> panels, int sx, int sy)
    {
        DockPanel first = panels[0];
        DockGroupNode? g = __layout.GroupOf(first);

        // A panel that is alone in a window is not put in a new one: the window is the place.
        DockFloat? own = __layout.FloatOf(first);
        if (own != null && own.Group.Panels.Count == panels.Count)
            return;

        FloatSize(first);
        Rectangle bounds = new Rectangle(sx - Theme.Px(40), sy - Theme.Px(12), __floatW, __floatH);
        bool whole = g != null && g.Panels.Count == panels.Count;
        __layout.Float(first, bounds, whole);

        // The others of a dragged set of tabs go with the first one.
        DockFloat? f = __layout.FloatOf(first);
        for (int i = 1; i < panels.Count && f != null; i++)
            __layout.Dock(panels[i], f.Group, DockPosition.Center, 0.5f);
    }

    private void Drop(List<DockPanel> panels, DockTarget t)
    {
        DockPanel first = panels[0];

        if (t.Kind == DockTargetKind.Edge)
            __layout.AddToEdge(first, t.Side, 0.25f);
        else
            __layout.Dock(first, t.Group!, t.Position, t.Fraction);

        DockGroupNode? g = __layout.GroupOf(first);
        for (int i = 1; i < panels.Count && g != null; i++)
            __layout.Dock(panels[i], g, DockPosition.Center, 0.5f);

        g = __layout.GroupOf(first);
        if (g != null)
        {
            g.Active = g.Panels.IndexOf(first);
            for (int i = 0; i < __groupViews.Count; i++)
                if (__groupViews[i].Node == g)
                    __groupViews[i].Sync();
        }
    }

    private int ButtonSize => Theme.Px(32);
    private int ButtonGap => Theme.Px(4);

    // The five buttons of a compass in the rectangle of a group: center, left, right, top, bottom.
    private Rectangle[]? CompassRects(Rectangle r, bool document)
    {
        int b = ButtonSize, gap = ButtonGap;
        if (r.Width < 4 * b || r.Height < 4 * b)
            return null;

        int cx = r.X + r.Width / 2 - b / 2, cy = r.Y + r.Height / 2 - b / 2;
        Rectangle[] rects = new Rectangle[5];
        rects[0] = new Rectangle(cx, cy, b, b);
        rects[1] = new Rectangle(cx - b - gap, cy, b, b);
        rects[2] = new Rectangle(cx + b + gap, cy, b, b);
        rects[3] = new Rectangle(cx, cy - b - gap, b, b);
        rects[4] = new Rectangle(cx, cy + b + gap, b, b);

        // A button that would be under an arrow of an edge is not offered: the arrow is the one that is meant there.
        Rectangle[] edges = EdgeRects();
        for (int i = 0; i < 5 && __dragDocument == null; i++)
        {
            for (int k = 0; k < 4; k++)
            {
                if (rects[i].IntersectsWith(edges[k]))
                    rects[i] = new Rectangle(0, 0, 0, 0);
            }
        }

        return rects;
    }

    // The arrows at the edges of the host: left, right, top, bottom.
    private Rectangle[] EdgeRects()
    {
        int b = ButtonSize, m = Theme.Px(8);
        Rectangle a = ViewArea();
        Rectangle[] rects = new Rectangle[4];
        rects[0] = new Rectangle(a.X + m, a.Y + a.Height / 2 - b / 2, b, b);
        rects[1] = new Rectangle(a.X + a.Width - m - b, a.Y + a.Height / 2 - b / 2, b, b);
        rects[2] = new Rectangle(a.X + a.Width / 2 - b / 2, a.Y + m, b, b);
        rects[3] = new Rectangle(a.X + a.Width / 2 - b / 2, a.Y + a.Height - m - b, b, b);
        return rects;
    }

    // The bounds of a group view in the coordinates of the host.
    private Rectangle BoundsOf(DockGroupView v)
    {
        Rectangle a = v.AbsoluteBounds, h = AbsoluteBounds;
        return new Rectangle(a.X - h.X, a.Y - h.Y, a.Width, a.Height);
    }

    private DockTarget FindTarget(int x, int y)
    {
        DockTarget none = new DockTarget();

        Rectangle[] edges = EdgeRects();
        for (int i = 0; i < 4 && __dragDocument == null; i++)
        {
            if (edges[i].Contains(x, y))
            {
                DockTarget t = new DockTarget();
                t.Kind = DockTargetKind.Edge;
                t.Side = (DockSide)i;

                Rectangle a = ViewArea();
                int w = Math.Min(a.Width / 3, Math.Max(Theme.Px(160), a.Width / 4)), h = Math.Min(a.Height / 3, Math.Max(Theme.Px(120), a.Height / 4));
                t.Preview = i == 0 ? new Rectangle(a.X, a.Y, w, a.Height) : (i == 1 ? new Rectangle(a.X + a.Width - w, a.Y, w, a.Height) : (i == 2 ? new Rectangle(a.X, a.Y, a.Width, h) : new Rectangle(a.X, a.Y + a.Height - h, a.Width, h)));
                return t;
            }
        }

        for (int i = 0; i < __groupViews.Count; i++)
        {
            DockGroupView v = __groupViews[i];
            Rectangle r = BoundsOf(v);
            if (!r.Contains(x, y))
                continue;

            // A tab of documents goes to groups of documents only; the group that the panels come from has no compass.
            if ((__dragDocument != null && !v.Node.IsDocument) || IsSourceGroup(v.Node))
                return none;

            Rectangle[]? c = CompassRects(r, v.Node.IsDocument);
            if (c == null)
                return none;

            for (int k = v.Node.IsDocument && __dragDocument == null ? 1 : 0; k < 5; k++)
            {
                if (!c[k].Contains(x, y))
                    continue;

                DockTarget t = new DockTarget();
                t.Kind = DockTargetKind.Group;
                t.Group = v.Node;
                t.Position = (DockPosition)k;
                t.Fraction = v.Node.IsDocument && __dragDocument == null ? 0.3f : 0.5f;

                float f = t.Fraction;
                switch (t.Position)
                {
                    case DockPosition.Center: t.Preview = r; break;
                    case DockPosition.Left: t.Preview = new Rectangle(r.X, r.Y, (int)(r.Width * f), r.Height); break;
                    case DockPosition.Right: t.Preview = new Rectangle(r.X + r.Width - (int)(r.Width * f), r.Y, (int)(r.Width * f), r.Height); break;
                    case DockPosition.Top: t.Preview = new Rectangle(r.X, r.Y, r.Width, (int)(r.Height * f)); break;
                    default: t.Preview = new Rectangle(r.X, r.Y + r.Height - (int)(r.Height * f), r.Width, (int)(r.Height * f)); break;
                }

                return t;
            }

            // Over a group, but not on a button: the compass of this group is shown, no target.
            DockTarget over = new DockTarget();
            over.Kind = DockTargetKind.None;
            over.Group = v.Node;
            return over;
        }

        return none;
    }

    ////////// ////////// ////////// ////////// //////////
    // Painting

    public override void OnPaint(Graphics g)
    {
        g.FillRectangle(Theme.Window, 0, 0, Width, Height);
        PaintStrips(g);
    }

    ////////// ////////// ////////// ////////// //////////
    // The strips of the auto-hidden panels, and the flyout

    private int StripSize => Font.Height + 2 * Theme.Px(5);

    // The size of the strip at each edge: 0 when no panel is auto-hidden there.
    private void Insets(out int l, out int r, out int t, out int b)
    {
        int s = StripSize;
        l = __layout.AutoHiddenAt(DockSide.Left).Count > 0 ? s : 0;
        r = __layout.AutoHiddenAt(DockSide.Right).Count > 0 ? s : 0;
        t = __layout.AutoHiddenAt(DockSide.Top).Count > 0 ? s : 0;
        b = __layout.AutoHiddenAt(DockSide.Bottom).Count > 0 ? s : 0;
    }

    // The place of the layout (what is left by the strips), in the coordinates of the host.
    private Rectangle ViewArea()
    {
        int l, r, t, b;
        Insets(out l, out r, out t, out b);
        return new Rectangle(l, t, Math.Max(0, Width - l - r), Math.Max(0, Height - t - b));
    }

    private Rectangle StripRect(DockSide side)
    {
        int l, r, t, b;
        Insets(out l, out r, out t, out b);
        switch (side)
        {
            case DockSide.Left: return new Rectangle(0, t, l, Math.Max(0, Height - t - b));
            case DockSide.Right: return new Rectangle(Width - r, t, r, Math.Max(0, Height - t - b));
            case DockSide.Top: return new Rectangle(0, 0, Width, t);
            default: return new Rectangle(0, Height - b, Width, b);
        }
    }

    private int StripTabLength(DockPanel p)
    {
        int icon = p.HasIcon ? Icons.RowSize(Theme) + Theme.Px(5) : 0;
        return icon + Font.MeasureWidth(p.Title) + 2 * Theme.Px(8);
    }

    // The rectangle of the tab of each panel of a strip.
    private List<Rectangle> StripTabRects(DockSide side)
    {
        List<DockPanel> list = __layout.AutoHiddenAt(side);
        List<Rectangle> rects = new List<Rectangle>();
        Rectangle s = StripRect(side);
        bool vertical = side == DockSide.Left || side == DockSide.Right;
        int pos = Theme.Px(4);

        for (int i = 0; i < list.Count; i++)
        {
            int len = StripTabLength(list[i]);
            rects.Add(vertical ? new Rectangle(s.X, s.Y + pos, s.Width, len) : new Rectangle(s.X + pos, s.Y, len, s.Height));
            pos += len + Theme.Px(2);
        }

        return rects;
    }

    // The auto-hidden panel whose tab is at the point.
    private DockPanel? StripTabAt(int x, int y)
    {
        for (int side = 0; side < 4; side++)
        {
            List<DockPanel> list = __layout.AutoHiddenAt((DockSide)side);
            if (list.Count == 0)
                continue;

            List<Rectangle> rects = StripTabRects((DockSide)side);
            for (int i = 0; i < list.Count; i++)
                if (rects[i].Contains(x, y))
                    return list[i];
        }

        return null;
    }

    // The text turned a quarter clockwise (the labels of the strips at the left and the right).
    private Bitmap VerticalLabel(string text, Color color)
    {
        string key = text + "|" + color.ToArgb();
        Bitmap cached;
        if (__vertical.TryGetValue(key, out cached))
            return cached;

        Font f = Font;
        int w = Math.Max(1, f.MeasureWidth(text) + 2), h = f.Height;
        Bitmap src = new Bitmap(w, h);
        Graphics sg = new Graphics(src);
        sg.DrawString(text, f, color, 1, 0);

        Bitmap dst = new Bitmap(h, w);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                dst.SetRaw(h - 1 - y, x, src.GetRaw(x, y));

        src.Dispose();
        __vertical[key] = dst;
        return dst;
    }

    private void PaintStrips(Graphics g)
    {
        Theme t = Theme;
        int is0 = Icons.RowSize(t);

        for (int side = 0; side < 4; side++)
        {
            DockSide sd = (DockSide)side;
            List<DockPanel> list = __layout.AutoHiddenAt(sd);
            if (list.Count == 0)
                continue;

            Rectangle s = StripRect(sd);
            bool vertical = sd == DockSide.Left || sd == DockSide.Right;
            g.FillRectangle(t.Panel, s.X, s.Y, s.Width, s.Height);

            // The line between the strip and the layout.
            int lw = Math.Max(1, t.BorderWidth);
            switch (sd)
            {
                case DockSide.Left: g.FillRectangle(t.Border, s.X + s.Width - lw, s.Y, lw, s.Height); break;
                case DockSide.Right: g.FillRectangle(t.Border, s.X, s.Y, lw, s.Height); break;
                case DockSide.Top: g.FillRectangle(t.Border, s.X, s.Y + s.Height - lw, s.Width, lw); break;
                default: g.FillRectangle(t.Border, s.X, s.Y, s.Width, lw); break;
            }

            List<Rectangle> rects = StripTabRects(sd);
            for (int i = 0; i < list.Count; i++)
            {
                DockPanel p = list[i];
                Rectangle r = rects[i];
                bool out0 = p == FlyoutPanel;

                if (out0)
                    g.FillRectangle(t.ButtonFace, r.X, r.Y, r.Width, r.Height);
                else if (p == __hoverPanel)
                    g.FillRectangle(t.ButtonHover, r.X, r.Y, r.Width, r.Height);

                // The accent line on the side of the layout.
                int aw = Math.Max(2, t.Px(2));
                Color ac = out0 ? t.Accent : t.TextDisabled;
                switch (sd)
                {
                    case DockSide.Left: g.FillRectangle(ac, r.X + r.Width - aw, r.Y, aw, r.Height); break;
                    case DockSide.Right: g.FillRectangle(ac, r.X, r.Y, aw, r.Height); break;
                    case DockSide.Top: g.FillRectangle(ac, r.X, r.Y + r.Height - aw, r.Width, aw); break;
                    default: g.FillRectangle(ac, r.X, r.Y, r.Width, aw); break;
                }

                Color c = out0 || p == __hoverPanel ? t.Text : t.TextDisabled;
                int pad = t.Px(8);

                if (vertical)
                {
                    int y = r.Y + pad, cx = r.X + (r.Width - is0) / 2;
                    if (p.HasIcon)
                    {
                        Icons.Draw(g, p.Icon, cx, y, is0, c);
                        y += is0 + t.Px(5);
                    }

                    Bitmap label = VerticalLabel(p.Title, c);
                    g.DrawImage(label, r.X + (r.Width - label.Width) / 2, y);
                }
                else
                {
                    int x = r.X + pad;
                    if (p.HasIcon)
                    {
                        Icons.Draw(g, p.Icon, x, r.Y + (r.Height - is0) / 2, is0, c);
                        x += is0 + t.Px(5);
                    }

                    g.DrawString(p.Title, Font, c, x, r.Y + (r.Height - Font.Height) / 2);
                }
            }
        }
    }

    private static bool IsInside(Control c, Control ancestor)
    {
        Control? x = c;
        while (x != null)
        {
            if (x == ancestor)
                return true;

            x = x.Parent;
        }

        return false;
    }

    private static Control? FirstFocusable(Control root)
    {
        if (root.CanFocus)
            return root;

        for (int i = 0; i < root.Controls.Count; i++)
        {
            Control? f = FirstFocusable(root.Controls[i]);
            if (f != null)
                return f;
        }

        return null;
    }

    // The panel comes out of its strip over the layout. focus: the focus goes into it (a click); else it only shows (the pointer is on the tab).
    public void ShowFlyout(DockPanel panel, bool focus)
    {
        if (!__layout.IsAutoHidden(panel))
            return;

        if (__flyPanel != panel || __flyLeaving)
        {
            CloseFlyout(false);

            __flyPanel = panel;
            __flyout = new DockFlyout(this, panel);
            Controls.Add(__flyout);
            panel.Visible = true;

            __flyDir = 1;
            __flyT = AnimationMs > 0 ? 0.0f : 1.0f;
            PlaceFlyout();
            RequestLayout();
            Invalidate();

            if (AnimationMs > 0)
                __flyTimer = Application.StartTimer(15, true, FlyStep);

            __watchTimer = Application.StartTimer(250, true, WatchFlyout);
        }

        if (focus)
        {
            Control? f = FirstFocusable(panel);
            if (f != null)
                f.Focus();
        }
    }

    // The panel goes back to its strip (it slides in).
    public void CloseFlyout() => CloseFlyout(true);

    private void CloseFlyout(bool animate)
    {
        if (__watchTimer != 0)
        {
            Application.StopTimer(__watchTimer);
            __watchTimer = 0;
        }

        if (__flyout == null)
            return;

        if (animate && AnimationMs > 0)
        {
            if (!__flyLeaving)
            {
                __flyLeaving = true;
                __flyDir = -1;
                if (__flyTimer == 0)
                    __flyTimer = Application.StartTimer(15, true, FlyStep);
            }

            return;
        }

        if (__flyTimer != 0)
        {
            Application.StopTimer(__flyTimer);
            __flyTimer = 0;
        }

        DockFlyout fl = __flyout;
        DockPanel? p = __flyPanel;
        __flyout = null;
        __flyPanel = null;
        __flyLeaving = false;
        __flyT = 1.0f;

        fl.Controls.Clear();
        Controls.Remove(fl);
        if (p != null)
            p.Visible = false;

        RequestLayout();
        Invalidate();
    }

    private void FlyStep()
    {
        __flyT += __flyDir * 15.0f / AnimationMs;
        if (__flyDir > 0 && __flyT >= 1.0f)
        {
            __flyT = 1.0f;
            if (__flyTimer != 0)
            {
                Application.StopTimer(__flyTimer);
                __flyTimer = 0;
            }
        }
        else if (__flyDir < 0 && __flyT <= 0.0f)
        {
            __flyLeaving = false;
            CloseFlyout(false);
            return;
        }

        PlaceFlyout();
        Invalidate();
    }

    private void PlaceFlyout()
    {
        if (__flyout == null || __flyPanel == null)
            return;

        Rectangle a = ViewArea();
        DockSide side = __flyPanel.__autoSide;
        float f = __flyPanel.__lastWeight > 0.05f && __flyPanel.__lastWeight < 0.6f ? __flyPanel.__lastWeight : 0.25f;
        int w = Math.Min(a.Width * 3 / 4, Math.Max(Theme.Px(220), (int)(Width * f)));
        int h = Math.Min(a.Height * 3 / 4, Math.Max(Theme.Px(140), (int)(Height * f)));

        // The part that is out: the rest is still behind the edge of the strip.
        float e = 1.0f - (1.0f - __flyT) * (1.0f - __flyT);
        int vw = Math.Max(1, (int)(w * e)), vh = Math.Max(1, (int)(h * e));

        switch (side)
        {
            case DockSide.Left: __flyout.SetShown(a.X, a.Y, vw, a.Height, w, a.Height, vw - w, 0); break;
            case DockSide.Right: __flyout.SetShown(a.X + a.Width - vw, a.Y, vw, a.Height, w, a.Height, 0, 0); break;
            case DockSide.Top: __flyout.SetShown(a.X, a.Y, a.Width, vh, a.Width, h, 0, vh - h); break;
            default: __flyout.SetShown(a.X, a.Y + a.Height - vh, a.Width, vh, a.Width, h, 0, 0); break;
        }
    }

    // The panel that is out goes back to its strip when the pointer and the focus are not on it.
    private void WatchFlyout()
    {
        Window? w = Window;
        if (__flyout == null || w == null || IsDragging || __flyLeaving)
            return;

        Point m = w.MousePosition;
        Rectangle h = AbsoluteBounds;
        bool overFlyout = __flyout.AbsoluteBounds.Contains(m.X, m.Y);
        bool overTab = StripTabAt(m.X - h.X, m.Y - h.Y) == __flyPanel;
        Control? f = w.FocusedControl;
        bool focusIn = f != null && IsInside(f, __flyout);

        if (!overFlyout && !overTab && !focusIn)
            CloseFlyout();
    }

    private void HoverFire()
    {
        __hoverTimer = 0;
        DockPanel? p = __pendingPanel;
        __pendingPanel = null;
        if (p != null && p == __hoverPanel)
            ShowFlyout(p, false);
    }

    private void CancelHover()
    {
        if (__hoverTimer != 0)
        {
            Application.StopTimer(__hoverTimer);
            __hoverTimer = 0;
        }

        __pendingPanel = null;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        DockPanel? p = StripTabAt(e.X, e.Y);
        if (p != __hoverPanel)
        {
            __hoverPanel = p;
            Invalidate();
            CancelHover();

            if (p != null && p != FlyoutPanel)
            {
                __pendingPanel = p;
                __hoverTimer = Application.StartTimer(__flyPanel != null ? 80 : 300, false, HoverFire);
            }
        }
    }

    public override void OnMouseLeave()
    {
        CancelHover();
        if (__hoverPanel != null)
        {
            __hoverPanel = null;
            Invalidate();
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        DockPanel? p = StripTabAt(e.X, e.Y);
        if (p == null || e.Button != MouseButton.Left)
            return;

        CancelHover();
        if (p == FlyoutPanel)
            CloseFlyout();
        else
            ShowFlyout(p, true);
    }

    private void OnStripMenuOpening()
    {
        Window? w = Window;
        Rectangle h = AbsoluteBounds;
        Point m = w == null ? new Point(-1, -1) : w.MousePosition;
        __menuPanel = StripTabAt(m.X - h.X, m.Y - h.Y);
        __stripMenu.Items[0].Enabled = __menuPanel != null;
        __stripMenu.Items[1].Enabled = __menuPanel != null && __menuPanel.Closable;
    }

    public override void OnPaintOverlay(Graphics g)
    {
        if (!IsDragging)
            return;

        Theme t = Theme;

        // The compass of the group that is under the pointer (all the groups show it when they are big enough: the one under the pointer is the strong one).
        for (int i = 0; i < __groupViews.Count; i++)
        {
            DockGroupView v = __groupViews[i];
            Rectangle r = BoundsOf(v);
            if ((__dragDocument != null && !v.Node.IsDocument) || IsSourceGroup(v.Node))
                continue;

            Rectangle[]? c = CompassRects(r, v.Node.IsDocument);
            if (c == null)
                continue;

            for (int k = v.Node.IsDocument && __dragDocument == null ? 1 : 0; k < 5; k++)
                if (c[k].Width > 0)
                    PaintButton(g, c[k], (DockPosition)k, __target.Kind == DockTargetKind.Group && __target.Group == v.Node && __target.Position == (DockPosition)k);
        }

        Rectangle[] e = EdgeRects();
        for (int i = 0; i < 4 && __dragDocument == null; i++)
        {
            DockPosition p = i == 0 ? DockPosition.Left : (i == 1 ? DockPosition.Right : (i == 2 ? DockPosition.Top : DockPosition.Bottom));
            PaintButton(g, e[i], p, __target.Kind == DockTargetKind.Edge && (int)__target.Side == i);
        }

        if (__target.Kind != DockTargetKind.None)
        {
            Rectangle p = PreviewNow();
            g.FillRectangle(Color.FromArgb(70, t.Accent), p.X, p.Y, p.Width, p.Height);
            g.DrawRectangle(new Pen(t.Accent, Math.Max(2, t.Px(2))), p.X, p.Y, p.Width, p.Height);
        }
    }

    // A button of the compass: a small picture of the place (a block on the side that the panel goes to).
    private void PaintButton(Graphics g, Rectangle r, DockPosition position, bool hot)
    {
        Theme t = Theme;
        g.FillRoundedRectangle(hot ? t.Accent : t.Panel, r.X, r.Y, r.Width, r.Height, t.Radius);
        g.DrawRoundedRectangle(new Pen(hot ? t.Accent : t.Border, t.BorderWidth), r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1, t.Radius);

        int m = Math.Max(4, r.Width / 5);
        Rectangle inner = new Rectangle(r.X + m, r.Y + m, r.Width - 2 * m, r.Height - 2 * m);
        Color frame = hot ? t.AccentText : t.TextDisabled;
        Color block = hot ? t.AccentText : t.Accent;

        g.DrawRectangle(new Pen(frame, t.BorderWidth), inner.X, inner.Y, inner.Width, inner.Height);

        switch (position)
        {
            case DockPosition.Center: g.FillRectangle(block, inner.X + inner.Width / 4, inner.Y + inner.Height / 4, inner.Width / 2, inner.Height / 2); break;
            case DockPosition.Left: g.FillRectangle(block, inner.X, inner.Y, inner.Width / 2, inner.Height); break;
            case DockPosition.Right: g.FillRectangle(block, inner.X + inner.Width / 2, inner.Y, inner.Width / 2, inner.Height); break;
            case DockPosition.Top: g.FillRectangle(block, inner.X, inner.Y, inner.Width, inner.Height / 2); break;
            default: g.FillRectangle(block, inner.X, inner.Y + inner.Height / 2, inner.Width, inner.Height / 2); break;
        }
    }
}

internal enum DockTargetKind : int
{
    None = 0,
    Group,
    Edge,
}

// Where a drop would go.
internal class DockTarget
{
    public DockTargetKind Kind = DockTargetKind.None;
    public DockGroupNode? Group;
    public DockPosition Position;
    public DockSide Side;
    public float Fraction = 0.5f;
    public Rectangle Preview;
}

// The children of a split with the dividers between them.
internal class DockSplitView : Control
{
    private DockHost __host;
    private DockSplitNode __node;
    private int __drag = -1, __hover = -1;

    public DockSplitView(DockHost host, DockSplitNode node)
    {
        __host = host;
        __node = node;
    }

    private bool Vertical => __node.Orientation == Orientation.Vertical;
    private int Along => Vertical ? Width : Height;
    private int DividerWidth => Math.Max(3, Theme.Px(4));

    private int[] Sizes()
    {
        int n = __node.Children.Count;
        int total = Math.Max(0, Along - (n - 1) * DividerWidth);
        int[] sizes = new int[n];
        int used = 0;

        for (int i = 0; i < n; i++)
        {
            sizes[i] = i == n - 1 ? Math.Max(0, total - used) : (int)(__node.Weights[i] * total + 0.5f);
            used += sizes[i];
        }

        return sizes;
    }

    public override void LayoutChildren()
    {
        int[] sizes = Sizes();
        int pos = 0;

        for (int i = 0; i < Controls.Count && i < sizes.Length; i++)
        {
            if (Vertical)
                Controls[i].SetBounds(pos, 0, sizes[i], Height);
            else
                Controls[i].SetBounds(0, pos, Width, sizes[i]);

            pos += sizes[i] + DividerWidth;
        }
    }

    // The divider at the point (the index of the child before it), -1 if none.
    private int DividerAt(int x, int y)
    {
        int[] sizes = Sizes();
        int pos = 0;

        for (int i = 0; i + 1 < sizes.Length; i++)
        {
            pos += sizes[i];
            int p = Vertical ? x : y;
            if (p >= pos && p < pos + DividerWidth)
                return i;

            pos += DividerWidth;
        }

        return -1;
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left)
            __drag = DividerAt(e.X, e.Y);
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__drag >= 0)
        {
            int[] sizes = Sizes();
            int start = 0;
            for (int i = 0; i < __drag; i++)
                start += sizes[i] + DividerWidth;

            int pair = sizes[__drag] + sizes[__drag + 1];
            int min = Math.Min(Theme.Px(60), pair / 2);
            int p = Vertical ? e.X : e.Y;
            int mine = Math.Max(min, Math.Min(pair - min, p - start - DividerWidth / 2));

            float both = __node.Weights[__drag] + __node.Weights[__drag + 1];
            __node.Weights[__drag] = pair == 0 ? both / 2 : both * mine / pair;
            __node.Weights[__drag + 1] = both - __node.Weights[__drag];

            RequestLayout();
            Invalidate();
            return;
        }

        int h = DividerAt(e.X, e.Y);
        if (h != __hover)
        {
            __hover = h;
            Cursor = h >= 0 ? (Vertical ? CursorKind.SizeWE : CursorKind.SizeNS) : CursorKind.Arrow;
            Invalidate();
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (__drag >= 0)
        {
            __drag = -1;
            Invalidate();
            __host.NotifyChanged();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hover >= 0)
        {
            __hover = -1;
            Cursor = CursorKind.Arrow;
            Invalidate();
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int[] sizes = Sizes();
        int pos = 0;

        for (int i = 0; i + 1 < sizes.Length; i++)
        {
            pos += sizes[i];
            Color c = i == __drag || i == __hover ? t.Accent : t.Border;
            if (Vertical)
                g.FillRectangle(c, pos, 0, DividerWidth, Height);
            else
                g.FillRectangle(c, 0, pos, Width, DividerWidth);

            pos += DividerWidth;
        }
    }
}

// A group: the caption, the content (the active panel, or the document) and the tabs.
internal class DockGroupView : Control
{
    private DockHost __host;
    private DockGroupNode __node;
    private int __pressTab = -2;          // -2: no press; -1: the caption; else the tab
    private int __pressX, __pressY;
    private bool __dragging;
    private int __hoverTab = -1;
    private bool __hoverClose, __pressClose, __hoverPin, __pressPin;
    private ContextMenu __menu;

    public DockGroupView(DockHost host, DockGroupNode node)
    {
        __host = host;
        __node = node;
        Focusable = false;

        if (node.IsDocument)
        {
            if (node.Document != null)
                Controls.Add(node.Document);
        }
        else
        {
            for (int i = 0; i < node.Panels.Count; i++)
                Controls.Add(node.Panels[i]);

            __menu = new ContextMenu();
            __menu.Opening += OnMenuOpening;
            __menu.Add("Move to Left Edge", () => { MoveActive(DockSide.Left); });
            __menu.Add("Move to Right Edge", () => { MoveActive(DockSide.Right); });
            __menu.Add("Move to Top Edge", () => { MoveActive(DockSide.Top); });
            __menu.Add("Move to Bottom Edge", () => { MoveActive(DockSide.Bottom); });
            __menu.AddSeparator();
            __menu.Add("Float", () => { FloatActive(); });
            __menu.Add("Dock", () => { DockActive(); });
            __menu.Add("Auto Hide", () => { AutoHideActive(); });
            __menu.Add("Hide", () => { HideActive(); });
            ContextMenu = __menu;
        }

        Sync();
    }

    public DockGroupNode Node => __node;

    private void OnMenuOpening()
    {
        DockPanel? p = __node.ActivePanel;
        bool floating = __node.Float != null;
        __menu.Items[0].Enabled = !floating;
        __menu.Items[1].Enabled = !floating;
        __menu.Items[2].Enabled = !floating;
        __menu.Items[3].Enabled = !floating;
        __menu.Items[5].Enabled = !floating;
        __menu.Items[6].Enabled = floating;
        __menu.Items[7].Enabled = !floating;
        __menu.Items[9].Enabled = p != null && p.Closable;
    }

    private void FloatActive()
    {
        DockPanel? p = __node.ActivePanel;
        if (p != null)
            __host.Float(p, true);
    }

    private void DockActive()
    {
        DockPanel? p = __node.ActivePanel;
        if (p != null)
            __host.Unfloat(p);
    }

    private void AutoHideActive()
    {
        DockPanel? p = __node.ActivePanel;
        if (p != null)
            __host.AutoHide(p);
    }

    private void MoveActive(DockSide side)
    {
        DockPanel? p = __node.ActivePanel;
        if (p != null)
            __host.Layout.AddToEdge(p, side, 0.25f);
    }

    private void HideActive()
    {
        DockPanel? p = __node.ActivePanel;
        if (p != null && p.Closable)
            __host.Hide(p);
    }

    // The visibility of the panels follows the active one.
    public void Sync()
    {
        for (int i = 0; i < __node.Panels.Count; i++)
            __node.Panels[i].Visible = i == __node.Active;

        RequestLayout();
        Invalidate();
    }

    private bool HasCaption => !__node.IsDocument;
    private int CaptionHeight => HasCaption ? Font.Height + 2 * Theme.Px(4) : 0;
    private int TabsHeight => HasCaption && __node.Panels.Count > 1 ? Font.Height + 2 * Theme.Px(4) : 0;

    public override void LayoutChildren()
    {
        int top = CaptionHeight, h = Math.Max(0, Height - top - TabsHeight);

        if (__node.IsDocument)
        {
            if (__node.Document != null)
                __node.Document.SetBounds(0, 0, Width, Height);

            return;
        }

        for (int i = 0; i < __node.Panels.Count; i++)
            __node.Panels[i].SetBounds(0, top, Width, h);
    }

    private int IconSize => Icons.RowSize(Theme);

    private int TabWidth(int i)
    {
        DockPanel p = __node.Panels[i];
        return (p.HasIcon ? IconSize + Theme.Px(5) : 0) + Font.MeasureWidth(p.Title) + 2 * Theme.Px(10);
    }

    private int TabAt(int x, int y)
    {
        int th = TabsHeight;
        if (th == 0 || y < Height - th || y >= Height)
            return -1;

        int pos = 0;
        for (int i = 0; i < __node.Panels.Count; i++)
        {
            int w = TabWidth(i);
            if (x >= pos && x < pos + w)
                return i;

            pos += w;
        }

        return -1;
    }

    private Rectangle CloseRect()
    {
        int s = Theme.Px(14);
        return new Rectangle(Width - s - Theme.Px(6), (CaptionHeight - s) / 2, s, s);
    }

    // The pin: left of the close button.
    private Rectangle PinRect()
    {
        Rectangle c = CloseRect();
        return new Rectangle(c.X - c.Width - Theme.Px(2), c.Y, c.Width, c.Height);
    }

    private bool OnCaption(int y) => HasCaption && y >= 0 && y < CaptionHeight;

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left || !HasCaption)
            return;

        // A double click on a caption: a group goes into a window, a window goes back into the layout.
        if (e.Clicks == 2 && OnCaption(e.Y) && !PinRect().Contains(e.X, e.Y) && !CloseRect().Contains(e.X, e.Y))
        {
            DockPanel? dp = __node.ActivePanel;
            if (dp != null)
            {
                __pressTab = -2;
                if (__node.Float != null)
                    __host.Unfloat(dp);
                else
                    __host.Float(dp, true);

                return;
            }
        }

        __pressX = e.X;
        __pressY = e.Y;
        __dragging = false;
        __pressClose = false;
        __pressPin = false;

        int tab = TabAt(e.X, e.Y);
        if (tab >= 0)
        {
            __pressTab = tab;
            if (__node.Active != tab)
            {
                __node.Active = tab;
                Sync();
                __host.NotifyChanged();
            }
        }
        else if (OnCaption(e.Y))
        {
            DockPanel? p = __node.ActivePanel;
            if (p != null && p.Closable && CloseRect().Contains(e.X, e.Y))
                __pressClose = true;
            else if (p != null && PinRect().Contains(e.X, e.Y))
                __pressPin = true;
            else
                __pressTab = -1;
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__pressTab > -2 && !__pressClose && !__pressPin)
        {
            if (!__dragging)
            {
                int dx = e.X - __pressX, dy = e.Y - __pressY;
                if (dx * dx + dy * dy < 25)
                    return;

                __dragging = true;
                List<DockPanel> panels = new List<DockPanel>();
                if (__pressTab >= 0)
                    panels.Add(__node.Panels[__pressTab]);
                else
                    for (int i = 0; i < __node.Panels.Count; i++)
                        panels.Add(__node.Panels[i]);

                Point h = HostPoint(e);
                __host.BeginDrag(panels, h.X, h.Y);
                return;
            }

            Point p = HostPoint(e);
            __host.MoveDrag(p.X, p.Y);
            return;
        }

        int tab = TabAt(e.X, e.Y);
        bool close = OnCaption(e.Y) && CloseRect().Contains(e.X, e.Y);
        bool pin = OnCaption(e.Y) && PinRect().Contains(e.X, e.Y);
        if (tab != __hoverTab || close != __hoverClose || pin != __hoverPin)
        {
            __hoverTab = tab;
            __hoverClose = close;
            __hoverPin = pin;
            Invalidate();
        }
    }

    // The point of the event on the screen (the host takes it as its own: the view may be in a window of its own).
    private Point HostPoint(MouseEvent e)
    {
        return PointToScreen(e.X, e.Y);
    }

    public override void OnMouseUp(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        if (__dragging)
        {
            __dragging = false;
            __pressTab = -2;
            __host.EndDrag(true);
            return;
        }

        if (__pressClose && CloseRect().Contains(e.X, e.Y))
        {
            DockPanel? p = __node.ActivePanel;
            __pressClose = false;
            __pressTab = -2;
            if (p != null)
                __host.Hide(p);

            return;
        }

        if (__pressPin && PinRect().Contains(e.X, e.Y))
        {
            DockPanel? p = __node.ActivePanel;
            __pressPin = false;
            __pressTab = -2;
            if (p != null && __node.Float != null)
                __host.Unfloat(p);
            else if (p != null)
                __host.AutoHide(p);

            return;
        }

        __pressClose = false;
        __pressPin = false;
        __pressTab = -2;
    }

    public override void OnCaptureLost()
    {
        if (__dragging)
            __host.EndDrag(false);

        __dragging = false;
        __pressTab = -2;
        __pressClose = false;
        __pressPin = false;
    }

    public override void OnMouseLeave()
    {
        if (__hoverTab >= 0 || __hoverClose || __hoverPin)
        {
            __hoverTab = -1;
            __hoverClose = false;
            __hoverPin = false;
            Invalidate();
        }
    }

    public override void OnPaint(Graphics g)
    {
        if (__node.IsDocument)
            return;

        Theme t = Theme;
        Font f = Font;
        bool active = __host.IsActive(__node);
        int ch = CaptionHeight;

        g.FillRectangle(t.Panel, 0, 0, Width, Height);

        // The caption.
        Color back = active ? t.Accent : t.ButtonFace;
        Color fore = active ? t.AccentText : t.Text;
        g.FillRectangle(back, 0, 0, Width, ch);

        DockPanel? cur = __node.ActivePanel;
        if (cur != null)
        {
            int x = t.Px(8);
            if (cur.HasIcon)
            {
                int s = IconSize;
                Icons.Draw(g, cur.Icon, x, (ch - s) / 2, s, fore);
                x += s + t.Px(5);
            }

            g.DrawString(cur.Title, f, fore, x, (ch - f.Height) / 2);

            Rectangle pr = PinRect();
            if (__hoverPin)
                g.FillRoundedRectangle(active ? t.Accent.Lighter(0.25f) : t.ButtonPressed, pr.X, pr.Y, pr.Width, pr.Height, t.Radius);

            Icons.Draw(g, __node.Float != null ? IconKind.Unpin : IconKind.Pin, pr.X + (pr.Width - IconSize) / 2, pr.Y + (pr.Height - IconSize) / 2, IconSize, fore);

            if (cur.Closable)
            {
                Rectangle c = CloseRect();
                if (__hoverClose)
                    g.FillRoundedRectangle(active ? t.Accent.Lighter(0.25f) : t.ButtonPressed, c.X, c.Y, c.Width, c.Height, t.Radius);

                int m = Math.Max(3, c.Width / 4);
                Pen pen = new Pen(fore, Math.Max(1, t.Px(1)));
                g.DrawLine(pen, c.X + m, c.Y + m, c.X + c.Width - m, c.Y + c.Height - m, true);
                g.DrawLine(pen, c.X + c.Width - m, c.Y + m, c.X + m, c.Y + c.Height - m, true);
            }
        }

        // The tabs, under the content.
        int th = TabsHeight;
        if (th > 0)
        {
            int y = Height - th;
            g.FillRectangle(t.Window, 0, y, Width, th);
            g.FillRectangle(t.Border, 0, y, Width, Math.Max(1, t.BorderWidth));

            int x = 0;
            for (int i = 0; i < __node.Panels.Count; i++)
            {
                DockPanel p = __node.Panels[i];
                int w = TabWidth(i);
                bool on = i == __node.Active;

                if (on)
                {
                    g.FillRectangle(t.Panel, x, y, w, th);
                    g.FillRectangle(t.Accent, x, y + th - Math.Max(2, t.Px(2)), w, Math.Max(2, t.Px(2)));
                }
                else if (i == __hoverTab)
                {
                    g.FillRectangle(t.ButtonHover, x, y + 1, w, th - 1);
                }

                int tx = x + t.Px(10);
                Color c = on ? t.Text : t.TextDisabled;
                if (p.HasIcon)
                {
                    Icons.Draw(g, p.Icon, tx, y + (th - IconSize) / 2, IconSize, c);
                    tx += IconSize + t.Px(5);
                }

                g.DrawString(p.Title, f, c, tx, y + (th - f.Height) / 2);
                x += w;
            }
        }
    }
}

// An auto-hidden panel that is out of its strip: a caption (title, the pin that docks it again, the close) over the panel. While it slides, the bounds are the part that is
// out; the content has its full size and is moved (the origin), the part that is behind the edge is cut.
internal class DockFlyout : Control
{
    private DockHost __host;
    private DockPanel __panel;
    private bool __hoverPin, __hoverClose;
    private int __fw, __fh, __ox, __oy;

    public DockFlyout(DockHost host, DockPanel panel)
    {
        __host = host;
        __panel = panel;
        Focusable = false;
        Controls.Add(panel);
    }

    public DockPanel Panel => __panel;

    // The part that is out (x, y, width, height in the host), the full size of the content and where its upper left corner is in the part.
    public void SetShown(int x, int y, int width, int height, int fullWidth, int fullHeight, int originX, int originY)
    {
        bool moved = __fw != fullWidth || __fh != fullHeight || __ox != originX || __oy != originY;
        __fw = fullWidth;
        __fh = fullHeight;
        __ox = originX;
        __oy = originY;
        SetBounds(x, y, width, height);
        if (moved)
        {
            RequestLayout();
            Invalidate();
        }
    }

    private int CaptionHeight => Font.Height + 2 * Theme.Px(4);
    private int IconSize => Icons.RowSize(Theme);

    private Rectangle CloseRect()
    {
        int s = Theme.Px(14);
        return new Rectangle(__fw - s - Theme.Px(6), (CaptionHeight - s) / 2, s, s);
    }

    private Rectangle PinRect()
    {
        Rectangle c = CloseRect();
        return new Rectangle(c.X - c.Width - Theme.Px(2), c.Y, c.Width, c.Height);
    }

    public override void LayoutChildren()
    {
        int top = CaptionHeight;
        int b = Math.Max(1, Theme.BorderWidth);
        __panel.SetBounds(__ox + b, __oy + top, Math.Max(0, __fw - 2 * b), Math.Max(0, __fh - top - b));
    }

    public override void OnMouseMove(MouseEvent e)
    {
        int x = e.X - __ox, y = e.Y - __oy;
        bool close = __panel.Closable && CloseRect().Contains(x, y);
        bool pin = PinRect().Contains(x, y);
        if (close != __hoverClose || pin != __hoverPin)
        {
            __hoverClose = close;
            __hoverPin = pin;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hoverClose || __hoverPin)
        {
            __hoverClose = false;
            __hoverPin = false;
            Invalidate();
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        int x = e.X - __ox, y = e.Y - __oy;
        if (PinRect().Contains(x, y))
            __host.Pin(__panel);
        else if (__panel.Closable && CloseRect().Contains(x, y))
            __host.Hide(__panel);
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        int ch = CaptionHeight;

        g.Save();
        g.Translate(__ox, __oy);

        g.FillRectangle(t.Panel, 0, 0, __fw, __fh);
        g.FillRectangle(t.ButtonFace, 0, 0, __fw, ch);

        int x = t.Px(8);
        if (__panel.HasIcon)
        {
            Icons.Draw(g, __panel.Icon, x, (ch - IconSize) / 2, IconSize, t.Text);
            x += IconSize + t.Px(5);
        }

        g.DrawString(__panel.Title, Font, t.Text, x, (ch - Font.Height) / 2);

        Rectangle pr = PinRect();
        if (__hoverPin)
            g.FillRoundedRectangle(t.ButtonPressed, pr.X, pr.Y, pr.Width, pr.Height, t.Radius);

        Icons.Draw(g, IconKind.Unpin, pr.X + (pr.Width - IconSize) / 2, pr.Y + (pr.Height - IconSize) / 2, IconSize, t.Text);

        if (__panel.Closable)
        {
            Rectangle c = CloseRect();
            if (__hoverClose)
                g.FillRoundedRectangle(t.ButtonPressed, c.X, c.Y, c.Width, c.Height, t.Radius);

            int m = Math.Max(3, c.Width / 4);
            Pen pen = new Pen(t.Text, Math.Max(1, t.Px(1)));
            g.DrawLine(pen, c.X + m, c.Y + m, c.X + c.Width - m, c.Y + c.Height - m, true);
            g.DrawLine(pen, c.X + c.Width - m, c.Y + m, c.X + m, c.Y + c.Height - m, true);
        }

        // The border: all round (the flyout lies over the layout).
        g.DrawRectangle(new Pen(t.Border, t.BorderWidth), 0, 0, __fw - 1, __fh - 1);
        g.Restore();
    }
}

// The small window that follows the pointer while a panel or a tab is dragged (it is seen also outside of the window of the host: there the panel gets a window of its own).
internal class DockGhostWindow : Window
{
    private DockGhostView __view;

    public DockGhostWindow(DockHost host, string title, int icon) : base("", 160, 28, WindowFlags.NoFrame | WindowFlags.Topmost | WindowFlags.NoActivate)
    {
        __view = new DockGhostView(title, icon);
        __view.Dock = System.Forms.Dock.Fill;
        Controls.Add(__view);
        RequestLayout();
        NativeWindow.Show();
    }

    // The window goes to the point (the screen); outside: the color tells that a window of its own will be made.
    public void Follow(int x, int y, bool outside)
    {
        NativeWindow.SetPosition(x, y);
        if (__view.Outside != outside)
        {
            __view.Outside = outside;
            __view.Invalidate();
        }
    }
}

internal class DockGhostView : Control
{
    private string __title;
    private int __icon;
    public bool Outside;

    public DockGhostView(string title, int icon)
    {
        __title = title;
        __icon = icon;
        Focusable = false;
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Color back = Outside ? t.Accent : t.ButtonFace;
        Color fore = Outside ? t.AccentText : t.Text;
        g.FillRectangle(back, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(t.Accent, Math.Max(1, t.BorderWidth)), 0, 0, Width - 1, Height - 1);

        int x = t.Px(8);
        if (__icon >= 0)
        {
            int s = Icons.RowSize(t);
            Icons.Draw(g, (IconKind)__icon, x, (Height - s) / 2, s, fore);
            x += s + t.Px(5);
        }

        g.DrawString(__title, Font, fore, x, (Height - Font.Height) / 2);
    }
}

// A window of a floating group: the group is shown in it as it is in the layout (a caption, the content, the tabs).
internal class DockFloatWindow : Window
{
    private DockHost __host;
    private DockFloat __float;
    private DockGroupView? __view;
    private bool __retired;

    public DockFloatWindow(DockHost host, DockFloat f) : base(TitleOf(f), Dip(host, f.Bounds.Width), Dip(host, f.Bounds.Height), WindowFlags.Resizable | WindowFlags.Tool)
    {
        __host = host;
        __float = f;
        NativeWindow.SetPosition(f.Bounds.X, f.Bounds.Y);
        this.Closing += OnClosing;
    }

    // Device pixels to the pixels that a window is asked for (they are multiplied by the scale of the screen).
    private static int Dip(DockHost host, int device)
    {
        int one = Math.Max(1, host.Theme.Px(100));
        return Math.Max(1, device * 100 / one);
    }

    private static string TitleOf(DockFloat f)
    {
        DockPanel? p = f.Group.ActivePanel;
        return p == null ? "" : p.Title;
    }

    // Shows the group again (its panels or the active tab changed).
    public void Fill()
    {
        if (__view != null)
        {
            __view.Controls.Clear();
            Controls.Remove(__view);
        }

        __view = new DockGroupView(__host, __float.Group);
        __view.Dock = System.Forms.Dock.Fill;
        Controls.Add(__view);
        Title = TitleOf(__float);
        RequestLayout();
    }

    // The system may give the size that was asked for a little after the window is shown (and the first picture was made at the old one): once more, then.
    public void Settle()
    {
        SyncSize();
        Application.StartTimer(60, false, () =>
        {
            if (!__retired && !IsClosed)
            {
                SyncSize();
                RequestLayout();
                Invalidate();
            }
        });
    }

    // The window is not wanted (any more): the panels are taken out of it, it closes when the event that is running is over.
    public void Retire()
    {
        if (__retired)
            return;

        __retired = true;
        if (__view != null)
        {
            __view.Controls.Clear();
            Controls.Remove(__view);
            __view = null;
        }

        Application.StartTimer(1, false, () => { Close(); });
    }

    private void OnClosing(CloseEvent e)
    {
        if (__retired)
            return;

        __retired = true;
        if (__view != null)
        {
            __view.Controls.Clear();
            __view = null;
        }

        __host.FloatClosed(__float);
    }
}

// The frame of the window that a drop would make: four thin windows without a frame (the pointer sees through the gaps: the compass under them stays visible).
internal class DockOutline
{
    private Window[] __bars = new Window[4];
    private int __w, __h, __t;
    private bool __shown;
    private int __x, __y;

    public DockOutline(DockHost host, int width, int height)
    {
        __w = width;
        __h = height;
        __t = Math.Max(2, host.Theme.Px(2));

        // The top and the bottom bars are wide, the left and the right bars are high.
        for (int i = 0; i < 4; i++)
        {
            bool wide = i < 2;
            int dw = Dip(host, wide ? width : __t), dh = Dip(host, wide ? __t : height);
            Window w = new Window("", dw, dh, WindowFlags.NoFrame | WindowFlags.Topmost | WindowFlags.NoActivate | WindowFlags.Tool);
            DockSolid s = new DockSolid();
            s.Dock = System.Forms.Dock.Fill;
            w.Controls.Add(s);
            __bars[i] = w;
        }
    }

    private static int Dip(DockHost host, int device)
    {
        int one = Math.Max(1, host.Theme.Px(100));
        return Math.Max(1, device * 100 / one);
    }

    // The frame has its upper left corner at the point (the screen); shown: it is seen.
    public void Follow(int x, int y, bool shown)
    {
        if (shown)
        {
            __bars[0].NativeWindow.SetPosition(x, y);
            __bars[1].NativeWindow.SetPosition(x, y + __h - __t);
            __bars[2].NativeWindow.SetPosition(x, y);
            __bars[3].NativeWindow.SetPosition(x + __w - __t, y);
        }

        if (shown != __shown)
        {
            __shown = shown;
            for (int i = 0; i < 4; i++)
            {
                if (shown)
                    __bars[i].NativeWindow.Show();
                else
                    __bars[i].NativeWindow.Hide();
            }
        }
    }

    public void Close()
    {
        for (int i = 0; i < 4; i++)
            __bars[i].Close();
    }
}

internal class DockSolid : Control
{
    public DockSolid()
    {
        Focusable = false;
    }

    public override void OnPaint(Graphics g)
    {
        g.FillRectangle(Theme.Accent, 0, 0, Width, Height);
    }
}
