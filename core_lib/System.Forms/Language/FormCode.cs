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
    // The enums of the properties that have one: `dock: top` is System.Forms.Dock.Top.
    static String EnumOf(String key)
    {
        switch (key.ToLower())
        {
            case "dock": return "Dock";
            case "anchor": return "Anchor";
            case "orientation": return "Orientation";
            case "textalign": return "TextAlign";
            default: return "";
        }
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

    // A value as a C# expression, for the property `key`.
    static String Convert(String key, String value)
    {
        String text = TextOf(value);
        switch (KindOf(value))
        {
            case "s": return text;
            case "c": return Code(text);
            case "h": return Color(text);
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
                    code[i] = Convert(key, items[i]);

                return "new[] { " + String.Join(", ", code) + " }";
            }
            default:
            {
                // names: an enum of the property (Top), or a name of the code (true, a constant, Dock.Top)
                String type = EnumOf(key);
                String[] names = text.Split('|');
                String[] code = new String[names.Length];
                for (Int32 i = 0; i < names.Length; i++)
                {
                    String n = names[i];
                    bool plain = type.Length > 0 && n.IndexOf('.') < 0 && n != "true" && n != "false" && n != "null";
                    code[i] = plain ? "System.Forms." + type + "." + Pascal(n) : n;
                }

                return String.Join(" | ", code);
            }
        }
    }

    // The statement that gives a property to the control `target`.
    static String Assign(String target, String key, String value)
    {
        String k = key.ToLower();
        String text = TextOf(value);
        String kind = KindOf(value);

        // The events: onClick is the event Click.
        if (k.Length > 2 && k.StartsWith("on") && key[2] >= 'A' && key[2] <= 'Z')
            return target + "." + key.Substring(2) + " += " + (kind == "c" ? Code(text) : text) + ";";

        switch (k)
        {
            case "width": return target + ".SetSize(" + Convert(key, value) + ", " + target + ".Height);";
            case "height": return target + ".SetSize(" + target + ".Width, " + Convert(key, value) + ");";
            case "x": return target + ".SetLocation(" + Convert(key, value) + ", " + target + ".Y);";
            case "y": return target + ".SetLocation(" + target + ".X, " + Convert(key, value) + ");";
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
            case "items":
            {
                if (kind == "l")
                {
                    String[] items = text.Split('\u0002');
                    String code = "";
                    for (Int32 i = 0; i < items.Length; i++)
                        code += target + ".Add(" + Convert(key, items[i]) + ");" + (i + 1 < items.Length ? " " : "");

                    return code;
                }

                break;
            }
        }

        return target + "." + Property(key) + " = " + Convert(key, value) + ";";
    }

    // A node: its fields and the statements that make it, give it its properties, make its children and put it in its parent (\u0003).
    static String Node(LanguageContext context, String type, String name, String attrs, String body)
    {
        Boolean named = name.Length > 0;
        String v = named ? name : context.NewName("c");

        String fields = named ? "    private " + type + " " + name + ";\n" : "";
        String code = "        " + (named ? "" : type + " ") + v + " = new " + type + "();\n";

        if (attrs.Length > 0)
        {
            String[] props = attrs.Split('\u0006');
            for (Int32 i = 0; i < props.Length; i++)
            {
                String[] p = props[i].Split('\u0005');
                code += "        " + Assign(v, p[0], p[1]) + "\n";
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
                    code += "        " + Assign(v, p[0], p[1]) + "\n";
                }
                else
                {
                    String[] parts = m.Substring(1).Split('\u0004');
                    fields += parts[0];
                    code += parts[1].Replace("\u0003", v);
                }
            }
        }

        code += "        \u0003.Controls.Add(" + v + ");\n";
        return fields + "\u0004" + code;
    }

    // The part of a class: the fields, the constructor of a window, and InitializeComponent.
    static String Form(String ns, String name, String baseType, String body)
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
                    if (key == "title")
                        title = Convert(p[0], p[1]);
                    else if (key == "size" && KindOf(p[1]) == "d")
                    {
                        String[] s = Size(TextOf(p[1]));
                        width = s[0];
                        height = s[1];
                    }
                    else if (key == "constructor")
                        manual = TextOf(p[1]) == "manual";
                    else
                        code += "        " + Assign("this", p[0], p[1]) + "\n";
                }
                else
                {
                    String[] parts = m.Substring(1).Split('\u0004');
                    fields += parts[0];
                    code += parts[1].Replace("\u0003", "this");
                }
            }
        }

        String text = (ns != null && ns.Length > 0 ? "namespace " + ns + ";\n" : "") + "using System;\nusing System.Drawing;\nusing System.Forms;\n\n";
        text += "public partial class " + name + " : " + baseType + "\n{\n" + fields;

        if (!manual)
        {
            String last = baseType.Substring(baseType.LastIndexOf('.') + 1);
            String init = last == "Window" ? " : base(" + title + ", " + width + ", " + height + ")" : "";
            text += "\n    public " + name + "()" + init + "\n    {\n        InitializeComponent();\n    }\n";
        }

        text += "\n    public void InitializeComponent()\n    {\n" + code + "    }\n}\n";
        return text;
    }
}
