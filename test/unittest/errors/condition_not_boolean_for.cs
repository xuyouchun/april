/* EXPECT_ERROR the condition must be a Boolean */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        for (Int32 i = 3; i; i--) { }
    }
}
