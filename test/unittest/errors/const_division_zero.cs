/* EXPECT_ERROR must be a constant */

import System;

using System;

class Program
{
    // A division by zero is made when the program runs: it is not a constant.
    const Int32 Value = 10 / 0;

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Value);
    }
}
