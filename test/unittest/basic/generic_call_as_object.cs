// The value of a generic param that a call returns, taken as an object: "v" + Make<T>(x), Object o = Make<T>(x), Take(Make<T>(x)).

/* EXPECT

v5 vs v1.5 vfoo
7 t 2.5
[8][u][foo]
4n

*/

import System;

using System;

struct P { public Int32 X; public String Name; }
class Foo : IStringable { public String ToString() => "foo"; }

class Program
{
    static T Make<T>(T v) { return v; }
    static String Show<T>(T v) { return "v" + Make<T>(v); }
    static Object Box<T>(T v) { Object o = Make<T>(v); return o; }
    static String Take(Object o) { return "[" + o + "]"; }
    static String Pass<T>(T v) { return Take(Make<T>(v)); }

    [EntryPoint]
    public static void Main()
    {
        P p = new P(); p.X = 4; p.Name = "n";
        Console.WriteLine(Show<Int32>(5) + " " + Show<String>("s") + " " + Show<Double>(1.5) + " " + Show<Foo>(new Foo()));
        Console.WriteLine(Box<Int32>(7) + " " + Box<String>("t") + " " + Box<Double>(2.5));
        Console.WriteLine(Pass<Int32>(8) + Pass<String>("u") + Pass<Foo>(new Foo()));
        P q = (P)Box<P>(p);
        Console.WriteLine(q.X + q.Name);
    }
}
