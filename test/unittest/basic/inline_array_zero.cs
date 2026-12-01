// An inline array of the length 0 (Int32 a[0]) has no size: a field of it is not in the object, the items of an array of them are at the same place.

/* EXPECT

0 8 0 0
7 9 0
123456789012 0 1
3 0
range
too many
9
2 0 0 2
Int32[0] Int32[2][0]5

*/

import System;
using System;
using System.Runtime;
using System.Utilities;

public struct Mid
{
    public Int32 A;
    public Int32 Empty[0];
    public Int32 B;
}

public class Holder
{
    public UInt8 Tag;
    public String Names[0];
    public Int64 Value;
}

public class P
{
    static Int32 Sum(Span<Int32> s) { Int32 t = 0; for (Int32 i = 0; i < s.Length; i++) t += s[i]; return t; }

    [EntryPoint]
    public static void Main()
    {
        Int32 a[0];
        Console.WriteLine(a.Length + " " + NativeMemory.SizeOf<Mid>() + " " + a.AsSpan().Length + " " + Sum(a));

        Mid m = new Mid();
        m.A = 7; m.B = 9;
        Mid m2 = m;
        Console.WriteLine(m2.A + " " + m2.B + " " + m2.Empty.Length);

        Holder h = new Holder();
        h.Tag = 1; h.Value = 123456789012;
        Console.WriteLine(h.Value + " " + h.Names.Length + " " + h.Tag);

        typedef Empty = Int32[0];
        Empty[] arr3 = new Empty[3];
        Console.WriteLine(arr3.Length + " " + arr3[2].Length);

        foreach (Int32 v in a) Console.WriteLine("never");
        try { a[0] = 1; } catch (OutOfRangeException e) { Console.WriteLine("range"); }

        Int32 b[0] = { };
        try { Int32 c[0] = { 1 }; } catch (OutOfRangeException e) { Console.WriteLine("too many"); }

        Object o = m;
        Mid m3 = (Mid)o;
        Console.WriteLine(m3.B);

        Int32[2][0] rows;
        Console.WriteLine(rows.Length + " " + rows[1].Length + " " + rows.TotalLength + " " + rows.Rank);
        Int32 z = 5;
        Console.WriteLine(a.GetType().Name + " " + rows.GetType().Name + z);
    }
}
