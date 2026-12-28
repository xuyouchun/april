/*
 *  April.Ide.Designer.dll
 *
 *  FormKnown: the properties that the property editor lists for a control even when the form file does not tell them yet (with the value that the control has), what each one
 *  is (the text under the rows), and the colors of the file. A table, not the reflection of the control (see FormEvents): the controls that the table does not know
 *  show the properties that they have in the file.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Reflection;

public class KnownProperty
{
    public string Key = "";
    public string Value = "";
    public List<string> Choices = new List<string>();      // when there are some, the value is one of them
    public bool IsColor;
    public bool IsImage;
    public Type? PropertyType;                             // tells the editor of the value (PropertyEditors)

    public KnownProperty(string key, string value)
    {
        Key = key;
        Value = value;
    }
}

public static class FormKnown
{
    private static List<string> Bools()
    {
        List<string> list = new List<string>();
        list.Add("true");
        list.Add("false");
        return list;
    }

    // The anchors as the file tells them: `Left | Top`.
    public static string AnchorText(Anchor anchor)
    {
        string text = "";
        if ((anchor & Anchor.Left) != Anchor.None) text += "Left";
        if ((anchor & Anchor.Top) != Anchor.None) text += (text.Length > 0 ? " | " : "") + "Top";
        if ((anchor & Anchor.Right) != Anchor.None) text += (text.Length > 0 ? " | " : "") + "Right";
        if ((anchor & Anchor.Bottom) != Anchor.None) text += (text.Length > 0 ? " | " : "") + "Bottom";
        return text.Length == 0 ? "None" : text;
    }

    private static string Flag(bool value) => value ? "true" : "false";

    // The text of a value that is a string of the form file (`"a \"b\""` is `a "b"`), and the string of a text.
    public static string Unquote(string source)
    {
        if (source.Length < 2 || source[0] != '"' || source[source.Length - 1] != '"')
            return source;

        string inside = source.Substring(1, source.Length - 2);
        string result = "";
        for (int i = 0; i < inside.Length; i++)
        {
            if (inside[i] == '\\' && i + 1 < inside.Length && (inside[i + 1] == '"' || inside[i + 1] == '\\'))
                i++;

            result += inside[i];
        }

        return result;
    }

    public static string QuoteText(string text) => Quote(text);

    public static bool IsQuoted(string source) => source.Length >= 2 && source[0] == '"' && source[source.Length - 1] == '"';

    private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static KnownProperty Bool(string key, bool value)
    {
        KnownProperty p = new KnownProperty(key, Flag(value));
        p.Choices = Bools();
        p.PropertyType = typeof(bool);
        return p;
    }

    private static string Two(int v)
    {
        string h = "0123456789abcdef";
        return h.Substring((v >> 4) & 15, 1) + h.Substring(v & 15, 1);
    }

    public static string Hex(Color c) => "#" + Two(c.R) + Two(c.G) + Two(c.B);

    private static int HexValue(string text)
    {
        int v = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = Char.ToLower(text[i]);
            int d = ch >= '0' && ch <= '9' ? ch - '0' : (ch >= 'a' && ch <= 'f' ? ch - 'a' + 10 : -1);
            if (d < 0)
                return -1;

            v = v * 16 + d;
        }

        return v;
    }

    // The color of `#rgb`, `#rrggbb` or `#aarrggbb`; false when the text is not one.
    public static bool TryColor(string source, out Color color)
    {
        color = Color.Black;
        if (source.Length < 4 || source[0] != '#')
            return false;

        string hex = source.Substring(1);
        if (hex.Length == 3)
            hex = hex.Substring(0, 1) + hex.Substring(0, 1) + hex.Substring(1, 1) + hex.Substring(1, 1) + hex.Substring(2, 1) + hex.Substring(2, 1);

        int a = 255, at = 0;
        if (hex.Length == 8)
        {
            a = HexValue(hex.Substring(0, 2));
            at = 2;
        }
        else if (hex.Length != 6)
            return false;

        int r = HexValue(hex.Substring(at, 2)), g = HexValue(hex.Substring(at + 2, 2)), b = HexValue(hex.Substring(at + 4, 2));
        if (a < 0 || r < 0 || g < 0 || b < 0)
            return false;

        color = Color.FromArgb(a, r, g, b);
        return true;
    }

    // The properties that a component (a dialog, a timer) has to show, with its values.
    public static List<KnownProperty> ForComponent(Component? component)
    {
        List<KnownProperty> list = new List<KnownProperty>();
        Timer? timer = component as Timer;
        if (timer != null)
        {
            list.Add(new KnownProperty("interval", "" + timer.Interval));
            list.Add(Bool("enabled", timer.Enabled));
        }

        MenuItem? menuItem = component as MenuItem;
        if (menuItem != null)
        {
            list.Add(new KnownProperty("text", Quote(menuItem.Text)));
            list.Add(new KnownProperty("shortcut", Quote(menuItem.Shortcut)));
            list.Add(Bool("checked", menuItem.Checked));
            list.Add(Bool("checkOnClick", menuItem.CheckOnClick));
            list.Add(Bool("enabled", menuItem.Enabled));
        }

        ContextMenu? menu = component as ContextMenu;
        if (menu != null)
        {
            string items = "";
            for (int i = 0; i < menu.Items.Count; i++)
                items += (i > 0 ? " " : "") + (menu.Items[i].IsSeparator ? "\"-\"" : Quote(menu.Items[i].Text));

            list.Add(new KnownProperty("items", "[" + items + "]"));
        }

        ColorDialog? color = component as ColorDialog;
        if (color != null)
        {
            list.Add(new KnownProperty("title", Quote(color.Title)));
            KnownProperty c = new KnownProperty("color", Hex(color.Color));
            c.IsColor = true;
            c.PropertyType = typeof(Color);
            list.Add(c);
        }

        FontDialog? font = component as FontDialog;
        if (font != null)
        {
            list.Add(new KnownProperty("title", Quote(font.Title)));
            list.Add(new KnownProperty("family", Quote(font.Family)));
            list.Add(new KnownProperty("size", "" + font.Size));
            list.Add(Bool("bold", font.Bold));
            list.Add(Bool("italic", font.Italic));
        }

        NotifyIcon? tray = component as NotifyIcon;
        if (tray != null)
        {
            list.Add(new KnownProperty("text", Quote(tray.Text)));
            list.Add(Bool("visible", tray.Visible));
        }

        ImageList? images = component as ImageList;
        if (images != null)
        {
            list.Add(new KnownProperty("imageWidth", "" + images.ImageWidth));
            list.Add(new KnownProperty("imageHeight", "" + images.ImageHeight));
        }

        ToolTip? tip = component as ToolTip;
        if (tip != null)
            list.Add(new KnownProperty("delay", "" + tip.Delay));

        FileDialog? dialog = component as FileDialog;
        if (dialog != null)
        {
            list.Add(new KnownProperty("title", Quote(dialog.Title)));
            list.Add(new KnownProperty("filter", Quote(dialog.Filter)));
            list.Add(new KnownProperty("initialDirectory", Quote(dialog.InitialDirectory)));
            list.Add(new KnownProperty("fileName", Quote(dialog.FileName)));
        }

        return list;
    }

    // The properties that the node has to show, with the values that its control has.
    public static List<KnownProperty> For(FormNode node, Control? control)
    {
        List<KnownProperty> list = new List<KnownProperty>();
        if (node.IsForm)
        {
            if (control != null)
                list.Add(new KnownProperty("size", control.Width + " x " + control.Height));

            return list;
        }

        if (control == null)
            return list;

        list.Add(new KnownProperty("x", "" + control.X));
        list.Add(new KnownProperty("y", "" + control.Y));
        list.Add(new KnownProperty("width", "" + control.Width));
        list.Add(new KnownProperty("height", "" + control.Height));
        KnownProperty dock = new KnownProperty("dock", control.Dock.ToString());
        dock.Choices.Add("None");
        dock.Choices.Add("Top");
        dock.Choices.Add("Bottom");
        dock.Choices.Add("Left");
        dock.Choices.Add("Right");
        dock.Choices.Add("Fill");
        dock.PropertyType = typeof(Dock);
        list.Add(dock);
        KnownProperty anchor = new KnownProperty("anchor", AnchorText(control.Anchor));
        anchor.Choices.Add("Left");
        anchor.Choices.Add("Top");
        anchor.Choices.Add("Right");
        anchor.Choices.Add("Bottom");
        anchor.PropertyType = typeof(Anchor);
        list.Add(anchor);
        list.Add(Bool("enabled", control.Enabled));
        list.Add(Bool("visible", control.Visible));
        KnownProperty back = new KnownProperty("backColor", Hex(control.BackColor));
        back.IsColor = true;
        back.PropertyType = typeof(Color);
        list.Add(back);
        KnownProperty fore = new KnownProperty("foreColor", Hex(control.ForeColor));
        fore.IsColor = true;
        fore.PropertyType = typeof(Color);
        list.Add(fore);

        string type = node.TypeName;
        switch (type)
        {
            case "Label":
            case "Button":
            case "CheckBox":
            case "RadioButton":
            case "LinkLabel":
            case "GroupBox":
                list.Add(new KnownProperty("text", Quote(control.Text)));
                break;
        }

        CheckBox? check = control as CheckBox;
        if (check != null)
            list.Add(Bool("checked", check.Checked));

        TextBox? box = control as TextBox;
        if (box != null)
        {
            list.Add(new KnownProperty("text", Quote(box.Text)));
            list.Add(new KnownProperty("placeholder", Quote(box.Placeholder)));
            list.Add(Bool("readOnly", box.ReadOnly));
            list.Add(Bool("multiline", box.Multiline));
        }

        PictureBox? picture = control as PictureBox;
        if (picture != null)
        {
            KnownProperty image = new KnownProperty("image", "");
            image.IsImage = true;
            list.Add(image);
            KnownProperty mode = new KnownProperty("sizeMode", picture.SizeMode.ToString());
            mode.Choices.Add("Normal");
            mode.Choices.Add("Center");
            mode.Choices.Add("Stretch");
            mode.Choices.Add("Zoom");
            mode.PropertyType = typeof(ImageMode);
            list.Add(mode);
        }

        ProgressBar? progress = control as ProgressBar;
        if (progress != null)
        {
            list.Add(new KnownProperty("minimum", "" + progress.Minimum));
            list.Add(new KnownProperty("maximum", "" + progress.Maximum));
            list.Add(new KnownProperty("value", "" + progress.Value));
        }

        TrackBar? track = control as TrackBar;
        if (track != null)
        {
            list.Add(new KnownProperty("minimum", "" + track.Minimum));
            list.Add(new KnownProperty("maximum", "" + track.Maximum));
            list.Add(new KnownProperty("value", "" + track.Value));
        }

        return list;
    }

    // What the property is (a line under the rows).
    public static string Describe(string key)
    {
        switch (key.ToLower())
        {
            case "x": return "The distance from the left edge of the container to the left edge of the control.";
            case "y": return "The distance from the top edge of the container to the top edge of the control.";
            case "width": return "The width of the control, in pixels.";
            case "height": return "The height of the control, in pixels.";
            case "size": return "The width and the height of the form or the control: width x height.";
            case "dock": return "Which edge of the container the control is attached to; fill takes all the room that is left.";
            case "anchor": return "The edges of the container that the control keeps its distance to when the container is resized.";
            case "text": return "The text associated with the control.";
            case "title": return "The text in the title bar of the form or of the dialog.";
            case "interval": return "The time between two Tick events, in milliseconds.";
            case "filter": return "The kinds of files that the dialog lists: names and patterns, separated by |  (\"Images|*.png;*.bmp|All files|*.*\").";
            case "initialdirectory": return "The folder that the dialog shows first.";
            case "filename": return "The file that the dialog has chosen, or shows first.";
            case "(name)": return "The name of the variable of the control or of the component in the code of the form.";
            case "enabled": return "Whether the control answers to the mouse and the keyboard.";
            case "visible": return "Whether the control is shown.";
            case "backcolor": return "The color of the background of the control.";
            case "forecolor": return "The color of the text of the control.";
            case "image": return "The image that the control shows (a resource of the .res file of the form, @name).";
            case "sizemode": return "How the image is put in the control: at its size, in the middle, stretched, or zoomed with its proportions.";
            case "tag": return "A value that the program keeps with the control.";
            case "placeholder": return "The text shown in the box while it is empty.";
            case "readonly": return "Whether the text can only be read.";
            case "multiline": return "Whether the box has more than one line.";
            case "checked": return "Whether the box is checked.";
            case "minimum": return "The smallest value.";
            case "maximum": return "The largest value.";
            case "value": return "The current value.";
            case "splitterdistance": return "The distance of the bar from the start of the container, in pixels.";
        }

        if (key.Length > 2 && key.StartsWith("on"))
            return "The handler of the event " + key.Substring(2) + ": a method of the code of the form. The button makes it.";

        return "";
    }
}
