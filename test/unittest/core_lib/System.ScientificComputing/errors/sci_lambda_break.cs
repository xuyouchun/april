/* EXPECT_ERROR break and continue are for the statements of a for or a while */

import System;
import System.ScientificComputing;

using System;
using System.ScientificComputing;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        <%sci quad(x => { break; x }, 0, 1) %>;
    }
}
