// A span over an inline array (a.AsSpan()) and over native memory (new Span<T>(pointer, length)): the items are read and written, the
// span is sliced, copied, sorted; foreach, ToArray, CopyTo, Fill and Clear of the inline array itself.

/* EXPECT

21 6 1
100 3 107
1 2 3 100
foreach 116
6 100
7 4
0
9 2 5 8 5
77 4
3 4 8

*/

import System;
using System;
using System.Collections;

struct P { public Int32 X; public Int32 Y; }

struct Frame
{
    public Int32 Id;
    public UInt8 Data[8];
}

class Program
{
    static Int32 Total(Span<Int32> s)
    {
        Int32 t = 0;
        for (Int32 i = 0; i < s.Length; i++)
            t += s[i];

        return t;
    }

    [EntryPoint]
    public static void Main()
    {
        Int32 a[6];
        Span<Int32> s = a.AsSpan();
        for (Int32 i = 0; i < s.Length; i++)
            s[i] = 6 - i;

        Console.WriteLine(Total(s) + " " + a[0] + " " + a[5]);

        Span<Int32> mid = s.Slice(1, 3);
        mid[0] = 100;
        Console.WriteLine(a[1] + " " + mid.Length + " " + Total(mid));

        Algorithms.Sort(s);
        Console.WriteLine(a[0] + " " + a[1] + " " + a[2] + " " + a[5]);

        Int32 sum = 0;
        foreach (Int32 v in a)
            sum += v;
        Console.WriteLine("foreach " + sum);

        Int32[] copy = a.ToArray();
        Console.WriteLine(copy.Length + " " + copy[5]);

        Int32 other[6];
        a.CopyTo(other.AsSpan());
        other.Fill(7);
        Console.WriteLine(other[3] + " " + a[3]);
        other.Clear();
        Console.WriteLine(other[3]);

        Frame f = new Frame();
        f.Id = 9;
        Span<UInt8> bytes = f.Data.AsSpan();
        bytes.Fill(2);
        bytes[7] = 5;
        UInt8[] arr = new UInt8[8];
        bytes.CopyTo(new Span<UInt8>(arr));
        ReadOnlySpan<UInt8> ro = f.Data.AsSpan();
        Console.WriteLine(f.Id + " " + f.Data[0] + " " + arr[7] + " " + ro.Length + " " + ro[7]);

        // A native memory
        Ptr<Int64> mem = System.Runtime.NativeMemory.Alloc<Int64>(4);
        Span<Int64> ns = new Span<Int64>(mem.ToPtr(), 4);
        ns[2] = 77;
        Console.WriteLine(mem[2] + " " + ns.Length);
        System.Runtime.NativeMemory.Free(mem);

        P ps[3];
        Span<P> pspan = ps.AsSpan();
        P one = new P();
        one.X = 3; one.Y = 4;
        pspan[1] = one;
        pspan.Slice(1)[1].X = 8;
        Console.WriteLine(ps[1].X + " " + ps[1].Y + " " + ps[2].X);
    }
}
