/* EXPECT_ERROR the param "a" of a lambda cannot have a default value */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        var f = (Int32 a = 3) => a;
        Console.WriteLine(f(1));
    }
}
