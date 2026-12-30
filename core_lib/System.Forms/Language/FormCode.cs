/*
 *  System.Forms.dll
 *
 *  FormLanguage: the helpers that the actions of the language `form` (Form.dialect) call. The compiler turns the dialect into the class `FormLanguage`,
 *  which is partial: this is the other part of it. They build the C# text of a form.
 *
 *  The pieces are texts with separators: a value is `kind \u0001 text` (s string, c C# code, h color, d size, n numbers, l list of values (\u0002), i names (|)),
 *  a property is `key \u0005 value`, a member is `P property` or `N node` (the members are separated by \u0006), a node is `fields \u0004 statements`, where the
 *  statements say \u0003 for the parent (it is not known when the node is made).
 */

using System;
using System.Collections;
using System.Compiler.Languages;

namespace System.Forms;

public partial class FormLanguage
{
    // The enum of a property that has one, by the type of the control (or of the component) and the key: `dock: top` is System.Forms.Dock.Top, `kind: SplitButton` of a
    // ToolItem is System.Forms.ToolItemKind.SplitButton. "": the property has none.
    static String EnumOf(String owner, String key)
    {
        switch (key.ToLower())
        {
            case "dock": return "Dock";
            case "anchor": return "Anchor";
            case "orientation": return "Orientation";
            case "textalign": return "TextAlign";
            case "icon": return "IconKind";
            case "charttype": return "ChartType";
            case "view": return "ListViewMode";
            case "sizemode": return "ImageMode";
            case "state": return "WindowState";
            case "cursor": return "CursorKind";
            case "dialogresult": return "DialogResult";
            case "kind":
                switch (owner)
                {
                    case "DataGridColumn": return "DataGridColumnKind";
                    case "ChartSeries": return "ChartType";
                }

                return "";
            default: return "";
        }
    }

    // The classes of the items of a tool strip (System.Forms.ToolItems).
    static Boolean IsToolItem(String type)
    {
        switch (type)
        {
            case "ToolItem":
            case "ToolButton":
            case "ToolSplitButton":
            case "ToolDropDownButton":
            case "ToolLabel":
            case "ToolSeparator":
            case "ToolComboBox":
            case "ToolTextBox":
            case "ToolProgressBar":
                return true;
            default:
                return false;
        }
    }

    // The old way of writing an item, `ToolItem x (kind: SplitButton)` (a text "-" is a line): the class that it is now.
    static String ToolItemClass(String attrs, String body)
    {
        String[] all = (attrs + "\u0006" + body).Split('\u0006');
        String kind = "Button";
        for (Int32 i = 0; i < all.Length; i++)
        {
            String m = all[i].StartsWith("P") ? all[i].Substring(1) : all[i];
            String[] p = m.Split('\u0005');
            if (p.Length < 2 || p[1].Length < 2)
                continue;

            String key = p[0].ToLower();
            if (key == "kind")
                kind = TextOf(p[1]);
            else if (key == "text" && TextOf(p[1]).Trim('"') == "-" && kind == "Button")
                kind = "Separator";
        }

        return "Tool" + kind;
    }

    // The name of a property of the code: `text` is Text, `grid.row` is GridRow, `selected` is SelectedIndex.
    static String Property(String key)
    {
        if (key.ToLower() == "selected")
            return "SelectedIndex";

        String[] parts = key.Split('.');
        String name = "";
        for (Int32 i = 0; i < parts.Length; i++)
            name += parts[i].Length == 0 ? "" : parts[i].Substring(0, 1).ToUpper() + parts[i].Substring(1);

        return name;
    }

    static String Pascal(String word) => word.Length == 0 ? word : word.Substring(0, 1).ToUpper() + word.Substring(1);

    static String KindOf(String value) => value.Substring(0, 1);
    static String TextOf(String value) => value.Substring(2);

    static String Color(String text)
    {
        String hex = text.Substring(1);
        if (hex.Length == 3)
            hex = hex.Substring(0, 1) + hex.Substring(0, 1) + hex.Substring(1, 1) + hex.Substring(1, 1) + hex.Substring(2, 1) + hex.Substring(2, 1);

        if (hex.Length == 6)
            return "Color.FromArgb(0x" + hex.Substring(0, 2) + ", 0x" + hex.Substring(2, 2) + ", 0x" + hex.Substring(4, 2) + ")";

        if (hex.Length == 8)
            return "Color.FromArgb(0x" + hex.Substring(0, 2) + ", 0x" + hex.Substring(2, 2) + ", 0x" + hex.Substring(4, 2) + ", 0x" + hex.Substring(6, 2) + ")";

        return Fail("a color has 3, 6 or 8 digits: " + text);
    }

    // The text of a code `{= ... =}` without its marks.
    static String Code(String text) => text.Substring(2, text.Length - 4).Trim();

    // The size `480 x 320` as two numbers.
    static String[] Size(String text)
    {
        Int32 x = text.IndexOf('x');
        return new String[] { text.Substring(0, x).Trim(), text.Substring(x + 1).Trim() };
    }

    // The name of a resource in the code: the same rule as System.Resources.ResNames.Identifier (this assembly does not use that one): what a name of C# cannot have
    // becomes `_`, `_` before a digit at the start, `_` after a keyword or `Resources`. (Two resources of the file that come out equal get `_1`, `_2` there; a reference
    // here is the first one.)
    static String ResourceIdentifier(String name)
    {
        String text = "";
        for (Int32 i = 0; i < name.Length; i++)
        {
            Char c = name[i];
            Boolean part = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || (c > 127 && Char.IsLetterOrDigit(c));
            text += part ? c.ToString() : "_";
        }

        if (text.Length == 0)
            return "_";

        if (text[0] >= '0' && text[0] <= '9')
            text = "_" + text;

        String[] words = new String[] { "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while", "from", "await", "async", "var", "dynamic", "Resources", "Get", "GetAll" };
        for (Int32 i = 0; i < words.Length; i++)
            if (words[i] == text)
                return text + "_";

        return text;
    }

    // A value as a C# expression, for the property `key`.
    static String Convert(String owner, String key, String value)
    {
        String text = TextOf(value);
        switch (KindOf(value))
        {
            case "s": return text;
            case "c": return Code(text);
            case "h": return Color(text);
            case "r":
            {
                // @logo is Resources.Logo; @Shared.logo is the resource of the class Shared (the res file of the project): Shared.Resources.Logo
                String body = text.Substring(1);
                Int32 dot = body.IndexOf('.');
                if (dot > 0)
                    return body.Substring(0, dot) + ".Resources." + ResourceIdentifier(body.Substring(dot + 1));

                return "Resources." + ResourceIdentifier(body);
            }
            case "d":
            {
                String[] size = Size(text);
                return "new Size(" + size[0] + ", " + size[1] + ")";
            }
            case "n":
            {
                String[] n = text.Split(' ');
                if (n.Length == 1)
                    return n[0];

                if (n.Length == 2 || n.Length == 4)
                    return "new System.Forms.Thickness(" + String.Join(", ", n) + ")";

                return Fail("a list of numbers has 1, 2 or 4 numbers (a Thickness): " + text);
            }
            case "l":
            {
                String[] items = text.Split('\u0002');
                String[] code = new String[items.Length];
                for (Int32 i = 0; i < items.Length; i++)
                    code[i] = Convert(owner, key, items[i]);

                return "new[] { " + String.Join(", ", code) + " }";
            }
            default:
            {
                // names: an enum of the property (Top), or a name of the code (true, a constant, Dock.Top)
                String enumType = EnumOf(owner, key);
                String[] names = text.Split('|');
                String[] code = new String[names.Length];
                for (Int32 i = 0; i < names.Length; i++)
                {
                    String n = names[i];
                    bool plain = enumType.Length > 0 && n.IndexOf('.') < 0 && n != "true" && n != "false" && n != "null";
                    code[i] = plain ? "System.Forms." + enumType + "." + Pascal(n) : n;
                }

                return String.Join(" | ", code);
            }
        }
    }

    // The statement that gives a property to the control `target`.
    static String Assign(String owner, String target, String key, String value)
    {
        String k = key.ToLower();
        String text = TextOf(value);
        String kind = KindOf(value);

        // The events: onClick is the event Click.
        if (k.Length > 2 && k.StartsWith("on") && key[2] >= 'A' && key[2] <= 'Z')
            return target + "." + key.Substring(2) + " += " + (kind == "c" ? Code(text) : text) + ";";

        // a tool item is not a control: it has only a Width
        if (IsToolItem(owner) && k == "width")
            return target + ".Width = " + Convert(owner, key, value) + ";";

        switch (k)
        {
            case "width": return target + ".SetSize(" + Convert(owner, key, value) + ", " + target + ".Height);";
            case "height": return target + ".SetSize(" + target + ".Width, " + Convert(owner, key, value) + ");";
            case "x": return target + ".SetLocation(" + Convert(owner, key, value) + ", " + target + ".Y);";
            case "y": return target + ".SetLocation(" + target + ".X, " + Convert(owner, key, value) + ");";
            case "size":
            {
                if (kind == "d")
                {
                    String[] s = Size(text);
                    return target + ".SetSize(" + s[0] + ", " + s[1] + ");";
                }

                break;
            }
            case "bounds":
            {
                if (kind == "n" && text.Split(' ').Length == 4)
                    return target + ".SetBounds(" + String.Join(", ", text.Split(' ')) + ");";

                return Fail("bounds: x y width height (four numbers)");
            }
            case "images":
            {
                // an ImageList: `images: [@logo @save]` adds the pictures of the res file by their names
                if (kind == "l")
                {
                    String[] pictures = text.Split('\u0002');
                    String code = "";
                    for (Int32 i = 0; i < pictures.Length; i++)
                        code += target + ".Add(\"" + TextOf(pictures[i]).Substring(1) + "\", " + Convert(owner, key, pictures[i]) + ");" + (i + 1 < pictures.Length ? " " : "");

                    return code;
                }

                break;
            }
            case "items":
            {
                if (kind == "l")
                {
                    String[] items = text.Split('\u0002');
                    String code = "";
                    for (Int32 i = 0; i < items.Length; i++)
                        code += target + ".Add(" + Convert(owner, key, items[i]) + ");" + (i + 1 < items.Length ? " " : "");

                    return code;
                }

                break;
            }
        }

        return target + "." + Property(key) + " = " + Convert(owner, key, value) + ";";
    }

    // A node: its fields and the statements that make it, give it its properties, make its children and put it in its parent (\u0003).
    static String Node(LanguageContext context, String type, String name, String attrs, String body, Int32 line)
    {
        Boolean legacyItem = type == "ToolItem";
        if (legacyItem)
            type = ToolItemClass(attrs, body);

        Boolean named = name.Length > 0;
        String v = named ? name : context.NewName("c");

        // A named node is a field that has its value from the start (the nodes can name each other whatever their order is); it knows its name (Component.Name).
        String fields = named ? Stmt(0, "private " + type + " " + name + " = new " + type + "();") : "";
        String code = named ? Stmt(line, v + ".Name = \"" + name + "\";") : Stmt(line, type + " " + v + " = new " + type + "();");

        if (attrs.Length > 0)
        {
            String[] props = attrs.Split('\u0006');
            for (Int32 i = 0; i < props.Length; i++)
            {
                String[] p = props[i].Split('\u0005');
                if (legacyItem && p[0].ToLower() == "kind")
                    continue;

                code += Stmt(Int32.Parse(p[2]), Assign(type, v, p[0], p[1]));
            }
        }

        if (body.Length > 0)
        {
            String[] members = body.Split('\u0006');
            for (Int32 i = 0; i < members.Length; i++)
            {
                String m = members[i];
                if (m.StartsWith("P"))
                {
                    String[] p = m.Substring(1).Split('\u0005');
                    if (legacyItem && p[0].ToLower() == "kind")
                        continue;

                    code += Stmt(Int32.Parse(p[2]), Assign(type, v, p[0], p[1]));
                }
                else
                {
                    String[] parts = m.Substring(1).Split('\u0004');
                    fields += parts[0];
                    code += parts[1].Replace("\u0003", v);
                }
            }
        }

        code += Stmt(line, "FormBuilder.Place(\u0003, " + v + ");");
        return fields + "\u0004" + code;
    }

    // A piece of the code that belongs to a line of the file (0: none): Layout puts it there, so an error of C# is told at the line of the form.
    static String Stmt(Int32 line, String text) => "\u0007" + line + "\u0007" + text + "\u0008";

    // The pieces at their lines: the text has the lines of the file as far as the pieces allow (a piece that is above the line that the text has gone to is put
    // at the end of that line).
    static String Layout(String ns, String pieces)
    {
        Boolean spaced = ns != null && ns.Length > 0;
        String text = "using System;using System.Drawing;using System.Forms;using System.Forms.ToolItems;" + (spaced ? "namespace " + ns + " { " : "");
        Int32 line = 1;
        Int32 pos = 0;

        while (pos < pieces.Length)
        {
            Int32 a = pieces.IndexOf('\u0007', pos);
            if (a < 0)
                break;

            Int32 b = pieces.IndexOf('\u0007', a + 1);
            Int32 c = pieces.IndexOf('\u0008', b + 1);
            Int32 at = Int32.Parse(pieces.Substring(a + 1, b - a - 1));
            String piece = pieces.Substring(b + 1, c - b - 1);

            while (line < at)
            {
                text += "\n";
                line++;
            }

            text += piece;
            for (Int32 i = 0; i < piece.Length; i++)
                if (piece[i] == '\n')
                    line++;

            pos = c + 1;
        }

        return text + (spaced ? "}" : "") + "\n";
    }

    // The part of a class: the fields, the constructor of a window, and InitializeComponent.
    static String Form(String name, String baseType, String body, Int32 line)
    {
        String fields = "", code = "", title = "\"\"", width = "640", height = "480";
        Boolean manual = false;

        if (body.Length > 0)
        {
            String[] members = body.Split('\u0006');
            for (Int32 i = 0; i < members.Length; i++)
            {
                String m = members[i];
                if (m.StartsWith("P"))
                {
                    String[] p = m.Substring(1).Split('\u0005');
                    String key = p[0].ToLower();
                    Int32 at = Int32.Parse(p[2]);
                    if (key == "title")
                        title = Convert("Window", p[0], p[1]);
                    else if (key == "size" && KindOf(p[1]) == "d")
                    {
                        String[] s = Size(TextOf(p[1]));
                        width = s[0];
                        height = s[1];
                    }
                    else if (key == "constructor")
                        manual = TextOf(p[1]) == "manual";
                    else
                        code += Stmt(at, Assign("Window", "this", p[0], p[1]));
                }
                else
                {
                    String[] parts = m.Substring(1).Split('\u0004');
                    fields += parts[0];
                    code += parts[1].Replace("\u0003", "this");
                }
            }
        }

        // The head, with the constructor, is at the line of `form`; the statements are at their lines; the fields and the closing are after them.
        String text = "public partial class " + name + " : " + baseType + " { ";

        if (!manual)
        {
            String last = baseType.Substring(baseType.LastIndexOf('.') + 1);
            String init = last == "Window" ? " : base(" + title + ", " + width + ", " + height + ")" : "";
            text += "public " + name + "()" + init + " { InitializeComponent(); } ";
        }

        text += "public void InitializeComponent() { ";
        return Stmt(line, text) + code + Stmt(0, " } ") + fields + Stmt(0, "}\n");
    }
}
