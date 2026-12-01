/* EXPECT_ERROR cannot prove that */
/* EXPECT_CODE AP5337 */

import System;

using System;

public struct Pair<Int32 A, Int32 B> { }

// N + 1 does not fit an Int32 for every N.
public struct Outer<Int32 N> { public Pair<N, (N + 1)> P; }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
