/* EXPECT_ERROR no overload of method "Lt" */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Boolean b = <%sci 1i < 2 %>;
    }
}
