/* EXPECT_ERROR an argument of the attribute "System.ObsoleteAttribute" must be a constant */
/* EXPECT_CODE AP3243 */

import System;

using System;

class Program
{
    static String V = "q";

    [Obsolete(V)]
    static void Old() { }

    [EntryPoint]
    public static void Main()
    {
        Old();
    }
}
