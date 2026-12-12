/* EXPECT_ERROR a positional pattern has 3 items, and the tuple has 2 */

import System;

using System;
using language csharp; using language patterns;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var t = (1, 2);
        Console.WriteLine(t is (1, 2, 3));
    }
}
