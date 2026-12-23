/* EXPECT_ERROR method "Whereabouts" is not defined */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 arr[3] = { 1, 2, 3 };
        var rr = arr.Whereabouts(1);
        foreach (var item in rr)
            Console.WriteLine(item);
    }
}
