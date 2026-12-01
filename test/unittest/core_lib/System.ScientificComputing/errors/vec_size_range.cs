/* EXPECT_ERROR does not satisfy the condition on the values of its generic params */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // The sizes go from 1 to 32.
        Mat<Int32, 40, 2> a;
        Vec<Int32, 0> b;
    }
}
