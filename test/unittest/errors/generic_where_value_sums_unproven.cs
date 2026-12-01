/* EXPECT_ERROR cannot prove that */
/* EXPECT_CODE AP5337 */

import System;

using System;

public struct Sum<Int32 A, Int32 B> where A + B <= 100 { }

// A + B <= 200 does not tell A + B <= 100.
public struct Outer<Int32 A, Int32 B> where A + B <= 200 { public Sum<A, B> S; }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
