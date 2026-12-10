// params ReadOnlySpan<T>, params Span<T>, params List<T>: the arguments are the items of a collection; an array or a span is the normal form.

/* EXPECT

3
0
2
2
10
3
2
3
0

*/

import System;

using System;
using System.Collections;
using language csharp;

class Program
{
    static Int32 Count(params ReadOnlySpan<Int32> xs) { return xs.Length; }
    static Int32 CountQ(Int32 a, params ReadOnlySpan<Int32> xs) { return a + xs.Length; }
    static Int32 CountG<T>(params ReadOnlySpan<T> xs) { return xs.Length; }
    static Int32 CountS(params Span<Int32> xs) { return xs.Length; }
    static Int32 CountL(params List<Int32> xs) { return xs.Count; }
    static Int32 CountA<T>(params T[] xs) { return xs.Length; }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Count(1, 2, 3));
        Console.WriteLine(Count());

        Int32[] a = new Int32[2];
        Console.WriteLine(Count(a));

        ReadOnlySpan<Int32> s = a;
        Console.WriteLine(Count(s));

        Console.WriteLine(CountQ(10));
        Console.WriteLine(CountG(1, 2, 3));
        Console.WriteLine(CountS(4, 5));
        Console.WriteLine(CountA(1, 2, 3));
        Console.WriteLine(CountA<Int32>());
    }
}
