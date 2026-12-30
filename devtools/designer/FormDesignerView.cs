/*
 *  April.Ide.Designer.dll
 *
 *  FormDesignerView: the designer of a `.form` file, beside its code. It shows the form that the text describes (FormSyntax, FormLoader: the real controls), the
 *  control that is selected (a click on it, or the caret of the code in it), the properties of the selection (a value is changed in its box: the text of the file is
 *  changed), and what adds and deletes a control. The text is the one thing that is kept: every change is an edit of the text of the document, and the view is made again
 *  from it, so the undo of the editor is the undo of the designer.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Reflection;
using System.Forms.Platform;
using System.Resources;
using April.DevTools.Languages;
using April.DevTools.Controls;
using April.DevTools.Processes;
using April.DevTools.Workspace;
using April.Ide.Core;

// Over the form: it takes the mouse, so that the controls of the form do not work, and draws the selection.
public class DesignGlass : Control
{
    public FormDesignerView View;

    public DesignGlass(FormDesignerView view)
    {
        View = view;
        Focusable = true;
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (e.Control && e.Key == Key.C) { View.CopySelected(); e.Handled = true; return; }
        if (e.Control && e.Key == Key.X) { View.CutSelected(); e.Handled = true; return; }
        if (e.Control && e.Key == Key.V) { View.Paste(); e.Handled = true; return; }
        if (e.Control && e.Key == Key.A) { View.SelectAll(); e.Handled = true; return; }
        if (e.Control && e.Key == Key.D) { View.Duplicate(); e.Handled = true; return; }

        switch (e.Key)
        {
            case Key.Delete: View.DeleteSelected(); e.Handled = true; break;
            case Key.F2: View.Rename(); e.Handled = true; break;
            case Key.Escape: if (View.Armed.Length > 0) { View.SetArmed(""); e.Handled = true; } break;
            case Key.Left: View.Nudge(-1, 0, e.Shift); e.Handled = true; break;
            case Key.Right: View.Nudge(1, 0, e.Shift); e.Handled = true; break;
            case Key.Up: View.Nudge(0, -1, e.Shift); e.Handled = true; break;
            case Key.Down: View.Nudge(0, 1, e.Shift); e.Handled = true; break;
        }
    }

    // What the mouse does: 0 nothing, 1 moves the selected control, 2 resizes it by a handle, 3 drags it to another place in the order of its container, 4 sizes the form, 5 draws a frame that selects.
    private int __dropIndex = -1;
    private string __dockEdge = "";                         // the edge that a tool strip that is dragged goes to
    private FormNode? __dropParent;
    private int __lastX, __lastY;
    private int __mode;
    private int __handle;
    private List<FormNode> __others = new List<FormNode>();       // the other nodes that move with the selected one
    private List<Rectangle> __otherStarts = new List<Rectangle>();
    private FormNode? __scope;                                  // the container of a frame that is drawn (mode 5)
    private Rectangle __frame;
    private int __startX, __startY;
    private Rectangle __start;
    private Rectangle __now;
    private FormNode? __node;
    private Control? __forward;                     // the control that has the mouse while it is down (the bar of a split container)
    private int __forwardX, __forwardY;             // the glass point minus the point of the control
    private List<int> __guideX = new List<int>();   // the guide lines that show while a control is moved or resized (the points of the glass)
    private List<int> __guideY = new List<int>();

    // Where a control from the toolbox would be put (the glass); null: nowhere.
    public Rectangle? Hint;

    public const int HandleCount = 8;

    // The rectangle of a handle (0 NW, 1 N, 2 NE, 3 E, 4 SE, 5 S, 6 SW, 7 W) of a selection.
    public static Rectangle HandleRect(Rectangle r, int handle, int size)
    {
        int cx = r.X + r.Width / 2 - size / 2, cy = r.Y + r.Height / 2 - size / 2;
        int left = r.X - size / 2, right = r.X + r.Width - size / 2, top = r.Y - size / 2, bottom = r.Y + r.Height - size / 2;
        switch (handle)
        {
            case 0: return new Rectangle(left, top, size, size);
            case 1: return new Rectangle(cx, top, size, size);
            case 2: return new Rectangle(right, top, size, size);
            case 3: return new Rectangle(right, cy, size, size);
            case 4: return new Rectangle(right, bottom, size, size);
            case 5: return new Rectangle(cx, bottom, size, size);
            case 6: return new Rectangle(left, bottom, size, size);
        }

        return new Rectangle(left, cy, size, size);
    }

    // The handle at the point, -1 when there is none.
    public int HandleAt(Rectangle selection, int x, int y)
    {
        int size = Theme.Px(8);
        for (int i = 0; i < HandleCount; i++)
            if (HandleRect(selection, i, size + 2).Contains(x, y))
                return i;

        return -1;
    }

    // The new rectangle when the handle is moved by (dx, dy); the width and the height are not less than 8.
    public static new Rectangle Resized(Rectangle r, int handle, int dx, int dy)
    {
        int left = r.X, top = r.Y, right = r.X + r.Width, bottom = r.Y + r.Height;
        if (handle == 0 || handle == 6 || handle == 7) left += dx;
        if (handle == 0 || handle == 1 || handle == 2) top += dy;
        if (handle == 2 || handle == 3 || handle == 4) right += dx;
        if (handle == 4 || handle == 5 || handle == 6) bottom += dy;
        if (right - left < 8)
        {
            if (handle == 0 || handle == 6 || handle == 7) left = right - 8; else right = left + 8;
        }

        if (bottom - top < 8)
        {
            if (handle == 0 || handle == 1 || handle == 2) top = bottom - 8; else bottom = top + 8;
        }

        return new Rectangle(left, top, right - left, bottom - top);
    }

    // The rectangle with the edges that the handle moves put on the grid (handle -1: the whole rectangle is moved, its corner is put on it).
    public static Rectangle SnapRect(Rectangle r, int handle, int grid)
    {
        if (grid <= 1)
            return r;

        if (handle < 0)
            return new Rectangle(Snap(r.X, grid), Snap(r.Y, grid), r.Width, r.Height);

        int left = r.X, top = r.Y, right = r.X + r.Width, bottom = r.Y + r.Height;
        if (handle == 0 || handle == 6 || handle == 7) left = Snap(left, grid);
        if (handle == 0 || handle == 1 || handle == 2) top = Snap(top, grid);
        if (handle == 2 || handle == 3 || handle == 4) right = Snap(right, grid);
        if (handle == 4 || handle == 5 || handle == 6) bottom = Snap(bottom, grid);
        if (right - left < 8) { if (handle == 0 || handle == 6 || handle == 7) left = right - 8; else right = left + 8; }
        if (bottom - top < 8) { if (handle == 0 || handle == 1 || handle == 2) top = bottom - 8; else bottom = top + 8; }
        return new Rectangle(left, top, right - left, bottom - top);
    }

    public static int Snap(int value, int grid) => grid <= 1 ? value : (value + grid / 2) / grid * grid;

    public override void OnMouseDown(MouseEvent e)
    {
        __mode = 0;
        if (e.Button == MouseButton.Right)
        {
            // (the menu of the right button works on what is under the mouse)
            View.PickAt(e.X, e.Y);
            return;
        }

        if (View.Armed.Length > 0)
        {
            View.Drop(e.X, e.Y);
            return;
        }

        // the shift key: the control is added to the selection, or taken out of it
        if ((e.Modifiers & Modifiers.Shift) != 0)
        {
            View.ToggleAt(e.X, e.Y);
            return;
        }

        // a control that works in the designer (the bar of a split container) gets the mouse
        int lx, ly;
        Control? mouse = View.DesignMouseTarget(e.X, e.Y, out lx, out ly);
        if (mouse != null)
        {
            View.SelectControl(mouse);
            __forward = mouse;
            __forwardX = e.X - lx;
            __forwardY = e.Y - ly;
            mouse.OnMouseDown(new MouseEvent(lx, ly, e.Button, e.Clicks, e.Modifiers));
            return;
        }

        FormNode? selected = View.Selected;
        Rectangle? r = View.SelectionRect(this);

        // several controls are selected: the mouse over one of them moves them all
        List<FormNode> many = View.SelectedNodes();
        if (many.Count > 1)
        {
            Rectangle? group = GroupRect();
            int gh = group == null ? -1 : HandleAt(group.Value, e.X, e.Y);
            if (gh >= 0)
            {
                Begin(6, many[0], gh, e);
                __others.Clear();
                __otherStarts.Clear();
                Rectangle u = new Rectangle(0, 0, 0, 0);
                for (int k = 0; k < many.Count; k++)
                {
                    Rectangle? ob = View.BoundsOf(many[k]);
                    if (ob == null)
                        continue;

                    if (__others.Count == 0)
                        u = ob.Value;
                    else
                    {
                        int l = Math.Min(u.X, ob.Value.X), t = Math.Min(u.Y, ob.Value.Y);
                        int rr = Math.Max(u.X + u.Width, ob.Value.X + ob.Value.Width), bb = Math.Max(u.Y + u.Height, ob.Value.Y + ob.Value.Height);
                        u = new Rectangle(l, t, rr - l, bb - t);
                    }

                    __others.Add(many[k]);
                    __otherStarts.Add(ob.Value);
                }

                __start = u;
                __now = u;
                return;
            }

            List<Rectangle> rects = View.SelectionRects(this);
            for (int i = 0; i < rects.Count; i++)
            {
                if (rects[i].Contains(e.X, e.Y))
                {
                    Begin(1, many[0], -1, e);
                    __others.Clear();
                    __otherStarts.Clear();
                    for (int k = 1; k < many.Count; k++)
                    {
                        Rectangle? ob = View.BoundsOf(many[k]);
                        if (ob != null)
                        {
                            __others.Add(many[k]);
                            __otherStarts.Add(ob.Value);
                        }
                    }

                    return;
                }
            }
        }

        // the form has handles on its right, its bottom and its corner: they set its size
        if (selected != null && r != null && selected.IsForm)
        {
            int fh = HandleAt(r.Value, e.X, e.Y);
            if (fh == 3 || fh == 4 || fh == 5)
            {
                Begin(4, selected, fh, e);
                return;
            }
        }

        if (selected != null && r != null && View.CanMove(selected) && many.Count < 2)
        {
            int h = HandleAt(r.Value, e.X, e.Y);
            if (h >= 0)
            {
                Begin(2, selected, h, e);
                return;
            }
        }

        View.PickAt(e.X, e.Y);
        selected = View.Selected;

        // a frame drawn on the form (or, with the control key, in the container that is under the mouse) selects the controls that it touches
        if (selected != null && ((selected.IsForm && View.InClient(e.X, e.Y)) || (e.Modifiers & Modifiers.Control) != 0))
        {
            FormNode scope = selected;
            if (!scope.IsForm && scope.Children.Count == 0 && scope.Parent != null)
                scope = scope.Parent;

            __mode = 5;
            __scope = scope;
            __startX = e.X;
            __startY = e.Y;
            __frame = new Rectangle(e.X, e.Y, 0, 0);
            __node = null;
            return;
        }

        if (selected != null && View.CanMove(selected))
            Begin(1, selected, -1, e);
        else if (selected != null && View.CanReorder(selected))
        {
            Begin(3, selected, -1, e);
            __dropIndex = -1;
        }
    }

    // The rectangle around the selected controls (in the coordinates of the glass); null when there are not several, or one of them cannot be resized by the mouse.
    private Rectangle? GroupRect()
    {
        List<FormNode> nodes = View.SelectedNodes();
        if (nodes.Count < 2)
            return null;

        for (int i = 0; i < nodes.Count; i++)
            if (!View.CanMove(nodes[i]))
                return null;

        List<Rectangle> rects = View.SelectionRects(this);
        if (rects.Count != nodes.Count)
            return null;

        int left = rects[0].X, top = rects[0].Y, right = rects[0].X + rects[0].Width, bottom = rects[0].Y + rects[0].Height;
        for (int i = 1; i < rects.Count; i++)
        {
            left = Math.Min(left, rects[i].X);
            top = Math.Min(top, rects[i].Y);
            right = Math.Max(right, rects[i].X + rects[i].Width);
            bottom = Math.Max(bottom, rects[i].Y + rects[i].Height);
        }

        return new Rectangle(left, top, right - left, bottom - top);
    }

    // The controls of a group take their places in the rectangle that the group was made (they were in __start): each one is scaled as the group is.
    private void ScaleGroup(Rectangle now)
    {
        for (int i = 0; i < __others.Count; i++)
        {
            Rectangle o = __otherStarts[i];
            int x = now.X + (o.X - __start.X) * now.Width / Math.Max(1, __start.Width);
            int y = now.Y + (o.Y - __start.Y) * now.Height / Math.Max(1, __start.Height);
            int w = Math.Max(4, o.Width * now.Width / Math.Max(1, __start.Width));
            int h = Math.Max(4, o.Height * now.Height / Math.Max(1, __start.Height));
            View.Preview(__others[i], new Rectangle(x, y, w, h));
        }
    }

    // The pointer over a handle shows the way that it resizes: the form has the handles E, SE and S only.
    private void ShowHandleCursor(int x, int y)
    {
        // a control that works in the designer (the bar of a split container) shows the cursor that it has over its bar
        int bx, by;
        Control? bar = View.DesignMouseTarget(x, y, out bx, out by);
        if (bar != null)
        {
            bar.OnMouseMove(new MouseEvent(bx, by, MouseButton.Left, 0, Modifiers.None));
            Cursor = bar.Cursor;
            return;
        }

        CursorKind kind = CursorKind.Arrow;
        FormNode? selected = View.Selected;
        bool group = View.SelectedNodes().Count > 1;
        Rectangle? r = group ? GroupRect() : View.SelectionRect(this);
        if (selected != null && r != null && View.Armed.Length == 0 && (group || selected.IsForm || View.CanMove(selected)))
        {
            int h = HandleAt(r.Value, x, y);
            if (h >= 0 && (group || !selected.IsForm || h == 3 || h == 4 || h == 5))
            {
                switch (h)
                {
                    case 0:
                    case 4:
                        kind = CursorKind.SizeNWSE;
                        break;
                    case 2:
                    case 6:
                        kind = CursorKind.SizeNESW;
                        break;
                    case 1:
                    case 5:
                        kind = CursorKind.SizeNS;
                        break;
                    default:
                        kind = CursorKind.SizeWE;
                        break;
                }
            }
        }

        // over a control of several that are selected: they are moved all
        if (kind == CursorKind.Arrow && View.SelectedNodes().Count > 1)
        {
            List<Rectangle> rects = View.SelectionRects(this);
            for (int i = 0; i < rects.Count; i++)
                if (rects[i].Contains(x, y))
                    kind = CursorKind.SizeAll;
        }

        Cursor = kind;
    }

    private void Begin(int mode, FormNode node, int handle, MouseEvent e)
    {
        __mode = mode;
        __handle = handle;
        __node = node;
        __startX = e.X;
        __startY = e.Y;
        Rectangle? b = View.BoundsOf(node);
        __start = b == null ? new Rectangle(0, 0, 0, 0) : b.Value;
        __now = __start;
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__forward != null)
        {
            Cursor = __forward.Cursor;
            __forward.OnMouseMove(new MouseEvent(e.X - __forwardX, e.Y - __forwardY, e.Button, e.Clicks, e.Modifiers));
            Invalidate();
            return;
        }

        if (__mode == 5)
        {
            int fx = Math.Min(__startX, e.X), fy = Math.Min(__startY, e.Y);
            __frame = new Rectangle(fx, fy, Math.Abs(e.X - __startX), Math.Abs(e.Y - __startY));
            Invalidate();
            return;
        }

        if (__mode == 0 || __node == null)
        {
            if (__mode == 0)
                ShowHandleCursor(e.X, e.Y);

            return;
        }

        int dx = e.X - __startX, dy = e.Y - __startY;

        // a control that has a fixed height (a combo box) is not made higher or lower
        Control? sized = __mode == 2 && View.Loaded != null ? View.Loaded.ControlOf(__node) : null;
        if (sized != null && sized.FixedHeight > 0)
            dy = 0;
        if (__mode == 3)
        {
            // (the drag begins after a few pixels, so that a click does not move the control)
            __dockEdge = Math.Abs(dx) + Math.Abs(dy) < 4 || __node.TypeName != "ToolStrip" ? "" : View.StripEdgeAt(__node, e.X, e.Y);
            if (__dockEdge == View.DockOf(__node))
                __dockEdge = "";

            __dropParent = Math.Abs(dx) + Math.Abs(dy) < 4 || __dockEdge.Length > 0 ? null : View.DropParent(__node, e.X, e.Y);
            __dropIndex = __dropParent == null ? -1 : View.DropIndexIn(__dropParent, __node, e.X, e.Y);
            __lastX = e.X;
            __lastY = e.Y;
            Invalidate();
            return;
        }

        __lastX = e.X;
        __lastY = e.Y;
        if (__mode == 6)
        {
            __now = SnapRect(Resized(__start, __handle, dx, dy), __handle, View.SnapGrid);
            ScaleGroup(__now);
            Invalidate();
            return;
        }

        __now = __mode == 1 ? new Rectangle(__start.X + dx, __start.Y + dy, __start.Width, __start.Height) : Resized(__start, __handle, dx, dy);
        if (__mode == 4)
        {
            // the form is snapped by its size (it is not in a container)
            Rectangle local = SnapRect(new Rectangle(0, 0, __now.Width, __now.Height), __handle, View.SnapGrid);
            __now = new Rectangle(__now.X, __now.Y, local.Width, local.Height);
        }
        else
        {
            __now = SnapRect(__now, __mode == 1 ? -1 : __handle, View.SnapGrid);
            __guideX.Clear();
            __guideY.Clear();
            if (View.Guides && __node.Parent != null)
                __now = View.AlignGuides(__node, __now, __mode == 1 ? -1 : __handle, __guideX, __guideY);
        }
        View.Preview(__node, __now);
        if (__mode == 1)
        {
            // the others move by the same way
            int mx = __now.X - __start.X, my = __now.Y - __start.Y;
            for (int i = 0; i < __others.Count; i++)
                View.Preview(__others[i], new Rectangle(__otherStarts[i].X + mx, __otherStarts[i].Y + my, __otherStarts[i].Width, __otherStarts[i].Height));
        }

        Invalidate();
    }

    public override void OnMouseUp(MouseEvent e)
    {
        EndForward(e.X, e.Y);
        Finish();
    }

    public override void OnCaptureLost()
    {
        EndForward(__forwardX, __forwardY);
        Finish();
    }

    // The mouse is up over the control that had it: it is told, and the change that it made is written in the text.
    private void EndForward(int x, int y)
    {
        Control? c = __forward;
        if (c == null)
            return;

        __forward = null;
        c.OnMouseUp(new MouseEvent(x - __forwardX, y - __forwardY, MouseButton.Left, 1, Modifiers.None));
        View.CommitSplitter(c);
    }

    // The rectangle that the mouse made is written in the text, when it is not the one that the control had.
    private void Finish()
    {
        int mode = __mode;
        FormNode? node = __node;
        int drop = __dropIndex;
        FormNode? target = __dropParent;
        __dropParent = null;
        string edge = __dockEdge;
        __dockEdge = "";
        __mode = 0;
        __node = null;
        __dropIndex = -1;
        __guideX.Clear();
        __guideY.Clear();
        if (mode == 5)
        {
            FormNode? scope = __scope;
            __scope = null;
            if (scope != null)
            {
                List<FormNode> hit = View.NodesIn(scope, __frame, this);
                if (hit.Count > 0)
                    View.SelectMany(hit);
            }

            Invalidate();
            return;
        }

        if (mode == 6 && node != null)
        {
            List<FormNode> all = new List<FormNode>();
            all.AddRange(__others);
            __others.Clear();
            __otherStarts.Clear();
            if (__now.X != __start.X || __now.Y != __start.Y || __now.Width != __start.Width || __now.Height != __start.Height)
                View.CommitMany(all, true);

            return;
        }

        if (mode == 1 && node != null && __others.Count > 0)
        {
            List<FormNode> group = new List<FormNode>();
            group.Add(node);
            group.AddRange(__others);
            __others.Clear();
            __otherStarts.Clear();
            if (__now.X != __start.X || __now.Y != __start.Y)
                View.CommitMany(group);
            else
                View.PickAt(__startX, __startY);

            return;
        }

        if (mode == 3 && node != null && edge.Length > 0)
        {
            View.SetDock(node, edge);
            Invalidate();
            return;
        }

        if (mode == 3 && node != null && drop >= 0 && target != null)
        {
            View.MoveTo(node, target, drop, __lastX, __lastY);
            Invalidate();
            return;
        }

        if (mode == 4 && node != null)
        {
            if (__now.Width != __start.Width || __now.Height != __start.Height)
                View.CommitFormSize(__now.Width, __now.Height);

            return;
        }

        // A control that is moved and let go over another container goes into it, where it was put.
        if (mode == 1 && node != null && node.Parent != null)
        {
            FormNode? other = View.DropParent(node, __lastX, __lastY);
            Rectangle? r = View.SelectionRect(this);
            if (other != null && other != node.Parent && r != null && View.MoveTo(node, other, other.Children.Count, r.Value.X, r.Value.Y))
                return;
        }

        if (mode != 0 && node != null && (__now.X != __start.X || __now.Y != __start.Y || __now.Width != __start.Width || __now.Height != __start.Height))
            View.Commit(node, __now, mode == 2);
    }

    // The frame of the form: a title bar (the icon, the title, the buttons of a window) and a border; a control has its border only.
    public override void OnPaint(Graphics g)
    {
        Rectangle? frame = View.FrameRect();
        if (frame == null || View.Loaded == null)
            return;

        Theme t = Theme;
        Rectangle f = frame.Value;
        Pen border = new Pen(t.Border, 1);
        if (View.HasFrame)
        {
            int title = View.TitleHeight;
            g.FillRectangle(t.ButtonFace, f.X, f.Y, f.Width, title + 1);
            int size = Icons.RowSize(t), iy = f.Y + (title - size) / 2;
            Icons.Draw(g, IconKind.AppLogo, f.X + t.Px(8), iy, size, t.Text);
            g.DrawString(View.Loaded.Title, t.Font, t.Text, f.X + t.Px(8) * 2 + size, f.Y + (title - t.Font.Height) / 2);

            // the buttons of the window: minimize, maximize and close
            Pen glyph = new Pen(t.Text, 1);
            int cell = title, gx = f.X + f.Width - 3 * cell, gy = f.Y + title / 2, a = Math.Max(3, cell / 6);
            g.DrawLine(glyph, gx + cell / 2 - a, gy, gx + cell / 2 + a, gy);
            g.DrawRectangle(glyph, gx + cell + cell / 2 - a, gy - a, 2 * a, 2 * a);
            g.DrawLine(glyph, gx + 2 * cell + cell / 2 - a, gy - a, gx + 2 * cell + cell / 2 + a, gy + a, true);
            g.DrawLine(glyph, gx + 2 * cell + cell / 2 - a, gy + a, gx + 2 * cell + cell / 2 + a, gy - a, true);
        }

        g.DrawRectangle(border, f.X, f.Y, f.Width, f.Height);
    }

    public override void OnPaintOverlay(Graphics g)
    {
        // the guides: the lines that the edges of the control that is moved are on, with the ones of the others
        if (View.Loaded != null && (__guideX.Count > 0 || __guideY.Count > 0))
        {
            Rectangle root = View.Loaded.Root.Bounds;
            Color guide = Color.FromArgb(255, 0, 170);
            for (int i = 0; i < __guideX.Count; i++)
                g.FillRectangle(guide, __guideX[i], root.Y, 1, root.Height);

            for (int i = 0; i < __guideY.Count; i++)
                g.FillRectangle(guide, root.X, __guideY[i], root.Width, 1);
        }

        if (Hint != null)
        {
            Rectangle h = Hint.Value;
            g.DrawRectangle(new Pen(Color.FromArgb(0, 120, 212), 1), h.X, h.Y, h.Width, h.Height);
        }

        // while the mouse moves or resizes: the grid in the form, and the size
        if (__mode != 0 && __mode != 3 && __node != null && View.Loaded != null && View.SnapGrid > 1)
        {
            Rectangle root = View.Loaded.Root.Bounds;
            Color dot = Color.FromArgb(90, 128, 128, 128);
            for (int gy = View.SnapGrid; gy < root.Height; gy += View.SnapGrid)
                for (int gx = View.SnapGrid; gx < root.Width; gx += View.SnapGrid)
                    g.FillRectangle(dot, root.X + gx, root.Y + gy, 1, 1);
        }

        if ((__mode == 2 || __mode == 4 || __mode == 6) && __node != null)
        {
            Theme t = Theme;
            string size = __now.Width + " x " + __now.Height;
            int w = t.Font.MeasureWidth(size) + t.Px(10), h = t.Font.Height + t.Px(6);
            g.FillRectangle(t.ButtonFace, __lastX + t.Px(12), __lastY + t.Px(12), w, h);
            g.DrawRectangle(new Pen(t.Border, 1), __lastX + t.Px(12), __lastY + t.Px(12), w, h);
            g.DrawString(size, t.Font, t.Text, __lastX + t.Px(17), __lastY + t.Px(15));
        }

        if (__mode == 3 && __node != null && __dockEdge.Length > 0)
        {
            Rectangle? band = View.StripEdgeRect(__node, __dockEdge);
            if (band != null)
            {
                g.FillRectangle(Color.FromArgb(50, 0, 120, 212), band.Value.X, band.Value.Y, band.Value.Width, band.Value.Height);
                g.DrawRectangle(new Pen(Color.FromArgb(0, 120, 212), 2), band.Value.X, band.Value.Y, band.Value.Width, band.Value.Height);
            }
        }

        if (__mode == 3 && __node != null && __dropIndex >= 0 && __dropParent != null)
        {
            Rectangle? line = View.DropLineIn(__dropParent, __node, __dropIndex);
            if (line != null)
                g.FillRectangle(Color.FromArgb(0, 120, 212), line.Value.X, line.Value.Y, line.Value.Width, line.Value.Height);
        }

        if (__mode == 5)
        {
            Color frameColor = Color.FromArgb(0, 120, 212);
            g.FillRectangle(Color.FromArgb(40, 0, 120, 212), __frame.X, __frame.Y, __frame.Width, __frame.Height);
            g.DrawRectangle(new Pen(frameColor, 1), __frame.X, __frame.Y, __frame.Width, __frame.Height);
        }

        if (View.SelectedNodes().Count > 1)
        {
            // several are selected: each has its frame, the main one is the strong
            List<Rectangle> rects = View.SelectionRects(this);
            for (int i = 0; i < rects.Count; i++)
            {
                Rectangle q = rects[i];
                g.DrawRectangle(new Pen(i == 0 ? Color.FromArgb(0, 120, 212) : Color.FromArgb(110, 170, 225), 2), q.X, q.Y, q.Width, q.Height);
            }

            // the handles around all of them
            Rectangle? around = GroupRect();
            if (around != null)
            {
                int size = Theme.Px(8);
                Color accent = Color.FromArgb(0, 120, 212);
                for (int i = 0; i < HandleCount; i++)
                {
                    Rectangle h = HandleRect(around.Value, i, size);
                    g.FillRectangle(Color.FromArgb(255, 255, 255), h.X, h.Y, h.Width, h.Height);
                    g.DrawRectangle(new Pen(accent, 1), h.X, h.Y, h.Width, h.Height);
                }
            }

            return;
        }

        Rectangle? r = View.SelectionRect(this);
        if (r != null)
        {
            Rectangle b = r.Value;
            Color accent = Color.FromArgb(0, 120, 212);
            g.DrawRectangle(new Pen(accent, 2), b.X, b.Y, b.Width, b.Height);
            FormNode? node = View.Selected;
            if (node != null && node.IsForm)
            {
                // the handles of the form: its right, its bottom and its corner
                int size = Theme.Px(8);
                for (int i = 3; i <= 5; i++)
                {
                    Rectangle h = HandleRect(b, i, size);
                    g.FillRectangle(Color.FromArgb(255, 255, 255), h.X, h.Y, h.Width, h.Height);
                    g.DrawRectangle(new Pen(accent, 1), h.X, h.Y, h.Width, h.Height);
                }
            }
            else if (node != null && View.CanMove(node))
            {
                int size = Theme.Px(8);
                for (int i = 0; i < HandleCount; i++)
                {
                    Rectangle h = HandleRect(b, i, size);
                    g.FillRectangle(Color.FromArgb(255, 255, 255), h.X, h.Y, h.Width, h.Height);
                    g.DrawRectangle(new Pen(accent, 1), h.X, h.Y, h.Width, h.Height);
                }
            }
        }
    }
}

public class TextChange
{
    public int Position, Length;
    public string Text;

    public TextChange(int position, int length, string text)
    {
        Position = position;
        Length = length;
        Text = text;
    }
}

public class FormDesignerView : Panel, IPropertyProvider
{
    private Document __document;
    private Panel __surface = new Panel();
    private DesignGlass __glass;
    private Panel __bar = new Panel();
    private ComponentTray __tray;
    private MenuEditor __menus;
    private ToolStripEditor __strips;
    private StatusBarEditor __status2;
    private TabEditor __tabs;
    private DataGridEditor __grids;
    private ListViewColumnEditor __lists;
    private ChartSeriesEditor __series;
    private TreeNodeEditor __trees;
    private string __armed = "";                        // the type of the tool that is chosen in the toolbox ("" when there is none)
    private Label __status = new Label("");
    private Panel __errorBar = new Panel();             // the red strip at the top: the text has a syntax error, the form that is shown is the last one that was right
    private Label __errorText = new Label("");
    private Button __errorGo = new Button("Go to error");
    private int __errorLine;
    private ComboBox __themeBox = new ComboBox();
    private static int __previewDefault;                // Light: the theme that the forms are shown in (the choice is kept while the IDE runs)
    private FormPropertySource __source;
    private Dictionary<string, Bitmap> __images = new Dictionary<string, Bitmap>();     // the decoded images of the res file, by their text

    private FormFile? __file;
    private LoadedForm? __loaded;
    private List<List<int>> __extra = new List<List<int>>();   // the other selected nodes (when a frame selected several): their paths
    private List<int> __path = new List<int>();         // the selected node: the indexes of the children from the form
    private bool __editing;                             // an edit of this view is in the buffer

    // The tool that is chosen changed (the toolbox shows it).
    public event Action ArmedChanged;

    // The grid that a control that is moved or resized by the mouse is put on (pixels; 0 or 1: none).
    public int SnapGrid = 8;

    // Whether a control that is moved or resized goes to the lines of the others (and a guide shows).
    public bool Guides = true;

    // The text of the properties of a new control: `text: "Label", width: 80, height: 20` (the size is not told in a Grid and a StackPanel).
    public static string DefaultsOf(string type, bool positioned, int x, int y)
    {
        string text = "";
        int w = 100, h = 24;
        switch (type)
        {
            case "Label": text = "text: \"Label\""; w = 80; h = 20; break;
            case "Button": text = "text: \"Button\""; w = 80; h = 26; break;
            case "CheckBox": text = "text: \"CheckBox\""; w = 100; h = 20; break;
            case "RadioButton": text = "text: \"RadioButton\""; w = 110; h = 20; break;
            case "LinkLabel": text = "text: \"LinkLabel\""; w = 80; h = 20; break;
            case "GroupBox": text = "text: \"GroupBox\""; w = 160; h = 100; break;
            case "ProgressBar": w = 150; h = 18; break;
            case "TrackBar": w = 150; h = 28; break;
            case "NumericUpDown": w = 90; h = 26; break;
            case "DateTimePicker": w = 130; h = 26; break;
            case "MonthCalendar": w = 224; h = 200; break;
            case "ListView": w = 240; h = 140; break;
            case "ListBox": w = 120; h = 100; break;
            case "CheckedListBox": w = 140; h = 100; break;
            case "RichTextBox": w = 200; h = 100; break;
            case "DataGrid": w = 300; h = 150; break;
            case "PropertyGrid": w = 240; h = 300; break;
            case "Chart": w = 360; h = 240; break;
            case "PrintPreviewControl": w = 300; h = 220; break;
            case "MaskedTextBox": text = "mask: \"000-0000\""; w = 120; h = 26; break;
            case "TreeView": w = 120; h = 100; break;
            case "SplitContainer": w = 200; h = 120; break;
            case "TabControl": w = 200; h = 120; break;
            case "ToolStrip": w = 200; h = 28; break;
            case "ToolStripContainer": w = 300; h = 200; break;
            case "StatusBar": w = 200; h = 22; break;
            case "PictureBox": w = 100; h = 80; break;
            case "Panel": w = 120; h = 80; break;
            case "Grid": w = 160; h = 100; break;
            case "StackPanel": w = 120; h = 80; break;
            case "FlowPanel": w = 200; h = 100; break;
        }

        if (!positioned)
            return text;

        string frame = "x: " + x + ", y: " + y + ", width: " + w + ", height: " + h;
        return text.Length > 0 ? text + ", " + frame : frame;
    }

    // Whether the controls of the type hold others.
    public static bool IsContainer(string type) => type == "Panel" || type == "Grid" || type == "StackPanel" || type == "FlowPanel" || type == "GroupBox" || type == "ToolStripContainer" || type == "TabPage";

    // The properties of a new control in a container: where the container puts the children by itself, no place is given (a container of strips docks them).
    public static string DefaultsIn(string parentType, string type, int x, int y)
    {
        bool positioned = parentType != "Grid" && parentType != "StackPanel" && parentType != "FlowPanel" && parentType != "ToolStripContainer";
        if (parentType == "FlowPanel")
        {
            // the children of a flow keep their sizes, and have no place
            string sized = DefaultsOf(type, true, x, y);
            return sized.Replace("x: " + x + ", y: " + y + ", ", "");
        }

        if (parentType == "TabControl" && type == "TabPage")
            return "text: \"Page\"";

        // a tool strip is docked at the top of what it is put in (a form, a panel), and a container of strips fills it, as in Visual Studio
        if (type == "ToolStrip" && parentType != "ToolStripContainer")
            return "dock: top";
        if (type == "ToolStripContainer" && parentType != "ToolStripContainer")
            return "dock: fill";

        string text = DefaultsOf(type, positioned, x, y);
        if (parentType != "ToolStripContainer")
            return text;

        if (type == "ToolStripContainer")
            text = "";

        string dock = type == "ToolStrip" ? "dock: top" : "dock: fill";
        return text.Length > 0 ? text + ", " + dock : dock;
    }

    // ---- the frame of the form: a window has a title bar, a control has its border only; the form is at ClientOrigin of the surface, the dark ground is around it

    public bool HasFrame => __loaded != null && __loaded.IsWindow;

    public int TitleHeight => Theme.Px(28);

    public Point ClientOrigin
    {
        get
        {
            int m = Theme.Px(24);
            if (HasFrame)
                return new Point(m + 1, m + TitleHeight + MenuHeight + 1);

            return new Point(m + 1, m + 1);
        }
    }

    // The rectangle of the frame (the title bar and the border) in the coordinates of the glass; null when there is no form.
    public Rectangle? FrameRect()
    {
        if (__loaded == null)
            return null;

        Rectangle c = __loaded.Root.Bounds;
        return HasFrame ? new Rectangle(c.X - 1, c.Y - TitleHeight - MenuHeight - 1, c.Width + 2, c.Height + TitleHeight + MenuHeight + 2) : new Rectangle(c.X - 1, c.Y - 1, c.Width + 2, c.Height + 2);
    }

    // The tool that is chosen ("" when there is none): the next click on the form puts a control of its type there.
    public string Armed => __armed;

    public void Arm(string type)
    {
        SetArmed(__armed == type ? "" : type);
    }

    public void SetArmed(string type)
    {
        if (__armed == type)
            return;

        __armed = type;
        __status.Text = __armed.Length > 0 ? "click on the form to put a " + __armed : (__loaded == null ? "" : __loaded.Title);
        if (ArmedChanged != null)
            ArmedChanged();
    }

    // A control of the type is put in the container that is selected (or holds the selected control), at a place near its corner; it is the selected one.
    public void AddToSelection(string type)
    {
        if (__file == null || __file.Forms.Count == 0)
            return;

        FormNode? node = Selected;
        if (node == null)
            node = __file.Forms[0];

        // a component has no place: the form owns it
        bool component = ToolboxCatalog.IsComponent(type);
        if (component)
            node = __file.Forms[0];

        while (node != null && !node.IsForm && !IsContainer(node.TypeName))
            node = node.Parent;

        if (node == null)
            return;

        List<int> path = new List<int>();
        PathOf(__file.Forms[0], node, path);
        int index = node.Children.Count;
        AddChildText(node, NewNodeText(type, component ? "" : DefaultsIn(node.TypeName, type, 16, 16)));
        path.Add(index);
        __path = path;
        __extra = new List<List<int>>();
        ShowInspector();
        __surface.Invalidate();
    }

    // The size of the form is written as `size: w x h` (it is added when the form has none).
    public void CommitFormSize(int width, int height)
    {
        if (__file == null || __file.Forms.Count == 0)
            return;

        FormNode form = __file.Forms[0];
        string text = width + " x " + height;
        FormProperty? p = form.Property("size");
        List<TextChange> changes = new List<TextChange>();
        if (p != null)
            changes.Add(new TextChange(p.Value.Start, p.Value.End - p.Value.Start, text));
        else if (form.BodyStart >= 0)
            changes.Add(new TextChange(form.BodyStart + 1, 0, "\n" + IndentOf(form) + "    size: " + text));

        Apply(changes);
    }

    public FormDesignerView(Document document)
    {
        IdeLog.Write("designer: view of " + document.Path);
        __document = document;
        __glass = new DesignGlass(this);
        __tray = new ComponentTray(this);
        __menus = new MenuEditor(this);
        __strips = new ToolStripEditor(this);
        __status2 = new StatusBarEditor(this);
        __tabs = new TabEditor(this);
        __grids = new DataGridEditor(this);
        __lists = new ListViewColumnEditor(this);
        __series = new ChartSeriesEditor(this);
        __trees = new TreeNodeEditor(this);

        __errorBar.BackColor = Color.FromArgb(192, 40, 40);
        __errorText.ForeColor = Color.FromArgb(255, 255, 255);
        __errorBar.Controls.Add(__errorText);
        __errorBar.Controls.Add(__errorGo);
        __errorBar.Visible = false;
        __errorGo.Click += () => { EditorHost.Open(__document.Path, EditorKinds.Code, Math.Max(1, __errorLine)); };

        __bar.Controls.Add(__status);
        __themeBox.Add("Light");
        __themeBox.Add("Dark");
        __themeBox.Add("System");
        __themeBox.SelectedIndex = __previewDefault;
        __themeBox.SelectionChanged += OnPreviewThemeChosen;
        __bar.Controls.Add(__themeBox);
        __glass.ContextMenu = MakeMenu();

        __source = new FormPropertySource(this);

        Controls.Add(__bar);
        Controls.Add(__surface);
        Controls.Add(__tray);
        Controls.Add(__errorBar);

        __document.TextEdited += OnTextEdited;
        IdeLog.Write("designer: parts made, first build");
        Rebuild();
        IdeLog.Write("designer: ready");
    }

    ////////// ////////// ////////// ////////// //////////
    // The text

    public FormFile? File => __file;
    public LoadedForm? Loaded => __loaded;

    public FormNode? Selected => NodeAt(__path);

    private void OnTextEdited()
    {
        Rebuild();
    }

    // Reads the text again: the form that it describes is shown; when it has an error, the form stays and the error is told.
    public void Rebuild()
    {
        IdeLog.Write("designer: parse");
        FormFile file = FormSyntax.Parse(__document.Text);
        IdeLog.Write("designer: parsed, " + file.Forms.Count + " forms, " + file.Errors.Count + " errors");
        if (!file.IsValid || file.Forms.Count == 0)
        {
            __file = null;
            if (file.Errors.Count > 0)
            {
                __status.Text = "line " + file.Errors[0].Line + ": " + file.Errors[0].Message;
                ShowError("Syntax error, line " + file.Errors[0].Line + ": " + file.Errors[0].Message, file.Errors[0].Line);
            }
            else
            {
                __status.Text = "no form";
                ShowError("There is no form in this file.", 1);
            }

            ShowInspector();
            return;
        }

        ShowError("", 0);

        __file = file;
        FormLoader loader = new FormLoader();
        ResFile res = ReadRes();
        ResFile shared = ReadProjectRes();
        loader.Resources = (name) => name.IndexOf('.') >= 0 ? ProjectResourceValue(shared, name) : ResourceValue(res, name);
        loader.ResourcesKnown = true;
        IdeLog.Write("designer: load of " + file.Forms[0].TypeName);
        LoadedForm loaded = loader.Load(file.Forms[0]);
        IdeLog.Write("designer: loaded");
        __loaded = loaded;
        ShowLoaded(loaded);
    }

    // The strip of the error is shown (text) or hidden (""): the form under it is not what the text says as long as the text has the error.
    private void ShowError(string text, int line)
    {
        bool was = __errorBar.Visible;
        __errorLine = line;
        __errorText.Text = text.Length == 0 ? "" : text + (__loaded != null ? "  (last good form shown)" : "");
        __errorBar.Visible = text.Length > 0;
        if (was != __errorBar.Visible)
            RequestLayout();

        __errorBar.Invalidate();
    }

    public bool HasError => __errorBar.Visible;

    // The theme that the form is shown in: light, dark, or the one of the system (the one that it has when it runs on this computer); not the one of the IDE.
    public int PreviewTheme
    {
        get => __themeBox.SelectedIndex;
        set { __themeBox.SelectedIndex = value; }
    }

    private void OnPreviewThemeChosen()
    {
        int index = __themeBox.SelectedIndex;
        if (index < 0)
            return;

        __previewDefault = index;
        if (__loaded != null)
        {
            ApplyPreviewTheme(__loaded);
            RequestLayout();
            __surface.Invalidate();
        }
    }

    private void ApplyPreviewTheme(LoadedForm loaded)
    {
        float scale = this.Theme.Scale;
        Theme shown;
        if (__themeBox.SelectedIndex == 1)
            shown = System.Forms.Theme.Create(true, scale);
        else if (__themeBox.SelectedIndex == 2)
            shown = System.Forms.Theme.ForSystem(scale);
        else
            shown = System.Forms.Theme.Create(false, scale);

        loaded.Root.ThemeOverride = shown;
    }

    private void ShowLoaded(LoadedForm loaded)
    {
        ApplyPreviewTheme(loaded);
        for (int i = 0; i < loaded.Problems.Count; i++)
        {
            string problem = loaded.Problems[i];
            IdeLog.Write("designer: problem: " + problem);
        }

        if (loaded.Problems.Count == 0)
            __status.Text = loaded.Title;
        else
            __status.Text = loaded.Problems[0];

        __surface.Controls.Clear();
        Point origin = ClientOrigin;
        loaded.Root.SetBounds(origin.X, origin.Y, loaded.Width, loaded.Height);
        __surface.Controls.Add(loaded.Root);
        __surface.Controls.Add(__glass);
        __surface.Controls.Add(__menus);
        __surface.Controls.Add(__strips);
        __surface.Controls.Add(__status2);
        __surface.Controls.Add(__tabs);
        __surface.Controls.Add(__grids);
        __surface.Controls.Add(__lists);
        __surface.Controls.Add(__series);
        __surface.Controls.Add(__trees);
        ShowSelectedTab();
        __tray.Invalidate();
        FormNode? atPath = NodeAt(__path);
        if (atPath == null)
            __path = new List<int>();

        RequestLayout();
        ShowInspector();
        __surface.Invalidate();
    }

    private FormNode? NodeAt(List<int> path)
    {
        if (__file == null || __file.Forms.Count == 0)
            return null;

        FormNode node = __file.Forms[0];
        for (int i = 0; i < path.Count; i++)
        {
            if (path[i] < 0 || path[i] >= node.Children.Count)
                return null;

            node = node.Children[path[i]];
        }

        return node;
    }

    // The indexes of the children from the form to the node; false when it is not below the form.
    private static bool PathOf(FormNode form, FormNode node, List<int> path)
    {
        if (form == node)
            return true;

        for (int i = 0; i < form.Children.Count; i++)
        {
            path.Add(i);
            if (PathOf(form.Children[i], node, path))
                return true;

            path.RemoveAt(path.Count - 1);
        }

        return false;
    }

    // The deepest node that has the offset.
    public static FormNode? NodeContaining(FormNode node, int offset)
    {
        if (offset < node.Start || offset > node.End)
            return null;

        for (int i = 0; i < node.Children.Count; i++)
        {
            FormNode? inner = NodeContaining(node.Children[i], offset);
            if (inner != null)
                return inner;
        }

        return node;
    }

    ////////// ////////// ////////// ////////// //////////
    // Selection

    public void Select(FormNode? node)
    {
        List<int> path = new List<int>();
        if (node != null && __file != null && __file.Forms.Count > 0 && PathOf(__file.Forms[0], node, path))
            __path = path;
        else
            __path = new List<int>();

        __extra = new List<List<int>>();
        __menus.SelectionChanged();
        __strips.SelectionChanged();
        __status2.SelectionChanged();
        __tabs.SelectionChanged();
        __grids.SelectionChanged();
        __lists.SelectionChanged();
        __series.SelectionChanged();
        __trees.SelectionChanged();
        ShowSelectedTreeNode();
        ShowSelectedTab();
        ShowInspector();
        __surface.Invalidate();
    }

    // The nodes that are selected, the main one first (it is the one that the property editor shows).
    public List<FormNode> SelectedNodes()
    {
        List<FormNode> list = new List<FormNode>();
        FormNode? main = Selected;
        if (main != null)
            list.Add(main);

        for (int i = 0; i < __extra.Count; i++)
        {
            FormNode? n = NodeAt(__extra[i]);
            if (n != null && main != null)
                list.Add(n);
        }

        return list;
    }

    // Several nodes are selected (a frame was drawn around them): the first is the main one.
    public void SelectMany(List<FormNode> nodes)
    {
        if (nodes.Count == 0)
            return;

        Select(nodes[0]);
        for (int i = 1; i < nodes.Count; i++)
        {
            List<int> path = new List<int>();
            if (__file != null && __file.Forms.Count > 0 && PathOf(__file.Forms[0], nodes[i], path))
                __extra.Add(path);
        }

        __surface.Invalidate();
    }

    // The rectangles of the selected nodes, in the coordinates of the glass (the main one first).
    public List<Rectangle> SelectionRects(Control glass)
    {
        List<Rectangle> list = new List<Rectangle>();
        if (__loaded == null)
            return list;

        List<FormNode> nodes = SelectedNodes();
        Rectangle g = glass.AbsoluteBounds;
        for (int i = 0; i < nodes.Count; i++)
        {
            Control? c = __loaded.ControlOf(nodes[i]);
            if (c != null)
            {
                Rectangle a = c.AbsoluteBounds;
                list.Add(new Rectangle(a.X - g.X, a.Y - g.Y, a.Width, a.Height));
            }
        }

        return list;
    }

    // The children of the node that the frame (in the coordinates of the glass) touches, and that can be moved.
    public List<FormNode> NodesIn(FormNode scope, Rectangle frame, Control glass)
    {
        List<FormNode> list = new List<FormNode>();
        if (__loaded == null)
            return list;

        Rectangle g = glass.AbsoluteBounds;
        for (int i = 0; i < scope.Children.Count; i++)
        {
            FormNode child = scope.Children[i];
            Control? c = __loaded.ControlOf(child);
            if (c == null || !CanMove(child))
                continue;

            Rectangle a = c.AbsoluteBounds;
            int ax = a.X - g.X, ay = a.Y - g.Y;
            if (ax < frame.X + frame.Width && frame.X < ax + a.Width && ay < frame.Y + frame.Height && frame.Y < ay + a.Height)
                list.Add(child);
        }

        return list;
    }

    // Whether the point (of the glass) is in the client area of the form.
    public bool InClient(int x, int y)
    {
        return __loaded != null && __loaded.Root.Bounds.Contains(x, y);
    }

    // The rectangles of the nodes are written in the text, as one edit.
    public void CommitMany(List<FormNode> nodes) { CommitMany(nodes, false); }

    public void CommitMany(List<FormNode> nodes, bool resized)
    {
        List<TextChange> changes = new List<TextChange>();
        for (int i = 0; i < nodes.Count; i++)
        {
            Control? c = __loaded == null ? null : __loaded.ControlOf(nodes[i]);
            if (c == null)
                continue;

            Rectangle b = c.Bounds;
            if (resized)
                changes.AddRange(NumberChanges(nodes[i], new string[] { "x", "y", "width", "height" }, new int[] { b.X, b.Y, b.Width, b.Height }));
            else
                changes.AddRange(NumberChanges(nodes[i], new string[] { "x", "y" }, new int[] { b.X, b.Y }));
        }

        Apply(changes);
    }

    // All the controls of the container of the selected one are selected (the selected one stays the main one); when the form is selected, the controls of the form.
    public void SelectAll()
    {
        FormNode? main = Selected;
        FormNode? parent = main == null || main.IsForm ? (__file != null && __file.Forms.Count > 0 ? __file.Forms[0] : null) : main.Parent;
        if (parent == null || __loaded == null)
            return;

        List<FormNode> nodes = new List<FormNode>();
        if (main != null && !main.IsForm)
            nodes.Add(main);

        for (int i = 0; i < parent.Children.Count; i++)
        {
            FormNode child = parent.Children[i];
            if (child != main && __loaded.ControlOf(child) != null)
                nodes.Add(child);
        }

        if (nodes.Count > 0)
            SelectMany(nodes);
    }

    // The control under the point of the glass is added to the selection, or taken out of it when it is selected (the click with the shift key). The form is not added;
    // a control that is not in the container of the others starts a new selection.
    public void ToggleAt(int x, int y)
    {
        if (__loaded == null)
            return;

        Control? hit = __loaded.Root.HitTest(x - __loaded.Root.Bounds.X, y - __loaded.Root.Bounds.Y);
        FormNode? node = null;
        while (hit != null && node == null)
        {
            node = __loaded.NodeOf(hit);
            hit = hit.Parent;
        }

        if (node == null || node.IsForm)
            return;

        List<FormNode> nodes = SelectedNodes();
        if (nodes.Count == 0 || nodes[0].IsForm || nodes[0].Parent != node.Parent)
        {
            Select(node);
            return;
        }

        int at = -1;
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i] == node)
                at = i;

        if (at >= 0)
            nodes.RemoveAt(at);
        else
            nodes.Add(node);

        if (nodes.Count == 0)
            Select(node.Parent);
        else
            SelectMany(nodes);
    }

    // A click on the form: the control under the point (the point is in the coordinates of the glass).
    public void PickAt(int x, int y)
    {
        if (__loaded == null)
            return;

        Control? hit = __loaded.Root.HitTest(x - __loaded.Root.Bounds.X, y - __loaded.Root.Bounds.Y);
        FormNode? node = null;
        while (hit != null && node == null)
        {
            node = __loaded.NodeOf(hit);
            hit = hit.Parent;
        }

        if (node == null)
        {
            // the title bar and the border of the frame are the form
            Rectangle? frame = FrameRect();
            if (frame != null && frame.Value.Contains(x, y) && __file != null && __file.Forms.Count > 0)
                Select(__file.Forms[0]);

            return;
        }

        Select(node);
    }

    // The code of the form is opened in a tab of its own, at the line of the selected control (the form when none is).
    public void ViewCode()
    {
        FormNode? node = Selected;
        EditorHost.Open(__document.Path, EditorKinds.Code, node == null ? 1 : node.Line);
    }

    // Whether the node can be moved and resized with the mouse: it is a control of a form that puts it where x and y say (it has not a dock, and its parent does not
    // put the children by itself).
    public bool CanMove(FormNode node)
    {
        if (node.IsForm || node.Parent == null || __loaded == null || __loaded.ControlOf(node) == null)
            return false;

        if (node.Property("dock") != null || node.Property("bounds") != null || node.Property("size") != null)
            return false;

        string parent = node.Parent.TypeName;
        return parent != "Grid" && parent != "StackPanel" && parent != "FlowPanel" && parent != "ToolStrip" && parent != "ToolStripContainer" && parent != "TabControl";
    }

    ////////// ////////// ////////// ////////// //////////
    // The order of the controls in their container

    // Whether the control can be dragged to another place (of its container or of another one): it is not the form.
    public bool CanReorder(FormNode node)
    {
        return !node.IsForm && node.Parent != null && __loaded != null && __loaded.ControlOf(node) != null;
    }

    // The rectangles of the brothers of the node (it is not one of them), in the coordinates of the glass.
    private List<Rectangle> BrothersRects(FormNode node, out List<FormNode> brothers)
    {
        return ChildrenRects(node.Parent, node, out brothers);
    }

    // The rectangles of the children of a container (the one that is `except` not counted), in the coordinates of the glass.
    private List<Rectangle> ChildrenRects(FormNode? parent, FormNode except, out List<FormNode> brothers)
    {
        List<Rectangle> rects = new List<Rectangle>();
        brothers = new List<FormNode>();
        if (parent == null || __loaded == null)
            return rects;

        Rectangle g = __glass.AbsoluteBounds;
        for (int i = 0; i < parent.Children.Count; i++)
        {
            FormNode b = parent.Children[i];
            if (b == except)
                continue;

            Control? c = __loaded.ControlOf(b);
            if (c == null)
                continue;

            Rectangle a = c.AbsoluteBounds;
            rects.Add(new Rectangle(a.X - g.X, a.Y - g.Y, a.Width, a.Height));
            brothers.Add(b);
        }

        return rects;
    }

    // The place (among the brothers, the node not counted) where the control would go if it is dropped at the point of the glass: the brothers whose middle is before the
    // point are before it. Brothers in a row (the same top) are told apart by x, the others by y.
    public int DropIndex(FormNode node, int x, int y)
    {
        return IndexIn(node.Parent, node, x, y);
    }

    private int IndexIn(FormNode? parent, FormNode node, int x, int y)
    {
        List<FormNode> brothers;
        List<Rectangle> rects = ChildrenRects(parent, node, out brothers);
        bool row = rects.Count > 1;
        for (int i = 1; i < rects.Count; i++)
            if (Math.Abs(rects[i].Y - rects[0].Y) > 2)
                row = false;

        int index = 0;
        for (int i = 0; i < rects.Count; i++)
        {
            bool before;
            if (row)
                before = x > rects[i].X + rects[i].Width / 2;
            else
                before = y > rects[i].Y + rects[i].Height / 2;

            if (before)
                index = i + 1;
        }

        return index;
    }

    // The mark of a place: a line before the brother that is at the index (after the last one when it is past them).
    public Rectangle? DropLine(FormNode node, int index, Control glass)
    {
        return DropLineIn(node.Parent, node, index);
    }

    public Rectangle? DropLineIn(FormNode? parent, FormNode node, int index)
    {
        List<FormNode> brothers;
        List<Rectangle> rects = ChildrenRects(parent, node, out brothers);
        if (rects.Count == 0)
        {
            // an empty container: a line at its top
            Control? box = parent == null || __loaded == null ? null : __loaded.ControlOf(parent);
            if (box == null)
                return null;

            Rectangle a = box.AbsoluteBounds, g = __glass.AbsoluteBounds;
            return new Rectangle(a.X - g.X, a.Y - g.Y, a.Width, 3);
        }

        bool row = rects.Count > 1;
        for (int i = 1; i < rects.Count; i++)
            if (Math.Abs(rects[i].Y - rects[0].Y) > 2)
                row = false;

        bool inside = (index < rects.Count);
        Rectangle r = inside ? rects[index] : rects[rects.Count - 1];
        if (row)
            return new Rectangle(inside ? r.X - 1 : r.X + r.Width, r.Y, 3, r.Height);

        return new Rectangle(r.X, inside ? r.Y - 1 : r.Y + r.Height, r.Width, 3);
    }

    // Where a node dropped at the point of the glass goes: the container that is under the point (the node and what it holds are not counted; a control that is not a
    // container gives its own container) and the place among its children. A control may go to another container.
    public FormNode? DropParent(FormNode node, int x, int y)
    {
        if (__loaded == null)
            return null;

        Control? hit = __loaded.Root.HitTest(x - __loaded.Root.Bounds.X, y - __loaded.Root.Bounds.Y);
        FormNode? found = null;
        while (hit != null && found == null)
        {
            found = __loaded.NodeOf(hit);
            hit = hit.Parent;
        }

        while (found != null && (found == node || IsBelow(found, node) || (!found.IsForm && !IsContainer(found.TypeName))))
            found = found.Parent;

        return found;
    }

    // Whether the node is below the other one (at any depth).
    private static bool IsBelow(FormNode node, FormNode top)
    {
        FormNode? p = node.Parent;
        while (p != null)
        {
            if (p == top)
                return true;

            p = p.Parent;
        }

        return false;
    }

    public int DropIndexIn(FormNode parent, FormNode node, int x, int y) => IndexIn(parent, node, x, y);

    // The node goes into the container at the place `index` among its children. It is cut from where it is and put there in one edit (one step of the undo); its lines get the
    // indent of the new place. A control that is put by x and y (`px`, `py` in the glass; -1: not changed) gets the point as its place in the new container.
    public bool MoveTo(FormNode node, FormNode parent, int index, int px, int py)
    {
        if (node.Parent == null || __file == null || __loaded == null || parent == node || IsBelow(parent, node))
            return false;

        if (parent == node.Parent)
            return MoveNode(node, index);

        string text = __document.Text;
        int cutStart = node.Start;
        while (cutStart > 0 && (text[cutStart - 1] == ' ' || text[cutStart - 1] == '\t'))
            cutStart--;

        int cutEnd = LineEnd(text, node.End);
        string chunk = text.Substring(cutStart, cutEnd - cutStart);

        // x and y: the point, in the coordinates of the new container
        Control? box = __loaded.ControlOf(parent);
        FormProperty? fx = node.Property("x"), fy = node.Property("y");
        bool positioned = parent.TypeName != "Grid" && parent.TypeName != "StackPanel" && parent.TypeName != "FlowPanel" && parent.TypeName != "ToolStrip" && parent.TypeName != "ToolStripContainer" && parent.TypeName != "TabControl";
        if (px >= 0 && box != null && positioned && fx != null && fy != null && node.Property("dock") == null)
        {
            Rectangle a = box.AbsoluteBounds, g = __glass.AbsoluteBounds;
            int nx = Math.Max(0, px - (a.X - g.X)), ny = Math.Max(0, py - (a.Y - g.Y));
            FormProperty first = fx.Value.Start < fy.Value.Start ? fx : fy;
            FormProperty second = first == fx ? fy : fx;
            string t1 = first == fx ? nx.ToString() : ny.ToString();
            string t2 = first == fx ? ny.ToString() : nx.ToString();
            int o1 = first.Value.Start - cutStart, e1 = first.Value.End - cutStart, o2 = second.Value.Start - cutStart, e2 = second.Value.End - cutStart;
            chunk = chunk.Substring(0, o1) + t1 + chunk.Substring(e1, o2 - e1) + t2 + chunk.Substring(e2);
        }

        // the indent of the lines
        string oldIndent = IndentOf(node), newIndent = IndentOf(parent) + "    ";
        string[] lines = chunk.Split('\n');
        string moved = "";
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (oldIndent.Length > 0 && line.StartsWith(oldIndent))
                line = newIndent + line.Substring(oldIndent.Length);
            else if (oldIndent.Length == 0 && line.Length > 0 && line != "\r")
                line = newIndent + line;

            moved += (i > 0 ? "\n" : "") + line;
        }

        if (!moved.EndsWith("\n"))
            moved += "\n";

        // the place
        TextChange put;
        FormNode? before = index < parent.Children.Count ? parent.Children[index] : null;
        if (before != null)
        {
            int at = before.Start;
            while (at > 0 && (text[at - 1] == ' ' || text[at - 1] == '\t'))
                at--;

            put = new TextChange(at, 0, moved);
        }
        else if (parent.Children.Count > 0)
            put = new TextChange(LineEnd(text, parent.Children[parent.Children.Count - 1].End), 0, moved);
        else if (parent.BodyStart >= 0 && parent.BodyEnd > parent.BodyStart)
        {
            int at = parent.BodyEnd - 1;
            while (at > parent.BodyStart && (text[at - 1] == ' ' || text[at - 1] == '\t'))
                at--;

            put = new TextChange(at, 0, (at > 0 && text[at - 1] == '\n' ? "" : "\n") + moved);
        }
        else
            put = new TextChange(parent.End, 0, " {\n" + moved + IndentOf(parent) + "}");

        // the path of the node afterwards: the path of the container, when the node was before it in a container of its way, one less
        List<int> path = new List<int>();
        PathOf(__file.Forms[0], parent, path);
        List<int> old = new List<int>();
        PathOf(__file.Forms[0], node.Parent, old);
        int level = old.Count;
        if (level < path.Count)
        {
            bool prefix = true;
            for (int i = 0; i < level; i++)
                if (path[i] != old[i])
                    prefix = false;

            int mine = node.Parent.Children.IndexOf(node);
            if (prefix && mine < path[level])
                path[level]--;
        }

        path.Add(Math.Min(index, parent.Children.Count));

        List<TextChange> changes = new List<TextChange>();
        changes.Add(new TextChange(cutStart, cutEnd - cutStart, ""));
        changes.Add(put);
        Apply(changes);
        __path = path;
        __extra = new List<List<int>>();
        ShowInspector();
        __surface.Invalidate();
        return true;
    }

    // The node goes to the place `index` among the brothers (the node not counted): the lines of it are cut and put before the line of the brother that is there, or after
    // the last one. One edit of the text, so one step of the undo. The node stays selected. Gives false when it is already there.
    public bool MoveNode(FormNode node, int index)
    {
        FormNode? parent = node.Parent;
        if (parent == null || __file == null)
            return false;

        List<FormNode> rest = new List<FormNode>();
        int old = 0;
        for (int i = 0; i < parent.Children.Count; i++)
            if (parent.Children[i] == node)
                old = rest.Count;
            else
                rest.Add(parent.Children[i]);

        index = Math.Max(0, Math.Min(index, rest.Count));
        if (index == old || rest.Count == 0)
            return false;

        string text = __document.Text;
        int cutStart = node.Start, cutEnd = node.End;
        while (cutStart > 0 && (text[cutStart - 1] == ' ' || text[cutStart - 1] == '\t'))
            cutStart--;

        cutEnd = LineEnd(text, cutEnd);
        string chunk = text.Substring(cutStart, cutEnd - cutStart);
        int at;
        if (index < rest.Count)
        {
            at = rest[index].Start;
            while (at > 0 && (text[at - 1] == ' ' || text[at - 1] == '\t'))
                at--;
        }
        else
            at = LineEnd(text, rest[rest.Count - 1].End);

        string made;
        int editAt;
        if (at <= cutStart)
        {
            editAt = at;
            made = chunk + text.Substring(at, cutStart - at);
        }
        else
        {
            editAt = cutStart;
            made = text.Substring(cutEnd, at - cutEnd) + chunk;
        }

        List<int> path = new List<int>();
        PathOf(__file.Forms[0], parent, path);
        path.Add(index);
        Edit(editAt, Math.Max(at, cutEnd) - editAt, made);
        __path = path;
        __extra = new List<List<int>>();
        ShowInspector();
        __surface.Invalidate();
        return true;
    }

    // The offset after the end of the line that has the offset (after its line break; the end of the text when there is none).
    private static int LineEnd(string text, int offset)
    {
        int end = offset;
        if (end < text.Length && text[end] == '\r')
            end++;

        if (end < text.Length && text[end] == '\n')
            end++;

        return end;
    }

    // The bounds of the control of the node in its parent (what x, y, width and height tell).
    public Rectangle? BoundsOf(FormNode node)
    {
        Control? c = __loaded == null ? null : __loaded.ControlOf(node);
        if (c == null)
            return null;

        Rectangle b = c.Bounds;
        return b;
    }

    // The control takes the rectangle (in its parent, as BoundsOf tells) while the mouse is down; the text is not changed yet.
    public void Preview(FormNode node, Rectangle bounds)
    {
        Control? c = __loaded == null ? null : __loaded.ControlOf(node);
        if (c == null)
            return;

        c.SetBounds(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        __surface.Invalidate();
    }

    // The rectangle is written as x, y (and width, height when it was resized) of the node.
    public void Commit(FormNode node, Rectangle bounds, bool resized)
    {
        Control? c = __loaded == null ? null : __loaded.ControlOf(node);
        if (c == null)
            return;

        Rectangle b = c.Bounds;
        if (resized)
            SetNumbers(node, new string[] { "x", "y", "width", "height" }, new int[] { b.X, b.Y, b.Width, b.Height });
        else
            SetNumbers(node, new string[] { "x", "y" }, new int[] { b.X, b.Y });
    }

    // `key: number` of the node, for each key: the value is replaced, or the property is added. It is one edit of the text: one step of the undo.
    public void SetNumbers(FormNode node, string[] keys, int[] values)
    {
        Apply(NumberChanges(node, keys, values));
    }

    private List<TextChange> NumberChanges(FormNode node, string[] keys, int[] values)
    {
        List<TextChange> changes = new List<TextChange>();
        string added = "";
        for (int i = 0; i < keys.Length; i++)
        {
            FormProperty? p = node.Property(keys[i]);
            if (p == null)
                added += (added.Length > 0 || node.Properties.Count > 0 ? " " : "") + keys[i] + ": " + values[i];
            else if (p.Value.Source != values[i].ToString())
                changes.Add(new TextChange(p.Value.Start, p.Value.End - p.Value.Start, values[i].ToString()));
        }

        if (added.Length > 0)
        {
            if (node.AttrsEnd > 0)
                changes.Add(new TextChange(node.AttrsEnd - 1, 0, added));
            else if (node.BodyStart >= 0)
                changes.Add(new TextChange(node.BodyStart + 1, 0, "\n" + IndentOf(node) + "    " + added));
        }

        return changes;
    }

    // The changes (they do not overlap, the offsets are the ones of the text now) are one edit: the text from the first to the last is replaced.
    public void Apply(List<TextChange> changes)
    {
        if (changes.Count == 0)
            return;

        if (changes.Count == 1)
        {
            Edit(changes[0].Position, changes[0].Length, changes[0].Text);
            return;
        }

        changes.Sort((a, b) => a.Position - b.Position);
        string text = __document.Text;
        int first = changes[0].Position;
        int last = changes[changes.Count - 1].Position + changes[changes.Count - 1].Length;
        string made = "";
        int at = first;
        for (int i = 0; i < changes.Count; i++)
        {
            made += text.Substring(at, changes[i].Position - at) + changes[i].Text;
            at = changes[i].Position + changes[i].Length;
        }

        made += text.Substring(at, last - at);
        Edit(first, last - first, made);
    }

    ////////// ////////// ////////// ////////// //////////
    // The controls that work in the designer

    // The control under the point of the glass that wants the mouse (in the design mode) and the point in its coordinates; null when there is none.
    public Control? DesignMouseTarget(int x, int y, out int localX, out int localY)
    {
        localX = 0;
        localY = 0;
        if (__loaded == null)
            return null;

        Rectangle rb = __loaded.Root.Bounds;
        Control? c = __loaded.Root.HitTest(x - rb.X, y - rb.Y);
        Rectangle g = __glass.AbsoluteBounds;
        while (c != null)
        {
            Rectangle a = c.AbsoluteBounds;
            int px = x - (a.X - g.X), py = y - (a.Y - g.Y);
            if (c.WantsDesignMouse(px, py))
            {
                localX = px;
                localY = py;
                return c;
            }

            c = c.Parent;
        }

        return null;
    }

    public void SelectControl(Control c)
    {
        FormNode? node = __loaded == null ? null : __loaded.NodeOf(c);
        if (node != null)
            Select(node);
    }

    // The split container was dragged: the place of the bar is written in the text (`splitterDistance`).
    public void CommitSplitter(Control c)
    {
        SplitContainer? split = c as SplitContainer;
        FormNode? node = __loaded == null ? null : __loaded.NodeOf(c);
        if (split == null || node == null)
            return;

        SetNumbers(node, new string[] { "splitterDistance" }, new int[] { split.SplitterDistance });
    }

    ////////// ////////// ////////// ////////// //////////
    // The guides

    private static int Nearest(List<int> values, List<int> targets, int threshold)
    {
        int best = int.MaxValue;
        for (int i = 0; i < values.Count; i++)
        {
            for (int k = 0; k < targets.Count; k++)
            {
                int d = targets[k] - values[i];
                if (Math.Abs(d) <= threshold && (best == int.MaxValue || Math.Abs(d) < Math.Abs(best)))
                    best = d;
            }
        }

        return best;
    }

    // The rectangle (in its container) is moved to the lines of its brothers and of the container (their edges and their middles) when it is near them; the guides that it
    // is on are told (the points of the glass). handle: -1 for a control that is moved, else the handle that resizes it (only the edges that it moves are put on a line).
    public Rectangle AlignGuides(FormNode node, Rectangle r, int handle, List<int> guideX, List<int> guideY)
    {
        Control? parent = node.Parent == null || __loaded == null ? null : __loaded.ControlOf(node.Parent);
        if (parent == null || __loaded == null)
            return r;

        List<int> tx = new List<int>(), ty = new List<int>();
        tx.Add(0); tx.Add(parent.Width / 2); tx.Add(parent.Width);
        ty.Add(0); ty.Add(parent.Height / 2); ty.Add(parent.Height);
        for (int i = 0; i < node.Parent!.Children.Count; i++)
        {
            FormNode brother = node.Parent.Children[i];
            Control? c = brother == node ? null : __loaded.ControlOf(brother);
            if (c == null)
                continue;

            Rectangle b = c.Bounds;
            tx.Add(b.X); tx.Add(b.X + b.Width / 2); tx.Add(b.X + b.Width);
            ty.Add(b.Y); ty.Add(b.Y + b.Height / 2); ty.Add(b.Y + b.Height);
        }

        int th = Theme.Px(5);
        int left = r.X, right = r.X + r.Width, top = r.Y, bottom = r.Y + r.Height;
        List<int> own = new List<int>();
        if (handle < 0)
        {
            own.Add(left); own.Add((left + right) / 2); own.Add(right);
            int dx = Nearest(own, tx, th);
            if (dx != int.MaxValue) { left += dx; right += dx; }

            own = new List<int>();
            own.Add(top); own.Add((top + bottom) / 2); own.Add(bottom);
            int dy = Nearest(own, ty, th);
            if (dy != int.MaxValue) { top += dy; bottom += dy; }
        }
        else
        {
            if (handle == 0 || handle == 6 || handle == 7) { own.Add(left); int d = Nearest(own, tx, th); if (d != int.MaxValue) left += d; }
            own = new List<int>();
            if (handle == 2 || handle == 3 || handle == 4) { own.Add(right); int d = Nearest(own, tx, th); if (d != int.MaxValue) right += d; }
            own = new List<int>();
            if (handle == 0 || handle == 1 || handle == 2) { own.Add(top); int d = Nearest(own, ty, th); if (d != int.MaxValue) top += d; }
            own = new List<int>();
            if (handle == 4 || handle == 5 || handle == 6) { own.Add(bottom); int d = Nearest(own, ty, th); if (d != int.MaxValue) bottom += d; }
            if (right - left < 8) right = left + 8;
            if (bottom - top < 8) bottom = top + 8;
        }

        // the guides: the lines that an edge is exactly on
        Rectangle pa = parent.AbsoluteBounds, g = __glass.AbsoluteBounds;
        int ox = pa.X - g.X, oy = pa.Y - g.Y;
        int[] xs = handle < 0 ? new int[] { left, (left + right) / 2, right } : new int[] { left, right };
        int[] ys = handle < 0 ? new int[] { top, (top + bottom) / 2, bottom } : new int[] { top, bottom };
        for (int i = 0; i < xs.Length; i++)
            if (tx.IndexOf(xs[i]) >= 0 && guideX.IndexOf(ox + xs[i]) < 0)
                guideX.Add(ox + xs[i]);

        for (int i = 0; i < ys.Length; i++)
            if (ty.IndexOf(ys[i]) >= 0 && guideY.IndexOf(oy + ys[i]) < 0)
                guideY.Add(oy + ys[i]);

        return new Rectangle(left, top, right - left, bottom - top);
    }

    ////////// ////////// ////////// ////////// //////////
    // Copy, cut and paste: the text of the control (and its controls) is what goes to the clipboard

    public bool CopySelected()
    {
        string text = SelectedText();
        if (text.Length == 0)
            return false;

        Host.SetClipboardText(text);
        return true;
    }

    // The text of the selected controls, one after the other (in the order of the file); empty when none is selected or the form is.
    private string SelectedText()
    {
        List<FormNode> nodes = SelectedNodes();
        nodes.Sort((a, b) => a.Start - b.Start);
        string text = "";
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].IsForm)
                return "";

            text += (i > 0 ? "\n" : "") + __document.Text.Substring(nodes[i].Start, nodes[i].End - nodes[i].Start);
        }

        return text;
    }

    // The selected controls are made again where they are (in their container, a little aside, with new names); the new ones are the selection. The clipboard is not used.
    public bool Duplicate()
    {
        FormNode? main = Selected;
        string text = SelectedText();
        if (main == null || main.Parent == null || text.Length == 0)
            return false;

        return PasteText(text, main.Parent);
    }

    public void CutSelected()
    {
        if (CopySelected())
            DeleteSelected();
    }

    private static void AllNames(FormNode node, List<string> names)
    {
        if (node.Name.Length > 0)
            names.Add(node.Name);

        for (int i = 0; i < node.Children.Count; i++)
            AllNames(node.Children[i], names);
    }

    // The edits of the text of a pasted control: its name and the names of the controls in it are made new, and the first control moves a little.
    private static void RenameEdits(FormNode node, int origin, List<string> used, List<TextChange> edits)
    {
        if (node.Name.Length > 0 && node.NameStart >= 0)
        {
            string baseName = node.Name;
            int digits = baseName.Length;
            while (digits > 0 && baseName[digits - 1] >= '0' && baseName[digits - 1] <= '9')
                digits--;

            baseName = baseName.Substring(0, digits);
            int n = 1;
            while (used.IndexOf(baseName + n) >= 0)
                n++;

            string name = baseName + n;
            used.Add(name);
            edits.Add(new TextChange(node.NameStart - origin, node.Name.Length, name));
        }

        for (int i = 0; i < node.Children.Count; i++)
            RenameEdits(node.Children[i], origin, used, edits);
    }

    // The control of the clipboard is put in the container that is selected (or holds the selected control). Gives false when the clipboard has no control.
    public bool Paste()
    {
        return PasteText(Host.GetClipboardText(), null);
    }

    private bool PasteText(string? clip, FormNode? into)
    {
        if (clip == null || clip.Trim().Length == 0 || __file == null || __file.Forms.Count == 0)
            return false;

        string head = "form P : Window\n{\n";
        FormFile parsed = FormSyntax.Parse(head + clip + "\n}\n");
        if (!parsed.IsValid || parsed.Forms.Count == 0 || parsed.Forms[0].Children.Count == 0)
            return false;

        FormNode? target = into == null ? Selected : into;
        if (target == null)
            target = __file.Forms[0];

        while (target != null && !target.IsForm && !IsContainer(target.TypeName))
            target = target.Parent;

        if (target == null)
            return false;

        List<string> used = new List<string>();
        AllNames(__file.Forms[0], used);
        List<int> targetPath = new List<int>();
        PathOf(__file.Forms[0], target, targetPath);
        int index = target.Children.Count;
        bool positioned = target.TypeName != "Grid" && target.TypeName != "StackPanel";
        List<FormNode> sources = parsed.Forms[0].Children;
        List<string> mades = new List<string>();
        for (int k = 0; k < sources.Count; k++)
        {
            FormNode source = sources[k];
            List<TextChange> edits = new List<TextChange>();
            RenameEdits(source, source.Start, used, edits);

            // a control that is put by its x and y is put a little aside, not over the one that it was copied from
            FormProperty? px = source.Property("x"), py = source.Property("y");
            if (positioned && px != null && py != null)
            {
                int x, y;
                if (int.TryParse(px.Value.Source, out x) && int.TryParse(py.Value.Source, out y))
                {
                    edits.Add(new TextChange(px.Value.Start - source.Start, px.Value.End - px.Value.Start, (x + 16).ToString()));
                    edits.Add(new TextChange(py.Value.Start - source.Start, py.Value.End - py.Value.Start, (y + 16).ToString()));
                }
            }

            edits.Sort((a, b) => b.Position - a.Position);
            string made = parsed.Text.Substring(source.Start, source.End - source.Start);
            for (int i = 0; i < edits.Count; i++)
                made = made.Substring(0, edits[i].Position) + edits[i].Text + made.Substring(edits[i].Position + edits[i].Length);

            mades.Add(made);
        }

        // (one edit for all of them: the text of the controls, one after the other)
        string all = "";
        for (int k = 0; k < mades.Count; k++)
            all += (k > 0 ? "\n" + IndentOf(target) + "    " : "") + mades[k];

        AddChildText(target, all);
        List<FormNode> pasted = new List<FormNode>();
        FormNode? now = NodeAt(targetPath);
        if (now != null)
            for (int k = 0; k < mades.Count && index + k < now.Children.Count; k++)
                pasted.Add(now.Children[index + k]);

        if (pasted.Count > 0)
            SelectMany(pasted);

        ShowInspector();
        __surface.Invalidate();
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // The events

    // The handler of the event of a node: `onClick: ok_Click` is put in the form when the node has none, the method is put in the code of the form (the file `.form.cs` or
    // `.form.vb` beside it), and the code is opened at the method. Gives the name of the handler, "" when it could not be made.
    public string ActivateEvent(FormNode node, string eventName)
    {
        string key = "on" + eventName;
        FormProperty? existing = node.Property(key);
        string handler = existing != null ? existing.Value.Source : FormEvents.HandlerName(node.IsForm ? "" : node.Name, eventName);
        if (existing == null)
            AddProperty(node, key + ": " + handler);

        string code = CodeFile();
        if (code.Length == 0)
        {
            // the code may be a document of the IDE that is not on the disk yet
            List<LanguageSupport> languages = Languages.CompanionLanguages("form");
            for (int i = 0; i < languages.Count && code.Length == 0; i++)
            {
                string candidate = __document.Path + languages[i].CompanionExtension;
                if (EditorHost.EditText(candidate, (t) => t))
                    code = candidate;
            }
        }

        if (code.Length == 0)
        {
            __status.Text = "the code of the form is not there (" + __document.Path + ".*)";
            return handler;
        }

        LanguageSupport language = Languages.ForPath(code);
        int line = 1;
        EditorHost.EditText(code, (text) =>
        {
            string after = FormEvents.AddHandler(text, handler, language);
            line = FormEvents.LineOf(after, handler);
            return after;
        });

        EditorHost.Open(code, EditorKinds.Code, line);
        return handler;
    }

    // The rectangle of the selected control in the coordinates of the glass.
    public Rectangle? SelectionRect(Control glass)
    {
        FormNode? node = Selected;
        if (node == null || __loaded == null)
            return null;

        Control? c = __loaded.ControlOf(node);
        if (c == null)
            return null;

        Rectangle a = c.AbsoluteBounds, g = glass.AbsoluteBounds;
        return new Rectangle(a.X - g.X, a.Y - g.Y, a.Width, a.Height);
    }

    ////////// ////////// ////////// ////////// //////////
    // The properties

    // The properties of the selected node are what the property editor of the IDE shows (this view is the one that has them now).
    public PropertySource Properties => __source;

    private void ShowInspector()
    {
        __tray.Invalidate();
        PropertyHub.Show(__source);
        __source.RaiseChanged();
    }

    ////////// ////////// ////////// ////////// //////////
    // The resources: the res file of the form is `Form.form.res`, beside it

    public string ResPath => __document.Path + ".res";

    // The picture of the image that the property tells (@name of the res file, or @Class.name of the one of the project), for the small square before the value; null when
    // there is none.
    public Bitmap? ThumbOf(FormProperty p)
    {
        string source = p.Value.Source;
        if (!source.StartsWith("@"))
            return null;

        string name = source.Substring(1);
        Object? value = name.IndexOf('.') >= 0 ? ProjectResourceValue(ReadProjectRes(), name) : ResourceValue(ReadRes(), name);
        return value as Bitmap;
    }

    ////////// ////////// ////////// ////////// //////////
    // The resources of the project: `Properties/Resources.res` in the folder of the project, a class of its own (`@AppResources.logo` is AppResources.Resources.Logo)

    public const string ProjectResourceClass = "AppResources";

    // The folder of the project that has the form: the nearest folder above it that has a file `.project`; "" when there is none.
    public string ProjectDirectory()
    {
        string dir = System.IO.Path.GetDirectoryName(__document.Path);
        for (int i = 0; i < 8 && dir != null && dir.Length > 0; i++)
        {
            string[] projects = System.IO.Directory.GetFiles(dir, "*.project");
            if (projects.Length > 0)
                return dir;

            dir = System.IO.Path.GetDirectoryName(dir);
        }

        return "";
    }

    public string ProjectResPath
    {
        get
        {
            string dir = ProjectDirectory();
            return dir.Length == 0 ? "" : System.IO.Path.Combine(System.IO.Path.Combine(dir, "Properties"), "Resources.res");
        }
    }

    public ResFile ReadProjectRes()
    {
        string path = ProjectResPath;
        return ResFile.Parse(path.Length > 0 && System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : "");
    }

    // The resource of the project that `Class.name` tells; null when the class is not the one of the file, or the file has no such resource.
    private Object? ProjectResourceValue(ResFile res, string name)
    {
        int dot = name.IndexOf('.');
        string cls = res.ClassName.Length > 0 ? res.ClassName : ProjectResourceClass;
        if (dot <= 0 || name.Substring(0, dot) != cls)
            return null;

        return ResourceValue(res, name.Substring(dot + 1));
    }

    // The images of the form (@name) and of the project (@Class.name), as the value of a property tells them.
    public List<string> ProjectImageChoices()
    {
        ResFile res = ReadProjectRes();
        List<string> names = res.Names("image");
        List<string> choices = new List<string>();
        string cls = res.ClassName.Length > 0 ? res.ClassName : ProjectResourceClass;
        for (int i = 0; i < names.Count; i++)
            choices.Add("@" + cls + "." + names[i]);

        return choices;
    }

    // The file of an image is put in the res file of the form (project false) or of the project: the file is made when it is not there (the project file gets it in its files).
    // Gives what a property says to use it (`@name`, `@Class.name`); "" when the file is not an image (or there is no project).
    public string ImportImage(string path, bool project)
    {
        byte[] data = System.IO.File.ReadAllBytes(path);
        if (ResourceData.ImageFormat(data).Length == 0)
        {
            __status.Text = "the file is not a PNG or a BMP image";
            return "";
        }

        string target = project ? ProjectResPath : ResPath;
        if (target.Length == 0)
        {
            __status.Text = "the form is not in a project";
            return "";
        }

        ResFile res = ResFile.Parse(System.IO.File.Exists(target) ? System.IO.File.ReadAllText(target) : "");
        if (res.ClassName.Length == 0)
        {
            string cls = project ? ProjectResourceClass : (__file != null && __file.Forms.Count > 0 ? __file.Forms[0].Name : "Resources");
            res = ResFile.Parse(ResFile.NewText(cls));
            if (project)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target));
                IncludeProjectResources();
            }
        }

        string name = res.FreeName(ResFile.NameOf(path));
        SourceText.Rewrite(target, res.AddBytes(name, "image", data));
        return project ? "@" + res.ClassName + "." + name : "@" + name;
    }

    // The project file lists `Properties/*.res`, so that the resources of the project are in the program.
    private void IncludeProjectResources()
    {
        string dir = ProjectDirectory();
        if (dir.Length == 0)
            return;

        string[] projects = System.IO.Directory.GetFiles(dir, "*.project");
        if (projects.Length == 0)
            return;

        string text = System.IO.File.ReadAllText(projects[0]);
        if (text.IndexOf("Properties/*.res") >= 0 || text.IndexOf("Properties\\*.res") >= 0)
            return;

        int end = text.LastIndexOf("</files>");
        if (end < 0)
            return;

        string entry = "    <file>\n            <path>Properties/*.res</path>\n        </file>\n\n    ";
        System.IO.File.WriteAllText(projects[0], text.Substring(0, end) + entry + text.Substring(end));
    }

    // The picture that a node uses: the reference of a resource is the property `image`; the icon of the library is its property `icon` (the image is taken away).
    public void UseImage(FormNode node, string reference)
    {
        FormProperty? image = node.Property("image");
        if (image != null)
            ChangeValue(image, reference);
        else
            AddProperty(node, "image: " + reference);
    }

    public void UseIcon(FormNode node, string icon)
    {
        FormProperty? image = node.Property("image");
        FormProperty? current;
        List<int>? path = PathTo(node);
        if (image != null)
            RemoveProperty(node, image);

        FormNode? again = image == null ? node : (path == null ? null : NodeAt(path));
        if (again == null)
            return;

        current = again.Property("icon");
        if (current != null)
            ChangeValue(current, icon);
        else
            AddProperty(again, "icon: " + icon);
    }

    // The property `key: value` is taken out of the text of the node, with the comma that separates it (or its line, when it has a line of its own).
    public void RemoveProperty(FormNode node, FormProperty p)
    {
        TextChange change = FormRefs.RemovalOf(__document.Text, p);
        Edit(change.Position, change.Length, "");
    }

    // The picture is taken away from the node (its image; the icon of the library stays).
    public void ClearImage(FormNode node)
    {
        FormProperty? image = node.Property("image");
        if (image != null)
            RemoveProperty(node, image);
    }

    public ResFile ReadRes()
    {
        string path = ResPath;
        return ResFile.Parse(System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : "");
    }

    private Object? ResourceValue(ResFile res, string name)
    {
        ResEntry? e = res.Find(name);
        if (e == null)
            return null;

        if (e.Kind == "string")
            return res.GetString(name);

        Bitmap? image;
        if (__images.TryGetValue(e.Data, out image))
            return image;

        image = res.GetImage(name);
        if (image != null)
            __images[e.Data] = image;

        return image;
    }

    // The names of the images of the res file, as the value of a property tells them (`@name`).
    public List<string> ImageChoices()
    {
        List<string> names = ReadRes().Names("image");
        List<string> choices = new List<string>();
        for (int i = 0; i < names.Count; i++)
            choices.Add("@" + names[i]);

        choices.AddRange(ProjectImageChoices());
        return choices;
    }

    ////////// ////////// ////////// ////////// //////////
    // The dialog that chooses a picture (the button `...` of the icon and of the image)

    // Whether the property of the node is the picture of a control: the dialog chooses it.
    public static bool IsPictureKey(string key)
    {
        string k = key.ToLower();
        return k == "image" || k == "icon";
    }

    public const int GroupFile = 0, GroupForm = 1, GroupProject = 2, GroupIcons = 3;

    // The dialog for the node: the groups in the order file, the form, the project, the icons of the library; the one of what the node uses is shown first.
    public ImageChooserWindow MakeChooser(FormNode node, Window? owner)
    {
        ResFile form = ReadRes();
        ResFile shared = ReadProjectRes();
        List<ImageChoiceGroup> groups = new List<ImageChoiceGroup>();

        ImageChoiceGroup file = new ImageChoiceGroup("From a file");
        file.FromFile = true;
        groups.Add(file);

        ImageChoiceGroup mine = new ImageChoiceGroup("Resources of this form");
        mine.Names = form.Names("image");
        mine.Load = (name) => ResourceValue(form, name) as Bitmap;
        groups.Add(mine);

        ImageChoiceGroup project = new ImageChoiceGroup("Resources of the project");
        project.Names = shared.Names("image");
        project.Load = (name) => ResourceValue(shared, name) as Bitmap;
        groups.Add(project);

        ImageChoiceGroup icons = new ImageChoiceGroup("Icons of the library");
        String[] iconNames = Enum.GetNames(typeof(IconKind));
        for (int i = 0; i < iconNames.Length; i++)
            icons.Names.Add(iconNames[i]);
        Color ink = Theme.Text;
        icons.Load = (name) => Icons.Get((IconKind)Enum.Parse(typeof(IconKind), name), 48, ink);
        groups.Add(icons);

        List<string> places = new List<string>();
        places.Add("the resources of this form");
        places.Add("the resources of the project");
        ImageChooserWindow window = new ImageChooserWindow("Select Resource", groups, places, owner);
        window.FileLoader = (path) => ImageOfFile(path);
        window.FileAsker = () => AskImageFile();

        // what the node uses now
        FormProperty? image = node.Property("image");
        FormProperty? icon = node.Property("icon");
        if (image != null && image.Value.Source.StartsWith("@"))
        {
            bool shared2 = image.Value.Source.IndexOf('.') > 0;
            window.ChooseGroup(shared2 ? GroupProject : GroupForm);
            string name = image.Value.Source.Substring(image.Value.Source.IndexOf('.') + 1).TrimStart('@');
            ListBox names = window.Names;
            for (int i = 0; i < names.Count; i++)
                if (names[i] == name)
                    window.ChooseName(i);
        }
        else if (icon != null)
        {
            window.ChooseGroup(GroupIcons);
            string name = icon.Value.Source.Trim();
            ListBox names = window.Names;
            for (int i = 0; i < names.Count; i++)
                if (names[i] == name)
                    window.ChooseName(i);
        }

        return window;
    }

    private Bitmap? ImageOfFile(string path)
    {
        try
        {
            byte[] data = System.IO.File.ReadAllBytes(path);
            return ResourceData.ImageFormat(data).Length == 0 ? null : ResourceData.Image(data);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private string AskImageFile()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Choose a picture";
        dialog.Filter = "Images|*.png;*.bmp|All files|*.*";
        return dialog.ShowDialog() ? dialog.FileName : "";
    }

    // The choice of the dialog is written in the form: a picture of a file goes to the resources (of the form or of the project, made when they are not there), and the node uses it.
    // False when there was nothing to do.
    public bool ApplyChoice(FormNode node, ImageChooserWindow window)
    {
        if (window.Cleared)
        {
            ClearImage(node);
            return true;
        }

        if (!window.HasChoice)
            return false;

        string reference = "";
        switch (window.SelectedGroup)
        {
            case GroupFile:
                reference = ImportImage(window.FilePath, window.Place == 1);
                if (reference.Length == 0)
                    return false;

                break;
            case GroupForm:
                reference = "@" + window.SelectedName;
                break;
            case GroupProject:
            {
                ResFile shared = ReadProjectRes();
                reference = "@" + (shared.ClassName.Length > 0 ? shared.ClassName : ProjectResourceClass) + "." + window.SelectedName;
                break;
            }
            default:
                UseIcon(node, window.SelectedName);
                return true;
        }

        List<int>? path = PathTo(node);
        UseImage(node, reference);
        Rebuild();
        FormNode? again = path == null ? null : NodeAt(path);
        if (again != null)
            Select(again);

        return true;
    }

    // The button `...` of the icon or of the image of the selected node: the dialog.
    public void ChooseImage()
    {
        FormNode? node = Selected;
        if (node == null)
            return;

        ImageChooserWindow window = MakeChooser(node, null);
        if (window.ShowDialog() == System.Forms.DialogResult.OK)
            ApplyChoice(node, window);
    }

    // The menu of the right button on the form: what the buttons of the bar did, and the order of the controls.
    private ContextMenu MakeMenu()
    {
        ContextMenu menu = new ContextMenu();
        MenuItem cut = menu.Add("Cut", CutSelected);
        MenuItem copy = menu.Add("Copy", () => { CopySelected(); });
        MenuItem paste = menu.Add("Paste", () => { Paste(); });
        MenuItem delete = menu.Add("Delete", DeleteSelected);
        MenuItem rename = menu.Add("Rename", Rename);
        MenuItem code = menu.Add("View Code", ViewCode);
        menu.AddSeparator();
        MenuItem front = menu.Add("Bring to Front", BringToFront);
        MenuItem back = menu.Add("Send to Back", SendToBack);
        menu.AddSeparator();
        MenuItem remove = menu.Add("Remove Image Resource", RemoveSelectedImage);
        __menuCut = cut;
        __menuCopy = copy;
        __menuDelete = delete;
        __menuRename = rename;
        __menuFront = front;
        __menuBack = back;
        __menuRemove = remove;
        menu.Opening += UpdateMenu;
        return menu;
    }

    private MenuItem? __menuRename, __menuDelete, __menuFront, __menuBack, __menuRemove, __menuCut, __menuCopy;

    // The items of the menu are enabled for what is selected.
    public void UpdateMenu()
    {
        FormNode? node = Selected;
        if (__menuDelete == null)
            return;

        __menuDelete.Enabled = node != null && !node.IsForm;
        __menuRename!.Enabled = node != null && !node.IsForm && SelectedNodes().Count == 1;
        __menuCut!.Enabled = node != null && !node.IsForm;
        __menuCopy!.Enabled = node != null && !node.IsForm;
        __menuFront!.Enabled = node != null && CanReorder(node);
        __menuBack!.Enabled = node != null && CanReorder(node);
        __menuRemove!.Enabled = node != null && HasResource(node);
    }

    private static bool HasResource(FormNode node)
    {
        for (int i = 0; i < node.Properties.Count; i++)
            if (node.Properties[i].Value.Kind == FormValueKind.Resource)
                return true;

        return false;
    }

    // The name of the selected control (or component) is typed in its place, on the form: Enter changes it in the form file and in the code (RenameNode), Escape and a click
    // elsewhere leave it. The menu of the right button and F2 start it.
    private MenuInput __renameBox = new MenuInput();
    private List<int>? __renamePath;

    public bool IsRenaming => __renamePath != null;

    // Whether the menu lets the selection be renamed (UpdateMenu tells it).
    public bool IsRenameEnabled => __menuRename != null && __menuRename.Enabled;

    // What the status line says.
    public string StatusText => __status.Text;

    public TextBox RenameBox => __renameBox;

    public void Rename()
    {
        FormNode? node = Selected;
        if (node == null || node.IsForm || SelectedNodes().Count != 1)
            return;

        // a component is renamed in the tray, under its icon
        if (__loaded != null && __loaded.ComponentOf(node) != null && __tray.IndexOf(node) >= 0)
        {
            __tray.BeginRename(node);
            return;
        }

        List<int>? path = PathTo(node);
        if (path == null)
            return;

        if (__renameBox.Parent == null)
        {
            __renameBox.Flat = false;
            __renameBox.Visible = false;
            __glass.Controls.Add(__renameBox);
            __renameBox.EnterPressed += CommitRename;
            __renameBox.LostFocus += CommitRename;
            __renameBox.Cancelled += CancelRename;
        }

        // over the control (a component of the tray has no place on the form: the corner)
        Theme t = Theme;
        Control? c = __loaded == null ? null : __loaded.ControlOf(node);
        Rectangle at = new Rectangle(t.Px(8), t.Px(8), t.Px(140), t.Px(24));

        // an item of a tool strip or of a menu is renamed over its place in the editor of the strip or of the menu (they have the size of the glass)
        Rectangle? part = FormKnown.IsToolItem(node.TypeName) ? __strips.BoundsOf(node) : (node.TypeName == "MenuItem" ? __menus.BoundsOf(node) : null);

        if (part != null)
        {
            Rectangle pr = part.Value;
            at = new Rectangle(pr.X, pr.Y, Math.Max(pr.Width, t.Px(120)), Math.Max(pr.Height, t.Px(24)));
        }
        else if (c != null)
        {
            Rectangle a = c.AbsoluteBounds, g = __glass.AbsoluteBounds;
            at = new Rectangle(a.X - g.X, a.Y - g.Y, Math.Max(a.Width, t.Px(120)), Math.Max(a.Height, t.Px(24)));
        }

        __renamePath = path;
        __renameBox.Text = node.Name;
        __renameBox.SetBounds(at.X, at.Y, at.Width, at.Height);
        __renameBox.Visible = true;
        Window? w = Window;
        if (w != null)
            w.SetFocus(__renameBox);

        __renameBox.SelectAll();
    }

    private void EndRename()
    {
        __renamePath = null;
        __renameBox.Visible = false;
        Window? w = Window;
        if (w != null && w.FocusedControl == __renameBox)
            w.SetFocus(__glass);
    }

    public void CancelRename()
    {
        if (__renamePath != null)
            EndRename();
    }

    // The name that was typed: it is the new one of the node when it is a good name that no other node has, else the status says why not.
    public void CommitRename()
    {
        List<int>? path = __renamePath;
        if (path == null)
            return;

        string name = __renameBox.Text.Trim();
        EndRename();
        FormNode? node = NodeByPath(path);
        if (node != null)
            TryRename(node, name);
    }

    // The name is the new one of the node when it is a good name that no other node has, else the status says why not.
    public bool TryRename(FormNode node, string name)
    {
        name = name.Trim();
        if (name == node.Name)
            return true;

        if (!CanRename(node, name))
        {
            __status.Text = "\"" + name + "\" is not a name that can be used here (it is not a name, or another control has it)";
            return false;
        }

        return RenameNode(node, name);
    }

    public ComponentTray Tray => __tray;

    // The control goes to the end of its container (it is drawn over the others), or to the start (under them).
    public void BringToFront()
    {
        FormNode? node = Selected;
        if (node != null && node.Parent != null && CanReorder(node))
            MoveNode(node, node.Parent.Children.Count - 1);
    }

    public void SendToBack()
    {
        FormNode? node = Selected;
        if (node != null && CanReorder(node))
            MoveNode(node, 0);
    }

    // The controls are moved by the arrow keys: one pixel (a step of the grid with Shift).
    public void Nudge(int dx, int dy, bool grid)
    {
        List<FormNode> nodes = SelectedNodes();
        int step = grid && SnapGrid > 1 ? SnapGrid : 1;
        List<TextChange> changes = new List<TextChange>();
        for (int i = 0; i < nodes.Count; i++)
        {
            if (!CanMove(nodes[i]))
                continue;

            Rectangle? b = BoundsOf(nodes[i]);
            if (b != null)
                changes.AddRange(NumberChanges(nodes[i], new string[] { "x", "y" }, new int[] { b.Value.X + dx * step, b.Value.Y + dy * step }));
        }

        Apply(changes);
    }

    // The dialog that takes an image into the resources of the form (the button `...` of the property image).
    public void BrowseImage()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Add an image to the resources";
        dialog.Filter = "Images|*.png;*.bmp|All files|*.*";
        if (dialog.ShowDialog())
            AddImage(dialog.FileName);
    }

    // The resource that the selected control uses as its image (`image: @name`) is taken out of the res file; the property stays, and the form tells that the
    // resource is not there.
    public void RemoveSelectedImage()
    {
        FormNode? node = Selected;
        if (node == null)
            return;

        for (int i = 0; i < node.Properties.Count; i++)
            if (node.Properties[i].Value.Kind == FormValueKind.Resource)
            {
                RemoveResource(node.Properties[i].Value.Source.Substring(1));
                return;
            }

        __status.Text = "the selected control has no resource";
    }

    // The entry is taken out of the res file; false when the file has no such entry.
    public bool RemoveResource(string name)
    {
        ResFile res = ReadRes();
        if (res.Find(name) == null)
            return false;

        SourceText.Rewrite(ResPath, res.Remove(name));
        Rebuild();
        return true;
    }

    // The file of an image (PNG or BMP) is put in the res file (made when there is none) as a resource; the selected control gets it as its image when it has one.
    // Gives the name of the resource, "" when the file is not an image.
    public string AddImage(string path)
    {
        byte[] data = System.IO.File.ReadAllBytes(path);
        if (ResourceData.ImageFormat(data).Length == 0)
        {
            __status.Text = "the file is not a PNG or a BMP image";
            return "";
        }

        ResFile res = ReadRes();
        if (res.ClassName.Length == 0)
            res = ResFile.Parse(ResFile.NewText(__file != null && __file.Forms.Count > 0 ? __file.Forms[0].Name : "Resources"));

        string name = res.FreeName(ResFile.NameOf(path));
        SourceText.Rewrite(ResPath, res.AddBytes(name, "image", data));

        FormNode? node = Selected;
        if (node != null)
        {
            FormProperty? image = null;
            for (int i = 0; i < node.Properties.Count; i++)
                if (node.Properties[i].Key.ToLower() == "image")
                    image = node.Properties[i];

            if (image != null)
                ChangeValue(image, "@" + name);
            else if (node.TypeName == "PictureBox")
                AddProperty(node, "image: @" + name);
        }

        Rebuild();
        return name;
    }

    // The groups of the properties in the inspector, in the order that they are shown.
    public static readonly string[] Groups = new string[] { "Design", "Appearance", "Layout", "Behavior", "Events" };

    // A key that is an event (onClick): its group is Events, and its text says what the handler is. The other keys are told by the [Property] of the control.
    public static bool IsEventKey(string key)
    {
        return key.Length > 2 && key.ToLower().StartsWith("on") && key[2] >= 'A' && key[2] <= 'Z';
    }

    public static string EventHint(string key)
    {
        return "The handler of the event " + key.Substring(2) + ": a method of the code of the form. The button makes it.";
    }

    // The value of a property is written in the text in place of the old one.
    public void ChangeValue(FormProperty p, string text)
    {
        Edit(p.Value.Start, p.Value.End - p.Value.Start, text);
    }

    // `key: value` is added to the node: in its ( ) when it has them, else in its { }.
    public void AddProperty(FormNode node, string property)
    {
        if (node.AttrsEnd > 0)
            Edit(node.AttrsEnd - 1, 0, (node.Properties.Count > 0 ? ", " : "") + property);
        else if (node.BodyStart >= 0)
            Edit(node.BodyStart + 1, 0, "\n" + IndentOf(node) + "    " + property);
    }

    ////////// ////////// ////////// ////////// //////////
    // Add and delete

    public void DeleteSelected()
    {
        List<FormNode> nodes = SelectedNodes();
        if (nodes.Count == 0 || nodes[0].IsForm)
            return;

        if (nodes.Count == 1)
        {
            DeleteNode(nodes[0]);
            return;
        }

        List<TextChange> changes = new List<TextChange>();
        for (int i = 0; i < nodes.Count; i++)
            changes.Add(DeleteChange(nodes[i]));

        AddClearRefs(nodes, changes);
        Select(nodes[0].Parent);
        Apply(changes);
    }

    // The text of a new control: `Label ()`; it is the last of the body of the node (the body is made when there is none).
    public void AddChild(FormNode parent, string type)
    {
        AddChildText(parent, type + " ()");
    }

    // A control is put in the container at the point (the glass coordinates) of the form, with what the type has by default; the new control is the selected one.
    public void Drop(int x, int y)
    {
        DropType(__armed, x, y);
    }

    // A control of the type is dropped from the toolbox at a point of the window: it is put in the form when the point is over it. Gives whether it was.
    public bool DropFromToolbox(string type, int windowX, int windowY)
    {
        Rectangle g = __glass.AbsoluteBounds;
        int x = windowX - g.X, y = windowY - g.Y;
        __glass.Hint = null;
        __glass.Invalidate();
        Rectangle? frame = FrameRect();
        if (__loaded == null || frame == null || !frame.Value.Contains(x, y))
            return false;

        DropType(type, x, y);
        return true;
    }

    // The place where the dragged control would be put is shown (null window point: nothing).
    public void HintFromToolbox(string type, int windowX, int windowY)
    {
        Rectangle g = __glass.AbsoluteBounds;
        int x = windowX - g.X, y = windowY - g.Y;
        Rectangle? frame = null;
        if (__loaded != null)
            frame = FrameRect();

        if (frame != null && frame.Value.Contains(x, y) && !ToolboxCatalog.IsComponent(type))
        {
            int w = 100, h = 24;
            string d = DefaultsOf(type, true, 0, 0);
            int at = d.IndexOf("width: ");
            if (at >= 0)
                int.TryParse(d.Substring(at + 7, d.IndexOf(',', at) - at - 7), out w);

            at = d.IndexOf("height: ");
            if (at >= 0)
                int.TryParse(d.Substring(at + 8), out h);

            __glass.Hint = new Rectangle(x, y, w, h);
        }
        else
            __glass.Hint = null;

        __glass.Invalidate();
    }

    public void DropType(string type, int x, int y)
    {
        FormNode? node = null;
        Control? hit = __loaded == null ? null : __loaded.Root.HitTest(x - __loaded.Root.Bounds.X, y - __loaded.Root.Bounds.Y);
        while (hit != null && node == null)
        {
            node = __loaded!.NodeOf(hit);
            hit = hit.Parent;
        }

        while (node != null && !node.IsForm && !IsContainer(node.TypeName))
            node = node.Parent;

        if (type.Length == 0 || node == null || __loaded == null || __file == null)
            return;

        // a component has no place: the form owns it, wherever it is dropped
        bool component = ToolboxCatalog.IsComponent(type);
        if (component)
            node = __file.Forms[0];

        Control? container = __loaded.ControlOf(node);
        if (container == null)
            return;

        Rectangle a = container.AbsoluteBounds, g = __glass.AbsoluteBounds;
        List<int> path = new List<int>();
        PathOf(__file.Forms[0], node, path);
        int index = node.Children.Count;

        SetArmed("");
        AddChildText(node, NewNodeText(type, component ? "" : DefaultsIn(node.TypeName, type, x - (a.X - g.X), y - (a.Y - g.Y))));
        path.Add(index);
        __path = path;
        __extra = new List<List<int>>();
        ShowInspector();
        __surface.Invalidate();
    }

    ////////// ////////// ////////// ////////// //////////
    // The names: each control and each component has one, it is the name of its variable in the code of the form

    private static void CollectNames(FormNode node, List<string> names)
    {
        names.Add(node.Name.ToLower());
        for (int i = 0; i < node.Children.Count; i++)
            CollectNames(node.Children[i], names);
    }

    // A name for a new node of the type that no node has: `button1`, `button2` ...
    public string FreeName(string type)
    {
        List<string> names = new List<string>();
        if (__file != null && __file.Forms.Count > 0)
            CollectNames(__file.Forms[0], names);

        string stem = type.Length == 0 ? "item" : type.Substring(0, 1).ToLower() + type.Substring(1);
        for (int n = 1; ; n++)
            if (!NameTaken(names, stem + n))
                return stem + n;
    }

    // Whether a name is used: by a node of the form, or (when the text has an error and is not read) as a word of the text.
    private bool NameTaken(List<string> names, string name)
    {
        string lower = name.ToLower();
        if (names.IndexOf(lower) >= 0)
            return true;

        string text = __document.Text.ToLower();
        int at = text.IndexOf(lower);
        while (at >= 0)
        {
            int end = at + lower.Length;
            bool before = at > 0 && (char.IsLetterOrDigit(text[at - 1]) || text[at - 1] == '_');
            bool after = end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_');
            if (!before && !after)
                return true;

            at = text.IndexOf(lower, at + 1);
        }

        return false;
    }

    ////////// ////////// ////////// ////////// //////////
    // The menus: the menu bar of the form is drawn under its title bar and its items are edited there (MenuEditor)

    // Whether the form has a menu bar (a node MenuBar in it).
    public bool HasMenuBar
    {
        get
        {
            if (__loaded == null || !__loaded.IsWindow || __file == null || __file.Forms.Count == 0)
                return false;

            FormNode form = __file.Forms[0];
            for (int i = 0; i < form.Children.Count; i++)
                if (form.Children[i].TypeName == "MenuBar")
                    return true;

            return false;
        }
    }

    // The height of the strip of the menu bar (0 when there is none).
    public int MenuHeight => HasMenuBar ? Theme.Px(24) : 0;

    public MenuEditor Menus => __menus;

    public ToolStripEditor Strips => __strips;

    public StatusBarEditor StatusParts => __status2;

    public TabEditor Tabs => __tabs;

    public DataGridEditor GridColumns => __grids;

    public ListViewColumnEditor ListColumns => __lists;
    public ChartSeriesEditor SeriesBar => __series;

    public TreeNodeEditor TreeNodes => __trees;

    // ---- the edges of a tool strip: a strip that is dragged near an edge of what holds it is docked there

    // The edge (top, bottom, left, right) of the container of the strip that the point (of the glass) is near, "" when it is not near one (or the strip is not docked in a container).
    public string StripEdgeAt(FormNode strip, int x, int y)
    {
        Rectangle? area = StripArea(strip);
        if (area == null)
            return "";

        Rectangle a = area.Value;
        if (!a.Contains(x, y))
            return "";

        int bandX = Math.Min(Theme.Px(48), a.Width / 4), bandY = Math.Min(Theme.Px(48), a.Height / 4);
        int left = x - a.X, right = a.Right - x, top = y - a.Y, bottom = a.Bottom - y;
        string best = "";
        int distance = int.MaxValue;
        if (top < bandY && top < distance) { best = "top"; distance = top; }
        if (bottom < bandY && bottom < distance) { best = "bottom"; distance = bottom; }
        if (left < bandX && left < distance) { best = "left"; distance = left; }
        if (right < bandX && right < distance) { best = "right"; distance = right; }
        return best;
    }

    private Rectangle? StripArea(FormNode strip)
    {
        if (strip.Parent == null || __loaded == null || strip.Property("dock") == null)
            return null;

        Control? box = __loaded.ControlOf(strip.Parent);
        if (box == null)
            return null;

        Rectangle a = box.AbsoluteBounds, g = __glass.AbsoluteBounds;
        return new Rectangle(a.X - g.X, a.Y - g.Y, a.Width, a.Height);
    }

    // The band that shows where a strip goes at the edge (the glass).
    public Rectangle? StripEdgeRect(FormNode strip, string edge)
    {
        Rectangle? area = StripArea(strip);
        if (area == null || edge.Length == 0)
            return null;

        Rectangle a = area.Value;
        int thick = Theme.Px(30);
        switch (edge)
        {
            case "bottom": return new Rectangle(a.X, a.Bottom - thick, a.Width, thick);
            case "left": return new Rectangle(a.X, a.Y, thick, a.Height);
            case "right": return new Rectangle(a.Right - thick, a.Y, thick, a.Height);
        }

        return new Rectangle(a.X, a.Y, a.Width, thick);
    }

    // The edge that the strip is docked at ("" when it has none).
    public string DockOf(FormNode node)
    {
        FormProperty? p = node.Property("dock");
        return p == null ? "" : p.Value.Source.Trim().ToLower();
    }

    // The strip is docked at the edge: it goes to the end of the strips that are there.
    public void SetDock(FormNode node, string edge)
    {
        FormProperty? p = node.Property("dock");
        if (p != null)
            ChangeValue(p, edge);
        else
            AddProperty(node, "dock: " + edge);
    }

    // A property of a node is given the value `true` or `false` (written when the node has none).
    public void SetNodeFlag(FormNode node, string key, bool value)
    {
        FormProperty? p = node.Property(key);
        if (p != null)
            ChangeValue(p, value ? "true" : "false");
        else
            AddProperty(node, key + ": " + (value ? "true" : "false"));
    }

    // A property of a node is given a text (written when the node has none).
    public void SetNodeText(FormNode node, string key, string text)
    {
        FormProperty? p = node.Property(key);
        if (p != null)
            ChangeValue(p, FormKnown.QuoteText(text));
        else
            AddProperty(node, key + ": " + FormKnown.QuoteText(text));
    }

    // A new column is put in the data grid before the child at `index` (-1: at the end); it is the selected one.
    public FormNode? AddDataGridColumn(FormNode grid, int index)
    {
        List<int>? path = PathTo(grid);
        string node = "DataGridColumn " + FreeName("DataGridColumn") + " (title: \"Column\", width: 100)";
        int at = index < 0 ? grid.Children.Count : index;
        InsertChildText(grid, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    // The nodes of a tree that the selected node is in are opened, as the form is read again after each change.
    private void ShowSelectedTreeNode()
    {
        FormNode? n = Selected;
        if (n == null || n.TypeName != "TreeNode" || __loaded == null)
            return;

        TreeNode? node = __loaded.ComponentOf(n) as TreeNode;
        TreeNode? p = node == null ? null : node.Parent;
        while (p != null)
        {
            p.Expanded = true;
            p = p.Parent;
        }
    }

    // A new node is put in the tree view, or in a node, before the child at `index` (-1: at the end); it is the selected one.
    public FormNode? AddTreeNode(FormNode parent, int index)
    {
        List<int>? path = PathTo(parent);
        string node = "TreeNode " + FreeName("TreeNode") + " (text: \"Node\")";
        int at = index < 0 ? parent.Children.Count : index;
        InsertChildText(parent, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    // A new series is put in the chart before the child at `index` (-1: at the end); it is the selected one.
    public FormNode? AddChartSeries(FormNode chart, int index)
    {
        List<int>? path = PathTo(chart);
        string node = "ChartSeries " + FreeName("ChartSeries") + " (title: \"Series\", values: [1 2 3])";
        int at = index < 0 ? chart.Children.Count : index;
        InsertChildText(chart, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    // A new column is put in the list view before the child at `index` (-1: at the end); it is the selected one.
    public FormNode? AddListViewColumn(FormNode list, int index)
    {
        List<int>? path = PathTo(list);
        string node = "ListViewColumn " + FreeName("ListViewColumn") + " (title: \"Column\", width: 100)";
        int at = index < 0 ? list.Children.Count : index;
        InsertChildText(list, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    // The page that has the selected node (or is it) is the shown one of its tab control, as the form is read again after each change.
    private void ShowSelectedTab()
    {
        FormNode? n = Selected;
        while (n != null && __loaded != null)
        {
            FormNode? parent = n.Parent;
            if (n.TypeName == "TabPage" && parent != null && parent.TypeName == "TabControl")
            {
                TabControl? tabs = __loaded.ControlOf(parent) as TabControl;
                if (tabs != null)
                {
                    int at = parent.Children.IndexOf(n);
                    if (at >= 0 && at < tabs.PageCount && tabs.SelectedIndex != at)
                        tabs.SelectedIndex = at;
                }
            }

            n = parent;
        }
    }

    // A new page is put in the tab control before the child at `index` (-1: at the end); it is the selected one.
    public FormNode? AddTabPage(FormNode tabs, int index)
    {
        List<int>? path = PathTo(tabs);
        string node = "TabPage " + FreeName("TabPage") + " (text: \"Page\")";
        int at = index < 0 ? tabs.Children.Count : index;
        InsertChildText(tabs, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    // A new part is put in the status bar before the child at `index` (-1: at the end). A bar that has no parts listed has one (its own text): it is listed first, so nothing is lost.
    public FormNode? AddStatusSection(FormNode bar, int index)
    {
        List<int>? path = PathTo(bar);
        int count = 0;
        for (int i = 0; i < bar.Children.Count; i++)
            if (bar.Children[i].TypeName == "StatusSection")
                count++;

        if (count == 0)
        {
            FormProperty? own = bar.Property("text");
            string first = "StatusSection " + FreeName("StatusSection") + " (text: " + (own == null ? "\"\"" : own.Value.Source) + ")";
            InsertChildText(bar, bar.Children.Count, first);
            FormNode? again = path == null ? null : NodeAt(path);
            if (again == null)
                return null;

            bar = again;
            index = -1;
        }

        string node = "StatusSection " + FreeName("StatusSection") + " (text: \"\", width: 120)";
        int at = index < 0 ? bar.Children.Count : index;
        InsertChildText(bar, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    // The kinds of the items that a tool strip can have, in the order of the menu of the editor.
    public static string[] ToolItemKinds = new string[] { "Button", "Label", "SplitButton", "DropDownButton", "Separator", "ComboBox", "TextBox", "ProgressBar" };

    // A new item is put in the tool strip before the child at `index` (-1: at the end): of the kind (Button, Label, SplitButton, DropDownButton, Separator, ComboBox, TextBox,
    // ProgressBar). It is the selected one; gives its node.
    public FormNode? AddToolItem(FormNode strip, int index, string kind)
    {
        string name = FreeName("ToolItem");
        string props;
        switch (kind)
        {
            case "Separator": props = ""; break;
            case "Label": props = "text: \"Label\""; break;
            case "SplitButton":
            case "DropDownButton": props = "icon: Tool, tip: \"" + kind + "\""; break;
            case "ComboBox":
            case "TextBox":
            case "ProgressBar": props = "width: 100"; break;
            default: props = "icon: Tool, tip: \"Button\""; break;
        }

        string node = FormKnown.ToolItemType(kind) + " " + name + (props.Length > 0 ? " (" + props + ")" : " ()");
        List<int>? path = PathTo(strip);
        int at = index < 0 ? strip.Children.Count : index;
        InsertChildText(strip, at, node);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && at < now.Children.Count)
            Select(now.Children[at]);

        return Selected;
    }

    public FormNode? NodeByPath(List<int> path) => NodeAt(path);

    // The indexes of the children from the form to the node; null when it is not in the form.
    public List<int>? PathTo(FormNode node)
    {
        List<int> path = new List<int>();
        if (__file != null && __file.Forms.Count > 0 && PathOf(__file.Forms[0], node, path))
            return path;

        return null;
    }

    // The name of the variable of a new menu item from its text: `File` is `fileMenuItem`, `Save &As...` is `saveAsMenuItem`, the line between items is `separator1`.
    public string MenuItemName(string text)
    {
        string stem = "";
        bool upper = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
            {
                string one = c.ToString();
                stem += stem.Length == 0 ? one.ToLower() : (upper ? one.ToUpper() : one);
                upper = false;
            }
            else if (c != '&')
                upper = stem.Length > 0;
        }

        if (text == "-")
            stem = "separator";
        else if (stem.Length == 0 || (stem[0] >= '0' && stem[0] <= '9'))
            stem = "item";
        else
            stem += "MenuItem";

        List<string> names = new List<string>();
        if (__file != null && __file.Forms.Count > 0)
            CollectNames(__file.Forms[0], names);

        if (text != "-" && !NameTaken(names, stem))
            return stem;

        for (int n = 1; ; n++)
            if (!NameTaken(names, stem + n))
                return stem + n;
    }

    // A node is put in the text before the child at `index` of the parent (at the end when there is no such child).
    public void InsertChildText(FormNode parent, int index, string control)
    {
        if (index >= parent.Children.Count)
        {
            AddChildText(parent, control);
            return;
        }

        string text = __document.Text;
        int at = parent.Children[index].Start;
        while (at > 0 && (text[at - 1] == ' ' || text[at - 1] == '\t'))
            at--;

        string lead = at > 0 && text[at - 1] == '\n' ? "" : "\n";
        Edit(at, 0, lead + IndentOf(parent) + "    " + control + "\n");
    }

    // A menu item with the text is put in the parent (a menu bar, a context menu, or an item) at the index (-1: at the end); gives its name.
    public string AddMenuItem(FormNode parent, int index, string text)
    {
        string name = MenuItemName(text);
        string node = "MenuItem " + name + " (text: " + FormKnown.QuoteText(text) + ")";
        InsertChildText(parent, index < 0 ? parent.Children.Count : index, node);
        return name;
    }

    // The text of a menu item is changed (written when the item has none).
    public void SetMenuText(FormNode node, string text)
    {
        FormProperty? p = node.Property("text");
        if (p != null)
            ChangeValue(p, FormKnown.QuoteText(text));
        else
            AddProperty(node, "text: " + FormKnown.QuoteText(text));
    }

    // The node changes places with the one before it (delta -1) or after it (delta 1) in its parent, as one step of the undo.
    public bool SwapWithSibling(FormNode node, int delta)
    {
        FormNode? parent = node.Parent;
        if (parent == null)
            return false;

        int at = parent.Children.IndexOf(node), other = at + delta;
        if (at < 0 || other < 0 || other >= parent.Children.Count)
            return false;

        FormNode a = parent.Children[Math.Min(at, other)], b = parent.Children[Math.Max(at, other)];
        string text = __document.Text;
        List<TextChange> changes = new List<TextChange>();
        changes.Add(new TextChange(a.Start, a.End - a.Start, text.Substring(b.Start, b.End - b.Start)));
        changes.Add(new TextChange(b.Start, b.End - b.Start, text.Substring(a.Start, a.End - a.Start)));
        List<int>? path = PathTo(parent);
        Apply(changes);
        FormNode? now = path == null ? null : NodeAt(path);
        if (now != null && other < now.Children.Count)
            Select(now.Children[other]);

        return true;
    }

    // `Label label1 (text: "x")`: the text of a new node.
    private string NewNodeText(string type, string properties)
    {
        return type + " " + FreeName(type) + " (" + properties + ")";
    }

    // The code of the form beside the form file (`Form.form.cs`, `Form.form.vb`: the languages that can have it tell its extension); "" when there is none.
    private string CodeFile()
    {
        return Languages.FindCompanion(__document.Path, "form");
    }

    // The language that decides what a name is: the language of the code of the form (the first language that can have one when there is no code yet).
    private LanguageSupport NameLanguage()
    {
        string code = CodeFile();
        if (code.Length > 0)
            return Languages.ForPath(code);

        List<LanguageSupport> languages = Languages.CompanionLanguages("form");
        return languages.Count > 0 ? languages[0] : Languages.PlainText;
    }

    // Whether the name can be given to the node: a name of the language of the code that no other node of the form has (the language tells if `Ok` and `ok` are the same).
    public bool CanRename(FormNode node, string name)
    {
        if (node.IsForm || __file == null || __file.Forms.Count == 0)
            return false;

        LanguageSupport language = NameLanguage();
        if (!language.IsValidName(name))
            return false;

        List<string> names = new List<string>();
        CollectOthers(__file.Forms[0], node, names);
        for (int i = 0; i < names.Count; i++)
            if (language.SameName(names[i], name))
                return false;

        return true;
    }

    private static void CollectOthers(FormNode node, FormNode except, List<string> names)
    {
        if (node != except)
            names.Add(node.Name);

        for (int i = 0; i < node.Children.Count; i++)
            CollectOthers(node.Children[i], except, names);
    }

    // The places in the code where the node is used (what the compiler says: the uses of the field that the node makes). Empty and `why` set when the code is not
    // there to ask (does not compile, no compiler).
    private List<SemanticUse>? FindReferences(FormNode node, string code, out string why)
    {
        why = "";
        string form = __document.Path;
        string codeText = "";
        EditorHost.EditText(code, (t) =>
        {
            codeText = t;
            return t;
        });

        List<string[]> texts = new List<string[]>();
        texts.Add(new string[] { form, __document.Text });
        texts.Add(new string[] { code, codeText });

        CheckService service = new CheckService(CheckService.DefaultOverlayDirectory());
        service.Interest.Add(System.IO.Path.GetFullPath(form));
        service.Interest.Add(System.IO.Path.GetFullPath(code));
        string owner = CheckService.FindOwner(code);
        ToolResult r = service.Check(owner.Length > 0 ? owner : code, texts);
        if (!r.Started || r.Semantic == null)
        {
            why = "the compiler could not be asked, the name is not changed";
            return null;
        }

        if (r.ErrorCount > 0)
        {
            why = "the code does not compile, the name is not changed (fix the errors first)";
            return null;
        }

        LanguageSupport language = NameLanguage();
        string formKey = SemanticMap.Canonical(form);
        List<SemanticUse> found = new List<SemanticUse>();
        for (int i = 0; i < r.Semantic.Uses.Count; i++)
        {
            SemanticUse u = r.Semantic.Uses[i];
            if (u.Kind == "field" && u.HasDefinition && SemanticMap.Canonical(u.DefPath) == formKey && SemanticMap.Canonical(u.Path) != formKey
                && language.SameName(u.Name, node.Name))
                found.Add(u);
        }

        return found;
    }

    // The offset of the line and the column (both from 1) in the text; -1 when it is not there.
    private static int OffsetOf(string text, int line, int column)
    {
        int at = 0;
        for (int n = 1; n < line; n++)
        {
            at = text.IndexOf('\n', at);
            if (at < 0)
                return -1;

            at++;
        }

        return at + column - 1;
    }

    // The uses of one file are changed to the name (from the end, so the places stay right). False when a place is not the name any more.
    private string RenameUses(string text, List<SemanticUse> uses, string oldName, string name, LanguageSupport language, out bool ok)
    {
        ok = true;
        List<SemanticUse> sorted = new List<SemanticUse>();
        for (int i = 0; i < uses.Count; i++)
        {
            int k = sorted.Count;
            while (k > 0 && (sorted[k - 1].Line < uses[i].Line || (sorted[k - 1].Line == uses[i].Line && sorted[k - 1].Column < uses[i].Column)))
                k--;

            sorted.Insert(k, uses[i]);
        }

        // (the list is from the last place in the text to the first)
        string after = text;
        for (int i = 0; i < sorted.Count; i++)
        {
            SemanticUse u = sorted[i];
            int at = OffsetOf(after, u.Line, u.Column);
            if (i > 0 && sorted[i - 1].Line == u.Line && sorted[i - 1].Column == u.Column)
                continue;

            if (at < 0 || at + u.Length > after.Length || !language.SameName(after.Substring(at, u.Length), oldName))
            {
                ok = false;
                return text;
            }

            after = after.Substring(0, at) + name + after.Substring(at + u.Length);
        }

        return after;
    }

    // The name of the node is changed in the form file and in the code of the form (every place that uses the variable). The code files are changed first and only when
    // the compiler tells the places (the code compiles); each file is one step of its undo.
    public bool RenameNode(FormNode node, string name)
    {
        name = name.Trim();
        if (!CanRename(node, name))
            return false;

        if (name == node.Name)
            return true;

        string code = CodeFile();
        if (code.Length > 0 && node.Name.Length > 0)
        {
            string why;
            List<SemanticUse>? uses = FindReferences(node, code, out why);
            if (uses == null)
            {
                __status.Text = why;
                return false;
            }

            // the files that have the uses
            List<string> paths = new List<string>();
            for (int i = 0; i < uses.Count; i++)
                if (paths.IndexOf(uses[i].Path) < 0)
                    paths.Add(uses[i].Path);

            LanguageSupport language = NameLanguage();
            string oldName = node.Name;
            for (int p = 0; p < paths.Count; p++)
            {
                List<SemanticUse> own = new List<SemanticUse>();
                for (int i = 0; i < uses.Count; i++)
                    if (uses[i].Path == paths[p])
                        own.Add(uses[i]);

                bool allOk = true;
                EditorHost.EditText(paths[p], (t) =>
                {
                    bool ok;
                    string result = RenameUses(t, own, oldName, name, language, out ok);
                    allOk = allOk && ok;
                    return result;
                });

                if (!allOk)
                {
                    __status.Text = "a place in " + paths[p] + " did not match, the name is not changed there";
                    return false;
                }
            }
        }

        if (node.NameStart >= 0 && node.Name.Length > 0)
            Edit(node.NameStart, node.Name.Length, name);
        else
            Edit(node.Start + node.TypeName.Length, 0, " " + name);

        return true;
    }

    // The text of a control (`Label (text: "x")`) is the last of the body of the node (the body is made when there is none).
    public void AddChildText(FormNode parent, string control)
    {
        string indent = IndentOf(parent) + "    ";
        if (parent.BodyStart >= 0 && parent.BodyEnd > parent.BodyStart)
        {
            // before the closing bracket (and the blanks of its line)
            string text = __document.Text;
            int at = parent.BodyEnd - 1;
            while (at > parent.BodyStart && (text[at - 1] == ' ' || text[at - 1] == '\t'))
                at--;

            string lead = at > 0 && text[at - 1] == '\n' ? "" : "\n";
            Edit(at, 0, lead + indent + control + "\n");
        }
        else
            Edit(parent.End, 0, " {\n" + indent + control + "\n" + IndentOf(parent) + "}");
    }

    // The node and its line are taken out of the text.
    public void DeleteNode(FormNode node)
    {
        List<TextChange> changes = new List<TextChange>();
        changes.Add(DeleteChange(node));
        AddClearRefs(MakeList(node), changes);
        Select(node.Parent);
        Apply(changes);
    }

    private static List<FormNode> MakeList(FormNode node)
    {
        List<FormNode> list = new List<FormNode>();
        list.Add(node);
        return list;
    }

    // What named the nodes that go (a contextMenu, an imageList, a dataSource of the nodes that stay) goes too.
    private void AddClearRefs(List<FormNode> going, List<TextChange> changes)
    {
        if (__file != null && __file.Forms.Count > 0)
            FormRefs.ClearComponents(__file.Forms[0], going, __document.Text, changes);
    }

    // The names of the components of the type that the form has (the choices of a property that names one): "(none)" first.
    public List<string> ComponentChoices(string type)
    {
        List<string> list = new List<string>();
        list.Add(FormRefs.None);
        if (__file != null && __file.Forms.Count > 0)
            CollectComponents(__file.Forms[0], type, list);

        return list;
    }

    private static void CollectComponents(FormNode node, string type, List<string> list)
    {
        if (!node.IsForm && node.TypeName == type && node.Name.Length > 0)
            list.Add(node.Name);

        for (int i = 0; i < node.Children.Count; i++)
            CollectComponents(node.Children[i], type, list);
    }

    private TextChange DeleteChange(FormNode node)
    {
        string text = __document.Text;
        int start = node.Start, end = node.End;
        while (start > 0 && (text[start - 1] == ' ' || text[start - 1] == '\t'))
            start--;

        if (end < text.Length && text[end] == '\r')
            end++;

        if (end < text.Length && text[end] == '\n')
            end++;

        return new TextChange(start, end - start, "");
    }

    // The blanks that start the line of the node.
    private string IndentOf(FormNode node)
    {
        string text = __document.Text;
        int start = node.Start;
        while (start > 0 && text[start - 1] != '\n')
            start--;

        int k = start;
        while (k < text.Length && (text[k] == ' ' || text[k] == '\t'))
            k++;

        return text.Substring(start, k - start);
    }

    private void Edit(int position, int length, string text)
    {
        // What the designer does is a step of the undo of its own, not a part of the typing before it.
        __document.Buffer.BreakUndo();
        __document.Buffer.Replace(position, length, text);
    }

    ////////// ////////// ////////// ////////// //////////
    // Layout

    // The ground around the form: dark in a dark theme, and a gray in a light one. The tray of the components and the bar under it have it too, so that they are seen as a part of
    // the designer (not of the panels that are under it).
    public Color GroundColor => Theme.Window.R < 128 ? Color.FromArgb(30, 30, 30) : Color.FromArgb(160, 163, 170);

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int barH = t.Px(24);
        int rowH = t.Px(26);

        int mid = Math.Max(0, Height - barH);
        __bar.SetBounds(0, mid, Width, barH);

        // the tray of the components (the dialogs, the timers) is under the form, when the form has some
        int trayH = __tray.Count > 0 ? Math.Min(__tray.PreferredHeight, mid) : 0;
        __tray.Visible = trayH > 0;
        __tray.SetBounds(0, mid - trayH, Width, trayH);
        mid -= trayH;
        int errorH = __errorBar.Visible ? Math.Min(t.Px(32), mid) : 0;
        __errorBar.SetBounds(0, 0, Width, errorH);
        int goW = t.Px(100);
        __errorGo.SetBounds(Math.Max(pad, Width - goW - pad), Math.Max(0, (errorH - t.Px(24)) / 2), goW, t.Px(24));
        __errorText.SetBounds(pad * 2, 0, Math.Max(0, Width - goW - 4 * pad), errorH);
        __surface.SetBounds(0, errorH, Width, Math.Max(0, mid - errorH));
        __glass.SetBounds(0, 0, __surface.Width, __surface.Height);
        __menus.SetBounds(0, 0, __surface.Width, __surface.Height);
        __strips.SetBounds(0, 0, __surface.Width, __surface.Height);
        __status2.SetBounds(0, 0, __surface.Width, __surface.Height);
        __tabs.SetBounds(0, 0, __surface.Width, __surface.Height);
        __grids.SetBounds(0, 0, __surface.Width, __surface.Height);
        __lists.SetBounds(0, 0, __surface.Width, __surface.Height);
        __series.SetBounds(0, 0, __surface.Width, __surface.Height);
        __trees.SetBounds(0, 0, __surface.Width, __surface.Height);

        // the ground around the form: dark in a dark theme, and a gray in a light one
        __surface.BackColor = GroundColor;
        __bar.BackColor = GroundColor;
        __status.ForeColor = t.Window.R < 128 ? Color.FromArgb(220, 220, 220) : Color.FromArgb(20, 20, 20);

        int boxW = t.Px(90);
        __themeBox.SetBounds(Math.Max(pad, Width - boxW - pad), 1, boxW, barH - 2);
        __status.SetBounds(pad, 0, Math.Max(0, Width - boxW - 3 * pad), barH);
    }
}

// What the property editor of the IDE shows for the selected node of a designer: its properties in groups, and the changes that go to the text.
public class FormPropertySource : PropertySource
{
    private FormDesignerView __view;
    private List<FormProperty> __shown = new List<FormProperty>();

    public FormPropertySource(FormDesignerView view)
    {
        __view = view;
    }

    public override string Title
    {
        get
        {
            FormNode? node = __view.Selected;
            return node == null ? "" : (node.IsForm ? "form " : node.TypeName + " ") + node.Name;
        }
    }

    // The form and its controls, one after the other (the list above the rows).
    private static void Collect(FormNode node, List<FormNode> nodes)
    {
        nodes.Add(node);
        for (int i = 0; i < node.Children.Count; i++)
            Collect(node.Children[i], nodes);
    }

    private List<FormNode> AllNodes()
    {
        List<FormNode> nodes = new List<FormNode>();
        FormFile? file = __view.File;
        if (file != null && file.Forms.Count > 0)
            Collect(file.Forms[0], nodes);

        return nodes;
    }

    public override List<string> Targets
    {
        get
        {
            List<string> names = new List<string>();
            List<FormNode> nodes = AllNodes();
            for (int i = 0; i < nodes.Count; i++)
                names.Add(nodes[i].Name + "  " + (nodes[i].IsForm ? "Form" : nodes[i].TypeName));

            return names;
        }
    }

    public override int TargetIndex
    {
        get
        {
            FormNode? node = __view.Selected;
            List<FormNode> nodes = AllNodes();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] == node)
                    return i;

            return -1;
        }
    }

    public override void SelectTarget(int index)
    {
        List<FormNode> nodes = AllNodes();
        if (index >= 0 && index < nodes.Count)
            __view.Select(nodes[index]);
    }

    private static KnownProperty? KnownOf(List<KnownProperty> known, string key)
    {
        string k = key.ToLower();
        for (int i = 0; i < known.Count; i++)
            if (known[i].Key.ToLower() == k)
                return known[i];

        return null;
    }

    private static void ColorOf(PropertyItem item, string source)
    {
        Color c;
        item.HasSwatch = true;
        if (FormKnown.TryColor(source, out c))
            item.SwatchColor = c;
    }

    // What [Property] of the control (or of the component) says of the key: its text, its group, its name, whether it is read only, whether it is not the default value.
    // False when the attribute says that the editor must not list it.
    private static bool ApplyMeta(PropertyItem item, object? live, bool written)
    {
        if (live == null)
            return true;

        PropertyMeta meta = PropertyMeta.Of(Type.GetType(live), item.Key);
        if (!meta.Visible)
            return false;

        if (meta.Description.Length > 0)
            item.Description = meta.Description;

        if (meta.Category.Length > 0)
            item.Group = meta.Category;

        if (meta.DisplayName.Length > 0)
            item.DisplayName = meta.DisplayName;

        // a form file sets the properties by its own ways: a property that has no setter (Width) is read only only when its attribute says so
        if (meta.ReadOnly == ReadOnlyMode.Yes || (meta.Found && meta.IsReadOnly))
        {
            item.ReadOnly = true;
            item.Description = (written ? "Read only: it is set in the form file, change it in the text.  " : "Read only.  ") + item.Description;
        }

        if (meta.Found && meta.Default != null)
            item.Modified = meta.IsModified(item.Value);

        return true;
    }

    // The items by the text that is shown (the name of the property, or its display name), the case does not matter; the ones that are equal keep their order.
    private static List<PropertyItem> SortedByName(List<PropertyItem> list)
    {
        List<PropertyItem> sorted = new List<PropertyItem>();
        for (int i = 0; i < list.Count; i++)
        {
            string name = list[i].DisplayName.Length > 0 ? list[i].DisplayName.ToLower() : list[i].Key.ToLower();
            int at = sorted.Count;
            while (at > 0)
            {
                string other = sorted[at - 1].DisplayName.Length > 0 ? sorted[at - 1].DisplayName.ToLower() : sorted[at - 1].Key.ToLower();
                if (string.CompareOrdinal(other, name) <= 0)
                    break;

                at--;
            }

            sorted.Insert(at, list[i]);
        }

        return sorted;
    }

    public override List<PropertyItem> GetItems()
    {
        List<PropertyItem> unsorted = new List<PropertyItem>();
        __shown = new List<FormProperty>();
        FormNode? node = __view.Selected;
        if (node == null)
            return unsorted;

        Control? control = null;
        if (__view.Loaded != null)
            control = __view.Loaded.ControlOf(node);

        Component? component = __view.Loaded == null ? null : __view.Loaded.ComponentOf(node);
        StringLists.Register();
        List<KnownProperty> known = component != null ? FormKnown.ForComponent(component) : FormKnown.For(node, control);
        List<string> written = new List<string>();

        // the name of the variable of the node in the code (as the one of Visual Studio)
        PropertyItem nameItem = new PropertyItem("(Name)", node.Name, "Design");
        nameItem.Description = "The name of the variable of the control or of the component in the code of the form. F2 on the form changes it in place.";
        nameItem.ReadOnly = node.IsForm;
        unsorted.Add(nameItem);
        List<FormProperty> ordered = node.Properties;
        for (int i = 0; i < ordered.Count; i++)
        {
            FormProperty p = ordered[i];
            PropertyItem item = new PropertyItem(p.Key, p.Value.Source, FormDesignerView.IsEventKey(p.Key) ? "Events" : "Misc");
            item.Description = FormDesignerView.IsEventKey(p.Key) ? FormDesignerView.EventHint(p.Key) : "";
            written.Add(p.Key.ToLower());
            KnownProperty? k = KnownOf(known, p.Key);
            if (k != null && k.Choices.Count > 0)
                item.Choices = k.Choices;

            if (k != null)
                item.PropertyType = k.PropertyType;

            if (FormRefs.ComponentTypeOf(p.Key).Length > 0)
                item.Choices = __view.ComponentChoices(FormRefs.ComponentTypeOf(p.Key));

            if (k != null && k.IsColor)
                ColorOf(item, p.Value.Source);

            if (p.Value.Kind == FormValueKind.Text && FormKnown.IsQuoted(p.Value.Source) && item.Choices.Count == 0)
            {
                item.IsText = true;
                item.Value = FormKnown.Unquote(p.Value.Source);
            }

            if (p.Value.Kind == FormValueKind.Resource || p.Key.ToLower() == "image")
            {
                item.Choices = __view.ImageChoices();
                item.Button = "...";
                item.HasSwatch = true;
                item.Thumb = __view.ThumbOf(p);
            }

            if (item.Group == "Events")
            {
                item.IsEvent = true;
                item.Button = "...";
            }
            else
                item.Modified = true;

            if (item.Group != "Events" && !ApplyMeta(item, (object?)control ?? component, true))
                continue;

            if (item.Key.ToLower() == "icon")
                item.Button = "...";

            unsorted.Add(item);
            __shown.Add(p);
        }

        // what the control has and the file does not tell (the value is the one of the control; it is written in the file when it is changed)
        for (int i = 0; i < known.Count; i++)
        {
            KnownProperty k = known[i];
            if (written.IndexOf(k.Key.ToLower()) >= 0)
                continue;

            PropertyItem item = new PropertyItem(k.Key, k.Value, "Misc");
            item.Choices = FormRefs.ComponentTypeOf(k.Key).Length > 0 ? __view.ComponentChoices(FormRefs.ComponentTypeOf(k.Key)) : k.Choices;
            item.PropertyType = k.PropertyType;
            if (k.IsColor)
                ColorOf(item, k.Value);

            if (k.IsImage)
            {
                item.Choices = __view.ImageChoices();
                item.Button = "...";
                item.HasSwatch = true;
            }
            else if (FormKnown.IsQuoted(k.Value) && k.Choices.Count == 0)
            {
                item.IsText = true;
                item.Value = FormKnown.Unquote(k.Value);
            }

            if (!ApplyMeta(item, (object?)control ?? component, false))
                continue;

            if (item.Key.ToLower() == "icon")
                item.Button = "...";

            unsorted.Add(item);
        }

        // the events that the control has and that are not told yet (they are made when the button or a value is given)
        List<string> events = FormEvents.For(node.TypeName, node.IsForm);
        for (int i = 0; i < events.Count; i++)
        {
            string key = "on" + events[i];
            if (written.IndexOf(key.ToLower()) >= 0)
                continue;

            PropertyItem item = new PropertyItem(key, "", "Events");
            item.IsEvent = true;
            item.Description = FormDesignerView.EventHint(key);
            item.Button = "...";
            unsorted.Add(item);
        }

        // by group, then the groups that a [Property] made, in the order that they came; in a group by name, so a property does not move when it is written in the file
        unsorted = SortedByName(unsorted);
        List<PropertyItem> items = new List<PropertyItem>();
        for (int g = 0; g < FormDesignerView.Groups.Length; g++)
            for (int i = 0; i < unsorted.Count; i++)
                if (unsorted[i].Group == FormDesignerView.Groups[g])
                    items.Add(unsorted[i]);

        List<string> extra = new List<string>();
        for (int i = 0; i < unsorted.Count; i++)
            if (Array.IndexOf(FormDesignerView.Groups, unsorted[i].Group) < 0 && extra.IndexOf(unsorted[i].Group) < 0)
                extra.Add(unsorted[i].Group);

        for (int g = 0; g < extra.Count; g++)
            for (int i = 0; i < unsorted.Count; i++)
                if (unsorted[i].Group == extra[g])
                    items.Add(unsorted[i]);

        return items;
    }

    public override bool Set(PropertyItem item, string value)
    {
        FormNode? target = __view.Selected;
        if (item.Key == "(Name)")
            return target != null && __view.TryRename(target, value);

        // The choice "(none)" of a property that names a component takes the property away.
        if (target != null && value == FormRefs.None && FormRefs.ComponentTypeOf(item.Key).Length > 0)
        {
            FormProperty? named = target.Property(item.Key);
            if (named != null)
                __view.RemoveProperty(target, named);

            return true;
        }

        // A text is typed without quotes (a code `{= =}` or a resource `@name` is the program's: it is written as it is).
        if (item.IsText && target != null)
        {
            string t = value.Trim();
            if (t.StartsWith("{=") || (t.StartsWith("@") && t.IndexOf(' ') < 0))
                value = t;
            else if (value.Length == 0 && target.Property(item.Key) == null)
                return false;
            else
                value = FormKnown.QuoteText(value);
        }

        if (target != null && target.Property(item.Key) == null)
        {
            if (value.Trim().Length == 0)
                return false;

            __view.AddProperty(target, item.Key + ": " + value.Trim());
            return true;
        }

        for (int i = 0; i < __shown.Count; i++)
            if (__shown[i].Key == item.Key)
            {
                __view.ChangeValue(__shown[i], value);
                return true;
            }

        return false;
    }

    public override void Invoke(PropertyItem item)
    {
        FormNode? node = __view.Selected;
        if (item.IsEvent && node != null)
        {
            __view.ActivateEvent(node, item.Key.Substring(2));
            return;
        }

        if (FormDesignerView.IsPictureKey(item.Key))
            __view.ChooseImage();
    }

}

public static class FormDesigner
{
    private static bool __registered;

    public const string DesignerKind = "form.designer";
    public const string ResourcesKind = "res.editor";

    // The editors of the files of a form: the designer of `.form` and the editor of resources of `.res` (both are what a double click opens), and the items that the menu
    // of the right button of these files has (open it in the designer or as code). Called once by the program of the IDE.
    public static void Register()
    {
        if (__registered)
            return;

        __registered = true;

        // The words of the languages form and res: the IDE that is built with --jit has this assembly in itself, and the loader of the languages (ExternalLanguages) cannot load it a second time.
        Languages.Register(new FormSupport());
        Languages.Register(new ResSupport());

        EditorKind designer = new EditorKind(DesignerKind, "Design");
        designer.Icon = IconKind.TemplateForms;
        designer.IsDefault = true;
        designer.Accepts = (path) => path.ToLower().EndsWith(".form");
        designer.Create = (document) => new FormDesignerView(document);
        EditorKinds.Add(designer);

        ToolboxCatalog.RegisterDefaults();
        ToolWindowKind toolbox = new ToolWindowKind("toolbox", "Toolbox");
        toolbox.Icon = IconKind.CtlGeneric;
        toolbox.Side = DockSide.Left;
        toolbox.Size = 0.18f;
        toolbox.Create = () => new ToolboxView();
        ToolWindows.Add(toolbox);

        EditorKind resources = new EditorKind(ResourcesKind, "Resources");
        resources.Icon = IconKind.FileImage;
        resources.IsDefault = true;
        resources.Accepts = (path) => path.ToLower().EndsWith(".res");
        resources.Create = (document) => new ResEditorView(document);
        EditorKinds.Add(resources);

        FileMenu.Add((path) =>
        {
            List<FileMenuItem> items = new List<FileMenuItem>();
            string lower = path.ToLower();
            if (lower.EndsWith(".form"))
            {
                items.Add(new FileMenuItem("Open Form Designer", IconKind.TemplateForms, (p) => { EditorHost.Open(p, DesignerKind, 0); }));
                items.Add(new FileMenuItem("View Code", IconKind.File, (p) => { EditorHost.Open(p, EditorKinds.Code, 0); }));
            }
            else if (lower.EndsWith(".res"))
            {
                items.Add(new FileMenuItem("Open Resource Editor", IconKind.FileImage, (p) => { EditorHost.Open(p, ResourcesKind, 0); }));
                items.Add(new FileMenuItem("View Code", IconKind.File, (p) => { EditorHost.Open(p, EditorKinds.Code, 0); }));
            }

            AddCompanionItems(items, path);
            return items;
        });
    }

    // "Add Code File" for a file that has no code of its own (`.form`, `.res`): one item for each language that can write the code beside it (it asks each language, whether
    // it can: no language is named here) and that has not written it yet.
    private static void AddCompanionItems(List<FileMenuItem> items, string path)
    {
        CompanionRequest? request = Languages.ForPath(path).DescribeCompanion(path);
        if (request == null)
            return;

        List<LanguageSupport> languages = Languages.CompanionLanguages(request.Kind);
        List<FileMenuItem> free = new List<FileMenuItem>();
        for (int i = 0; i < languages.Count; i++)
        {
            LanguageSupport language = languages[i];
            if (System.IO.File.Exists(path + language.CompanionExtension))
                continue;

            free.Add(new FileMenuItem(language.ProjectTitle + " (" + language.CompanionExtension + ")", IconKind.NewFile, (p) => { AddCompanionFile(p, language); }));
        }

        if (free.Count == 0)
            return;

        FileMenuItem menu = new FileMenuItem("Add Code File", IconKind.NewFile, (p) => { });
        menu.Children = free;
        items.Add(menu);
    }

    private static void AddCompanionFile(string path, LanguageSupport language)
    {
        CompanionRequest? request = Languages.ForPath(path).DescribeCompanion(path);
        CompanionCode? code = request == null ? null : language.CreateCompanion(request);
        if (code == null)
            return;

        string file = path + language.CompanionExtension;
        if (System.IO.File.Exists(file))
        {
            EditorHost.Open(file, EditorKinds.Code, 1);
            return;
        }

        SourceText.WriteNew(file, code.Text);
        EditorHost.CreateFile(file, path);
        EditorHost.Open(file, EditorKinds.Code, 1);
    }
}
