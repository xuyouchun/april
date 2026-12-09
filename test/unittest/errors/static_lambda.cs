/* EXPECT_ERROR a lambda and a local function are not written with the keyword static */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Func<Int32, Int32> f = static x => x + 1;
        Console.WriteLine(f(1));
    }
}
