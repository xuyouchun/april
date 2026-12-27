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

    public override void OnMouseDown(MouseEvent e)
    {
        __mode = 0;
        if (View.Armed.Length > 0)
        {
            View.Drop(e.X, e.Y);
            return;
        }

        FormNode? selected = View.Selected;
        Rectangle? r = View.SelectionRect(this);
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
        View.Preview(__node, __now);
        Invalidate();
    }

    public override void OnMouseUp(MouseEvent e)
    {
        Finish();
    }

    public override void OnCaptureLost()
    {
        Finish();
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
        if (mode == 3 && node != null && drop >= 0 && target != null)
        {
            View.MoveTo(node, target, drop, __lastX, __lastY);
            Invalidate();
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

    public override void OnPaint(Graphics g)
    {
    }

    public override void OnPaintOverlay(Graphics g)
    {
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
            if (node != null && View.CanMove(node))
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
    private Panel __toolbox = new Panel();
    private List<Button> __tools = new List<Button>();
    private string __armed = "";                        // the type of the tool that is chosen in the toolbox ("" when there is none)
    private Button __delete = new Button("Delete");
    private Label __status = new Label("");
    private FormPropertySource __source;
    private Button __viewCode = new Button("View Code");
    private Button __addImage = new Button("Image...");
    private Button __removeImage = new Button("Remove image");
    private Dictionary<string, Bitmap> __images = new Dictionary<string, Bitmap>();     // the decoded images of the res file, by their text

    private FormFile? __file;
    private LoadedForm? __loaded;
    private List<int> __path = new List<int>();         // the selected node: the indexes of the children from the form
    private bool __editing;                             // an edit of this view is in the buffer

    // The toolbox: the type, and what a new control has (the text, the size); the controls that have a size of their own have 0.
    public static readonly string[] ToolboxTypes = new string[] { "Label", "Button", "TextBox", "CheckBox", "ComboBox", "PictureBox", "Panel", "Grid", "StackPanel" };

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
    public static bool IsContainer(string type) => type == "Panel" || type == "Grid" || type == "StackPanel";

    // The tool that is chosen ("" when there is none): the next click on the form puts a control of its type there.
    public string Armed => __armed;

    public void Arm(string type)
    {
        __armed = __armed == type ? "" : type;
        for (int i = 0; i < __tools.Count; i++)
            __tools[i].IsDefault = __tools[i].Text == __armed;

        __status.Text = __armed.Length > 0 ? "click on the form to put a " + __armed : (__loaded == null ? "" : __loaded.Title);
    }
    public FormDesignerView(Document document)
    {
        IdeLog.Write("designer: view of " + document.Path);
        __document = document;
        __glass = new DesignGlass(this);

        for (int i = 0; i < ToolboxTypes.Length; i++)
        {
            string type = ToolboxTypes[i];
            Button tool = new Button(type);
            tool.AutoSize = false;
            tool.Click += () => { Arm(type); };
            __tools.Add(tool);
            __toolbox.Controls.Add(tool);
        }

        __delete.Click += OnDelete;
        __bar.Controls.Add(__delete);
        __viewCode.Click += ViewCode;
        __bar.Controls.Add(__viewCode);
        __addImage.Click += OnAddImage;
        __bar.Controls.Add(__addImage);
        __removeImage.Click += OnRemoveImage;
        __bar.Controls.Add(__removeImage);
        __bar.Controls.Add(__status);

        __surface.BackColor = Color.FromArgb(128, 128, 128);
        __source = new FormPropertySource(this);

        Controls.Add(__bar);
        Controls.Add(__toolbox);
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
            __status.Text = file.Errors.Count > 0 ? "line " + file.Errors[0].Line + ": " + file.Errors[0].Message : "no form";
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
        for (int i = 0; i < loaded.Problems.Count; i++)
            IdeLog.Write("designer: problem: " + loaded.Problems[i]);

        __status.Text = loaded.Problems.Count == 0 ? loaded.Title : loaded.Problems[0];

        __surface.Controls.Clear();
        loaded.Root.SetBounds(12, 12, loaded.Width, loaded.Height);
        __surface.Controls.Add(loaded.Root);
        __surface.Controls.Add(__glass);
        if (NodeAt(__path) == null)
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
            return;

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

    private void OnAddImage()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Add an image to the resources";
        dialog.Filter = "Images|*.png;*.bmp|All files|*.*";
        if (dialog.ShowDialog())
            AddImage(dialog.FileName);
    }

    // The resource that the selected control uses as its image (`image: @name`) is taken out of the res file; the property stays, and the form tells that the
    // resource is not there.
    private void OnRemoveImage()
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

    private void OnDelete()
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
        string type = __armed;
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

        Arm(type);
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
        int barH = t.Px(30);
        int rowH = t.Px(26);

        int toolW = t.Px(96);
        int mid = Math.Max(0, Height - barH);
        __bar.SetBounds(0, 0, Width, barH);
        __toolbox.SetBounds(0, barH, toolW, mid);
        __surface.SetBounds(toolW, barH, Math.Max(0, Width - toolW), mid);
        __glass.SetBounds(0, 0, __surface.Width, __surface.Height);

        for (int i = 0; i < __tools.Count; i++)
            __tools[i].SetBounds(pad, pad + i * (t.Px(26) + pad), toolW - 2 * pad, t.Px(26));

        __delete.SetBounds(pad, pad, t.Px(60), barH - 2 * pad);
        __addImage.SetBounds(2 * pad + t.Px(60), pad, t.Px(70), barH - 2 * pad);
        __removeImage.SetBounds(3 * pad + t.Px(130), pad, t.Px(110), barH - 2 * pad);
        __viewCode.SetBounds(4 * pad + t.Px(240), pad, t.Px(90), barH - 2 * pad);
        int sx = 5 * pad + t.Px(330);
        __status.SetBounds(sx, pad, Math.Max(0, Width - sx - pad), barH - 2 * pad);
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

        List<FormProperty> ordered = FormDesignerView.Grouped(node.Properties);
        for (int i = 0; i < ordered.Count; i++)
        {
            FormProperty p = ordered[i];
            PropertyItem item = new PropertyItem(p.Key, p.Value.Source, FormDesignerView.GroupOf(p.Key));
            if (p.Value.Kind == FormValueKind.Resource || p.Key.ToLower() == "image")
                item.Choices = __view.ImageChoices();

            items.Add(item);
            __shown.Add(p);
        }

        return items;
    }

    public override bool Set(PropertyItem item, string value)
    {
        for (int i = 0; i < __shown.Count; i++)
            if (__shown[i].Key == item.Key)
            {
                __view.ChangeValue(__shown[i], value);
                return true;
            }

        return false;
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
