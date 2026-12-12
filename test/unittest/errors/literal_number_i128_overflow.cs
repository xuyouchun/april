/* EXPECT_ERROR the numeric literal is too large */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = 170141183460469231731687303715884105728i128;
    }
}
