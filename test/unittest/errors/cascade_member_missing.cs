/* EXPECT_ERROR method "Where" is not defined */

import System;

using System;
using language linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 arr[3] = { 1, 2, 3 };
        var rr = from item in arr where item % 2 == 1 select item;
        foreach (var item in rr)
            Console.WriteLine(item);
    }
}
