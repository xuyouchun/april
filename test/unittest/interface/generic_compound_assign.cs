// Compound assignment (+=, -=, *=, ++, --) of values of a generic param: a local, a param, an array item, a field; the value of it is used or not.

/* EXPECT

3
30
3
6
19 14
6
5 10

*/

import System;
using System;
using System.Numerics;

class Box<T> where T : INumberBase<T>
{
    public T Value;
    public T Add(T y) { Value += y; return Value; }
}

class P
{
    static T A<T>(T[] a) where T : INumberBase<T> { T s = a[1]; s += a[0]; return s; }
    static T B<T>(T x, T y) where T : INumberBase<T> { x += y; x -= y; x *= y; return x; }
    static T C<T>(T[] a) where T : INumberBase<T> { a[1] += a[0]; return a[1]; }
    static T D<T>(T[] a) where T : INumberBase<T> { T s = a[1]; T r = (s += a[0]); return r + s; }
    static T F<T>(T[] a) where T : INumberBase<T> { T s = T.Zero; for (Int32 i = 0; i < a.Length; i++) s += a[i] * a[i]; return s; }
    static T G<T>(T a) where T : INumberBase<T> { T s = a; s++; ++s; s--; return s; }

    [EntryPoint]
    public static void Main()
    {
        Double[] a = new Double[] { 1, 2, 3 };
        Console.WriteLine(A<Double>(a));
        Console.WriteLine(B<Double>(5, 6));
        Console.WriteLine(C<Double>(a));
        Console.WriteLine(D<Double>(new Double[] { 1, 2 }));
        Console.WriteLine(F<Double>(a) + " " + F<Int32>(new Int32[] { 1, 2, 3 }));
        Console.WriteLine(G<Double>(5));
        Box<Double> b = new Box<Double>();
        b.Value = 1;
        Console.WriteLine(b.Add(4) + " " + b.Add(5));
    }
}
