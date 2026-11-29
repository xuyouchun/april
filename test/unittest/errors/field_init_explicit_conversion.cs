/* EXPECT_ERROR cannot implicitly convert type "System.Single" to "System.Half" */
/* EXPECT_CODE AP5302 */

import System;

using System;

class C
{
    public Half h = 1.5f;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
    }
}
