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
using System.Forms.Platform;
using System.Resources;
using April.DevTools.Controls;
using April.DevTools.Processes;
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

        switch (e.Key)
        {
            case Key.Delete: View.DeleteSelected(); e.Handled = true; break;
            case Key.Left: View.Nudge(-1, 0, e.Shift); e.Handled = true; break;
            case Key.Right: View.Nudge(1, 0, e.Shift); e.Handled = true; break;
            case Key.Up: View.Nudge(0, -1, e.Shift); e.Handled = true; break;
            case Key.Down: View.Nudge(0, 1, e.Shift); e.Handled = true; break;
        }
    }

    // What the mouse does: 0 nothing, 1 moves the selected control, 2 resizes it by a handle, 3 drags it to another place in the order of its container.
    private int __dropIndex = -1;
    private FormNode? __dropParent;
    private int __lastX, __lastY;
    private int __mode;
    private int __handle;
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
    public static Rectangle Resized(Rectangle r, int handle, int dx, int dy)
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

        if (selected != null && r != null && View.CanMove(selected))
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
        if (selected != null && View.CanMove(selected))
            Begin(1, selected, -1, e);
        else if (selected != null && View.CanReorder(selected))
        {
            Begin(3, selected, -1, e);
            __dropIndex = -1;
        }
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
            __forward.OnMouseMove(new MouseEvent(e.X - __forwardX, e.Y - __forwardY, e.Button, e.Clicks, e.Modifiers));
            Invalidate();
            return;
        }

        if (__mode == 0 || __node == null)
            return;

        int dx = e.X - __startX, dy = e.Y - __startY;
        if (__mode == 3)
        {
            // (the drag begins after a few pixels, so that a click does not move the control)
            __dropParent = Math.Abs(dx) + Math.Abs(dy) < 4 ? null : View.DropParent(__node, e.X, e.Y);
            __dropIndex = __dropParent == null ? -1 : View.DropIndexIn(__dropParent, __node, e.X, e.Y);
            __lastX = e.X;
            __lastY = e.Y;
            Invalidate();
            return;
        }

        __lastX = e.X;
        __lastY = e.Y;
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
        __mode = 0;
        __node = null;
        __dropIndex = -1;
        __guideX.Clear();
        __guideY.Clear();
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

        if ((__mode == 2 || __mode == 4) && __node != null)
        {
            Theme t = Theme;
            string size = __now.Width + " x " + __now.Height;
            int w = t.Font.MeasureWidth(size) + t.Px(10), h = t.Font.Height + t.Px(6);
            g.FillRectangle(t.ButtonFace, __lastX + t.Px(12), __lastY + t.Px(12), w, h);
            g.DrawRectangle(new Pen(t.Border, 1), __lastX + t.Px(12), __lastY + t.Px(12), w, h);
            g.DrawString(size, t.Font, t.Text, __lastX + t.Px(17), __lastY + t.Px(15));
        }

        if (__mode == 3 && __node != null && __dropIndex >= 0 && __dropParent != null)
        {
            Rectangle? line = View.DropLineIn(__dropParent, __node, __dropIndex);
            if (line != null)
                g.FillRectangle(Color.FromArgb(0, 120, 212), line.Value.X, line.Value.Y, line.Value.Width, line.Value.Height);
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
    private string __armed = "";                        // the type of the tool that is chosen in the toolbox ("" when there is none)
    private Label __status = new Label("");
    private FormPropertySource __source;
    private Dictionary<string, Bitmap> __images = new Dictionary<string, Bitmap>();     // the decoded images of the res file, by their text

    private FormFile? __file;
    private LoadedForm? __loaded;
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
            case "TreeView": w = 120; h = 100; break;
            case "SplitContainer": w = 200; h = 120; break;
            case "TabControl": w = 200; h = 120; break;
            case "ToolBar": w = 200; h = 28; break;
            case "StatusBar": w = 200; h = 22; break;
            case "PictureBox": w = 100; h = 80; break;
            case "Panel": w = 120; h = 80; break;
            case "Grid": w = 160; h = 100; break;
            case "StackPanel": w = 120; h = 80; break;
        }

        if (!positioned)
            return text;

        string frame = "x: " + x + ", y: " + y + ", width: " + w + ", height: " + h;
        return text.Length > 0 ? text + ", " + frame : frame;
    }

    // Whether the controls of the type hold others.
    public static bool IsContainer(string type) => type == "Panel" || type == "Grid" || type == "StackPanel" || type == "GroupBox";

    // ---- the frame of the form: a window has a title bar, a control has its border only; the form is at ClientOrigin of the surface, the dark ground is around it

    public bool HasFrame => __loaded != null && __loaded.IsWindow;

    public int TitleHeight => Theme.Px(28);

    public Point ClientOrigin
    {
        get
        {
            int m = Theme.Px(24);
            if (HasFrame)
                return new Point(m + 1, m + TitleHeight + 1);

            return new Point(m + 1, m + 1);
        }
    }

    // The rectangle of the frame (the title bar and the border) in the coordinates of the glass; null when there is no form.
    public Rectangle? FrameRect()
    {
        if (__loaded == null)
            return null;

        Rectangle c = __loaded.Root.Bounds;
        return HasFrame ? new Rectangle(c.X - 1, c.Y - TitleHeight - 1, c.Width + 2, c.Height + TitleHeight + 2) : new Rectangle(c.X - 1, c.Y - 1, c.Width + 2, c.Height + 2);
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

        while (node != null && !node.IsForm && !IsContainer(node.TypeName))
            node = node.Parent;

        if (node == null)
            return;

        bool positioned = node.TypeName != "Grid" && node.TypeName != "StackPanel";
        List<int> path = new List<int>();
        PathOf(__file.Forms[0], node, path);
        int index = node.Children.Count;
        AddChildText(node, type + " (" + DefaultsOf(type, positioned, 16, 16) + ")");
        path.Add(index);
        __path = path;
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

        __bar.Controls.Add(__status);
        __glass.ContextMenu = MakeMenu();

        __source = new FormPropertySource(this);

        Controls.Add(__bar);
        Controls.Add(__surface);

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
                __status.Text = "line " + file.Errors[0].Line + ": " + file.Errors[0].Message;
            else
                __status.Text = "no form";
            ShowInspector();
            return;
        }

        __file = file;
        FormLoader loader = new FormLoader();
        ResFile res = ReadRes();
        loader.Resources = (name) => ResourceValue(res, name);
        loader.ResourcesKnown = true;
        IdeLog.Write("designer: load of " + file.Forms[0].TypeName);
        LoadedForm loaded = loader.Load(file.Forms[0]);
        IdeLog.Write("designer: loaded");
        __loaded = loaded;
        ShowLoaded(loaded);
    }

    private void ShowLoaded(LoadedForm loaded)
    {
        // the form is shown in the theme that it will have when it runs (the one of the system), not in the one of the IDE
        float scale = this.Theme.Scale;
        Theme systemTheme = System.Forms.Theme.ForSystem(scale);
        loaded.Root.ThemeOverride = systemTheme;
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

        ShowInspector();
        __surface.Invalidate();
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
        return parent != "Grid" && parent != "StackPanel" && parent != "ToolBar";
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
        bool positioned = parent.TypeName != "Grid" && parent.TypeName != "StackPanel" && parent.TypeName != "ToolBar";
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

        Apply(changes);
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
        FormNode? node = Selected;
        if (node == null || node.IsForm)
            return false;

        Host.SetClipboardText(__document.Text.Substring(node.Start, node.End - node.Start));
        return true;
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
        string? clip = Host.GetClipboardText();
        if (clip == null || clip.Trim().Length == 0 || __file == null || __file.Forms.Count == 0)
            return false;

        string head = "form P : Window\n{\n";
        FormFile parsed = FormSyntax.Parse(head + clip + "\n}\n");
        if (!parsed.IsValid || parsed.Forms.Count == 0 || parsed.Forms[0].Children.Count != 1)
            return false;

        FormNode source = parsed.Forms[0].Children[0];
        FormNode? target = Selected;
        if (target == null)
            target = __file.Forms[0];

        while (target != null && !target.IsForm && !IsContainer(target.TypeName))
            target = target.Parent;

        if (target == null)
            return false;

        List<string> used = new List<string>();
        AllNames(__file.Forms[0], used);
        List<TextChange> edits = new List<TextChange>();
        RenameEdits(source, source.Start, used, edits);

        // a control that is put by its x and y is put a little aside, not over the one that it was copied from
        bool positioned = target.TypeName != "Grid" && target.TypeName != "StackPanel";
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

        List<int> path = new List<int>();
        PathOf(__file.Forms[0], target, path);
        int index = target.Children.Count;
        AddChildText(target, made);
        path.Add(index);
        __path = path;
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

        string cs = __document.Path + ".cs", vb = __document.Path + ".vb";
        string code = System.IO.File.Exists(cs) || EditorHost.EditText(cs, (t) => t) ? cs : (System.IO.File.Exists(vb) || EditorHost.EditText(vb, (t) => t) ? vb : "");
        if (code.Length == 0)
        {
            __status.Text = "the code of the form is not there (" + __document.Path + ".cs)";
            return handler;
        }

        string language = code.EndsWith(".vb") ? "vb" : "cs";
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
        PropertyHub.Show(__source);
        __source.RaiseChanged();
    }

    ////////// ////////// ////////// ////////// //////////
    // The resources: the res file of the form is `Form.form.res`, beside it

    public string ResPath => __document.Path + ".res";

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

        return choices;
    }

    // The menu of the right button on the form: what the buttons of the bar did, and the order of the controls.
    private ContextMenu MakeMenu()
    {
        ContextMenu menu = new ContextMenu();
        MenuItem cut = menu.Add("Cut", CutSelected);
        MenuItem copy = menu.Add("Copy", () => { CopySelected(); });
        MenuItem paste = menu.Add("Paste", () => { Paste(); });
        MenuItem delete = menu.Add("Delete", DeleteSelected);
        MenuItem code = menu.Add("View Code", ViewCode);
        menu.AddSeparator();
        MenuItem front = menu.Add("Bring to Front", BringToFront);
        MenuItem back = menu.Add("Send to Back", SendToBack);
        menu.AddSeparator();
        MenuItem remove = menu.Add("Remove Image Resource", RemoveSelectedImage);
        __menuCut = cut;
        __menuCopy = copy;
        __menuDelete = delete;
        __menuFront = front;
        __menuBack = back;
        __menuRemove = remove;
        menu.Opening += UpdateMenu;
        return menu;
    }

    private MenuItem? __menuDelete, __menuFront, __menuBack, __menuRemove, __menuCut, __menuCopy;

    // The items of the menu are enabled for what is selected.
    public void UpdateMenu()
    {
        FormNode? node = Selected;
        if (__menuDelete == null)
            return;

        __menuDelete.Enabled = node != null && !node.IsForm;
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
        FormNode? node = Selected;
        if (node == null || !CanMove(node))
            return;

        Rectangle? b = BoundsOf(node);
        if (b == null)
            return;

        int step = grid && SnapGrid > 1 ? SnapGrid : 1;
        SetNumbers(node, new string[] { "x", "y" }, new int[] { b.Value.X + dx * step, b.Value.Y + dy * step });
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

        System.IO.File.WriteAllText(ResPath, res.Remove(name));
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
        System.IO.File.WriteAllText(ResPath, res.AddBytes(name, "image", data));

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
    public static readonly string[] Groups = new string[] { "Appearance", "Layout", "Behavior", "Events" };

    // The group of a property by its key: the events (onClick), what tells where the control is and how big, what tells how it looks, and the rest.
    public static string GroupOf(string key)
    {
        string k = key.ToLower();
        if (key.Length > 2 && k.StartsWith("on") && key[2] >= 'A' && key[2] <= 'Z')
            return "Events";

        switch (k)
        {
            case "x":
            case "y":
            case "width":
            case "height":
            case "size":
            case "bounds":
            case "dock":
            case "margin":
            case "padding":
            case "anchor":
            case "row":
            case "column":
            case "rowspan":
            case "columnspan":
                return "Layout";
            case "text":
            case "title":
            case "color":
            case "backcolor":
            case "forecolor":
            case "font":
            case "image":
            case "sizemode":
            case "textalign":
            case "placeholder":
                return "Appearance";
        }

        return "Behavior";
    }

    // The properties by group (the order of the text stays in a group).
    public static List<FormProperty> Grouped(List<FormProperty> properties)
    {
        List<FormProperty> result = new List<FormProperty>();
        for (int g = 0; g < Groups.Length; g++)
            for (int i = 0; i < properties.Count; i++)
                if (GroupOf(properties[i].Key) == Groups[g])
                    result.Add(properties[i]);

        return result;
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
            Edit(node.AttrsEnd - 1, 0, (node.Properties.Count > 0 ? " " : "") + property);
        else if (node.BodyStart >= 0)
            Edit(node.BodyStart + 1, 0, "\n" + IndentOf(node) + "    " + property);
    }

    ////////// ////////// ////////// ////////// //////////
    // Add and delete

    public void DeleteSelected()
    {
        FormNode? node = Selected;
        if (node != null && !node.IsForm)
            DeleteNode(node);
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

        if (frame != null && frame.Value.Contains(x, y))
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

        Control? container = __loaded.ControlOf(node);
        if (container == null)
            return;

        Rectangle a = container.AbsoluteBounds, g = __glass.AbsoluteBounds;
        bool positioned = node.TypeName != "Grid" && node.TypeName != "StackPanel";
        List<int> path = new List<int>();
        PathOf(__file.Forms[0], node, path);
        int index = node.Children.Count;

        SetArmed("");
        AddChildText(node, type + " (" + DefaultsOf(type, positioned, x - (a.X - g.X), y - (a.Y - g.Y)) + ")");
        path.Add(index);
        __path = path;
        ShowInspector();
        __surface.Invalidate();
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
        string text = __document.Text;
        int start = node.Start, end = node.End;
        while (start > 0 && (text[start - 1] == ' ' || text[start - 1] == '\t'))
            start--;

        if (end < text.Length && text[end] == '\r')
            end++;

        if (end < text.Length && text[end] == '\n')
            end++;

        Select(node.Parent);
        Edit(start, end - start, "");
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

    public override void LayoutChildren()
    {
        Theme t = Theme;
        int pad = t.Px(4);
        int barH = t.Px(24);
        int rowH = t.Px(26);

        int mid = Math.Max(0, Height - barH);
        __bar.SetBounds(0, mid, Width, barH);
        __surface.SetBounds(0, 0, Width, mid);
        __glass.SetBounds(0, 0, __surface.Width, __surface.Height);

        // the ground around the form: dark in a dark theme, and a gray in a light one
        __surface.BackColor = t.Window.R < 128 ? Color.FromArgb(30, 30, 30) : Color.FromArgb(160, 163, 170);

        __status.SetBounds(pad, 0, Math.Max(0, Width - 2 * pad), barH);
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

    public override List<PropertyItem> GetItems()
    {
        List<PropertyItem> items = new List<PropertyItem>();
        __shown = new List<FormProperty>();
        FormNode? node = __view.Selected;
        if (node == null)
            return items;

        List<string> eventKeys = new List<string>();
        List<FormProperty> ordered = FormDesignerView.Grouped(node.Properties);
        for (int i = 0; i < ordered.Count; i++)
        {
            FormProperty p = ordered[i];
            PropertyItem item = new PropertyItem(p.Key, p.Value.Source, FormDesignerView.GroupOf(p.Key));
            if (p.Value.Kind == FormValueKind.Resource || p.Key.ToLower() == "image")
            {
                item.Choices = __view.ImageChoices();
                item.Button = "...";
            }

            if (item.Group == "Events")
            {
                item.Button = "...";
                eventKeys.Add(p.Key.ToLower());
            }

            items.Add(item);
            __shown.Add(p);
        }

        // the events that the control has and that are not told yet (they are made when the button or a value is given)
        List<string> events = FormEvents.For(node.TypeName, node.IsForm);
        for (int i = 0; i < events.Count; i++)
        {
            string key = "on" + events[i];
            if (eventKeys.IndexOf(key.ToLower()) >= 0)
                continue;

            PropertyItem item = new PropertyItem(key, "", "Events");
            item.Button = "...";
            items.Add(item);
        }

        return items;
    }

    public override bool Set(PropertyItem item, string value)
    {
        FormNode? target = __view.Selected;
        if (target != null && item.Group == "Events" && target.Property(item.Key) == null)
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
        if (item.Group == "Events" && node != null)
        {
            __view.ActivateEvent(node, item.Key.Substring(2));
            return;
        }

        if (item.Key.ToLower() == "image")
            __view.BrowseImage();
    }

    public override bool CanAdd => __view.Selected != null;
    public override string AddHint => "add a property:  key: value";

    public override bool Add(string text)
    {
        FormNode? node = __view.Selected;
        if (node == null)
            return false;

        __view.AddProperty(node, text);
        return true;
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

            return items;
        });
    }
}
