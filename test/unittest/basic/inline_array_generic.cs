// Inline arrays in generic types and generic methods: the items are of the param (T Slots[4]), or of another type; the struct that
// is made has the params of the type and of the method.

/* EXPECT

42 4 11
one True
9 nine
7 r2
3 s 6
11

*/

import System;
using System;

struct P { public Int32 X; public String Name; }

class Bag<T>
{
    public T Slots[4];
    public Int32 Count[2] = { 5, 6 };

    public Void Put(Int32 i, T v) { Slots[i] = v; }
    public T Get(Int32 i) { return Slots[i]; }
    public Int32 Total() { return Count[0] + Count[1]; }
}

class Pair<A, B>
{
    public A Left[2];
    public B Right[3];
}

class Program
{
    static T First<T>(T a, T b)
    {
        T buf[2];
        buf[0] = a;
        buf[1] = b;
        return buf[0];
    }

    static Int32 Sum<T>(T x, Int32 n)
    {
        Int32 acc[3];
        for (Int32 i = 0; i < 3; i++) acc[i] = i * n;
        return acc[0] + acc[1] + acc[2];
    }

    [EntryPoint]
    public static void Main()
    {
        Bag<Int32> a = new Bag<Int32>();
        a.Put(2, 42);
        Console.WriteLine(a.Get(2) + " " + a.Slots.Length + " " + a.Total());

        Bag<String> b = new Bag<String>();
        b.Put(1, "one");
        GC.Collect();
        Console.WriteLine(b.Get(1) + " " + (b.Get(0) == null));

        Bag<P> c = new Bag<P>();
        P p = new P(); p.X = 9; p.Name = "nine";
        c.Put(3, p);
        GC.Collect();
        Console.WriteLine(c.Get(3).X + " " + c.Get(3).Name);

        Pair<Int32, String> pr = new Pair<Int32, String>();
        pr.Left[1] = 7; pr.Right[2] = "r2";
        Console.WriteLine(pr.Left[1] + " " + pr.Right[2]);

        Console.WriteLine(First<Int32>(3, 4) + " " + First<String>("s", "t") + " " + Sum<Double>(1.5, 2));
        Span<Int32> sp = a.Slots.AsSpan();
        sp[0] = 11;
        Console.WriteLine(a.Slots[0]);
    }
}
