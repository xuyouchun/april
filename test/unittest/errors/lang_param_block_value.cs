/* EXPECT_ERROR has no value "weird" */

import System;

using System;
using System.Linq;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32[] xs = new Int32[] { 1, 2 };
        Console.WriteLine((``lq(case: weird) from x in xs select x).Count());
    }
}
