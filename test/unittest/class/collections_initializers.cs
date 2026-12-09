// The language collections, the initializers of an object: [key] = value, Name = { A = 1, 2 }.

/* EXPECT

d 3 123
q 2 3 3 6 7
g 5 6 0
q2 9

*/

import System;

using System;
using language csharp; using language collections;
using System.Collections;

class P
{
    public Int32 X;
    public Int32 Y;
}

class Q
{
    public P Inner = new P();
    public List<Int32> L = new List<Int32>();
    public Dictionary<String, Int32> D = new Dictionary<String, Int32>();
    public P[] Ps = new P[2];
}

class Grid
{
    Int32[] __cells = new Int32[4];

    public Int32 this[Int32 row, Int32 col]
    {
        get { return __cells[row * 2 + col]; }
        set { __cells[row * 2 + col] = value; }
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // Index initializer.
        var d = new Dictionary<String, Int32> { ["a"] = 1, ["b"] = 2, { "c", 3 } };
        Console.WriteLine("d " + d.Count + " " + d["a"] + d["b"] + d["c"]);

        // Nested member initializer: the members of the member, and the items of a collection member.
        var q = new Q { Inner = { X = 2, Y = 3 }, L = { 4, 5, 6 }, D = { ["k"] = 7 } };
        Console.WriteLine("q " + q.Inner.X + " " + q.Inner.Y + " " + q.L.Count + " " + q.L[2] + " " + q.D["k"]);

        // An indexer that has two keys, and a nested one inside a nested one.
        var g = new Grid { [1, 0] = 5, [0, 1] = 6 };
        Console.WriteLine("g " + g[1, 0] + " " + g[0, 1] + " " + g[0, 0]);

        var q2 = new Q { Ps = { [0] = new P { X = 9 } } };
        Console.WriteLine("q2 " + q2.Ps[0].X);
    }
}
