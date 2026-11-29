// An inline array: Byte buf[16] is a field that has 16 items in the object (a struct that is copied with the object).

/* EXPECT

16 1 7 9
8 8 20
copy 1 0
sizes 16 32 8
sum 140
mixed 3 100 6

*/

import System;

using System;
using System.Runtime;

struct Header
{
    public Int32 Id;
    public UInt8 Tag[16];
    public Int32 Tail;
}

class Holder
{
    public Int64 Values[4];
    public UInt16 Marks[8];
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Header h = new Header();
        h.Id = 3;
        h.Tail = 100;

        for (Int32 i = 0; i < h.Tag.Length; i++)
            h.Tag[i] = (UInt8)(i + 1);

        h.Tag[3] += 3;
        h.Tag[4]++;
        Console.WriteLine(h.Tag.Length + " " + h.Tag[0] + " " + h.Tag[3] + " " + h.Tag[8]);

        Holder holder = new Holder();
        holder.Values[3] = 8;
        holder.Marks[7] = 20;
        Console.WriteLine(holder.Values[3] + " " + holder.Values.Length * 2 + " " + holder.Marks[7]);

        // The array is a part of the struct: a copy of the struct has its own items.
        Header g = h;
        g.Tag[0] = 99;
        Console.WriteLine("copy " + h.Tag[0] + " " + (g.Tag[0] == 99? 0 : 1));

        Console.WriteLine("sizes " + NativeMemory.SizeOf<UInt8>() * 16 + " " + (NativeMemory.SizeOf<Header>() - 8) * 2 + " " + NativeMemory.SizeOf<Int64>());

        Int32 sum = 0;
        for (Int32 i = 0; i < h.Tag.Length; i++)
            sum += h.Tag[i];

        Console.WriteLine("sum " + sum);
        Console.WriteLine("mixed " + h.Id + " " + h.Tail + " " + h.Tag[4]);
    }
}
