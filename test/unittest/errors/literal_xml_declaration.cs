/* EXPECT_ERROR declaration of the document is not allowed */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = xml"""<?xml version="1.0"?><a/>""";
    }
}
