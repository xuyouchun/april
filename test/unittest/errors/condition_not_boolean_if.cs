/* EXPECT_ERROR the condition must be a Boolean, it is of the type "System.Int32" */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 1; if (x) Console.WriteLine("if");
    }
}
