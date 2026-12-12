/* EXPECT_ERROR the text is not a guid */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "xyz"guid;
    }
}
