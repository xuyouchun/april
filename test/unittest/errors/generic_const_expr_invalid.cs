/* EXPECT_ERROR the generic param of */
/* EXPECT_CODE AP5332 */

import System;

using System;

public struct Box<Int32 A> { }

// A comparison is not a number.
public struct Outer<Int32 N> where N >= 0 and N <= 100 { public Box<(N < 3)> P; }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
