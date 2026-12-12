// A struct that has no [StructLayout] is aligned (as a field of another struct) as the fields that are aligned most in it, not as its size: a struct of two
// Int32 is aligned to 4, not to 8. The size of a struct is rounded up to its alignment, so the items of an array of it are all aligned.

/* EXPECT

sizes 12 12 4 6 16 16 12 4
array 7 8 9 10 11 12
tri 16
pad 8 10
seq 12 6
ref 1 2 3 text

*/

import System;

using System;
using System.Runtime;
using System.Runtime.InteropServices;

struct In { public Int32 A; public Int32 B; }
struct Out { public In I; public Int8 T; }
struct Out2 { public Int32 I; public Int32 J; public Int8 T; }
struct Small { public Int16 A; public Int8 B; }
struct SmallOut { public Int8 X; public Small S; }
struct Deep { public Out O; public Int8 Z; }
struct Big { public Int64 L; public Int8 T; }
struct Gen<T> { public T A; public Int8 B; }
struct Odd { public UInt8 A[5]; public Int16 N; }
struct OddOut { public Odd O; public Int8 Z; }
struct Tri { public Int64 L; public In I; }
[StructLayout(LayoutKind.Sequential)]
struct Seq { public Int8 A; public In I; }
[StructLayout(LayoutKind.Sequential)]
struct SeqSmall { public Int8 A; public Small S; }
struct WithRef { public Int8 X; public In I; public String S; }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("sizes " + NativeMemory.SizeOf<Out>() + " " + NativeMemory.SizeOf<Out2>() + " " + NativeMemory.SizeOf<Small>() + " "
            + NativeMemory.SizeOf<SmallOut>() + " " + NativeMemory.SizeOf<Deep>() + " " + NativeMemory.SizeOf<Big>() + " " + NativeMemory.SizeOf<Gen<In>>()
            + " " + NativeMemory.SizeOf<Gen<Int16>>());

        // The items of an array of them are aligned and independent.
        Out[] items = new Out[3];
        for (Int32 i = 0; i < 3; i++)
        {
            items[i].I.A = 7 + i * 2;
            items[i].I.B = 8 + i * 2;
            items[i].T = (Int8)i;
        }

        Console.WriteLine("array " + items[0].I.A + " " + items[0].I.B + " " + items[1].I.A + " " + items[1].I.B + " " + items[2].I.A + " " + items[2].I.B);

        Console.WriteLine("tri " + NativeMemory.SizeOf<Tri>());
        Console.WriteLine("pad " + NativeMemory.SizeOf<Odd>() + " " + NativeMemory.SizeOf<OddOut>());
        Console.WriteLine("seq " + NativeMemory.SizeOf<Seq>() + " " + NativeMemory.SizeOf<SeqSmall>());

        WithRef w = new WithRef();
        w.X = 1;
        w.I.A = 2;
        w.I.B = 3;
        w.S = "text";
        Console.WriteLine("ref " + w.X + " " + w.I.A + " " + w.I.B + " " + w.S);
    }
}
