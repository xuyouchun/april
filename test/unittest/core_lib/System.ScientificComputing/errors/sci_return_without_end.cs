/* EXPECT_ERROR ends with an expression */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Double x = 0.0;
        x = <%sci let t = 1; if t > 0 { return 5; } %>;
    }
}
