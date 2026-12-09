/* EXPECT_ERROR the condition must be a Boolean */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 1; do { x = 0; } while (x);
    }
}
