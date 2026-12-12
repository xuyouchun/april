/* EXPECT_ERROR the text is not in base 64 */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "ab=c"b64;
    }
}
