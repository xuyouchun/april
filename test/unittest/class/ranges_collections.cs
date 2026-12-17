// The languages ranges and collections together (the package modern has both): [..a] is a spread of a collection, a[1..3] a range of the items.

/* EXPECT

spread 4 3
range in spread 3 20 5
range as item 2

*/

import System;

using System;
using System.Collections;
using language modern;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        List<Int32> a = [1, 2, 3];
        List<Int32> b = [..a, 4];
        Int32[] arr = [..a];
        Console.WriteLine("spread " + b.Count + " " + arr.Length);

        Int32[] c = new Int32[] { 10, 20, 30, 40 };
        Int32[] d = [..c[1..3], 5];
        Console.WriteLine("range in spread " + d.Length + " " + d[0] + " " + d[2]);

        // A range as an item of a collection expression (a range that has no start is a spread: Range.EndAt(2) is ..2).
        List<Range> ranges = [Range.EndAt(2), (1..3)];
        Console.WriteLine("range as item " + ranges.Count);
    }
}
