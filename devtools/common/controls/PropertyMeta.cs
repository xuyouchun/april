/*
 *  April.DevTools.Controls.dll
 *
 *  PropertyMeta: what the [Property] attribute (System.Forms) says of a property, a field or an event of a type, for the property editor: its text, its group, whether it is
 *  listed, whether it can be edited, its name, and its default value. The attribute is searched in the type and in the types that it derives from: a property that overrides
 *  another one takes the attribute of the one that it overrides. A member that has none is `Found = false`: it is listed, with no text, in the group that the caller has.
 */

using System;
using System.Collections;
using System.Forms;
using System.Reflection;

public class PropertyMeta
{
    public bool Found;                          // the member has a [Property]
    public string Description = "";
    public string Category = "";                // "": the caller's group
    public bool Visible = true;
    public ReadOnlyMode ReadOnly = ReadOnlyMode.Auto;
    public string DisplayName = "";
    public object? Default;
    public bool NoSetter;                       // the property that has the name cannot be set (it has no setter): a read only one when ReadOnly is Auto

    private static Dictionary<string, PropertyMeta> __cache = new Dictionary<string, PropertyMeta>();
    private static PropertyMeta __none = new PropertyMeta();

    // The meta of the member of the type that has the name (the case does not matter: the keys of a form file are in lower case).
    public static PropertyMeta Of(Type? type, string name)
    {
        if (type == null)
            return __none;

        string key = type.FullName + "." + name.ToLower();
        PropertyMeta? known;
        if (__cache.TryGetValue(key, out known))
            return known!;

        PropertyMeta meta = Read(type, name);
        __cache[key] = meta;
        return meta;
    }

    private static PropertyMeta Read(Type type, string name)
    {
        string lower = name.ToLower();
        bool seen = false, noSetter = false;
        PropertyMeta? result = null;
        for (Type? t = type; t != null; t = t.BaseType)
        {
            Array<Property> properties = t.GetProperties();
            for (int i = 0; i < properties.Length; i++)
            {
                if (properties[i].Name.ToLower() == lower)
                {
                    // the one that is nearest to the type tells whether it can be set
                    if (!seen)
                    {
                        seen = true;
                        noSetter = !properties[i].CanWrite;
                    }

                    result = Merge(result, From(properties[i].GetAttributes(typeof(PropertyAttribute))));
                }
            }

            Array<Field> fields = t.GetFields();
            for (int i = 0; i < fields.Length; i++)
                if (fields[i].Name.ToLower() == lower)
                    result = Merge(result, From(fields[i].GetAttributes(typeof(PropertyAttribute))));

            Array<Event> events = t.GetEvents();
            for (int i = 0; i < events.Length; i++)
                if (events[i].Name.ToLower() == lower)
                    result = Merge(result, From(events[i].GetAttributes(typeof(PropertyAttribute))));
        }

        if (result != null)
        {
            result.NoSetter = noSetter;
            return result;
        }

        if (noSetter)
        {
            PropertyMeta bare = new PropertyMeta();
            bare.NoSetter = true;
            return bare;
        }

        return __none;
    }

    // The attribute of an override tells what it says; what it leaves out (the text, the group, the name, the default value) is the one of the property that it overrides.
    private static PropertyMeta? Merge(PropertyMeta? near, PropertyMeta? far)
    {
        if (near == null)
            return far;

        if (far == null)
            return near;

        if (near.Description.Length == 0) near.Description = far.Description;
        if (near.Category.Length == 0) near.Category = far.Category;
        if (near.DisplayName.Length == 0) near.DisplayName = far.DisplayName;
        if (near.Default == null) near.Default = far.Default;
        return near;
    }

    // Whether the editor must not change the value: [Property(ReadOnly = Yes)], or Auto and there is no setter.
    public bool IsReadOnly => ReadOnly == ReadOnlyMode.Yes || (ReadOnly == ReadOnlyMode.Auto && NoSetter);

    private static PropertyMeta? From(Array<Attribute> attributes)
    {
        if (attributes.Length == 0)
            return null;

        PropertyAttribute a = (PropertyAttribute)attributes[0];
        PropertyMeta meta = new PropertyMeta();
        meta.Found = true;
        meta.Description = a.Description == null ? "" : a.Description;
        meta.Category = a.Category == null ? "" : a.Category;
        meta.Visible = a.Visible;
        meta.ReadOnly = a.ReadOnly;
        meta.DisplayName = a.DisplayName == null ? "" : a.DisplayName;
        meta.Default = a.Default;
        return meta;
    }

    // Whether the value is the default one that the attribute says: the numbers are compared as numbers (a default 5 is a 5.0 of a Double), the others by their text.
    // Without a Default, a value is never "modified".
    public bool IsModified(object? value)
    {
        if (Default == null)
            return false;

        if (value == null)
            return true;

        string a = "" + value, b = "" + Default;
        // (the form file writes true, the box of a bool says True)
        if (a.ToLower() == b.ToLower())
            return false;

        double x, y;
        if (Double.TryParse(a, out x) && Double.TryParse(b, out y))
            return x != y;

        return true;
    }
}
