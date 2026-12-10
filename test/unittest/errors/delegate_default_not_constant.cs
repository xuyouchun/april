/* EXPECT_ERROR not a constant */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Int32 x = 3;
        Delegate<Int32 result, Int32 a = x> f = (Int32 a) => a;
    }
}
