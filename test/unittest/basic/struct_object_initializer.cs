// An object initializer on a struct: new P { X = 1 } makes the struct in a temp variable, sets its members, and copies it to the destination.

/* EXPECT

3 4 7
12
9
5

*/

import System;

using System;

struct P { public Int32 X; public Int32 Y; }

struct Q
{
    public Int32 A; public Int32 B;
    public Q(Int32 a) { this.A = a; this.B = 0; }
}

class Holder { public P Value; }

class Program
{
    static Int32 Sum(P p) => p.X + p.Y;

    [EntryPoint]
    public static void Main()
    {
        P p = new P { X = 3, Y = 4 };
        Console.WriteLine(p.X + " " + p.Y + " " + (p.X + p.Y));

        Q q = new Q(10) { B = 2 };
        Console.WriteLine(q.A + q.B);

        Console.WriteLine(Sum(new P { X = 4, Y = 5 }));

        Holder h = new Holder { Value = new P { X = 5 } };
        Console.WriteLine(h.Value.X);
    }
}
