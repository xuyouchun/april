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
                return true;
        }

        return false;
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
                try
                {
                    Object? v = p.GetValue(__target);
                    value = v == null ? "" : "" + v;
                }
                catch (Exception)
                {
                    continue;                   // an indexer, or what cannot be read
                }

                PropertyItem item = new PropertyItem(p.Name, value, "Properties");
                item.ReadOnly = !p.CanWrite || !Simple(p.PropertyType);
                if (p.PropertyType != null && p.PropertyType.NameInAssembly == "Boolean")
                {
                    item.Choices.Add("True");
                    item.Choices.Add("False");
                }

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

                PropertyItem item = new PropertyItem(e.Name, "", "Events");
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
        int at = __keys.IndexOf(item.Key);
        if (at < 0 || item.ReadOnly)
            return false;

        Property p = __properties[at];
        Object? parsed = Parse(p.PropertyType, value);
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

    // The value that the text tells for the type; null when the text is not one.
    private static Object? Parse(Type? type, string text)
    {
        if (type == null)
            return null;

        if (type.IsEnum)
        {
            Object? e;
            return Enum.TryParse(type, text, true, out e) ? e : null;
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
        }

        return null;
    }
}
