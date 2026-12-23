/* EXPECT_ERROR "u8" is a keyword of the language lit: add `using language lit;` */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var g = "abc"u8;
    }
}
