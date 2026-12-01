/* EXPECT_ERROR cannot prove that */
/* EXPECT_CODE AP5337 */

import System;

using System;
using System.Numerics;

// Nothing is told about Bits: it can be 0, or more than 65536.
public struct Field<Int32 Bits> { public Int<Bits> Value; }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
