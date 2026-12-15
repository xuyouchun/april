/* EXPECT_ERROR has no parameter "foo" */

import System;

using System;
using System.Linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] xs = new Int32[] { 1, 2 };
        Console.WriteLine((<%lq(foo: bar) from x in xs select x %>).Count());
    }
}
