/* EXPECT_ERROR is not a generic type or method */

import System;

using System;

struct Buf<Int32 N> where NoSuchRule<N>
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
