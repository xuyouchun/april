/*
 *  System.dll
 *
 *  ExpandoObject: an object whose members are made when they are assigned.
 */

using Collections;

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// An object whose members are made when they are assigned (dynamic o = new ExpandoObject(); o.Name = "x"; o.Count = 3;).
public class ExpandoObject : IDynamicMembers
{
    private Dictionary<String, Object?> __values = new Dictionary<String, Object?>();

    public Boolean TryGetMember(String name, out Object? result)
    {
        return __values.TryGetValue(name, out result);
    }

    public Boolean TrySetMember(String name, Object? value)
    {
        __values[name] = value;
        return true;
    }

    public Boolean TryInvokeMember(String name, Array<Object?> args, out Object? result)
    {
        Object? value;
        if (__values.TryGetValue(name, out value) && value is IDynamicInvoke function)
            return function.TryInvoke(args, out result);

        result = null;
        return false;
    }

    public Object? this[String name]
    {
        get { return __values[name]; }
        set { __values[name] = value; }
    }

    public Boolean ContainsKey(String name) => __values.ContainsKey(name);

    public Boolean Remove(String name) => __values.Remove(name);

    public Int32 Count => __values.Count;
}
