// An inline array is passed to a Span<T> or a ReadOnlySpan<T> as it is (Sum(buf)): the span is on the items of the variable, not on a copy
// (the conversion takes the array by ref). A field, a member of a struct, a row of an array of more dimensions, and the member of the value
// of a call are the same; the exact type (Span or an array) is the one that is called when there are two.

/* EXPECT

10 4
9 9
18
2
4 4
15 6 3
100 1
9

*/

import System;

using System;

struct Header { public Int32 Id; public UInt8 Tag[4]; }

struct Packet { public Int32 Id; public Int32 Data[4]; }

class Holder { public Int32 Values[3] = { 5, 6, 7 }; }

class Program
{
    static Int32 Sum(Span<Int32> s) { Int32 t = 0; for (Int32 i = 0; i < s.Length; i++) t += s[i]; return t; }

    static Int32 Count(ReadOnlySpan<Int32> s) { return s.Length; }

    static Void Fill(Span<Int32> s, Int32 v) { for (Int32 i = 0; i < s.Length; i++) s[i] = v; }

    static Int32 Over(Span<Int32> s) { return 1; }

    static Int32 Over(Int32[] a) { return 2; }

    static Int32 Tags(Span<UInt8> s) { return s.Length; }

    static Int32 ViaRef(ref Header h) { return Tags(h.Tag); }

    static Packet Make() { Packet p = new Packet(); p.Data[0] = 5; p.Data[3] = 4; return p; }

    [EntryPoint]
    public static void Main()
    {
        Int32 buf[4] = { 1, 2, 3, 4 };
        Console.WriteLine(Sum(buf) + " " + Count(buf));
        Fill(buf, 9);
        Console.WriteLine(buf[0] + " " + buf[3]);

        Holder h = new Holder();
        Console.WriteLine(Sum(h.Values));
        Fill(h.Values, 2);
        Console.WriteLine(h.Values[1]);

        Header hd = new Header();
        hd.Tag[2] = 7;
        Console.WriteLine(Tags(hd.Tag) + " " + ViaRef(ref hd));

        Int32 grid[2][3] = { {1, 2, 3}, {4, 5, 6} };
        Console.WriteLine(Sum(grid[1]) + " " + Sum(grid[0]) + " " + Count(grid[1]));

        Span<Int32> sp = buf;
        sp[1] = 100;
        Console.WriteLine(buf[1] + " " + Over(buf));

        Console.WriteLine(Sum(Make().Data));
    }
}
