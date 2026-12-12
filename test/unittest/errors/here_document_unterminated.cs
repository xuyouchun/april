/* EXPECT_ERROR unterminated here document */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String s = <<END
text
        ;
    }
}
