// The language dynamic, phase 4: the patterns about a dynamic value (a dynamic value stays dynamic in `is var`, the tests about it are the operators and the
// members of a dynamic value: `d is > 3`, `d is { X: 5 }`, `case > 1:`), null as a dynamic value, the generic methods of Math (Max, Min, Clamp, Abs, Sign) with a
// dynamic argument, and Dynamic.CreateInstance (the constructor that fits the arguments).

/* EXPECT

relational True
and True
type pattern True
property pattern True
property pattern false False
big
gt1
p5
null
other
max 30
min 21
max double 30.5
abs double 2.5
abs int 7
sign -1
clamp 10
converted 22
sqrt True
create 21i
create string 0s

*/

import System;

using System;
using System.Runtime.Dynamic;
using language patterns;
using language dynamic;
using language csharp;

public class P
{
    public Int32 X = 5;
    public String Name = "p";
}

public class Foo
{
    public Int32 A;
    public String S;

    public Foo(Int32 a) { A = a; S = "i"; }
    public Foo(String s) { A = 0; S = s; }
}

public class Program
{
    static String Kind(dynamic d)
    {
        switch (d)
        {
            case Int32 n when n > 3: return "big";
            case P { X: 5 }: return "p5";
            case > 1: return "gt1";
            case null: return "null";
            default: return "other";
        }
    }

    [EntryPoint]
    public static void Main()
    {
        dynamic a = 5;
        dynamic b = new P();
        Console.WriteLine("relational " + (a is > 3));
        Console.WriteLine("and " + (a is > 3 and < 9));
        Console.WriteLine("type pattern " + (b is P { X: 5 }));
        Console.WriteLine("property pattern " + (b is { X: 5 }));
        Console.WriteLine("property pattern false " + (b is { X: 6 }));

        // The switch: the order of the labels matters (a relational label tests a number).
        Console.WriteLine(Kind(a));
        Console.WriteLine(Kind(2));
        Console.WriteLine(Kind(b));
        Console.WriteLine(Kind(null));
        Console.WriteLine(Kind("text"));

        // The generic methods of Math.
        dynamic d = 21;
        dynamic x = -2.5;
        dynamic n = -7;
        Console.WriteLine("max " + Math.Max(d, 30));
        Console.WriteLine("min " + Math.Min(d, 30));
        Console.WriteLine("max double " + Math.Max(d, 30.5));
        Console.WriteLine("abs double " + Math.Abs(x));
        Console.WriteLine("abs int " + Math.Abs(n));
        Console.WriteLine("sign " + Math.Sign(n));
        Console.WriteLine("clamp " + Math.Clamp(d, 0, 10));
        Int32 m = Math.Max(d, 5);
        Console.WriteLine("converted " + (m + 1));
        Console.WriteLine("sqrt " + (Math.Sqrt(d) > 4));

        // The constructor that fits the arguments.
        dynamic f = Dynamic.CreateInstance(typeof(Foo), d);
        Console.WriteLine("create " + f.A + f.S);
        dynamic g = Dynamic.CreateInstance(typeof(Foo), "s");
        Console.WriteLine("create string " + g.A + g.S);
    }
}
