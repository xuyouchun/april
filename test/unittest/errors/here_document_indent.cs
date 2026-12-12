/* EXPECT_ERROR less indentation than its end */

import System; using language literals;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String s = <<END
    text
  bad
    END;
    }
}
