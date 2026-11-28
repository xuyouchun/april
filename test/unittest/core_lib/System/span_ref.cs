// The indexer of Span<T> returns ref T: the item is read, assigned, changed (s[0] += 1, s[1]++) and passed by reference, in
// generic code too (a swap, a fill of a T that is a number, a string or a struct).

/* EXPECT

5 4 3 3 11
cba
3 1 9
77 78
5
42
*/

import System;
using System;

struct P { public Int32 X; public Int32 Y; }

class Algo
{
    public static Void Swap<T>(Span<T> s, Int32 i, Int32 j)
    {
        T t = s[i];
        s[i] = s[j];
        s[j] = t;
    }

    public static Void Reverse<T>(Span<T> s)
    {
        Int32 j = s.Length - 1;
        for (Int32 i = 0; i < j; i++)
        {
            Swap(s, i, j);
            j--;
        }
    }

    public static Void Fill<T>(Span<T> s, T v)
    {
        for (Int32 i = 0; i < s.Length; i++)
            s[i] = v;
    }

    public static Int32 CountEq<T>(Span<T> s, T v) where T : IComparable<T>
    {
        Int32 n = 0;
        for (Int32 i = 0; i < s.Length; i++)
            if (s[i].CompareTo(v) == 0) n++;
        return n;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] a = new Int32[] { 1, 2, 3, 4, 5 };
        Span<Int32> s = a;
        s[0] += 10;
        s[1]++;
        Algo.Reverse(s);
        Console.WriteLine(a[0] + " " + a[1] + " " + a[2] + " " + a[3] + " " + a[4]);

        String[] n = new String[] { "a", "b", "c" };
        Algo.Reverse<String>(new Span<String>(n));
        Console.WriteLine(n[0] + n[1] + n[2]);

        P[] ps = new P[3];
        ps[0].X = 1; ps[1].X = 2; ps[2].X = 3;
        Span<P> sp = ps;
        sp[0].Y = 9;
        Algo.Reverse(sp);
        Console.WriteLine(ps[0].X + " " + ps[2].X + " " + ps[2].Y);
        P q = new P(); q.X = 77; q.Y = 78;
        Algo.Fill(sp, q);
        Console.WriteLine(ps[1].X + " " + ps[1].Y);
        Algo.Fill(s, 5);
        Console.WriteLine(Algo.CountEq(s, 5));
        Span<Int32> sl = s.Slice(1, 2);
        sl[0] = 42;
        Console.WriteLine(a[1]);
    }
}
