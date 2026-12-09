// The unsigned right shift >>> (and >>>=): the vacated bits are zeros whatever the sign. >> of a signed number keeps the sign. A type
// that has >>> stays usable in the generic angles: List<List<List<Int32>>>.

/* EXPECT

2147483644
-2
9223372036854775804
-2
3
2147483647
2147483644
2147483646 16 1
7
3

*/

import System;

using System;
using System.Collections;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 a = -8;
        Console.WriteLine(a >>> 1);
        Console.WriteLine(a >> 2);

        Int64 b = -8;
        Console.WriteLine(b >>> 1);
        Console.WriteLine((Int32)(b >> 2));

        UInt32 c = 12;
        Console.WriteLine(c >>> 2);

        Console.WriteLine(-1 >>> 1);

        Int32 d = -8;
        d >>>= 1;
        Console.WriteLine(d);

        Int32[] items = new Int32[2];
        items[0] = -4;
        items[1] = 64;
        Int32 i = 0;
        items[i] >>>= 1;
        i++;
        items[1] >>>= 2;
        Console.WriteLine(items[0] + " " + items[1] + " " + i);

        List<List<List<Int32>>> nested = new List<List<List<Int32>>>();
        nested.Add(new List<List<Int32>>());
        nested[0].Add(new List<Int32>());
        nested[0][0].Add(7);
        Console.WriteLine(nested[0][0][0]);

        Int8 e = -128;
        Console.WriteLine(e >>> 30);
    }
}
