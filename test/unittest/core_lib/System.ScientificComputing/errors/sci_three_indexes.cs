/* EXPECT_ERROR an array has two indexes at most */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
        Console.WriteLine(<%sci A[0, 1, 2] %>);
    }
}
