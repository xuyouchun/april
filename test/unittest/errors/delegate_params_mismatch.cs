/* EXPECT_ERROR cannot implicitly convert type */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Delegate<Int32, params Int32[]> g = (Int32[] a) => 1;
    }
}
