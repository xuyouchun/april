/* EXPECT_ERROR the length of the inline array "System.Int32" must be a constant integer */
/* EXPECT_CODE AP5328 */

import System;

using System;

class Program
{
    static Int32 Sum(Int32[2000000] x) { return 0; }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(1);
    }
}
