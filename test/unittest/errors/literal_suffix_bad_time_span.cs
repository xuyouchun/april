/* EXPECT_ERROR the text is not a time span */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "1:2:3:4"ts;
    }
}
