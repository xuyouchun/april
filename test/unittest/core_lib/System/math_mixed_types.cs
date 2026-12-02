// Math.Max / Math.Min of values of different types: the type is the one that the others convert to (as in C#).

/* EXPECT

2.5 2.5 5000000000 0 7 4 2.5
NaN NaN 9 9

*/

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Double x = 2.5; Int64 big = 5000000000; Single f = 1.5f; Int32 i = 3;
        Console.WriteLine(Math.Max(1, x) + " " + Math.Min(i, x) + " " + Math.Max(i, big) + " " + Math.Min(0, f) + " " + Math.Max(i, 7) + " " + Math.Max(x, 4.0) + " " + Math.Max(f, x));
        Console.WriteLine(Math.Max(Double.NaN, 1) + " " + Math.Min(2, Double.NaN) + " " + Math.Max<Int32>(4, 9) + " " + Math.Max((UInt8)3, (UInt8)9));
    }
}
