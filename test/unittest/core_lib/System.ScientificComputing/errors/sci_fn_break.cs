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
        Double x = 0.0;
        <%sci for i in 0 .. 3 { fn f(a) { break; return a; } } %>;
    }
}
