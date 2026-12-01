/* EXPECT_ERROR method "Multiply" is not defined */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // 2 x 3 times 2 x 3: the columns of the first (3) are not the rows of the second (2).
        Mat<Int32, 2, 3> a;
        Mat<Int32, 2, 3> b;
        Console.WriteLine(a.Multiply(b));
    }
}
