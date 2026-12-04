/* EXPECT_ERROR the function qr has not 3 results */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        <%sci let [a, b, c] = qr([1, 2; 3, 4]); a %>;
    }
}
