/*
 *  System.Forms.dll
 *
 *  The editors of the properties (what a property editor shows for the value of a property, and how it is changed):
 *
 *    IPropertyEditor            one method, Build(cell): the editor puts what it needs in the area of the value (PropertyCell): controls (a button), and a drawing
 *                               (a color, a picture) in the event Drawing. What opens (a drop-down area, a dialog) is the editor's own: it is made when the user
 *                               clicks.
 *    [PropertyEditor]           says the class of the editor: on a property, or on the type of the property (a class, a struct, an enum). The class is given
 *                               by typeof(...) or by its name, "Type, Assembly" or "Assembly.Type" (Type.GetType).
 *    [assembly: PropertyEditorFor(typeof(DateTime), typeof(DateEditor))]
 *                               the editor of a type that cannot have the attribute (a type of System, of System.Drawing), given by any assembly.
 *    PropertyEditors            finds the editor of a property: the attribute of the property of the control, then of the properties of the same name of its
 *                               base classes, then of the type of the property, then what was registered (Register), then the editor of the enums.
 *
 *  The classes TextEditor, ChoiceEditor, DropDownEditor and DialogEditor are editors that make the usual work (a text box, a list, a field with an arrow that opens a
 *  drop-down area, a field with a button that opens a dialog): an editor derives from them and tells what is special.
 *
 *  The values are texts, as they are written in the form file: `#ff0000`, `Top|Left`, `"a text"`. The editor reads and writes them.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;
using System.Reflection;

public interface IPropertyEditor
{
    // Puts the editor in the cell: it is called when the cell is made (not at each paint). The editor works with the events of the cell: ValueChanged (the value
    // is another one: update what is shown), Resized, Drawing; and it tells a new value with cell.Commit(text).
    void Build(PropertyCell cell);
}

// The class of the editor of a property (an IPropertyEditor with a constructor without parameters). It is put on a property, or on a class, a struct or an enum:
// then all the properties of the type have it. The properties of a base class give theirs to the ones that override them.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Interface)]
public class PropertyEditorAttribute : Attribute
{
    public Type? Editor;
    public string? TypeName;
    public string Parameter = "";           // a text that the editor reads (cell.Parameter): a filter of a dialog, a list

    public PropertyEditorAttribute(Type editor)
    {
        Editor = editor;
    }

    // The name of the class: "PathEditor, MyControls", or "MyControls.PathEditor" (see Type.GetType).
    public PropertyEditorAttribute(string typeName)
    {
        TypeName = typeName;
    }

    // The class of the editor; null when the name is not found.
    public Type? Resolve()
    {
        if (Editor != null)
            return Editor;

        return TypeName == null ? null : Type.GetType(TypeName);
    }
}

// The editor of a type that cannot have the attribute PropertyEditor (a type of an assembly that is made before System.Forms): it is put on the assembly that has the
// editor. PropertyEditors.RegisterAssembly reads them.
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public class PropertyEditorForAttribute : Attribute
{
    public Type Target;
    public Type Editor;

    public PropertyEditorForAttribute(Type target, Type editor)
    {
        Target = target;
        Editor = editor;
    }
}

// The area of the value of a property, in the rows of a property editor: it holds the controls of the editor of the property, and draws what the editor draws.
public class PropertyCell : Panel
{
    private string __value = "";
    private Font? __bold;

    public string PropertyName = "";
    public string TypeName = "";            // the name of the type of the property (when the property is not known by the reflection)
    public Type? PropertyType;
    public Object? Component;               // the object that has the property, when the editor works on a living one
    public bool ReadOnly;
    public bool Modified;                   // the value is written in the file (it is shown in bold)
    public string Parameter = "";           // see PropertyEditorAttribute.Parameter
    public List<string> Choices = new List<string>();       // the values that the property can have, when they are known

    // The value is another one (the owner of the cell sets it: a change of the text, an undo).
    public event Action ValueChanged;

    // The editor tells a new value: the owner writes it.
    public event Action<string> Committed;

    // Draws in the area of the cell, over the background, under the controls.
    public event Action<Graphics, Rectangle> Drawing;

    public string Value
    {
        get => __value;
        set
        {
            if (value != __value)
            {
                __value = value;
                Invalidate();
                if (ValueChanged != null)
                    ValueChanged();
            }
        }
    }

    // The editor says that the value is `text`.
    public void Commit(string text)
    {
        if (Committed != null)
            Committed(text);
    }

    // The font of the value: bold when it is written in the file.
    public Font ValueFont
    {
        get
        {
            Font f = Font;
            if (!Modified)
                return f;

            if (__bold == null || __bold.Size != f.Size)
                __bold = new Font(f.Family, f.Size, true, false);

            return __bold;
        }
    }

    public override void OnPaint(Graphics g)
    {
        base.OnPaint(g);
        if (Drawing != null)
            Drawing(g, new Rectangle(0, 0, Width, Height));
    }
}

// The editors of the types: the ones that the attributes name, and the ones that were registered.
public static class PropertyEditors
{
    private static Dictionary<Type, Type> __registered = new Dictionary<Type, Type>();
    private static Dictionary<Type, IPropertyEditor> __made = new Dictionary<Type, IPropertyEditor>();
    private static Dictionary<string, Type?> __found = new Dictionary<string, Type?>();
    private static List<Assembly> __scanned = new List<Assembly>();
    private static Type? __enumEditor;
    private static Type? __flagsEditor;

    // The editor of a type: the properties of the type that have no editor of their own use it. A type that derives from it has it too.
    public static void Register(Type target, Type editor)
    {
        __registered[target] = editor;
        __found.Clear();
    }

    // The editor of the enums that have no other one, and of the enums that are [Flags].
    public static void RegisterEnum(Type editor)
    {
        __enumEditor = editor;
        __found.Clear();
    }

    public static void RegisterFlags(Type editor)
    {
        __flagsEditor = editor;
        __found.Clear();
    }

    // Reads the attributes PropertyEditorFor of an assembly (once).
    public static void RegisterAssembly(Assembly assembly)
    {
        for (int i = 0; i < __scanned.Count; i++)
            if (__scanned[i] == assembly)
                return;

        __scanned.Add(assembly);
        Array<Attribute> attributes = assembly.GetAttributes(typeof(PropertyEditorForAttribute));
        for (int i = 0; i < attributes.Length; i++)
        {
            PropertyEditorForAttribute? one = attributes[i] as PropertyEditorForAttribute;
            if (one != null)
                Register(one.Target, one.Editor);
        }
    }

    // The editor of a property of a type of controls (or of another class); null when nothing was said about it: the owner uses its own editor (a text box, a list).
    public static IPropertyEditor? EditorFor(Type owner, string propertyName)
    {
        Type? editor = EditorTypeFor(owner, propertyName, null);
        return editor == null ? null : Make(editor);
    }

    // The editor of a property that is known by its type only.
    public static IPropertyEditor? EditorForType(Type propertyType)
    {
        Type? editor = EditorTypeFor(null, "", propertyType);
        return editor == null ? null : Make(editor);
    }

    // The attribute of a property (the same name in the base classes too) or of its type.
    public static PropertyEditorAttribute? AttributeFor(Type? owner, string propertyName, Type? propertyType)
    {
        for (Type? c = owner; c != null; c = c.BaseType)
        {
            Property? p = propertyName.Length == 0 ? null : c.GetProperty(propertyName);
            if (p == null)
                continue;

            Array<Attribute> own = p.GetAttributes(typeof(PropertyEditorAttribute));
            if (own.Length > 0)
                return (PropertyEditorAttribute)own[0];

            if (propertyType == null)
                propertyType = p.PropertyType;
        }

        if (propertyType != null)
        {
            Array<Attribute> typed = propertyType.GetAttributes(typeof(PropertyEditorAttribute), true);
            if (typed.Length > 0)
                return (PropertyEditorAttribute)typed[0];
        }

        return null;
    }

    // The class of the editor of a property: the attribute on the property, on the same property of a base class, on its type; then the registered ones.
    public static Type? EditorTypeFor(Type? owner, string propertyName, Type? propertyType)
    {
        string key = (owner == null ? "" : owner.FullName) + "|" + propertyName + "|" + (propertyType == null ? "" : propertyType.FullName);
        Type? cached;
        if (__found.TryGetValue(key, out cached))
            return cached;

        Type? found = null;
        PropertyEditorAttribute? attribute = AttributeFor(owner, propertyName, propertyType);
        if (attribute != null)
            found = attribute.Resolve();

        if (found == null)
        {
            Type? type = propertyType;
            for (Type? c = owner; c != null && type == null && propertyName.Length > 0; c = c.BaseType)
            {
                Property? p = c.GetProperty(propertyName);
                if (p != null)
                    type = p.PropertyType;
            }

            found = RegisteredFor(type);
        }

        __found[key] = found;
        return found;
    }

    private static Type? RegisteredFor(Type? type)
    {
        for (Type? t = type; t != null; t = t.BaseType)
        {
            Type? editor;
            if (__registered.TryGetValue(t, out editor))
                return editor;
        }

        if (type != null && type.IsEnum)
        {
            if (__flagsEditor != null && type.GetAttributes(typeof(FlagsAttribute)).Length > 0)
                return __flagsEditor;

            return __enumEditor;
        }

        return null;
    }

    // The editor of a class (one for each class: an editor has no state, it keeps what it needs in the controls that it makes).
    public static IPropertyEditor? Make(Type editorType)
    {
        IPropertyEditor? made;
        if (__made.TryGetValue(editorType, out made))
            return made;

        Method? constructor = editorType.GetDefaultConstructor();
        if (constructor == null)
            return null;

        Object made2 = Activator.NewInstance(constructor, new Object?[0]);
        made = made2 as IPropertyEditor;
        if (made != null)
            __made[editorType] = made;

        return made;
    }
}

// A text box: Enter, or leaving the box, gives the text as the new value.
public class TextEditor : IPropertyEditor
{
    public virtual void Build(PropertyCell cell)
    {
        TextBox box = new TextBox();
        box.Flat = true;
        box.Text = cell.Value;
        box.ReadOnly = cell.ReadOnly;
        if (cell.Modified)
            box.Font = cell.ValueFont;

        cell.Controls.Add(box);
        box.SetBounds(0, 0, cell.Width, cell.Height);
        cell.Resized += () => { box.SetBounds(0, 0, cell.Width, cell.Height); };
        cell.ValueChanged += () => { if (box.Text != cell.Value) box.Text = cell.Value; };
        string last = cell.Value;
        cell.ValueChanged += () => { last = cell.Value; };

        // Enter ends the typing: the value is given and the box leaves the focus (what the click on another place does too: the LostFocus gives the value).
        box.EnterPressed += () =>
        {
            Window? window = box.Window;
            if (!cell.ReadOnly && box.Text != last)
            {
                last = box.Text;
                cell.Commit(box.Text);
            }

            if (window != null)
                window.SetFocus(null);
        };
        box.LostFocus += () =>
        {
            if (!cell.ReadOnly && box.Text != last)
            {
                last = box.Text;
                cell.Commit(box.Text);
            }
        };
    }
}

// A list of the values (cell.Choices, or what Choices gives): the one that is chosen is the new value.
public class ChoiceEditor : IPropertyEditor
{
    public virtual List<string> Choices(PropertyCell cell)
    {
        return cell.Choices;
    }

    public virtual void Build(PropertyCell cell)
    {
        ComboBox box = new ComboBox();
        box.Flat = true;
        List<string> choices = Choices(cell);
        for (int i = 0; i < choices.Count; i++)
            box.Add(choices[i]);

        bool updating = false;
        Action show = () =>
        {
            updating = true;
            int at = -1;
            for (int i = 0; i < choices.Count; i++)
                if (choices[i].ToLower() == cell.Value.ToLower())
                    at = i;

            box.SelectedIndex = at;
            updating = false;
        };

        show();
        box.Enabled = !cell.ReadOnly;
        if (cell.Modified)
            box.Font = cell.ValueFont;

        cell.Controls.Add(box);
        box.SetBounds(0, 0, cell.Width, cell.Height);
        cell.Resized += () => { box.SetBounds(0, 0, cell.Width, cell.Height); };
        cell.ValueChanged += show;
        box.SelectionChanged += () =>
        {
            if (!updating && box.SelectedIndex >= 0)
                cell.Commit(box.TextAt(box.SelectedIndex));
        };
    }
}

// Where the editor of an existing item finds the things of a type that the program has (the controls, the components and the resources of a form): the designer gives it
// the function; it answers the names of the things of the type (a type name, `ContextMenu`).
public static class ExistingItems
{
    public static Func<List<string>, string> Provider = (type) => new List<string>();

    public const string None = "(none)";

    public static List<string> Names(string type)
    {
        List<string> names = new List<string>();
        names.Add(None);
        List<string> found = Provider(type);
        for (int i = 0; i < found.Count; i++)
            names.Add(found[i]);

        return names;
    }
}

// A list of the things of a type that are already there (cell.Parameter is the type: `ContextMenu`, `ImageList`): a property that names a control, a component or a
// resource of the form is chosen from them, "(none)" first. The things are given by ExistingItems.Provider.
public class ExistingItemEditor : ChoiceEditor
{
    public override List<string> Choices(PropertyCell cell)
    {
        return ExistingItems.Names(cell.Parameter);
    }
}

// The field that the editors with a drop-down area or a dialog show: the value drawn by the editor, as a text with something before it (a color), and an arrow or a
// button. It is made by the editors (DropDownEditor, DialogEditor), not by the programs.
internal class PropertyField : Control
{
    public PropertyCell Cell;
    public Func<string> TextOf;
    public Action<Graphics, Rectangle> DrawBefore;          // null: nothing before the text
    public int BeforeWidth;                                  // the width that the drawing has (0: the height of the field less a margin)
    public bool Arrow;
    public bool Open;
    public event Action Activated;

    private bool __hover;

    public PropertyField(PropertyCell cell)
    {
        Cell = cell;
        Focusable = true;
        Cursor = CursorKind.Arrow;
    }

    public override void OnMouseEnter() { __hover = true; Invalidate(); }
    public override void OnMouseLeave() { __hover = false; Invalidate(); }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button == MouseButton.Left && !Cell.ReadOnly && Activated != null)
            Activated();
    }

    public override void OnKeyDown(KeyEvent e)
    {
        if (Cell.ReadOnly)
            return;

        bool open = (e.Key == Key.Down && (e.Modifiers & Modifiers.Alt) != 0) || e.Key == Key.F4 || e.Key == Key.Space || e.Key == Key.Enter;
        if (open && Activated != null)
        {
            Activated();
            e.Handled = true;
        }
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;

        // Flat as the values of the list of properties of Visual Studio: the field, the frame and the arrow come when the pointer or the focus is on it.
        bool flat = !__hover && !Focused && !Open;
        g.FillRectangle(flat ? t.Window : (Cell.ReadOnly ? t.FieldDisabled : t.Field), 0, 0, Width, Height);
        if (!flat)
            g.DrawRectangle(new Pen(Focused || Open ? t.BorderFocus : t.Border, t.BorderWidth), 0, 0, Width, Height);

        int x = t.Px(4);
        if (DrawBefore != null)
        {
            int size = BeforeWidth > 0 ? BeforeWidth : Math.Max(4, Height - t.Px(8));
            DrawBefore(g, new Rectangle(x, (Height - Math.Min(size, Height - 2)) / 2, size, Math.Min(size, Height - 2)));
            x += size + t.Px(6);
        }

        Font f = Cell.ValueFont;
        g.DrawString(TextOf(), f, Cell.ReadOnly ? t.TextDisabled : t.Text, x, (Height - f.Height) / 2);

        if (Arrow && !flat)
        {
            int size = Math.Max(4, t.Px(5));
            int cx = Width - t.Px(12), cy = Height / 2;
            Pen pen = new Pen(Cell.ReadOnly ? t.TextDisabled : t.Text, Math.Max(1, t.Px(1)));
            g.DrawLine(pen, cx - size, cy - size / 2, cx, cy + size / 2, true);
            g.DrawLine(pen, cx, cy + size / 2, cx + size, cy - size / 2, true);
        }
    }
}

// A field with an arrow: a click opens a drop-down area (a Popup under the field) that the editor makes (CreateDropDown). The area gives a value with cell.Commit and
// closes with `close`. The editor tells how the value is shown: Format (the text), DrawBefore (what is drawn before the text: a color).
public abstract class DropDownEditor : IPropertyEditor
{
    // The text that the field shows.
    public virtual string Format(PropertyCell cell)
    {
        return cell.Value;
    }

    // Draws what is before the text (area: where it is); BeforeWidth tells how wide it is, 0: a square.
    public virtual void DrawBefore(Graphics g, Rectangle area, PropertyCell cell)
    {
    }

    public virtual bool HasBefore => false;

    public virtual int BeforeWidth(PropertyCell cell)
    {
        return 0;
    }

    // The content of the drop-down area, with its size set; null: nothing opens. `close` closes the area.
    public abstract Control? CreateDropDown(PropertyCell cell, Action close);

    public virtual void Build(PropertyCell cell)
    {
        PropertyField field = new PropertyField(cell);
        field.Arrow = true;
        field.TextOf = () => Format(cell);
        if (HasBefore)
        {
            field.DrawBefore = (Graphics g, Rectangle area) => { DrawBefore(g, area, cell); };
            field.BeforeWidth = BeforeWidth(cell);
        }

        Popup? popup = null;
        field.Activated += () =>
        {
            if (popup != null && popup.IsOpen)
            {
                popup.Close();
                return;
            }

            Popup made = new Popup();
            popup = made;
            Control? content = CreateDropDown(cell, () => { made.Close(); });
            if (content == null)
                return;

            // The area is as wide as the field (or wider when its content needs it): the content takes all of it.
            int b = Math.Max(1, field.Theme.BorderWidth);
            int width = Math.Max(field.Width, content.Width + 2 * b);
            made.Controls.Add(content);
            content.SetBounds(b, b, width - 2 * b, content.Height);
            made.Closed += () => { field.Open = false; field.Invalidate(); };
            field.Open = true;
            made.ShowBelow(field, width, content.Height + 2 * b);
        };

        cell.Controls.Add(field);
        field.SetBounds(0, 0, cell.Width, cell.Height);
        cell.Resized += () => { field.SetBounds(0, 0, cell.Width, cell.Height); };
        cell.ValueChanged += () => { field.Invalidate(); };
    }
}

// A field with a button `...`: the button (and a click on the field) opens a dialog that the editor makes (Edit). The new value is what Edit gives.
public abstract class DialogEditor : IPropertyEditor
{
    public virtual string Format(PropertyCell cell)
    {
        return cell.Value;
    }

    public virtual void DrawBefore(Graphics g, Rectangle area, PropertyCell cell)
    {
    }

    public virtual bool HasBefore => false;

    public virtual int BeforeWidth(PropertyCell cell)
    {
        return 0;
    }

    // Shows the dialog; gives the new value, or null when the user cancelled.
    public abstract string? Edit(PropertyCell cell);

    public virtual void Build(PropertyCell cell)
    {
        PropertyField field = new PropertyField(cell);
        field.TextOf = () => Format(cell);
        if (HasBefore)
        {
            field.DrawBefore = (Graphics g, Rectangle area) => { DrawBefore(g, area, cell); };
            field.BeforeWidth = BeforeWidth(cell);
        }

        Button more = new Button("...");
        more.AutoSize = false;
        more.Enabled = !cell.ReadOnly;
        Action open = () =>
        {
            string? result = Edit(cell);
            if (result != null)
                cell.Commit(result);
        };

        field.Activated += open;
        more.Click += open;
        cell.Controls.Add(field);
        cell.Controls.Add(more);

        Action layout = () =>
        {
            int bw = Math.Min(cell.Theme.Px(28), cell.Width / 3);
            more.SetBounds(cell.Width - bw, 0, bw, cell.Height);
            field.SetBounds(0, 0, Math.Max(0, cell.Width - bw - 2), cell.Height);
        };

        layout();
        cell.Resized += layout;
        cell.ValueChanged += () => { field.Invalidate(); };
    }
}
