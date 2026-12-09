/* EXPECT_ERROR the condition must be a Boolean */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Object o = null; Console.WriteLine(o ? "a" : "b");
    }
}
