/* EXPECT_ERROR unexpected characters after the value */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = json"""[1, 2] 3""";
    }
}
