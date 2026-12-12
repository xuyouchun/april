/* EXPECT_ERROR cannot be matched by this pattern */

import System;

using System;
using language csharp; using language patterns;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Object o = new Object();
        Console.WriteLine(o is [1, 2]);
    }
}
