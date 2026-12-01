/* EXPECT_ERROR the generic param of */
/* EXPECT_CODE AP5332 */

import System;

using System;

public class Box<Int32 N> { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 n = 4;
        Box<(n + 1)> a;
    }
}
