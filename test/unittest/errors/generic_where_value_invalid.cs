/* EXPECT_ERROR the condition on the values of the generic params must be made of */

import System;

using System;

public struct Box<Int32 N> where N > Missing { }

class Program
{
    [EntryPoint]
    public static void Main() { }
}
