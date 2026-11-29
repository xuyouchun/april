/* EXPECT_ERROR is ambiguous for */
/* EXPECT_CODE AP5331 */

import System;

using System;

class A
{
    public A(Int32 a, Object? o) { }

    public A(Object? o, Int32 a) { }

    public A(Int32 a) : this(a, 1) { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        new A(1);
    }
}
