/* EXPECT_ERROR the text is not an absolute http */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "ftp://example.com"uri;
    }
}
