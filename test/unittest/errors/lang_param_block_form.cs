/* EXPECT_ERROR a parameter has the form key: value */

import System;

using System;
using System.Linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] xs = new Int32[] { 1, 2 };
        Console.WriteLine((<%lq(case) from x in xs select x %>).Count());
    }
}
