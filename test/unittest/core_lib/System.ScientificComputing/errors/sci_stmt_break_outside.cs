/* EXPECT_ERROR statements of a for or a while */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        NDArray<Double> A = <%sci zeros(2, 2) %>;
        Double x = 0.0;
        <%sci break; %>;
    }
}
