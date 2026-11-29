/* EXPECT_ERROR is ambiguous for */
/* EXPECT_CODE AP5331 */

import System;

using System;

class A
{
    public A(Int64 a) { }

    public A(Int32 a, String? s) : this((Int64)a) { }

    public A(UInt64 a, Object? o) { }

    public A(Int64 a, Object? o) { }

    public A(Int32 a) : this(a, null) { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        new A(1);
    }
}
