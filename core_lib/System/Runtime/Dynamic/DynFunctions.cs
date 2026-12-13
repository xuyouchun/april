/*
 *  System.dll
 *
 *  DynFunc0.., DynAction0..: the functions that the delegates are when they are `dynamic` values.
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// The functions that the delegates are when they are dynamic values (see System.Dynamic.FromFunc1.., System.Dynamic.FromAction0..).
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
