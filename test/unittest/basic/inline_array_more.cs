// Inline arrays: items that are structs, a constant length, a local variable (zero each time it is defined), a ref to an item, a
// variable that a lambda uses, the check of the index, a struct that has an array is copied by value.

/* EXPECT

3 30 300 2.5 3
330 0
77
5 5
6
range
1 0 4 9 2
56 84
1
1
1

*/

import System;

using System;

struct P { public Int32 X; public Int32 Y; }

struct Box { public Int32 Id; public P Items[3]; public Double D[2]; }

class Program
{
    const Int32 N = 5;

    static Box Make(Int32 id)
    {
        Box b = new Box();
        b.Id = id;
        b.Items[1].X = id * 10;
        b.Items[2].Y = id * 100;
        b.D[1] = 2.5;
        return b;
    }

    static Int32 Total(Box b)
    {
        b.Items[0].X = 1000;   // a copy
        return b.Items[1].X + b.Items[2].Y;
    }

    static Int32 Sum(Int32 n)
    {
        Int32 buf[8];
        for (Int32 i = 0; i < buf.Length; i++)
            buf[i] = i * n;

        Int32 total = 0;
        for (Int32 i = 0; i < 8; i++)
            total += buf[i];

        return total;
    }

    [EntryPoint]
    public static void Main()
    {
        Box b = Make(3);
        Console.WriteLine(b.Id + " " + b.Items[1].X + " " + b.Items[2].Y + " " + b.D[1] + " " + b.Items.Length);
        Console.WriteLine(Total(b) + " " + b.Items[0].X);

        ref P r = ref b.Items[1];
        r.Y = 77;
        Console.WriteLine(b.Items[1].Y);

        Int32 local[N];
        local[N - 1] = 5;
        Console.WriteLine(local[4] + " " + local.Length);

        Func<Int32> f = () => local[4] + 1;
        Console.WriteLine(f());

        try
        {
            Int32 idx = 5;
            local[idx] = 1;
        }
        catch (OutOfRangeException)
        {
            Console.WriteLine("range");
        }

        UInt8 raw[4], other[2];
        raw[0] = 1;
        raw[3] = 4;
        other[1] = 9;
        Console.WriteLine(raw[0] + " " + raw[1] + " " + raw[3] + " " + other[1] + " " + other.Length);
        Console.WriteLine(Sum(2) + " " + Sum(3));
        for (Int32 k = 0; k < 3; k++)
        {
            Int32 fresh[2];
            fresh[0]++;
            Console.WriteLine(fresh[0]);
        }
    }
}
