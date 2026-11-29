/* EXPECT_ERROR the length of the inline array "buf" must be a constant integer */
/* EXPECT_CODE AP5328 */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 n = 4;
        Int32 buf[n];
        buf[0] = 1;
    }
}
