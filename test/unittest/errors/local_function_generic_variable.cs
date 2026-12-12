/* EXPECT_ERROR has type params, it is a method of the type: it cannot use the variable "offset" */

import System; using language csharp;
using System;
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 offset = 10;
        T Shift<T>(T x) { Console.WriteLine(offset); return x; }
        Shift(1);
    }
}
