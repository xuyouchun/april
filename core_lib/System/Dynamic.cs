/*
 *  System.dll
 *
 *  Dynamic: the members of the type of `dynamic` (the declaration is in +types.cs). A value whose members, calls, indexes and operators are
 *  bound when the program runs (Runtime.Dynamic.DynamicBinder).
 */

using Collections;
using Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The type of a `dynamic` variable. It holds any value (the numbers, the booleans and the strings are boxed). The operators are those of the values that it holds, and
// give a Dynamic; the comparisons give a Boolean. The language adds to it: d.Name is d.Members["Name"], d.Method(x) is d.Invoke("Method", x), and the value of
// a Dynamic that is assigned to a variable of a type T is Dynamic.To<T>() (an assignment, an initial value, a return, a cast).
public partial struct Dynamic
{
    // The value: null, a number, a boolean, a string or an object.
    public Object? Value;

    public Dynamic(Object? value)
    {
        this.Value = value;
    }

    public Boolean IsNull => this.Value == null;

    // The text of the value (null is an empty string).
    public String ToString() => Utilities.ObjectUtility.ToString(this.Value);

    ////////// ////////// ////////// ////////// //////////
    // Conversions to Dynamic.

    public static implicit operator Dynamic(Object? value) => new Dynamic(value);

    public static implicit operator Dynamic(String? value) => new Dynamic((Object?)value);

    public static implicit operator Dynamic(Boolean value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Char value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Int8 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(UInt8 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Int16 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(UInt16 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Int32 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(UInt32 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Int64 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(UInt64 value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Single value) => new Dynamic((Object)value);

    public static implicit operator Dynamic(Double value) => new Dynamic((Object)value);

    // The value as an Object (an argument of a method that takes an Object).
    public static implicit operator Object?(Dynamic value) => value.Value;

    // The value as a value of the type T: a number is converted to the number type, the other values are of the type or the conversion fails.
    public T To<T>() => DynamicBinder.Convert<T>(this.Value);

    // The conversion that the compiler uses for a Dynamic that is assigned, returned or cast to a type T (see find_user_conversion).
    public static T Convert<T>(Dynamic value) => DynamicBinder.Convert<T>(value.Value);

    ////////// ////////// ////////// ////////// //////////
    // Members, calls, indexes.

    // The members of the value: d.Name is d.Members["Name"] (it is read, assigned and combined with an operator as a member).
    // The member of a dynamic value (read by the compiler for d.Name).
    public Dynamic GetMember(String name)
    {
        return new Dynamic(DynamicBinder.GetMember(this.Value, name));
    }

    public DynMembers Members => new DynMembers(this.Value);

    // The call d.Name(arguments) is d.Invoke("Name", arguments).
    public Dynamic Invoke(String name, params Object?[] args)
    {
        return new Dynamic(DynamicBinder.Invoke(this.Value, name, args));
    }

    // The call d(arguments) of a value that is called as a function is Dynamic.Call(d, arguments).
    public static Dynamic Call(Dynamic target, params Object?[] args)
    {
        return new Dynamic(DynamicBinder.Call(target.Value, args));
    }

    // The call of a method of an object that has a dynamic argument (obj.Add(d), chosen when the program runs by the values of the arguments): the compiler makes
    // it of a call that no overload takes.
    public static Dynamic CallMethod(Object? target, String name, params Object?[] args)
    {
        return new Dynamic(DynamicBinder.Invoke(target, name, args));
    }

    // The same for a static method (Math.Max(d, 1)).
    public static Dynamic CallStatic(Reflection.Type type, String name, params Object?[] args)
    {
        return new Dynamic(DynamicBinder.InvokeStatic(type, name, args));
    }

    // The new object of a class made by the constructor that fits the dynamic arguments (new Foo(d) does not compile: Dynamic.CreateInstance(typeof(Foo), d)).
    public static Dynamic CreateInstance(Reflection.Type type, params Object?[] args)
    {
        return new Dynamic(DynamicBinder.NewInstance(type, args));
    }

    // new Foo(d), when no constructor takes the dynamic argument: the compiler makes it Dynamic.CreateInstance<Foo>(d).
    public static T CreateInstance<T>(params Object?[] args)
    {
        return DynamicBinder.Convert<T>(DynamicBinder.NewInstance(typeof(T), args));
    }

        // A delegate that is converted to a dynamic value is a function of it (d(1, 2)): the arguments are converted to the types of the parameters.
    public static Dynamic FromFunc1<R>(Func<R> f) => new Dynamic(new DynFunc0<R>(f));
    public static Dynamic FromFunc2<R, A>(Func<R, A> f) => new Dynamic(new DynFunc1<R, A>(f));
    public static Dynamic FromFunc3<R, A, B>(Func<R, A, B> f) => new Dynamic(new DynFunc2<R, A, B>(f));
    public static Dynamic FromFunc4<R, A, B, C>(Func<R, A, B, C> f) => new Dynamic(new DynFunc3<R, A, B, C>(f));
    public static Dynamic FromAction0(Action f) => new Dynamic(new DynAction0(f));
    public static Dynamic FromAction1<A>(Action<A> f) => new Dynamic(new DynAction1<A>(f));
    public static Dynamic FromAction2<A, B>(Action<A, B> f) => new Dynamic(new DynAction2<A, B>(f));
    public static Dynamic FromAction3<A, B, C>(Action<A, B, C> f) => new Dynamic(new DynAction3<A, B, C>(f));

    // foreach (var x in d): the items of an array, a string or an object that has GetEnumerator().
    public DynEnumerator GetEnumerator()
    {
        return new DynEnumerator(this.Value);
    }

    public Dynamic this[Dynamic index]
    {
        get
        {
            Object?[] indexes = new Object?[1];
            indexes[0] = index.Value;
            return new Dynamic(DynamicBinder.GetIndex(this.Value, indexes));
        }
        set
        {
            Object?[] indexes = new Object?[1];
            indexes[0] = index.Value;
            DynamicBinder.SetIndex(this.Value, indexes, value.Value);
        }
    }

    public Dynamic this[Dynamic index1, Dynamic index2]
    {
        get
        {
            Object?[] indexes = new Object?[2];
            indexes[0] = index1.Value;
            indexes[1] = index2.Value;
            return new Dynamic(DynamicBinder.GetIndex(this.Value, indexes));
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

    public static Dynamic operator +(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Add, a.Value, b.Value));

    public static Dynamic operator -(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Sub, a.Value, b.Value));

    public static Dynamic operator *(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Mul, a.Value, b.Value));

    public static Dynamic operator /(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Div, a.Value, b.Value));

    public static Dynamic operator %(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Mod, a.Value, b.Value));

    public static Dynamic operator &(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.BitAnd, a.Value, b.Value));

    public static Dynamic operator |(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.BitOr, a.Value, b.Value));

    public static Dynamic operator ^(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.BitXor, a.Value, b.Value));

    public static Dynamic operator <<(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.LeftShift, a.Value, b.Value));

    public static Dynamic operator >>(Dynamic a, Dynamic b) => new Dynamic(DynamicBinder.Binary(DynamicBinder.RightShift, a.Value, b.Value));

    public static Boolean operator ==(Dynamic a, Dynamic b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Equal, a.Value, b.Value);

    public static Boolean operator !=(Dynamic a, Dynamic b) => (Boolean)DynamicBinder.Binary(DynamicBinder.NotEqual, a.Value, b.Value);
    public static Boolean operator ==(Dynamic a, Object? b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Equal, a.Value, b);
    public static Boolean operator !=(Dynamic a, Object? b) => (Boolean)DynamicBinder.Binary(DynamicBinder.NotEqual, a.Value, b);

    public static Boolean operator <(Dynamic a, Dynamic b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Less, a.Value, b.Value);

    public static Boolean operator >(Dynamic a, Dynamic b) => (Boolean)DynamicBinder.Binary(DynamicBinder.Greater, a.Value, b.Value);

    public static Boolean operator <=(Dynamic a, Dynamic b) => (Boolean)DynamicBinder.Binary(DynamicBinder.LessEqual, a.Value, b.Value);

    public static Boolean operator >=(Dynamic a, Dynamic b) => (Boolean)DynamicBinder.Binary(DynamicBinder.GreaterEqual, a.Value, b.Value);

    public static Dynamic operator -(Dynamic a) => new Dynamic(DynamicBinder.Unary(DynamicBinder.Minus, a.Value));

    public static Dynamic operator +(Dynamic a) => new Dynamic(DynamicBinder.Unary(DynamicBinder.Positive, a.Value));

    public static Dynamic operator ~(Dynamic a) => new Dynamic(DynamicBinder.Unary(DynamicBinder.BitNot, a.Value));

    public static Dynamic operator ++(Dynamic a) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Add, a.Value, (Object?)1));
    public static Dynamic operator --(Dynamic a) => new Dynamic(DynamicBinder.Binary(DynamicBinder.Sub, a.Value, (Object?)1));
    public static Boolean operator !(Dynamic a) => (Boolean)DynamicBinder.Unary(DynamicBinder.LogicNot, a.Value);
}
