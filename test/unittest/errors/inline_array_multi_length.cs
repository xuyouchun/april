/* EXPECT_ERROR the length of the inline array "m" must be a constant integer */
/* EXPECT_CODE AP5328 */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 m[1024][1025];
        m[0][0] = 1;
    }
}
