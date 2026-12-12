/* EXPECT_ERROR does not match the start tag */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String k = "k";
        var a = xml"""<a><b></a></b>""";
    }
}
