/* EXPECT_ERROR cannot be used as type parameter "T" in */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.Statistics;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // Mean needs a floating point type: Int32 is not one (the constraint is kept by System.ScientificComputing.apl).
        NDArray<Int32> a = NDArray<Int32>.FromArray(new Int32[] { 1, 2, 4 }, 3);
        Console.WriteLine(Describe.Mean(a));
    }
}
