/* EXPECT_ERROR "Dead" is obsolete: gone */
/* EXPECT_CODE AP3242 */

import System;

using System;

class Box
{
    [Obsolete("gone", true)] public void Dead() { }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        new Box().Dead();
    }
}
