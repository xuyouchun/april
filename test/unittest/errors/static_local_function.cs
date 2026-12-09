/* EXPECT_ERROR a lambda and a local function are not written with the keyword static */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        static Int32 Add(Int32 a) { return a + 1; }
        Console.WriteLine(Add(1));
    }
}
