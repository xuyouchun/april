/* EXPECT_ERROR its argument must be a type, not a constant */
/* EXPECT_CODE AP5333 */

import System;

using System;

public class Pair<T> { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Pair<4> a;
    }
}
