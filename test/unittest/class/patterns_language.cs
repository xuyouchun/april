// The language patterns: the forms that follow `is`: constants, not, and, or, comparisons, groups, a type and a pattern after it.

/* EXPECT

null
int
big 50
string
other
True
True
True
False
True
neg
zero
small
huge
True
False
True
1

*/

import System;

using System;
using language csharp; using language patterns;

class Program
{
    static String Kind(Object o)
    {
        if (o is null) return "null";
        if (o is not String and not Int32) return "other";
        if (o is Int32 n and > 10) return "big " + n;
        if (o is Int32) return "int";
        return "string";
    }

    static String Size(Int32 v)
    {
        if (v is < 0) return "neg";
        if (v is 0) return "zero";
        if (v is >= 1 and <= 9) return "small";
        return "huge";
    }

    // The value is tested once: the pattern keeps it.
    static Int32 calls = 0;
    static Int32 Next() { calls++; return 7; }

    [EntryPoint]
    public static void Main()
    {
        Object a = null, b = 5, c = 50, d = "x", e = 1.5;
        Console.WriteLine(Kind(a));
        Console.WriteLine(Kind(b));
        Console.WriteLine(Kind(c));
        Console.WriteLine(Kind(d));
        Console.WriteLine(Kind(e));

        Int32 x = 7;
        Console.WriteLine(x is > 5 and < 10);
        Console.WriteLine(x is 1 or 7 or 9);
        Console.WriteLine(x is not (1 or 2));
        Console.WriteLine(x is -3);
        Console.WriteLine(d is not null);

        Console.WriteLine(Size(-4));
        Console.WriteLine(Size(0));
        Console.WriteLine(Size(5));
        Console.WriteLine(Size(500));

        // not binds before and, and before or: 1 or (2 and 3) is true for 1.
        Int32 one = 1;
        Console.WriteLine(one is 1 or 2 and 3);
        Console.WriteLine(one is not 1 or 2 and 3);
        Console.WriteLine(Next() is > 5 and < 8);
        Console.WriteLine(calls);
    }
}
