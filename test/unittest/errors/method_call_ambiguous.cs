/* EXPECT_ERROR conflicts in type */
/* EXPECT_CODE AP3212 */

import System;

using System;

class S
{
    public static String F(Int32 a, Object? o) { return "a"; }

    public static String F(Object? o, Int32 a) { return "b"; }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(S.F(1, 2));
    }
}
