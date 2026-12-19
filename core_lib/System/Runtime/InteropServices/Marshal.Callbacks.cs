/*
 *  System.dll
 *
 *  Marshal: the delegates as function pointers of C (see Callbacks.cs).
 */

using Reflection;

namespace Runtime.InteropServices;

////////// ////////// ////////// ////////// //////////

public static partial class Marshal
{
    // The pointer is valid until FreeFunctionPointer.
    public static Void FreeFunctionPointer(Ptr code) => Callbacks.Free(code);

    public static Ptr GetFunctionPointerForDelegate<R>(Func<R> f)
    {
        return Callbacks.__Register(slots => {
            Callbacks.__Write(slots, typeof(R), (Object)f());
        }, "" + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate(Action f)
    {
        return Callbacks.__Register(slots => {
            f();
        }, "" + ">" + "v");
    }

    public static Ptr GetFunctionPointerForDelegate<R, A1>(Func<R, A1> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            Callbacks.__Write(slots, typeof(R), (Object)f(a1));
        }, Callbacks.__Letter(typeof(A1)).ToString() + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate<A1>(Action<A1> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            f(a1);
        }, Callbacks.__Letter(typeof(A1)).ToString() + ">" + "v");
    }

    public static Ptr GetFunctionPointerForDelegate<R, A1, A2>(Func<R, A1, A2> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            Callbacks.__Write(slots, typeof(R), (Object)f(a1, a2));
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate<A1, A2>(Action<A1, A2> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            f(a1, a2);
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + ">" + "v");
    }

    public static Ptr GetFunctionPointerForDelegate<R, A1, A2, A3>(Func<R, A1, A2, A3> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            Callbacks.__Write(slots, typeof(R), (Object)f(a1, a2, a3));
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate<A1, A2, A3>(Action<A1, A2, A3> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            f(a1, a2, a3);
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + ">" + "v");
    }

    public static Ptr GetFunctionPointerForDelegate<R, A1, A2, A3, A4>(Func<R, A1, A2, A3, A4> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            A4 a4 = (A4)Callbacks.__Read(slots, 4, typeof(A4));
            Callbacks.__Write(slots, typeof(R), (Object)f(a1, a2, a3, a4));
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + Callbacks.__Letter(typeof(A4)).ToString() + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate<A1, A2, A3, A4>(Action<A1, A2, A3, A4> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            A4 a4 = (A4)Callbacks.__Read(slots, 4, typeof(A4));
            f(a1, a2, a3, a4);
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + Callbacks.__Letter(typeof(A4)).ToString() + ">" + "v");
    }

    public static Ptr GetFunctionPointerForDelegate<R, A1, A2, A3, A4, A5>(Func<R, A1, A2, A3, A4, A5> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            A4 a4 = (A4)Callbacks.__Read(slots, 4, typeof(A4));
            A5 a5 = (A5)Callbacks.__Read(slots, 5, typeof(A5));
            Callbacks.__Write(slots, typeof(R), (Object)f(a1, a2, a3, a4, a5));
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + Callbacks.__Letter(typeof(A4)).ToString() + Callbacks.__Letter(typeof(A5)).ToString() + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate<A1, A2, A3, A4, A5>(Action<A1, A2, A3, A4, A5> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            A4 a4 = (A4)Callbacks.__Read(slots, 4, typeof(A4));
            A5 a5 = (A5)Callbacks.__Read(slots, 5, typeof(A5));
            f(a1, a2, a3, a4, a5);
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + Callbacks.__Letter(typeof(A4)).ToString() + Callbacks.__Letter(typeof(A5)).ToString() + ">" + "v");
    }

    public static Ptr GetFunctionPointerForDelegate<R, A1, A2, A3, A4, A5, A6>(Func<R, A1, A2, A3, A4, A5, A6> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            A4 a4 = (A4)Callbacks.__Read(slots, 4, typeof(A4));
            A5 a5 = (A5)Callbacks.__Read(slots, 5, typeof(A5));
            A6 a6 = (A6)Callbacks.__Read(slots, 6, typeof(A6));
            Callbacks.__Write(slots, typeof(R), (Object)f(a1, a2, a3, a4, a5, a6));
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + Callbacks.__Letter(typeof(A4)).ToString() + Callbacks.__Letter(typeof(A5)).ToString() + Callbacks.__Letter(typeof(A6)).ToString() + ">" + Callbacks.__Letter(typeof(R)).ToString());
    }

    public static Ptr GetFunctionPointerForDelegate<A1, A2, A3, A4, A5, A6>(Action<A1, A2, A3, A4, A5, A6> f)
    {
        return Callbacks.__Register(slots => {
            A1 a1 = (A1)Callbacks.__Read(slots, 1, typeof(A1));
            A2 a2 = (A2)Callbacks.__Read(slots, 2, typeof(A2));
            A3 a3 = (A3)Callbacks.__Read(slots, 3, typeof(A3));
            A4 a4 = (A4)Callbacks.__Read(slots, 4, typeof(A4));
            A5 a5 = (A5)Callbacks.__Read(slots, 5, typeof(A5));
            A6 a6 = (A6)Callbacks.__Read(slots, 6, typeof(A6));
            f(a1, a2, a3, a4, a5, a6);
        }, Callbacks.__Letter(typeof(A1)).ToString() + Callbacks.__Letter(typeof(A2)).ToString() + Callbacks.__Letter(typeof(A3)).ToString() + Callbacks.__Letter(typeof(A4)).ToString() + Callbacks.__Letter(typeof(A5)).ToString() + Callbacks.__Letter(typeof(A6)).ToString() + ">" + "v");
    }

}
