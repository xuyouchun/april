/* EXPECT_ERROR cannot prove that */
/* EXPECT_CODE AP5337 */

import System;

using System;

public struct Less<Int32 A, Int32 B> where A < B { }

// N < N + 1 holds, N + 1 < N does not.
public struct Good<Int32 N> where N >= 0 and N <= 100 { public Less<N, (N + 1)> P; }
public struct Bad<Int32 N> where N >= 0 and N <= 100 { public Less<(N + 1), N> P; }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
