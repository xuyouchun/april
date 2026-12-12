/* EXPECT_ERROR a hole cannot be */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = xml$$"""<a {{k}}="1"/>""";
    }
}
