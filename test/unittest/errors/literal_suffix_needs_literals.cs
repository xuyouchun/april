/* EXPECT_ERROR unexpected token "u8" */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "abc"u8;
    }
}
