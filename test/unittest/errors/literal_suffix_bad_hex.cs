/* EXPECT_ERROR the text is not an even count of hexadecimal digits */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "abc"hex;
    }
}
