/*
 *  April.DevTools.Controls.dll
 *
 *  ObjectPropertySource: the property editor of the IDE for any object. Its public properties (the ones that the types above it have too) are the items, with their values as
 *  text, edited when they are of a simple kind (numbers, text, true/false, the items of an enum); its events are listed beside them, each with a small button that tells
 *  the owner (EventActivated) that the user wants to work on the event (a designer makes the handler in the code).
 *
 *    PropertyHub.ShowObject(object)   makes the properties of the object the current ones in the property window.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using System.Reflection;

public class ObjectPropertySource : PropertySource
{
    private Object __target;
    private string __title;
    private List<Property> __properties = new List<Property>();
    private List<string> __keys = new List<string>();

    // The user pressed the button of an event (its name).
    public event Action<string> EventActivated;

    public ObjectPropertySource(Object target, string title)
    {
        __target = target;
        __title = title;
    }

    public Object Target => __target;

    public override string Title => __title;

    // Whether the properties of the type can be edited as text.
    private static bool Simple(Type? type)
    {
        if (type == null)
            return false;

        if (type.IsEnum)
            return true;

        switch (type.NameInAssembly)
        {
            case "Int32": case "Int64": case "Int16": case "Byte": case "Single": case "Double": case "Boolean": case "String": case "Char":
            case "Color": case "DateTime": case "Font": case "Size": case "Point": case "Bitmap":
                return true;
        }

        return false;
    }

    private static bool IsFlags(Type type)
    {
        return type.IsEnum && type.GetAttributes(typeof(FlagsAttribute)).Length > 0;
    }

    // The text of a value, as the editors read it.
    private static string TextOf(Type? type, Object? v)
    {
        if (v == null || type == null)
            return "";

        switch (type.NameInAssembly)
        {
            case "Color": return ColorText.Format((Color)v);
            case "DateTime": return DateText.Format((DateTime)v);
            case "Font": return FontText.Format((Font)v);
            case "Size": { Size z = (Size)v; return z.Width + " x " + z.Height; }
            case "Point": { Point q = (Point)v; return q.X + ", " + q.Y; }
            case "Bitmap": return "";
        }

        string text = "" + v;
        if (type.IsEnum && IsFlags(type))
            text = text.Replace(", ", " | ");

        return text;
    }

    // The parts of a value that has some (a size, a point, a font).
    private static void AddParts(PropertyItem item, Type? type, Object? v, bool readOnly)
    {
        if (type == null || v == null)
            return;

        switch (type.NameInAssembly)
        {
            case "Size":
            {
                Size z = (Size)v;
                Part(item, "Width", "" + z.Width, typeof(int), readOnly);
                Part(item, "Height", "" + z.Height, typeof(int), readOnly);
                break;
            }
            case "Point":
            {
                Point q = (Point)v;
                Part(item, "X", "" + q.X, typeof(int), readOnly);
                Part(item, "Y", "" + q.Y, typeof(int), readOnly);
                break;
            }
            case "Font":
            {
                Font f = (Font)v;
                Part(item, "Family", f.Family, typeof(string), readOnly);
                Part(item, "Size", "" + f.Size, typeof(int), readOnly);
                Part(item, "Bold", f.Bold ? "true" : "false", typeof(bool), readOnly);
                Part(item, "Italic", f.Italic ? "true" : "false", typeof(bool), readOnly);
                break;
            }
        }
    }

    private static void Part(PropertyItem parent, string name, string value, Type type, bool readOnly)
    {
        PropertyItem part = new PropertyItem(parent.Key + "." + name, value, parent.Group);
        part.ReadOnly = readOnly;
        part.PropertyType = type;
        if (type == typeof(bool))
        {
            part.Choices.Add("true");
            part.Choices.Add("false");
        }

        parent.Children.Add(part);
    }

    public override List<PropertyItem> GetItems()
    {
        List<PropertyItem> items = new List<PropertyItem>();
        __properties = new List<Property>();
        __keys = new List<string>();

        Type? type = Type.GetType(__target);
        List<Type> chain = new List<Type>();
        while (type != null && type.NameInAssembly != "Object")
        {
            chain.Add(type);
            type = type.BaseType;
        }

        // the most basic type first: the properties of Control, then the ones of Button
        for (int c = chain.Count - 1; c >= 0; c--)
        {
            Array<Property> declared = chain[c].GetProperties();
            for (int i = 0; i < declared.Length; i++)
            {
                Property p = declared[i];
                if (!p.IsPublic || p.IsStatic || !p.CanRead || __keys.IndexOf(p.Name) >= 0)
                    continue;

                string value = "";
                Object? valueObject = null;
                try
                {
                    Object? v = p.GetValue(__target);
                    value = TextOf(p.PropertyType, v);
                    valueObject = v;
                }
                catch (Exception)
                {
                    continue;                   // an indexer, or what cannot be read
                }

                // what [Property] says: not listed, its group, its text, its name, whether it can be edited, whether it is not the default value
                PropertyMeta meta = PropertyMeta.Of(Type.GetType(__target), p.Name);
                if (!meta.Visible)
                    continue;

                PropertyItem item = new PropertyItem(p.Name, value, meta.Category.Length > 0 ? meta.Category : "Properties");
                item.Description = meta.Description;
                item.DisplayName = meta.DisplayName;
                item.Modified = meta.IsModified(valueObject);
                item.ReadOnly = meta.IsReadOnly || (meta.ReadOnly == ReadOnlyMode.Auto && !p.CanWrite) || !Simple(p.PropertyType);
                item.PropertyType = p.PropertyType;
                if (p.PropertyType != null && p.PropertyType.NameInAssembly == "Boolean")
                {
                    item.Choices.Add("true");
                    item.Choices.Add("false");
                }
                else if (p.PropertyType != null && p.PropertyType.IsEnum)
                {
                    String[] names = Enum.GetNames(p.PropertyType);
                    for (int n = 0; n < names.Length; n++)
                        item.Choices.Add(names[n]);
                }

                if (!item.ReadOnly)
                    item.Editor = PropertyEditors.EditorFor(chain[c], p.Name);

                AddParts(item, p.PropertyType, valueObject, item.ReadOnly);

                items.Add(item);
                __properties.Add(p);
                __keys.Add(p.Name);
            }
        }

        // the events
        for (int c = chain.Count - 1; c >= 0; c--)
        {
            Array<Event> events = chain[c].GetEvents();
            for (int i = 0; i < events.Length; i++)
            {
                Event e = events[i];
                if (!e.IsPublic || e.IsStatic)
                    continue;

                PropertyMeta meta = PropertyMeta.Of(Type.GetType(__target), e.Name);
                if (!meta.Visible)
                    continue;

                PropertyItem item = new PropertyItem(e.Name, "", "Events");
                item.Description = meta.Description;
                item.IsEvent = true;
                item.ReadOnly = true;
                item.Button = "...";
                items.Add(item);
            }
        }

        return items;
    }

    public override bool Set(PropertyItem item, string value)
    {
        string key = item.Key;
        string part = "";
        int dot = key.IndexOf('.');
        if (dot >= 0)
        {
            part = key.Substring(dot + 1);
            key = key.Substring(0, dot);
        }

        int at = __keys.IndexOf(key);
        if (at < 0 || item.ReadOnly)
            return false;

        Property p = __properties[at];
        Object? parsed = part.Length > 0 ? ParsePart(p, part, value) : Parse(p.PropertyType, value);
        if (parsed == null)
            return false;

        try
        {
            p.SetValue(__target, parsed);
        }
        catch (Exception)
        {
            return false;
        }

        RaiseChanged();
        return true;
    }

    public override void Invoke(PropertyItem item)
    {
        if (item.Group == "Events" && EventActivated != null)
            EventActivated(item.Key);
    }

    // The value of the property with one part changed (the width of a size, the family of a font).
    private Object? ParsePart(Property p, string part, string text)
    {
        Object? current = p.GetValue(__target);
        if (current == null || p.PropertyType == null)
            return null;

        int n;
        switch (p.PropertyType.NameInAssembly)
        {
            case "Size":
            {
                Size z = (Size)current;
                if (!int.TryParse(text.Trim(), out n))
                    return null;

                return part == "Width" ? new Size(n, z.Height) : new Size(z.Width, n);
            }
            case "Point":
            {
                Point q = (Point)current;
                if (!int.TryParse(text.Trim(), out n))
                    return null;

                return part == "X" ? new Point(n, q.Y) : new Point(q.X, n);
            }
            case "Font":
            {
                Font f = (Font)current;
                string family = f.Family;
                int size = f.Size;
                bool bold = f.Bold, italic = f.Italic;
                string low = text.Trim().ToLower();
                switch (part)
                {
                    case "Family": family = text.Trim(); break;
                    case "Size": if (!int.TryParse(low, out size) || size <= 0) return null; break;
                    case "Bold": bold = low == "true"; break;
                    default: italic = low == "true"; break;
                }

                return family.Length == 0 ? null : new Font(family, size, bold, italic);
            }
        }

        return null;
    }

    // The value that the text tells for the type; null when the text is not one.
    private static Object? Parse(Type? type, string text)
    {
        if (type == null)
            return null;

        if (type.IsEnum)
        {
            Object? e;
            return Enum.TryParse(type, text.Replace("|", ","), true, out e) ? e : null;
        }

        switch (type.NameInAssembly)
        {
            case "String": return text;
            case "Boolean": return text == "True" || text == "true" ? true : (text == "False" || text == "false" ? false : null);
            case "Int32": { int v; return int.TryParse(text, out v) ? (Object?)v : null; }
            case "Int64": { long v; return long.TryParse(text, out v) ? (Object?)v : null; }
            case "Single": { float v; return float.TryParse(text, out v) ? (Object?)v : null; }
            case "Double": { double v; return double.TryParse(text, out v) ? (Object?)v : null; }
            case "Char": return text.Length == 1 ? (Object?)text[0] : null;
            case "Color": { Color c; return ColorText.TryParse(text, out c) ? (Object?)c : null; }
            case "DateTime": { DateTime d; return DateText.TryParse(text, out d) ? (Object?)d : null; }
            case "Font":
            {
                string family;
                int size;
                bool bold, italic;
                return FontText.TryParse(text, out family, out size, out bold, out italic) ? (Object?)new Font(family, size, bold, italic) : null;
            }
            case "Size":
            {
                string[] w = text.Replace("x", ",").Split(',');
                int a, b;
                return w.Length == 2 && int.TryParse(w[0].Trim(), out a) && int.TryParse(w[1].Trim(), out b) ? (Object?)new Size(a, b) : null;
            }
            case "Point":
            {
                string[] w = text.Split(',');
                int a, b;
                return w.Length == 2 && int.TryParse(w[0].Trim(), out a) && int.TryParse(w[1].Trim(), out b) ? (Object?)new Point(a, b) : null;
            }
            case "Bitmap":
            {
                string low = text.ToLower();
                try
                {
                    return low.EndsWith(".bmp") ? (Object?)Bmp.Load(text) : (Object?)Png.Load(text);
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        return null;
    }
}
