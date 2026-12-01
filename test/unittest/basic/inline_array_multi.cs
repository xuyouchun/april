// A multi-dimensional inline array: Int32 m[4][8] is 4 rows of 8 items, one block of memory, row after row.

/* EXPECT

25
4 8 2 32 8
128
99
3 4 0 0
1 0 0 5 6
32 99
2 3 4
12
6 3 8
77
3
3
Int32[4][8]
Int32[2][3][4]
Int32[5]
Int32[8]
5 0
1 2 3 0
5 0 6
77 21 91
32
True

*/

import System;

using System;
using System.Utilities;
using System.Runtime;

class Grid
{
    public Int32 cells[3][4];
    public UInt8 tiny[2][2][2] = { { {1, 2}, {3, 4} }, { {5, 6}, {7, 8} } };

    public Int32 Sum()
    {
        Int32 s = 0;
        for (Int32 i = 0; i < 3; i++)
            for (Int32 j = 0; j < 4; j++)
                s += cells[i][j];
        return s;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 m[4][8];
        for (Int32 i = 0; i < 4; i++)
            for (Int32 j = 0; j < 8; j++)
                m[i][j] = i * 10 + j;

        Console.WriteLine(m[2][5]);
        Console.WriteLine(m.Length + " " + m[0].Length + " " + m.Rank + " " + m.TotalLength + " " + m.GetLength(1));
        Console.WriteLine(NativeMemory.SizeOf<Int32>() * m.TotalLength);

        // A row or an item is a ref: it is changed in place.
        ref Int32 r = ref m[3][7];
        r = 99;
        Console.WriteLine(m[3][7]);

        // The items that are not given are zero.
        Int32 n[2][3] = { {1, 2, 3}, {4} };
        Console.WriteLine(n[0][2] + " " + n[1][0] + " " + n[1][1] + " " + n[1][2]);

        Int32 p[3][2] = { {1}, {}, {5, 6} };
        Console.WriteLine(p[0][0] + " " + p[0][1] + " " + p[1][0] + " " + p[2][0] + " " + p[2][1]);

        // The block of the rows is a span of all the items.
        Span<Int32> flat = m.AsFlatSpan<Int32>();
        Console.WriteLine(flat.Length + " " + flat[8 * 3 + 7]);

        Int32[3][] jag = n.ToArray();
        Console.WriteLine(jag.Length + " " + jag[1].Length + " " + jag[1][0]);

        Grid g = new Grid();
        g.cells[1][2] = 5;
        g.cells[2][3] = 7;
        Console.WriteLine(g.Sum());
        Console.WriteLine(g.tiny[1][0][1] + " " + g.tiny[0][1][0] + " " + g.tiny[1][1][1]);

        Span<Int32> row = m[1].AsSpan();
        row[0] = 77;
        Console.WriteLine(m[1][0]);

        foreach (var rr in n)
            Console.WriteLine(rr.Length);

        // The name of the type has the lengths in the order of the declaration.
        Int32 a[4][8];
        Int32 b[2][3][4];
        Int32 c[5];
        Console.WriteLine(a.GetType());
        Console.WriteLine(b.GetType());
        Console.WriteLine(c.GetType());
        Console.WriteLine(a[0].GetType());

        // Conversions: an array of arrays (the rows), and an array of the items one after the other.
        Int32[][] rows = { new Int32[] { 1, 2 }, new Int32[] { 3 } };
        Int32 fromRows[2][2] = rows;
        Console.WriteLine(fromRows[0][1] + fromRows[1][0] + " " + fromRows[1][1]);

        Int32[] items = { 1, 2, 3 };
        Int32 fromItems[2][3] = items;
        Console.WriteLine(fromItems[0][0] + " " + fromItems[0][1] + " " + fromItems[0][2] + " " + fromItems[1][0]);

        Int32 lens[2][2];
        lens[1][1] = 6;
        lens[1][0] = 5;
        Console.WriteLine(lens[1][0] + " " + lens[0][0] + " " + lens[1][1]);

        Int32[] copy = m.ToFlatArray<Int32>();
        Console.WriteLine(copy[8] + " " + copy[17] + " " + copy[31] / 33 * 3 + 1);
        Console.WriteLine(copy.Length);
        Console.WriteLine(copy[0] == 0 && copy.Length == 32);
    }
}
