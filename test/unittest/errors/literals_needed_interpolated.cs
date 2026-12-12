/* EXPECT_ERROR this form of string is given by the language literals */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine($"a {1} b");
    }
}
