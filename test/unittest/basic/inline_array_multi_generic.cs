// A multi-dimensional inline array in a generic type or method, with items that are references or structs.

/* EXPECT

xyTrue
x
2
bcTrue
9
5

*/

import System;

using System;
using System.Runtime;

class Board<T>
{
    public T cells[2][3];

    public Void Set(Int32 r, Int32 c, T value) { cells[r][c] = value; }
    public T Get(Int32 r, Int32 c) { return cells[r][c]; }

    public static T Corner(T a, T b)
    {
        T m[2][2];
        m[0][0] = a;
        m[1][1] = b;
        return m[1][1];
    }
}

struct Pixel
{
    public UInt8 R; public UInt8 G;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Board<String> b = new Board<String>();
        b.Set(1, 2, "x");
        b.Set(0, 0, "y");
        Console.WriteLine(b.Get(1, 2) + b.Get(0, 0) + (b.Get(1, 0) == null));
        GC.Collect();
        Console.WriteLine(b.Get(1, 2));
        Console.WriteLine(Board<Int64>.Corner(1L, 2L));

        String names[2][2] = { {"a", "b"}, {"c"} };
        GC.Collect();
        Console.WriteLine(names[0][1] + names[1][0] + (names[1][1] == null));

        Pixel px[2][2];
        px[1][0].G = 9;
        Console.WriteLine(px[1][0].G + px[0][0].R);

        Int32[] flat = { 1, 2, 3, 4, 5, 6 };
        Int32 q[2][3] = flat;
        Console.WriteLine(q[1][1]);
    }
}
