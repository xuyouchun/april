/*
 *  System.dll
 *
 *  The type `dynamic` (the language dynamic): a value whose members, calls, indexes and operators are bound when the program runs (DynamicBinder).
 */

using Collections;

namespace Dynamic;

////////// ////////// ////////// ////////// //////////

// The type of a `dynamic` variable. It holds any value (the numbers, the booleans and the strings are boxed). The operators are those of the values that it holds, and
// give a Dyn; the comparisons give a Boolean. The language adds to it: d.Name is d.Members["Name"], d.Method(x) is d.Invoke("Method", x), and the value of
// a Dyn that is assigned to a variable of a type T is Dyn.To<T>() (an assignment, an initial value, a return, a cast).
public struct Dyn : IStringable
{
    // The value: null, a number, a boolean, a string or an object.
    public Object? Value;

    public Dyn(Object? value)
    {
        this.Value = value;
    }

    public Boolean IsNull => this.Value == null;

    // The text of the value (null is an empty string).
    public String ToString() => Utilities.ObjectUtility.ToString(this.Value);

    ////////// ////////// ////////// ////////// //////////
    // Conversions to Dyn.

    public static implicit operator Dyn(Object? value) => new Dyn(value);

    public static implicit operator Dyn(String? value) => new Dyn((Object?)value);

    public static implicit operator Dyn(Boolean value) => new Dyn((Object)value);

    public static implicit operator Dyn(Char value) => new Dyn((Object)value);

    public static implicit operator Dyn(Int8 value) => new Dyn((Object)value);

    public static implicit operator Dyn(UInt8 value) => new Dyn((Object)value);

    public static implicit operator Dyn(Int16 value) => new Dyn((Object)value);

    public static implicit operator Dyn(UInt16 value) => new Dyn((Object)value);

    public static implicit operator Dyn(Int32 value) => new Dyn((Object)value);

    public static implicit operator Dyn(UInt32 value) => new Dyn((Object)value);

    public static implicit operator Dyn(Int64 value) => new Dyn((Object)value);

    public static implicit operator Dyn(UInt64 value) => new Dyn((Object)value);

    public static implicit operator Dyn(Single value) => new Dyn((Object)value);

    public static implicit operator Dyn(Double value) => new Dyn((Object)value);

    // The value as an Object (an argument of a method that takes an Object).
    public static implicit operator Object?(Dyn value) => value.Value;

    // The value as a value of the type T: a number is converted to the number type, the other values are of the type or the conversion fails.
    public T To<T>() => DynamicBinder.Convert<T>(this.Value);

    // The conversion that the compiler uses for a Dyn that is assigned, returned or cast to a type T (see find_user_conversion).
    public static T Convert<T>(Dyn value) => DynamicBinder.Convert<T>(value.Value);

    ////////// ////////// ////////// ////////// //////////
    // Members, calls, indexes.

    // The members of the value: d.Name is d.Members["Name"] (it is read, assigned and combined with an operator as a member).
    // The member of a dynamic value (read by the compiler for d.Name).
    public Dyn GetMember(String name)
    {
        return new Dyn(DynamicBinder.GetMember(this.Value, name));
    }

    public DynMembers Members => new DynMembers(this.Value);

    // The call d.Name(arguments) is d.Invoke("Name", arguments).
    public Dyn Invoke(String name, params Object?[] args)
    {
        return new Dyn(DynamicBinder.Invoke(this.Value, name, args));
    }

    // The call d(arguments) of a value that is called as a function is Dyn.Call(d, arguments).
    public static Dyn Call(Dyn target, params Object?[] args)
    {
        return new Dyn(DynamicBinder.Call(target.Value, args));
    }

    // The call of a method of an object that has a dynamic argument (obj.Add(d), chosen when the program runs by the values of the arguments): the compiler makes
    // it of a call that no overload takes.
    public static Dyn CallMethod(Object? target, String name, params Object?[] args)
    {
        return new Dyn(DynamicBinder.Invoke(target, name, args));
    }

    // The same for a static method (Math.Max(d, 1)).
    public static Dyn CallStatic(Reflection.Type type, String name, params Object?[] args)
    {
        return new Dyn(DynamicBinder.InvokeStatic(type, name, args));
    }

    // The new object of a class made by the constructor that fits the dynamic arguments (new Foo(d) does not compile: Dyn.CreateInstance(typeof(Foo), d)).
    public static Dyn CreateInstance(Reflection.Type type, params Object?[] args)
    {
        return new Dyn(DynamicBinder.NewInstance(type, args));
    }

    // foreach (var x in d): the items of an array, a string or an object that has GetEnumerator().
    public DynEnumerator GetEnumerator()
    {
        return new DynEnumerator(this.Value);
    }

    public Dyn this[Dyn index]
    {
        get
        {
            Object?[] indexes = new Object?[1];
            indexes[0] = index.Value;
            return new Dyn(DynamicBinder.GetIndex(this.Value, indexes));
        }
        set
        {
            Object?[] indexes = new Object?[1];
            indexes[0] = index.Value;
            DynamicBinder.SetIndex(this.Value, indexes, value.Value);
        }
    }

    public Dyn this[Dyn index1, Dyn index2]
    {
        get
        {
            Object?[] indexes = new Object?[2];
            indexes[0] = index1.Value;
            indexes[1] = index2.Value;
            return new Dyn(DynamicBinder.GetIndex(this.Value, indexes));
        }
        set
        {
            Object?[] indexes = new Object?[2];
            indexes[0] = index1.Value;
            indexes[1] = index2.Value;
            DynamicBinder.SetIndex(this.Value, indexes, value.Value);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Operators.

    public static Dyn operator +(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.Add, a.Value, b.Value));

    public static Dyn operator -(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.Sub, a.Value, b.Value));

    public static Dyn operator *(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.Mul, a.Value, b.Value));

    public static Dyn operator /(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.Div, a.Value, b.Value));

    public static Dyn operator %(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.Mod, a.Value, b.Value));

    public static Dyn operator &(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.BitAnd, a.Value, b.Value));

    public static Dyn operator |(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.BitOr, a.Value, b.Value));

    public static Dyn operator ^(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.BitXor, a.Value, b.Value));

    public static Dyn operator <<(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.LeftShift, a.Value, b.Value));

    public static Dyn operator >>(Dyn a, Dyn b) => new Dyn(DynamicBinder.Binary(DynamicBinder.RightShift, a.Value, b.Value));

    public static Boolean operator ==(Dyn a, Dyn b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Equal, a.Value, b.Value);

    public static Boolean operator !=(Dyn a, Dyn b) => (Boolean)DynamicBinder.Binary(DynamicBinder.NotEqual, a.Value, b.Value);
    public static Boolean operator ==(Dyn a, Object? b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Equal, a.Value, b);
    public static Boolean operator !=(Dyn a, Object? b) => (Boolean)DynamicBinder.Binary(DynamicBinder.NotEqual, a.Value, b);

    public static Boolean operator <(Dyn a, Dyn b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Less, a.Value, b.Value);

    public static Boolean operator >(Dyn a, Dyn b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Greater, a.Value, b.Value);

    public static Boolean operator <=(Dyn a, Dyn b) => (Boolean)DynamicBinder.Binary(DynamicBinder.LessEqual, a.Value, b.Value);

    public static Boolean operator >=(Dyn a, Dyn b) => (Boolean)DynamicBinder.Binary(DynamicBinder.GreaterEqual, a.Value, b.Value);

    public static Dyn operator -(Dyn a) => new Dyn(DynamicBinder.Unary(DynamicBinder.Minus, a.Value));

    public static Dyn operator +(Dyn a) => new Dyn(DynamicBinder.Unary(DynamicBinder.Positive, a.Value));

    public static Dyn operator ~(Dyn a) => new Dyn(DynamicBinder.Unary(DynamicBinder.BitNot, a.Value));

    public static Dyn operator ++(Dyn a) => new Dyn(DynamicBinder.Binary(DynamicBinder.Add, a.Value, (Object?)1));
    public static Dyn operator --(Dyn a) => new Dyn(DynamicBinder.Binary(DynamicBinder.Sub, a.Value, (Object?)1));
    public static Boolean operator !(Dyn a) => (Boolean)DynamicBinder.Unary(DynamicBinder.LogicNot, a.Value);
}

////////// ////////// ////////// ////////// //////////

// The members of a value, by name: what d.Name is. It is the view that makes a member a thing that is read and assigned (d.Name += 1).
public struct DynMembers
{
    private Object? __target;

    public DynMembers(Object? target)
    {
        this.__target = target;
    }

    public Dyn this[String name]
    {
        get { return new Dyn(DynamicBinder.GetMember(this.__target, name)); }
        set { DynamicBinder.SetMember(this.__target, name, value.Value); }
    }
}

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

////////// ////////// ////////// ////////// //////////

// The enumerator of foreach over a dynamic value: an array (the items by their index), a string (the characters), or the object that has GetEnumerator() with
// MoveNext() and Current (the members are bound when the program runs).
public class DynEnumerator
{
    private Object? __source;
    private Object? __enumerator;
    private Int32 __index = -1;
    private Int32 __count = -1;
    private Dyn __current;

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

            this.__current = new Dyn(DynamicBinder.GetMember(this.__enumerator, "Current"));
            return true;
        }

        this.__index++;
        if (this.__index >= this.__count)
            return false;

        if (this.__source is Array)
            this.__current = new Dyn(((Array)this.__source).GetValue(this.__index));
        else
            this.__current = new Dyn(((String)this.__source)[this.__index]);

        return true;
    }

    public Dyn Current => this.__current;
}
