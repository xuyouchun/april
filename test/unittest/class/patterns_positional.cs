// The language patterns, positional patterns: (1, 2), Point(x, y), the tuple switch.

/* EXPECT

pair
origin
x-axis
other
7
True
False
3
nope
True
False
tuple-1
tuple-2
tuple-other
12

*/

import System;

using System;
using language csharp; using language patterns;

class Point
{
    public Int32 X;
    public Int32 Y;

    public Point(Int32 x, Int32 y) { X = x; Y = y; }

    public void Deconstruct(out Int32 x, out Int32 y) { x = X; y = Y; }
}

class Program
{
    static String Describe(Point p)
    {
        return p switch
        {
            Point(0, 0) => "origin",
            Point(_, 0) => "x-axis",
            _ => "other",
        };
    }

    static String Pair(Int32 a, Int32 b)
    {
        return (a, b) switch
        {
            (1, 2) => "tuple-1",
            (> 5, _) => "tuple-2",
            _ => "tuple-other",
        };
    }

    [EntryPoint]
    public static void Main()
    {
        // A tuple.
        var t = (1, "a");
        if (t is (1, "a"))
            Console.WriteLine("pair");

        // A type that has Deconstruct.
        Console.WriteLine(Describe(new Point(0, 0)));
        Console.WriteLine(Describe(new Point(4, 0)));
        Console.WriteLine(Describe(new Point(4, 5)));

        // The variables, the nested patterns.
        Point q = new Point(7, 8);
        if (q is Point(var x, > 5))
            Console.WriteLine(x);

        Console.WriteLine(q is (7, 8));
        Console.WriteLine(q is (7, 9));

        // The tuple that has names.
        (Int32 A, Int32 B) named = (1, 2);
        if (named is (var a, var b))
            Console.WriteLine(a + b);

        Point none = null;
        Console.WriteLine(none is (1, 2) ? "yes" : "nope");

        // A tuple of tuples.
        var nested = ((1, 2), 3);
        Console.WriteLine(nested is ((1, 2), 3));
        Console.WriteLine(nested is ((1, 3), 3));

        // The tuple switch.
        Console.WriteLine(Pair(1, 2));
        Console.WriteLine(Pair(9, 0));
        Console.WriteLine(Pair(2, 2));

        // The designation, a guard.
        String s = q switch
        {
            Point(var l, var r) pt when l + r > 10 => (pt.X * 2 - 2).ToString(),
            _ => "small",
        };
        Console.WriteLine(s);
    }
}
