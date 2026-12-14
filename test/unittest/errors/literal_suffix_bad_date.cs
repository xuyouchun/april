/* EXPECT_ERROR the text is not a date */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "2023-02-29"d;
    }
}
