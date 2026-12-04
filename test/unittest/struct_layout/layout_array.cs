// A struct that has a layout in arrays (the items are as far as its size), as an argument and a return value, and in a class.

/* EXPECT

8 8
1 2 3 4
24
7 8 9
7 11

*/

import System;

using System;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
struct Pair
{
    public Int8 A;
    public Int32 B;
}

[StructLayout(LayoutKind.Sequential)]
struct Item
{
    public Int8 Kind;
    public Int64 Value;
    public Int16 Count;
}

[StructLayout(LayoutKind.Explicit, Size = 12)]
struct Cell
{
    [FieldOffset(0)] public Int32 X;
    [FieldOffset(4)] public Int32 Y;
}

class Holder
{
    public Int32 Id;
    public Pair P;
    public Int8 Tail;
}

class Program
{
    static Pair Make(Int8 a, Int32 b)
    {
        Pair p = new Pair();
        p.A = a;
        p.B = b;
        return p;
    }

    static Int32 Total(Pair p) => p.A + p.B;

    [EntryPoint]
    public static void Main()
    {
        Pair[] pairs = new Pair[3];
        pairs[0] = Make(1, 2);
        pairs[1] = Make(3, 4);
        pairs[2] = Make(5, 6);

        Ptr p = Ptr.AddressOf<Pair>(pairs);
        Console.WriteLine(Marshal.SizeOf<Pair>() + " " + (Ptr.AddressOf<Pair>(pairs, 1) - p));
        Console.WriteLine(Marshal.ReadByte(p, 0) + " " + Marshal.ReadInt32(p, 4) + " " + Marshal.ReadByte(p, 8) + " " + Marshal.ReadInt32(p, 12));

        Item[] items = new Item[2];
        items[1].Kind = 7;
        items[1].Value = 8;
        items[1].Count = 9;
        Ptr q = Ptr.AddressOf<Item>(items);
        Console.WriteLine(Marshal.SizeOf<Item>());
        Console.WriteLine(Marshal.ReadByte(q, 24) + " " + Marshal.ReadInt64(q, 32) + " " + Marshal.ReadInt16(q, 40));

        Holder h = new Holder();
        h.P = Make(3, 4);
        h.Tail = 1;
        Cell[] cells = new Cell[2];
        cells[1].X = 5;
        cells[1].Y = 6;
        Console.WriteLine(Total(h.P) + " " + (Marshal.SizeOf<Cell>() - 1));
    }
}
