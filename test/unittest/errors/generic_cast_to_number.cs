/* EXPECT_ERROR cannot convert the generic type "T" to "Int32" */

import System;

using System;
using System.Numerics;

class Program
{
    static Int32 Truncate<T>(T x) where T : IFloatingPointIeee754<T>
    {
        return (Int32)T.Floor(x);
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Truncate<Double>(3.7));
    }
}
