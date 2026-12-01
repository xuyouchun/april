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
        // WideMul needs a width up to 32768: the result is up to 65536.
        UInt<40000> a;
        Console.WriteLine(a.WideMul(a).GetBitLength());
    }
}
