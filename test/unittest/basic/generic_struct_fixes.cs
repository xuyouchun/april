// A generic struct: this is copied to a variable, it is the type of a generic param that has a static abstract operator; the element of a
// getter that returns ref T is converted to a float.

/* EXPECT

77
77
7
7
1000 1000 5
1000

*/

import System;

using System;

public struct W<Int32 N> where N >= 1 and N <= 100
{
    public UInt64 L[(N + 63) / 64];
    public UInt64 A() { W<N> c = this; return c.L[0]; }
    public W<N> Copy() { W<N> c = this; return c; }
}

public struct Num<T> : Numerics.IAdditionOperators<Num<T>, Num<T>, Num<T>>
{
    public Int32 V;
    public static Num<T> operator +(Num<T> a, Num<T> b) { Num<T> r; r.V = a.V + b.V; return r; }
}

public struct Wide<Int32 N> : Numerics.IAdditionOperators<Wide<N>, Wide<N>, Wide<N>>
{
    public Int32 V;
    public static Wide<N> operator +(Wide<N> a, Wide<N> b) { Wide<N> r; r.V = a.V + b.V; return r; }
}

public struct Holder { public UInt64 L[2]; public Int32 I[2]; }

class Program
{
    static T Add3<T>(T a, T b, T c) where T : Numerics.IAdditionOperators<T, T, T> { return a + b + c; }

    [EntryPoint]
    public static void Main()
    {
        W<24> w; w.L[0] = 77;
        Console.WriteLine(w.A());
        Console.WriteLine(w.Copy().L[0]);

        Num<Int32> a; a.V = 1; Num<Int32> b; b.V = 2; Num<Int32> c; c.V = 4;
        Console.WriteLine(Add3<Num<Int32>>(a, b, c).V);

        Wide<3> x; x.V = 1; Wide<3> y; y.V = 2; Wide<3> z; z.V = 4;
        Console.WriteLine(Add3<Wide<3>>(x, y, z).V);

        Holder h; h.L[0] = 1000; h.I[0] = 5;
        UInt64[] arr = new UInt64[1]; arr[0] = 1000;
        Span<UInt64> sp = new Span<UInt64>(arr);
        Console.WriteLine((Double)h.L[0] + " " + (Double)sp[0] + " " + (Double)h.I[0]);
        Console.WriteLine((Single)h.L[0]);
    }
}
