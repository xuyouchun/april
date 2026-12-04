/* EXPECT_ERROR end needs an array that is a name */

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
        x = <%sci (A + 1)[0, end - 1] %>;
    }
}
