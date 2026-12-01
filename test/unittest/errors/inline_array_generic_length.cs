/* EXPECT_ERROR does not satisfy the condition on the values of its generic params */
/* EXPECT_CODE AP5336 */

import System;

using System;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        InlineArray<Int32, 2000000> a;
    }
}
