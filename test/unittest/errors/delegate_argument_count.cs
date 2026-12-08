/* EXPECT_ERROR the delegate "f" takes 1 arguments, 0 are given */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Func<Int32, Int32> f = a => a;
        Console.WriteLine(f());
    }
}
