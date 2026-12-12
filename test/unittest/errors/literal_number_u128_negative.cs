/* EXPECT_ERROR invalid numeric literal */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = -1u128;
    }
}
