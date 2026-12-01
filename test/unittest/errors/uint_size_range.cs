/* EXPECT_ERROR does not satisfy the condition on the values of its generic params */
/* EXPECT_CODE AP5336 */

import System;

using System;
using System.Numerics;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // The width is from 1 to 65536.
        UInt<0> x;
    }
}
