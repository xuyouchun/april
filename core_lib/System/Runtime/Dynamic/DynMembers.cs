/*
 *  System.dll
 *
 *  DynMembers: the members of a `dynamic` value, by name.
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The members of a value, by name: what d.Name is. It is the view that makes a member a thing that is read and assigned (d.Name += 1).
public struct DynMembers
{
    private Object? __target;

    public DynMembers(Object? target)
    {
        this.__target = target;
    }

    public System.Dynamic this[String name]
    {
        get { return new System.Dynamic(DynamicBinder.GetMember(this.__target, name)); }
        set { DynamicBinder.SetMember(this.__target, name, value.Value); }
    }
}
