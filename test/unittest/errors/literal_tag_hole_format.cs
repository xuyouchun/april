/* EXPECT_ERROR neither alignment nor format */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = json$$"""[{{k:N2}}]""";
    }
}
