/*
 *  System.dll
 *
 *  Marshal: the delegates as function pointers of C (see Callbacks.cs).
 */

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

public static partial class Marshal
{
    // The function pointer of a delegate (any Func, Action or other delegate of the supported types: numbers, Boolean, Char, pointers).
    // It is valid until FreeFunctionPointer.
    public static void * GetFunctionPointerForDelegate<TReturn, TArgs ...>(Delegate<TReturn, TArgs ...> f)
    {
        if (f.IsNull)
            throw new ArgumentException("the delegate is null");

        return Callbacks.Create(typeof(Delegate<TReturn, TArgs ...>), (Object)f);
    }

    public static Void FreeFunctionPointer(void * code) => Callbacks.Free(code);
}
