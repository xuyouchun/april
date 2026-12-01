/* EXPECT_ERROR operator "\+" is not defined */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Mat<Int32, 2, 3> a;
        Mat<Int32, 3, 2> b;
        Console.WriteLine(a + b);
    }
}
