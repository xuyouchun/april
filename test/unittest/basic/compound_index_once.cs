// The index of x[i++] += 1, x[i++]++ and x[F()] *= 2 is evaluated once: the value is read and written at the same item (arrays and indexers).

/* EXPECT

1
5 0
2 0
3 1
calls 1
6
1 7
2 3
x1
2

*/

import System;

using System;
using System.Collections;

class Program
{
    static Int32 calls = 0;
    static Int32 Pick() { calls++; return 2; }

    [EntryPoint]
    public static void Main()
    {
        Int32[] items = new Int32[4];
        Int32 i = 0;

        items[i++] += 5;
        Console.WriteLine(i);
        Console.WriteLine(items[0] + " " + items[1]);

        items[i++] <<= 2;
        Console.WriteLine(i + " " + items[1]);

        items[i++]++;
        Console.WriteLine(i + " " + items[2]);

        // A call as the index.
        items[3] = 3;
        items[Pick()] *= 6;
        Console.WriteLine("calls " + calls);
        Console.WriteLine(items[2]);

        // An indexer (a property with an index).
        List<Int32> list = new List<Int32>();
        list.Add(1); list.Add(2); list.Add(3);
        Int32 k = 0;
        list[k++] += 6;
        Console.WriteLine(k + " " + list[0]);

        k = 1;
        list[k++]--;
        Console.WriteLine(k + " " + list[2]);

        String[] texts = new String[2];
        texts[0] = "x";
        Int32 t = 0;
        texts[t++] += "1";
        Console.WriteLine(texts[0]);
        Console.WriteLine(t + 1);
    }
}
