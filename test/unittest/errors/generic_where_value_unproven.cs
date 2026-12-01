/* EXPECT_ERROR cannot prove that */
/* EXPECT_CODE AP5337 */

import System;

using System;

public struct Small<Int32 N> where N >= 0 and N <= 100 { }

// Nothing is told about N: it can be 1000.
public struct Outer<Int32 N> { public Small<N> S; }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
