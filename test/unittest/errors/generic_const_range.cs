/* EXPECT_ERROR does not fit the type of the generic param */
/* EXPECT_CODE AP5334 */

import System;

using System;

public class Tag<UInt8 K> { public Int32 V { get { return K; } } }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Tag<300> a;
    }
}
