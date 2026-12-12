/* EXPECT_ERROR unexpected token "\$" */

import System;
import System.ScientificComputing; using language literals;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
        Console.WriteLine(<%sci A $ 2 %>);
    }
}
