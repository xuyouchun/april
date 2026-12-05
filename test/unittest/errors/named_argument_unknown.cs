/* EXPECT_ERROR no overload of method */

import System;

using System;

class Program
{
    static Int32 F(Int32 a, Int32 b) => a - b;

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(F(a: 1, c: 2));
    }
}
