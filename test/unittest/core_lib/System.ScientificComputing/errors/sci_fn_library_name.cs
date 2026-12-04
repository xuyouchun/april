/* EXPECT_ERROR the name is a function of the language */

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
        <%sci fn sin(a) { return a; } %>;
    }
}
