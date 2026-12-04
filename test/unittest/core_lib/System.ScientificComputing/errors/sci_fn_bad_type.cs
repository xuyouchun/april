/* EXPECT_ERROR the type is num, array, complex or carray */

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
        <%sci fn f(a: matrix) { return a; } %>;
    }
}
