// o is var v: the test is always true (null too), and v has the type of o.

/* EXPECT

var 1
var a
null kept
sum 10
struct 4

*/

import System;

using System;

struct Point { public Int32 X; }

class Program
{
    static Object Make() => "text";

    [EntryPoint]
    public static void Main()
    {
        Int32 n = 1;
        if (n is var a)
            Console.WriteLine("var " + a);

        String s = "a";
        if (s is var b)
            Console.WriteLine("var " + b);

        String missing = null;
        if (missing is var c)
            Console.WriteLine(c == null ? "null kept" : "no");

        if (Int32.Parse("4") + 6 is var total)
            Console.WriteLine("sum " + total);

        Point p = new Point();
        p.X = 4;
        if (p is var q)
            Console.WriteLine("struct " + q.X);
    }
}
