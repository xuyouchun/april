/* EXPECT_ERROR a collection expression cannot be made for the type "System.Int32" */
import System;
using System;
using language csharp; using language collections;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 b = [1];
    }
}
