/*
 *  April.DevTools.Controls.dll
 *
 *  The editors of the property editor of the IDE (see PropertyEditors of System.Forms): bool and enum (a list), Flags (a drop-down area of check boxes), Dock and Anchor
 *  (a drop-down area with the edges to choose). PropertyEditorDefaults.Register() tells which type has which one.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// A list of true and false.
public class BoolEditor : ChoiceEditor
{
    public override List<string> Choices(PropertyCell cell)
    {
        List<string> list = new List<string>();
        list.Add("true");
        list.Add("false");
        return list;
    }
}

// A list of the names of an enum (cell.Choices).
public class EnumEditor : ChoiceEditor
{
}

public static class PropertyEditorDefaults
{
    private static bool __done;

    // The editors of the types that the IDE knows (it is done once).
    public static void Register()
    {
        if (__done)
            return;

        __done = true;
        PropertyEditors.Register(typeof(bool), typeof(BoolEditor));
        PropertyEditors.Register(typeof(Dock), typeof(DockEditor));
        PropertyEditors.Register(typeof(Anchor), typeof(AnchorEditor));
        PropertyEditors.Register(typeof(Color), typeof(ColorEditor));
        PropertyEditors.Register(typeof(DateTime), typeof(DateTimeEditor));
        PropertyEditors.Register(typeof(Font), typeof(FontEditor));
        PropertyEditors.Register(typeof(Bitmap), typeof(ImageEditor));
        PropertyEditors.RegisterEnum(typeof(EnumEditor));
        PropertyEditors.RegisterFlags(typeof(FlagsEditor));
    }

    // The names in a text of flags: `Left | Top`.
    public static List<string> Names(string text)
    {
        List<string> list = new List<string>();
        string[] parts = text.Split('|');
        for (int i = 0; i < parts.Length; i++)
        {
            string one = parts[i].Trim();
            int dot = one.LastIndexOf('.');
            if (dot >= 0)
                one = one.Substring(dot + 1);

            if (one.Length > 0)
                list.Add(one);
        }

        return list;
    }

    public static bool Has(List<string> names, string name)
    {
        string low = name.ToLower();
        for (int i = 0; i < names.Count; i++)
            if (names[i].ToLower() == low)
                return true;

        return false;
    }

    public static string Join(List<string> names)
    {
        if (names.Count == 0)
            return "None";

        string text = "";
        for (int i = 0; i < names.Count; i++)
            text += (i > 0 ? " | " : "") + names[i];

        return text;
    }
}

// The flags of an enum: a check box for each name (cell.Choices); a name that stands for no flag at all (None) is not one.
public class FlagsEditor : DropDownEditor
{
    public override Control? CreateDropDown(PropertyCell cell, Action close)
    {
        Theme t = cell.Theme;
        int rowH = t.Px(22);
        Panel panel = new Panel();
        List<string> shown = new List<string>();
        for (int i = 0; i < cell.Choices.Count; i++)
            if (cell.Choices[i].ToLower() != "none")
                shown.Add(cell.Choices[i]);

        List<string> on = PropertyEditorDefaults.Names(cell.Value);
        List<CheckBox> boxes = new List<CheckBox>();
        bool updating = false;
        for (int i = 0; i < shown.Count; i++)
        {
            string name = shown[i];
            CheckBox box = new CheckBox(name);
            box.Checked = PropertyEditorDefaults.Has(on, name);
            box.SetBounds(t.Px(4), i * rowH + t.Px(2), t.Px(150), rowH);
            box.CheckedChanged += () =>
            {
                if (updating)
                    return;

                List<string> now = new List<string>();
                for (int k = 0; k < boxes.Count; k++)
                    if (boxes[k].Checked)
                        now.Add(shown[k]);

                cell.Commit(PropertyEditorDefaults.Join(now));
            };
            panel.Controls.Add(box);
            boxes.Add(box);
        }

        cell.ValueChanged += () =>
        {
            updating = true;
            List<string> now = PropertyEditorDefaults.Names(cell.Value);
            for (int k = 0; k < boxes.Count; k++)
                boxes[k].Checked = PropertyEditorDefaults.Has(now, shown[k]);

            updating = false;
        };
        panel.SetBounds(0, 0, t.Px(160), shown.Count * rowH + t.Px(4));
        return panel;
    }
}

// How the pickers draw a shape: rounded, in the color of a button, the accent color when it is the value, a light one under the pointer.
public static class PickerPaint
{
    public static void Shape(Graphics g, Theme t, Rectangle r, bool on, bool hover)
    {
        float radius = Math.Max(2, t.Px(3));
        g.FillRoundedRectangle(on ? t.Accent : (hover ? t.ButtonHover : t.ButtonFace), r.X, r.Y, r.Width, r.Height, radius);
        g.DrawRoundedRectangle(new Pen(on ? t.Accent : t.ButtonBorder, 1), r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1, radius);
    }
}

// The picker of the docks, as the one of Visual Studio: a bar for each edge, a box in the middle for Fill, and None below. The one that is the value is dark; a click picks one.
public class DockPicker : Control
{
    public string Value = "None";
    public event Action<string> Picked;

    private string __hover = "";

    public DockPicker()
    {
        Focusable = true;
    }

    private static string[] __names = new string[] { "Top", "Left", "Fill", "Right", "Bottom", "None" };

    // The place of a shape: Top, Left, Fill, Right, Bottom, None. The shapes take all the room of the picker.
    public Rectangle RectOf(string name)
    {
        Theme t = Theme;
        int m = t.Px(8), g = t.Px(4), noneH = t.Px(24);
        int w = Width - 2 * m, h = Height - 2 * m - noneH - g;
        int bar = Math.Max(t.Px(14), Math.Min(h / 4, w / 5));
        int innerW = w - 2 * bar - 2 * g, innerH = h - 2 * bar - 2 * g;
        switch (name)
        {
            case "Top": return new Rectangle(m, m, w, bar);
            case "Bottom": return new Rectangle(m, m + h - bar, w, bar);
            case "Left": return new Rectangle(m, m + bar + g, bar, innerH);
            case "Right": return new Rectangle(m + w - bar, m + bar + g, bar, innerH);
            case "Fill": return new Rectangle(m + bar + g, m + bar + g, innerW, innerH);
        }

        return new Rectangle(m, m + h + g, w, noneH);
    }

    private string At(int x, int y)
    {
        for (int i = 0; i < __names.Length; i++)
        {
            Rectangle r = RectOf(__names[i]);
            if (x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height)
                return __names[i];
        }

        return "";
    }

    public override void OnMouseMove(MouseEvent e)
    {
        string at = At(e.X, e.Y);
        if (at != __hover)
        {
            __hover = at;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        __hover = "";
        Invalidate();
    }

    public override void OnMouseDown(MouseEvent e)
    {
        string at = At(e.X, e.Y);
        if (e.Button == MouseButton.Left && at.Length > 0 && Picked != null)
            Picked(at);
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Window, 0, 0, Width, Height);
        for (int i = 0; i < __names.Length; i++)
        {
            string name = __names[i];
            Rectangle r = RectOf(name);
            bool on = Value.ToLower() == name.ToLower();
            PickerPaint.Shape(g, t, r, on, __hover == name);
            if (name == "None")
            {
                Font f = Font;
                g.DrawString(name, f, on ? t.AccentText : t.Text, r.X + (r.Width - f.MeasureWidth(name)) / 2, r.Y + (r.Height - f.Height) / 2);
            }
        }
    }
}

// The docks: the picker in a drop-down area; a click gives the value and closes the area.
public class DockEditor : DropDownEditor
{
    public override Control? CreateDropDown(PropertyCell cell, Action close)
    {
        Theme t = cell.Theme;
        DockPicker picker = new DockPicker();
        picker.Value = cell.Value;
        picker.SetBounds(0, 0, t.Px(180), t.Px(150));
        picker.Picked += (string name) => { cell.Commit(name); close(); };
        return picker;
    }
}

// The four bars of the picker of the anchors: a bar is on when the control keeps its distance to that edge. A click on a bar changes it.
public class AnchorPicker : Control
{
    public bool Left, Top, Right, Bottom;
    public event Action Changed;

    public AnchorPicker()
    {
        Focusable = true;
    }

    public void Load(string text)
    {
        List<string> names = PropertyEditorDefaults.Names(text);
        Left = PropertyEditorDefaults.Has(names, "Left");
        Top = PropertyEditorDefaults.Has(names, "Top");
        Right = PropertyEditorDefaults.Has(names, "Right");
        Bottom = PropertyEditorDefaults.Has(names, "Bottom");
        Invalidate();
    }

    public string Text2()
    {
        List<string> names = new List<string>();
        if (Left) names.Add("Left");
        if (Top) names.Add("Top");
        if (Right) names.Add("Right");
        if (Bottom) names.Add("Bottom");
        return PropertyEditorDefaults.Join(names);
    }

    // The box in the middle (the control), and the bar of each edge: 0 left, 1 top, 2 right, 3 bottom. A bar goes from the box to the edge of the picker; the picker takes
    // the room that it has (the area is as wide as the field).
    private Rectangle BoxRect()
    {
        int side = Math.Min(Width, Height) * 2 / 5;
        return new Rectangle((Width - side) / 2, (Height - side) / 2, side, side);
    }

    private Rectangle BarRect(int bar)
    {
        Theme t = Theme;
        Rectangle b = BoxRect();
        int s = Math.Min(Width, Height);
        int thick = Math.Max(t.Px(10), s / 6);
        int m = t.Px(8), g = t.Px(4);
        int cx = Width / 2, cy = Height / 2;
        int arm = (s - b.Width) / 2 - g - m;                            // the same length for the four bars
        switch (bar)
        {
            case 0: return new Rectangle(b.X - g - arm, cy - thick / 2, arm, thick);
            case 1: return new Rectangle(cx - thick / 2, b.Y - g - arm, thick, arm);
            case 2: return new Rectangle(b.X + b.Width + g, cy - thick / 2, arm, thick);
        }

        return new Rectangle(cx - thick / 2, b.Y + b.Height + g, thick, arm);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        int at = BarAt(e.X, e.Y);
        if (at >= 0)
            Toggle(at);
    }

    public void Toggle(int bar)
    {
        switch (bar)
        {
            case 0: Left = !Left; break;
            case 1: Top = !Top; break;
            case 2: Right = !Right; break;
            default: Bottom = !Bottom; break;
        }

        Invalidate();
        if (Changed != null)
            Changed();
    }

    private int __hover = -1;

    public override void OnMouseMove(MouseEvent e)
    {
        int at = BarAt(e.X, e.Y);
        if (at != __hover)
        {
            __hover = at;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        __hover = -1;
        Invalidate();
    }

    private int BarAt(int x, int y)
    {
        for (int i = 0; i < 4; i++)
        {
            Rectangle r = BarRect(i);
            if (x >= r.X && x < r.X + r.Width && y >= r.Y && y < r.Y + r.Height)
                return i;
        }

        return -1;
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Window, 0, 0, Width, Height);
        Rectangle box = BoxRect();
        float radius = Math.Max(2, t.Px(3));
        g.FillRoundedRectangle(t.Field, box.X, box.Y, box.Width, box.Height, radius);
        g.DrawRoundedRectangle(new Pen(t.Border, 1), box.X + 0.5f, box.Y + 0.5f, box.Width - 1, box.Height - 1, radius);
        for (int i = 0; i < 4; i++)
            PickerPaint.Shape(g, t, BarRect(i), i == 0 ? Left : (i == 1 ? Top : (i == 2 ? Right : Bottom)), __hover == i);
    }
}

// The anchors: the picker in a drop-down area. The area stays open: each click gives a value.
public class AnchorEditor : DropDownEditor
{
    public override Control? CreateDropDown(PropertyCell cell, Action close)
    {
        AnchorPicker picker = new AnchorPicker();
        picker.Load(cell.Value);
        picker.SetBounds(0, 0, cell.Theme.Px(180), cell.Theme.Px(140));
        picker.Changed += () => { cell.Commit(picker.Text2()); };
        cell.ValueChanged += () => { if (picker.Text2() != PropertyEditorDefaults.Join(PropertyEditorDefaults.Names(cell.Value))) picker.Load(cell.Value); };
        return picker;
    }
}
