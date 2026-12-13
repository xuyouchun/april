/*
 *  System.dll
 *
 *  DynamicFunction: a function that is a value of a dynamic variable.
 */

namespace Runtime.Dynamic;

////////// ////////// ////////// ////////// //////////

// A function that is a value of a dynamic variable: dynamic d = new DynamicFunction(args => args[0]);
public class DynamicFunction : IDynamicInvoke
{
    private Func<Object?, Array<Object?>> __body;

    public DynamicFunction(Func<Object?, Array<Object?>> body)
    {
        this.__body = body;
    }

    public Boolean TryInvoke(Array<Object?> args, out Object? result)
    {
        result = this.__body(args);
        return true;
    }
}
