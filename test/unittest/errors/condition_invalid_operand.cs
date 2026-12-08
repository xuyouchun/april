/* EXPECT_ERROR invalid expression "x == 1 || 2" */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 1;
        Console.WriteLine((x == 1 || 2) ? "y" : "n");
    }
}
