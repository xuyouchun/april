/* EXPECT_ERROR its argument must be a constant */
/* EXPECT_CODE AP5332 */

import System;

using System;

public class Box<Int32 N> { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Box<Int32> a;
    }
}
