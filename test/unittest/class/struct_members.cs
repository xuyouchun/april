// A struct can have a parameterless constructor (new S() runs it, after the initial values of the fields), and readonly members.

/* EXPECT

6 7
5 0
0 5
3 4
1
True

*/

import System;

using System;
using language csharp;

struct P
{
    public Int32 X = 5;
    public Int32 Y;

    public P() { X = 6; Y = 7; }

    public P(Int32 x, Int32 y) { X = x; Y = y; }
}

struct Q
{
    public Int32 A = 5;
    public Int32 B;
}

struct R
{
    public Int32 X;
    public R(Int32 x) { X = x; }

    public readonly Int32 Twice() { return X * 2; }
    public readonly Int32 Half { get { return X / 2; } }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var p = new P();
        Console.WriteLine(p.X + " " + p.Y);

        var q = new Q();
        Console.WriteLine(q.A + " " + q.B);

        // default does not run the constructor.
        P d = default(P);
        Console.WriteLine(d.X + " " + (d.Y == 0? 5 : 0));

        var w = new P(3, 4);
        Console.WriteLine(w.X + " " + w.Y);

        var r = new R(2);
        Console.WriteLine(r.Twice() - r.Half - 2);
        Console.WriteLine(r.Twice() == 4);
    }
}
