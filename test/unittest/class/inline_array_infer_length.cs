// An inline array whose length is the count of its initializer (Int32 arr[] = { 1, 2, 3 }), and one that is the source of a query, of foreach and of LINQ.

/* EXPECT

5
9
9
3
4

*/

import System;

using System;
using System.Linq;
using language linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 arr[] = { 1, 2, 3, 4, 5 };
        Console.WriteLine(arr.Length);

        var odd = from item in arr where item % 2 == 1 select item;
        Int32 sum = 0;
        foreach (var item in odd)
            sum += item;
        Console.WriteLine(sum);

        Console.WriteLine(arr.Where(v => v % 2 == 1).Sum());

        Int32[3] small = { 7, 8, 9 };
        Console.WriteLine(small.Select(v => v - 6).Count());
        Console.WriteLine(arr.Where(v => v > 1).Count());
    }
}
