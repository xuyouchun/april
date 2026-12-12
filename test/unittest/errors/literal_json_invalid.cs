/* EXPECT_ERROR json literal: a value is expected */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = json"""{ "a": }""";
    }
}
