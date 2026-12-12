/* EXPECT_ERROR a hole cannot be the name of a property */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = json$$"""{ {{k}}: 1 }""";
    }
}
