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

    // new Foo(d), when no constructor takes the dynamic argument: the compiler makes it Dyn.CreateInstance<Foo>(d).
    public static T CreateInstance<T>(params Object?[] args)
    {
        return DynamicBinder.Convert<T>(DynamicBinder.NewInstance(typeof(T), args));
    }

        // A delegate that is converted to a dynamic value is a function of it (d(1, 2)): the arguments are converted to the types of the parameters.
    public static Dyn FromFunc1<R>(Func<R> f) => new Dyn(new DynFunc0<R>(f));
    public static Dyn FromFunc2<R, A>(Func<R, A> f) => new Dyn(new DynFunc1<R, A>(f));
    public static Dyn FromFunc3<R, A, B>(Func<R, A, B> f) => new Dyn(new DynFunc2<R, A, B>(f));
    public static Dyn FromFunc4<R, A, B, C>(Func<R, A, B, C> f) => new Dyn(new DynFunc3<R, A, B, C>(f));
    public static Dyn FromAction0(Action f) => new Dyn(new DynAction0(f));
    public static Dyn FromAction1<A>(Action<A> f) => new Dyn(new DynAction1<A>(f));
    public static Dyn FromAction2<A, B>(Action<A, B> f) => new Dyn(new DynAction2<A, B>(f));
    public static Dyn FromAction3<A, B, C>(Action<A, B, C> f) => new Dyn(new DynAction3<A, B, C>(f));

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

////////// ////////// ////////// ////////// //////////

// The functions that the delegates are when they are dynamic values (see Dyn.FromFunc1.., Dyn.FromAction0..).
public class DynFunc0<R> : IDynamicInvoke
{
    private Func<R> __f;
    public DynFunc0(Func<R> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 0)
            return false;

        result = (Object?)this.__f();
        return true;
    }
}

public class DynFunc1<R, A> : IDynamicInvoke
{
    private Func<R, A> __f;
    public DynFunc1(Func<R, A> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 1)
            return false;

        result = (Object?)this.__f(DynamicBinder.Convert<A>(args[0]));
        return true;
    }
}

public class DynFunc2<R, A, B> : IDynamicInvoke
{
    private Func<R, A, B> __f;
    public DynFunc2(Func<R, A, B> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 2)
            return false;

        result = (Object?)this.__f(DynamicBinder.Convert<A>(args[0]), DynamicBinder.Convert<B>(args[1]));
        return true;
    }
}

public class DynFunc3<R, A, B, C> : IDynamicInvoke
{
    private Func<R, A, B, C> __f;
    public DynFunc3(Func<R, A, B, C> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 3)
            return false;

        result = (Object?)this.__f(DynamicBinder.Convert<A>(args[0]), DynamicBinder.Convert<B>(args[1]), DynamicBinder.Convert<C>(args[2]));
        return true;
    }
}

public class DynAction0 : IDynamicInvoke
{
    private Action __f;
    public DynAction0(Action f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 0)
            return false;

        this.__f();
        return true;
    }
}

public class DynAction1<A> : IDynamicInvoke
{
    private Action<A> __f;
    public DynAction1(Action<A> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 1)
            return false;

        this.__f(DynamicBinder.Convert<A>(args[0]));
        return true;
    }
}

public class DynAction2<A, B> : IDynamicInvoke
{
    private Action<A, B> __f;
    public DynAction2(Action<A, B> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 2)
            return false;

        this.__f(DynamicBinder.Convert<A>(args[0]), DynamicBinder.Convert<B>(args[1]));
        return true;
    }
}

public class DynAction3<A, B, C> : IDynamicInvoke
{
    private Action<A, B, C> __f;
    public DynAction3(Action<A, B, C> f) { this.__f = f; }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = null;
        if (args.Length != 3)
            return false;

        this.__f(DynamicBinder.Convert<A>(args[0]), DynamicBinder.Convert<B>(args[1]), DynamicBinder.Convert<C>(args[2]));
        return true;
    }
}
