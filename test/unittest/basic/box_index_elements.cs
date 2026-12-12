// A number that is an item of an array, of a span or of an inline array is boxed when it is taken as an Object: Object o = a[0], a[0].GetType().

/* EXPECT

5 Int32
6 Int32
9 Int32
x03
Hello, World! - Int32
Hello, World! - Double

*/

import System; using language literals;

using System;
using System.Utilities;
using System.Reflection;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] a = new Int32[2];
        a[0] = 5;
        Object o = a[0];
        Console.WriteLine(o + " " + a[0].GetType());

        Int32 b[2];
        b[1] = 6;
        Object p = b[1];
        Console.WriteLine(p + " " + b[1].GetType());

        Span<Int32> s = new Span<Int32>(new Int32[2]);
        s[0] = 9;
        Object q = s[0];
        Console.WriteLine(q + " " + s[0].GetType());

        Console.WriteLine("x" + (Object)a[1] + (a[1] + 3));
        Int32 c[10];
        Double d[2];
        Console.WriteLine($"Hello, World! - {c[0].GetType()}");
        Console.WriteLine($"Hello, World! - {d[1].GetType()}");
    }
}
