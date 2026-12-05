/* EXPECT_ERROR step is for a range */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> v = <%sci [1, 2, 3] %>;
        Double s = <%sci let t = 0; for x in v step 2 { t += x; } t %>;
    }
}
