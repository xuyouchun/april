/* EXPECT_ERROR does not satisfy the condition on the values of its generic params */
/* EXPECT_CODE AP5336 */

import System;

using System;

public struct Even<Int32 N> where N % 2 == 0 { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Even<7> a;
    }
}
