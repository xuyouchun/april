/* EXPECT_ERROR the text is not a time  */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "25:00"t;
    }
}
