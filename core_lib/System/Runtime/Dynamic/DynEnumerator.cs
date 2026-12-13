/*
 *  System.dll
 *
 *  DynEnumerator: the enumerator of foreach over a `dynamic` value.
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The enumerator of foreach over a dynamic value: an array (the items by their index), a string (the characters), or the object that has GetEnumerator() with
// MoveNext() and Current (the members are bound when the program runs).
public class DynEnumerator
{
    private Object? __source;
    private Object? __enumerator;
    private Int32 __index = -1;
    private Int32 __count = -1;
    private System.Dynamic __current;

    public DynEnumerator(Object? source)
    {
        this.__source = source;

        if (source is Array)
        {
            this.__count = ((Array)source).Length;
            return;
        }

        if (source is String)
        {
            this.__count = ((String)source).Length;
            return;
        }

        this.__enumerator = DynamicBinder.Invoke(source, "GetEnumerator", new Object?[0]);
    }

    public Boolean MoveNext()
    {
        if (this.__enumerator != null)
        {
            if (!(Boolean)DynamicBinder.Invoke(this.__enumerator, "MoveNext", new Object?[0]))
                return false;

            this.__current = new System.Dynamic(DynamicBinder.GetMember(this.__enumerator, "Current"));
            return true;
        }

        this.__index++;
        if (this.__index >= this.__count)
            return false;

        if (this.__source is Array)
            this.__current = new System.Dynamic(((Array)this.__source).GetValue(this.__index));
        else
            this.__current = new System.Dynamic(((String)this.__source)[this.__index]);

        return true;
    }

    public System.Dynamic Current => this.__current;
}
