// Named arguments: F(b: 1, a: 5). The arguments are put in the order of the params, the params that are skipped take their default values.

/* EXPECT

4
yx
1,2,3
10,5,5
7
a=1;b=9;c=3
ctor 1 2 9
over int 3
over text x
gen 4
ext 11
lam 6
inst 8
named-then-positional-order 1 2
params 3
0

*/

import System;

using System;
using System.Linq;

class Point
{
    public Int32 X;
    public Int32 Y;
    public Int32 Z;

    public Point(Int32 x, Int32 y, Int32 z = 9)
    {
        X = x;
        Y = y;
        Z = z;
    }
}

static class Ext
{
    public static Int32 Add(this Int32 self, Int32 amount, Int32 scale = 1) => (self + amount) * scale;
}

class Calc
{
    public Int32 Base = 2;

    public Int32 Mul(Int32 left, Int32 right) => Base * left * right;
}

class Program
{
    static Int32 Sub(Int32 a, Int32 b) => a - b;

    static String Join(String a, String b) => a + b;

    static String Three(Int32 a, Int32 b, Int32 c) => a + "," + b + "," + c;

    static String Defaults(Int32 a, Int32 b = 5, Int32 c = 6) => a + "," + b + "," + c;

    static Int32 Skip(Int32 a = 1, Int32 b = 2, Int32 c = 4) => a + b + c;

    static String Abc(Int32 a, Int32 b = 2, Int32 c = 3) => "a=" + a + ";b=" + b + ";c=" + c;

    static String Over(Int32 number) => "over int " + number;

    static String Over(String text) => "over text " + text;

    static T Pick<T>(T first, T second) => second;

    static Int32 Apply(Int32 value, Func<Int32, Int32> fn) => fn(value);

    static Int32 Count(String label, params Int32[] items) => items.Length;

    static Int32 Order(Int32 a, Int32 b)
    {
        return a * 10 + b;
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Sub(b: 1, a: 5));
        Console.WriteLine(Join(b: "x", a: "y"));

        // Three names in any order, and a positional one first.
        Console.WriteLine(Three(c: 3, a: 1, b: 2));
        Console.WriteLine(Defaults(10, c: 5));

        // Skipped params in the middle take their default values.
        Console.WriteLine(Skip(c: 1, a: 4, b: 2));
        Console.WriteLine(Abc(1, c: 3, b: 9));

        // A constructor.
        Point p = new Point(y: 2, x: 1);
        Console.WriteLine("ctor " + p.X + " " + p.Y + " " + p.Z);

        // Overloads: the names choose the method.
        Console.WriteLine(Over(number: 3));
        Console.WriteLine(Over(text: "x"));

        // A generic method.
        Console.WriteLine("gen " + Pick(second: 4, first: 3));

        // An extension method: the object is the first.
        Console.WriteLine("ext " + 5.Add(scale: 1, amount: 6));

        // A lambda as a named argument.
        Console.WriteLine("lam " + Apply(fn: x => x * 2, value: 3));

        // An instance method.
        Calc calc = new Calc();
        Console.WriteLine("inst " + calc.Mul(right: 4, left: 1));

        Console.WriteLine("named-then-positional-order " + (Order(a: 1, b: 2) == 12? "1 2" : "wrong"));

        Console.WriteLine("params " + Count("x", 1, 2, 3));
        Console.WriteLine(Skip(a: -1, b: -2, c: 3));
    }
}
