/* EXPECT_ERROR the conversion overflows at compile time */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // A negative number is not a NUInt on a machine of 32 bits or of 64 bits.
        Console.WriteLine(checked((NUInt)(-1)));
    }
}
