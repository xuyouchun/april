/*
 *  System.Forms.dll
 *
 *  BindingSource: a list of objects with a current one, that the controls of a form share. A DataGrid that has it as its DataSource shows the list and its selected row is
 *  the current object; a control that is bound (`source.Bind(nameBox, "Text", "Name")`) shows a property of the current object and, when the user changes it, writes it back.
 *
 *    var people = new BindingSource();
 *    people.SetList(list);                 // the objects (the list of the program is not changed: the source keeps its own order)
 *    people.Bind(nameBox, "Text", "Name"); // the text box follows the current person
 *    grid.DataSource = people;             // the grid shows all of them; a click on a row moves the current one
 *
 *  Sort ("Name" or "Name desc") and FilterProperty/FilterText (the objects whose property has the text in it) make the view that the position and the indexes are about.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Reflection;

// What a bound control shows: the property of a control, and the property of the objects of a source.
public class Binding
{
    public Control Target;
    public string ControlProperty = "";
    public string Member = "";
}

public class BindingSource : Component
{
    private List<Object?> __all = new List<Object?>();                 // the objects as the program gave them
    private List<Object?> __view = new List<Object?>();                // the ones that are shown: filtered, sorted
    private int __position = -1;
    private string __sort = "";
    private string __filterProperty = "";
    private string __filterText = "";
    private List<Binding> __bindings = new List<Binding>();
    private bool __updating;

    // Raised when the current object is another one (or the list changed so that the current one is another).
    public event Action CurrentChanged;
    // Raised when the list changed: an object was added, removed, the order or the filter changed.
    public event Action ListChanged;
    // Raised when a property of an object was written through the source (a bound control, a grid); gives the index in the view.
    public event Action<int> ItemChanged;

    public override IconKind DefaultIcon => IconKind.CmpBindingSource;

    ////////// ////////// ////////// ////////// //////////
    // The list

    public void SetList<T>(List<T> list)
    {
        __all.Clear();
        for (int i = 0; i < list.Count; i++)
            __all.Add((Object?)list[i]);

        __position = -1;
        Rebuild(true);
    }

    public int Count => __view.Count;

    public Object? this[int index] => index >= 0 && index < __view.Count ? __view[index] : null;

    public int IndexOf(Object? item) => __view.IndexOf(item);

    public int Add(Object? item)
    {
        __all.Add(item);
        Rebuild(false);
        int i = __view.IndexOf(item);
        if (i >= 0)
            Position = i;

        return i;
    }

    public bool Remove(Object? item)
    {
        if (!__all.Remove(item))
            return false;

        Rebuild(false);
        return true;
    }

    public void RemoveAt(int index)
    {
        if (index >= 0 && index < __view.Count)
            Remove(__view[index]);
    }

    public void RemoveCurrent() => RemoveAt(__position);

    public void Clear()
    {
        __all.Clear();
        Rebuild(false);
    }

    ////////// ////////// ////////// ////////// //////////
    // The current object

    public int Position
    {
        get => __position;
        set
        {
            int p = __view.Count == 0 ? -1 : Math.Max(0, Math.Min(__view.Count - 1, value));
            if (p == __position)
                return;

            __position = p;
            Refresh();
            if (CurrentChanged != null)
                CurrentChanged();
        }
    }

    public Object? Current => __position >= 0 && __position < __view.Count ? __view[__position] : null;

    public void MoveFirst() => Position = 0;
    public void MoveLast() => Position = __view.Count - 1;
    public void MoveNext() => Position = __position + 1;
    public void MovePrevious() => Position = __position - 1;

    ////////// ////////// ////////// ////////// //////////
    // The view

    [Property("The property that the objects are ordered by; add ' desc' for the other way (Name desc).", Category = "Data")]
    public string Sort
    {
        get => __sort;
        set { __sort = value == null ? "" : value; Rebuild(false); }
    }

    [Property("The property that the filter looks at.", Category = "Data")]
    public string FilterProperty
    {
        get => __filterProperty;
        set { __filterProperty = value == null ? "" : value; Rebuild(false); }
    }

    [Property("The objects are shown when the property of the filter has this text in it (no matter the case); empty: all.", Category = "Data")]
    public string FilterText
    {
        get => __filterText;
        set { __filterText = value == null ? "" : value; Rebuild(false); }
    }

    // The index in the view of the first object whose property is the text (-1: none).
    public int Find(string property, string text)
    {
        for (int i = 0; i < __view.Count; i++)
        {
            if (Text(__view[i], property) == text)
                return i;
        }

        return -1;
    }

    private void Rebuild(bool reset)
    {
        Object? keep = reset ? null : Current;
        List<Object?> list = new List<Object?>();
        string f = __filterText.ToLower();
        for (int i = 0; i < __all.Count; i++)
        {
            if (f.Length == 0 || __filterProperty.Length == 0 || Text(__all[i], __filterProperty).ToLower().Contains(f))
                list.Add(__all[i]);
        }

        string sort = __sort.Trim();
        if (sort.Length > 0)
        {
            bool desc = false;
            string name = sort;
            if (sort.ToLower().EndsWith(" desc"))
            {
                desc = true;
                name = sort.Substring(0, sort.Length - 5).Trim();
            }
            else if (sort.ToLower().EndsWith(" asc"))
                name = sort.Substring(0, sort.Length - 4).Trim();

            list = Sorted(list, name, desc);
        }

        __view = list;
        int old = __position;
        int at = keep == null ? -1 : __view.IndexOf(keep);
        __position = at >= 0 ? at : (__view.Count == 0 ? -1 : Math.Min(Math.Max(old, 0), __view.Count - 1));
        Refresh();
        if (ListChanged != null)
            ListChanged();

        if (__position != old || Current != keep)
        {
            if (CurrentChanged != null)
                CurrentChanged();
        }
    }

    private static int Compare(string a, string b)
    {
        double x, y;
        if (Double.TryParse(a, out x) && Double.TryParse(b, out y))
            return x < y ? -1 : (x > y ? 1 : 0);

        return a.ToLower().CompareTo(b.ToLower());
    }

    // A stable merge sort by the text of a property.
    private static List<Object?> Sorted(List<Object?> items, string property, bool desc)
    {
        int n = items.Count;
        List<string> keys = new List<string>();
        List<int> a = new List<int>(), b = new List<int>();
        for (int i = 0; i < n; i++)
        {
            keys.Add(Text(items[i], property));
            a.Add(i);
            b.Add(0);
        }

        for (int w = 1; w < n; w *= 2)
        {
            for (int s = 0; s < n; s += 2 * w)
            {
                int mid = Math.Min(s + w, n), end = Math.Min(s + 2 * w, n), l = s, r = mid, k = s;
                while (l < mid && r < end)
                {
                    int c = Compare(keys[a[l]], keys[a[r]]);
                    if (desc)
                        c = -c;

                    if (c <= 0)
                        b[k++] = a[l++];
                    else
                        b[k++] = a[r++];
                }

                while (l < mid)
                    b[k++] = a[l++];

                while (r < end)
                    b[k++] = a[r++];
            }

            List<int> t = a;
            a = b;
            b = t;
        }

        List<Object?> result = new List<Object?>();
        for (int i = 0; i < n; i++)
            result.Add(items[a[i]]);

        return result;
    }

    ////////// ////////// ////////// ////////// //////////
    // The properties of the objects

    private static Property? FindProperty(Type? type, string name)
    {
        while (type != null)
        {
            Property? p = type.GetProperty(name);
            if (p != null)
                return p;

            type = type.BaseType;
        }

        return null;
    }

    public static Object? GetMember(Object? item, string name)
    {
        if (item == null || name.Length == 0)
            return null;

        Property? p = FindProperty(Type.GetType(item), name);
        return p == null ? null : p.GetValue(item);
    }

    public static string Text(Object? item, string name)
    {
        Object? v = GetMember(item, name);
        return v == null ? "" : "" + v;
    }

    // A property is given a value; a text is converted to the type of the property. Gives whether it was written.
    public static bool SetMember(Object? item, string name, Object? value)
    {
        if (item == null || name.Length == 0)
            return false;

        Property? p = FindProperty(Type.GetType(item), name);
        if (p == null || !p.CanWrite)
            return false;

        string type = p.PropertyType!.NameInAssembly;
        Object? v;
        if (value == null)
            v = type == "String" ? "" : null;
        else if (Type.GetType(value).Name == type)
            v = value;
        else if (!ConvertTo(type, "" + value, out v))
            return false;

        if (v == null)
            return false;

        p.SetValue(item, v);
        return true;
    }

    public static bool ConvertTo(string type, string text, out Object? value)
    {
        value = null;
        switch (type)
        {
            case "String": value = text; return true;
            case "Int32": { int v; if (!Int32.TryParse(text, out v)) return false; value = v; return true; }
            case "Int64": { long v; if (!Int64.TryParse(text, out v)) return false; value = v; return true; }
            case "Double": { double v; if (!Double.TryParse(text, out v)) return false; value = v; return true; }
            case "Boolean": { bool v; if (!Boolean.TryParse(text, out v)) return false; value = v; return true; }
        }

        return false;
    }

    // A property of an object was changed by the code that has it: the bound controls show it.
    public void ResetItem(int index)
    {
        if (index == __position)
            Refresh();

        if (ItemChanged != null)
            ItemChanged(index);
    }

    ////////// ////////// ////////// ////////// //////////
    // The bound controls

    public int BindingCount => __bindings.Count;

    // The property of the control shows the property of the current object; the text of a text box and the check of a check box are written back.
    public Binding Bind(Control control, string controlProperty, string member)
    {
        Binding b = new Binding();
        b.Target = control;
        b.ControlProperty = controlProperty;
        b.Member = member;
        __bindings.Add(b);

        if (controlProperty == "Text")
            control.TextChanged += () => FromControl(b);

        CheckBox? box = control as CheckBox;
        if (box != null && controlProperty == "Checked")
            box.CheckedChanged += () => FromControl(b);

        Show(b);
        return b;
    }

    public void Unbind(Control control)
    {
        for (int i = __bindings.Count - 1; i >= 0; i--)
        {
            if (__bindings[i].Target == control)
                __bindings.RemoveAt(i);
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < __bindings.Count; i++)
            Show(__bindings[i]);
    }

    private void Show(Binding b)
    {
        Property? p = FindProperty(Type.GetType(b.Target), b.ControlProperty);
        if (p == null || !p.CanWrite)
            return;

        Object? item = Current;
        Object? v = GetMember(item, b.Member);
        string type = p.PropertyType!.NameInAssembly;
        Object? set;
        if (item == null)
            set = type == "String" ? "" : (type == "Boolean" ? (Object?)false : null);
        else if (v == null)
            set = type == "String" ? "" : null;
        else if (Type.GetType(v).Name == type)
            set = v;
        else if (!ConvertTo(type, "" + v, out set))
            return;

        if (set == null)
            return;

        bool was = __updating;
        __updating = true;
        p.SetValue(b.Target, set);
        __updating = was;
    }

    private void FromControl(Binding b)
    {
        if (__updating || Current == null)
            return;

        Property? p = FindProperty(Type.GetType(b.Target), b.ControlProperty);
        if (p == null)
            return;

        __updating = true;
        if (SetMember(Current, b.Member, p.GetValue(b.Target)) && ItemChanged != null)
            ItemChanged(__position);

        __updating = false;
    }
}
