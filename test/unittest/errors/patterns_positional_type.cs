/* EXPECT_ERROR method "Deconstruct" is not defined in type "System.Int32" */

import System;

using System;
using language csharp; using language patterns;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 n = 5;
        Console.WriteLine(n is (1, 2));
    }
}
