/* EXPECT_ERROR cannot be used as type parameter "T" in */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;
using System.ScientificComputing.AutoDiff;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // Dual needs a floating point type: Int32 is not one (the constraint of the type is kept by System.ScientificComputing.apl).
        Dual<Int32> d;
        Console.WriteLine(d);
    }
}
