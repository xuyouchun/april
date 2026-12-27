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
using April.Ide.Core;

// Over the form: it takes the mouse, so that the controls of the form do not work, and draws the selection.
public class DesignGlass : Control
{
    public FormDesignerView View;

    public DesignGlass(FormDesignerView view)
    {
        View = view;
    }

    // What the mouse does: 0 nothing, 1 moves the selected control, 2 resizes it by a handle.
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
        __mode = 0;
        __node = null;
        if (mode != 0 && node != null && (__now.X != __start.X || __now.Y != __start.Y || __now.Width != __start.Width || __now.Height != __start.Height))
            View.Commit(node, __now, mode == 2);
    }

    public override void OnPaint(Graphics g)
    {
    }

    public override void OnPaintOverlay(Graphics g)
    {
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

public class FormDesignerView : Panel
{
    private Document __document;
    private TextBox __code;
    private Panel __surface = new Panel();
    private DesignGlass __glass;
    private Panel __bar = new Panel();
    private ComboBox __types = new ComboBox();
    private Button __add = new Button("Add");
    private Button __delete = new Button("Delete");
    private Label __status = new Label("");
    private Panel __inspector = new Panel();
    private Label __header = new Label("");
    private List<Control> __rows = new List<Control>();
    private TextBox __newProperty = new TextBox();

    private FormFile? __file;
    private LoadedForm? __loaded;
    private List<int> __path = new List<int>();         // the selected node: the indexes of the children from the form
    private bool __editing;                             // an edit of this view is in the buffer
    private bool __moving;                              // the caret is moved by this view

    public static readonly string[] ToolboxTypes = new string[] { "Label", "Button", "TextBox", "CheckBox", "ComboBox", "Panel", "Grid", "StackPanel" };

    public FormDesignerView(Document document, TextBox code)
    {
        __document = document;
        __code = code;
        __glass = new DesignGlass(this);

        for (int i = 0; i < ToolboxTypes.Length; i++)
            __types.Add(ToolboxTypes[i]);

        __types.SelectedIndex = 0;
        __add.Click += OnAdd;
        __delete.Click += OnDelete;
        __bar.Controls.Add(__types);
        __bar.Controls.Add(__add);
        __bar.Controls.Add(__delete);
        __bar.Controls.Add(__status);

        __surface.BackColor = Color.FromArgb(128, 128, 128);
        __inspector.Controls.Add(__header);
        __newProperty.Placeholder = "add a property:  key: value";
        __newProperty.EnterPressed += OnNewProperty;
        __inspector.Controls.Add(__newProperty);

        Controls.Add(__bar);
        Controls.Add(__inspector);
        Controls.Add(__surface);

        __document.TextEdited += OnTextEdited;
        __code.CaretMoved += OnCaretMoved;
        Rebuild();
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
        FormFile file = FormSyntax.Parse(__document.Text);
        if (!file.IsValid || file.Forms.Count == 0)
        {
            __file = null;
            __status.Text = file.Errors.Count > 0 ? "line " + file.Errors[0].Line + ": " + file.Errors[0].Message : "no form";
            ShowInspector();
            return;
        }

        __file = file;
        FormLoader loader = new FormLoader();
        LoadedForm loaded = loader.Load(file.Forms[0]);
        __loaded = loaded;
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

        // The code goes to the node.
        __moving = true;
        __code.CaretPosition = node.Start;
        __moving = false;
    }

    private void OnCaretMoved()
    {
        if (__moving || __file == null || __file.Forms.Count == 0)
            return;

        FormNode? node = NodeContaining(__file.Forms[0], __code.CaretPosition);
        if (node != null && node != Selected)
            Select(node);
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
        SetNumber(node, "x", b.X);
        SetNumber(Selected!, "y", b.Y);
        if (resized)
        {
            SetNumber(Selected!, "width", b.Width);
            SetNumber(Selected!, "height", b.Height);
        }
    }

    // `key: number` of the node: the value is replaced, or the property is added.
    public void SetNumber(FormNode node, string key, int value)
    {
        FormProperty? p = node.Property(key);
        if (p != null)
        {
            if (p.Value.Source != value.ToString())
                ChangeValue(p, value.ToString());
        }
        else
            AddProperty(node, key + ": " + value);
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

    private void ShowInspector()
    {
        for (int i = 0; i < __rows.Count; i++)
            __inspector.Controls.Remove(__rows[i]);

        __rows.Clear();
        FormNode? node = Selected;
        if (node == null)
        {
            __header.Text = "";
            RequestLayout();
            return;
        }

        __header.Text = (node.IsForm ? "form " : node.TypeName + " ") + node.Name;
        for (int i = 0; i < node.Properties.Count; i++)
        {
            FormProperty p = node.Properties[i];
            Label key = new Label(p.Key);
            TextBox value = new TextBox();
            value.Text = p.Value.Source;
            value.EnterPressed += () => { ChangeValue(p, value.Text); };
            __inspector.Controls.Add(key);
            __inspector.Controls.Add(value);
            __rows.Add(key);
            __rows.Add(value);
        }

        RequestLayout();
        __inspector.Invalidate();
    }

    // The value of a property is written in the text in place of the old one.
    public void ChangeValue(FormProperty p, string text)
    {
        Edit(p.Value.Start, p.Value.End - p.Value.Start, text);
    }

    private void OnNewProperty()
    {
        FormNode? node = Selected;
        string text = __newProperty.Text.Trim();
        if (node == null || text.Length == 0)
            return;

        AddProperty(node, text);
        __newProperty.Text = "";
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

    private void OnAdd()
    {
        FormNode? node = Selected;
        string? type = __types.SelectedItem;
        if (node != null && type != null)
            AddChild(node, type);
    }

    private void OnDelete()
    {
        FormNode? node = Selected;
        if (node != null && !node.IsForm)
            DeleteNode(node);
    }

    // The text of a new control: `Label ()`; it is the last of the body of the node (the body is made when there is none).
    public void AddChild(FormNode parent, string type)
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
            Edit(at, 0, lead + indent + type + " ()\n");
        }
        else
            Edit(parent.End, 0, " {\n" + indent + type + " ()\n" + IndentOf(parent) + "}");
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
        int rows = __rows.Count / 2;
        int inspectorH = Math.Min(Math.Max(Height / 3, t.Px(80)), t.Px(40) + (rows + 1) * rowH + pad);

        __bar.SetBounds(0, 0, Width, barH);
        __inspector.SetBounds(0, Height - inspectorH, Width, inspectorH);
        __surface.SetBounds(0, barH, Width, Math.Max(0, Height - barH - inspectorH));
        __glass.SetBounds(0, 0, __surface.Width, __surface.Height);

        __types.SetBounds(pad, pad, t.Px(120), barH - 2 * pad);
        __add.SetBounds(2 * pad + t.Px(120), pad, t.Px(50), barH - 2 * pad);
        __delete.SetBounds(3 * pad + t.Px(170), pad, t.Px(60), barH - 2 * pad);
        int sx = 4 * pad + t.Px(230);
        __status.SetBounds(sx, pad, Math.Max(0, Width - sx - pad), barH - 2 * pad);

        __header.SetBounds(pad, pad, Width - 2 * pad, rowH);
        int y = pad + rowH;
        int kw = t.Px(110);
        for (int i = 0; i + 1 < __rows.Count; i += 2)
        {
            __rows[i].SetBounds(pad, y, kw, rowH - 2);
            __rows[i + 1].SetBounds(pad + kw, y, Math.Max(0, Width - kw - 2 * pad), rowH - 2);
            y += rowH;
        }

        __newProperty.SetBounds(pad, y, Math.Max(0, Width - 2 * pad), rowH - 2);
    }
}

public static class FormDesigner
{
    private static bool __registered;

    // The designer is beside the code of the documents that are `.form` files. Called once by the program of the IDE.
    public static void Register()
    {
        if (__registered)
            return;

        __registered = true;
        DocumentCompanions.Add((document, code) =>
        {
            if (document.IsUntitled || !document.Path.ToLower().EndsWith(".form"))
                return null;

            return new FormDesignerView(document, code);
        });
    }
}
