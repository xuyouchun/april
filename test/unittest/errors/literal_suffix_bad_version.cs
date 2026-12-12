/* EXPECT_ERROR the text is not a version */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "1"v;
    }
}
