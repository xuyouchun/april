/* EXPECT_ERROR cannot implicitly convert type */
import System;
using System;
using language csharp;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Action<ref Int32> a = (Int32 x) => { };
    }
}
