/* EXPECT_ERROR cannot determine the type of local variable "a" */
import System;
using System;
using language csharp; using language collections;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // No items, no type: nothing tells the type of the array.
        var a = [];
    }
}
