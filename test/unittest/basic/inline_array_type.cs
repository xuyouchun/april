// Int32[4] is a type: it is the same everywhere (a variable, a parameter, a result, a generic argument, a typedef), and Int32 a[4] is the same
// as Int32[4] a. Int32[4] and Int32[6] are different types; the inline arrays derive from System.InlineArray.

/* EXPECT

19 10
Int32[4]
15
Int32[4][8] Int32[8]
10
True
Int32[4]
4
14
4
6 8 0 9 Int32[2][4]
3 4 0 b Int32[2][4]
6 2
7 7
True
Int32[3]
8
True

*/

import System;

using System;
using System.Collections;
using System.Runtime;
using System.Utilities;

typedef Row = Int32[8];

public struct Holder
{
    public Int32[4] Items;
    public Int32 Other[4];
}

public struct Defaults
{
    public Int32[2][3] Grid = { {1, 2, 3}, {4} };
    public String[2] Names = { "a", "b" };
    public Int32[4] Row[2];
}

public class Bag<T>
{
    public T[3] Slots;

    public T[3] Get() { return this.Slots; }
}

public class P
{
    static Int32[3] Make(Int32 a)
    {
        Int32 r[3];
        r[0] = a; r[1] = a * 2; r[2] = a * 3;
        return r;
    }

    static Int32 Sum(Int32[4] x)
    {
        Int32 s = 0;
        for (Int32 i = 0; i < x.Length; i++)
            s += x[i];

        return s;
    }

    static Int32 Last(Int32 x[3]) { return x[2]; }

    [EntryPoint]
    public static void Main()
    {
        Int32[4] a;
        Int32 b[4] = { 1, 2, 3, 4 };
        a = b;                                  // the same type
        a[0] = 10;
        Console.WriteLine(Sum(a) + " " + Sum(b));
        Console.WriteLine(a.GetType().Name);
        Int32[3] m = Make(5);
        Console.WriteLine(m[2]);

        Row r;
        r[7] = 3;
        Int32[4][8] g;
        Int32 h[4][8];
        h = g;
        Console.WriteLine(g.GetType().Name + " " + r.GetType().Name);
        Row[4] q;                               // Row[4] is Int32[4][8]
        g = q;

        List<Int32[4]> list = new List<Int32[4]>();
        list.Add(a);
        Console.WriteLine(list[0][0]);
        Object o = a;
        Console.WriteLine(o is InlineArray);
        Console.WriteLine(typeof(Int32[4]).Name);
        Int32[4] d = default(Int32[4]);
        Console.WriteLine(d.Length);

        Holder hh = new Holder();
        hh.Items = a;
        hh.Other = b;
        Console.WriteLine(hh.Items[0] + hh.Other[3]);
        Int32[] heap = new Int32[4];            // an array of the heap, as ever
        Console.WriteLine(heap.Length);

        Int32[2][3] grid = { {1, 2, 3}, {4, 5, 6} };
        Int32[3] part = { 7, 8 };
        Int32[4] two[2];
        two[1][3] = 9;
        Defaults df = new Defaults();
        Console.WriteLine(grid[1][2] + " " + part[1] + " " + part[2] + " " + two[1][3] + " " + two.GetType().Name);
        Console.WriteLine(df.Grid[0][2] + " " + df.Grid[1][0] + " " + df.Grid[1][1] + " " + df.Names[1] + " " + df.Row.GetType().Name);
        Int32[2][3] copy = grid;
        Console.WriteLine(copy.TotalLength + " " + copy.Rank);

        // The type of a generic param is the same as the one that is written with the type.
        Bag<Int32> bag = new Bag<Int32>();
        bag.Slots[1] = 7;
        Int32[3] fromBag = bag.Get();
        Console.WriteLine(fromBag[1] + " " + bag.Slots[1]);
        Console.WriteLine(Last(fromBag) == 0);
        Console.WriteLine(fromBag.GetType().Name);
        Console.WriteLine(Last(Make(4)) - 4);
        Object boxed = fromBag;
        Console.WriteLine(boxed is InlineArray);
    }
}
