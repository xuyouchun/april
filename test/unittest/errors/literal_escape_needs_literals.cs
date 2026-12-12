/* EXPECT_ERROR unknown escape sequence */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        String g = "\x41";
    }
}
